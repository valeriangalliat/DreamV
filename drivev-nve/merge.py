"""Merge Drive V's vehicle changes into NVE using Drive V's restoration OIV as baseline."""

from pathlib import Path
from struct import iter_unpack, pack_into, unpack_from
import sys
import xml.etree.ElementTree as ET
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED


def use_drive(stock, drive, nve, label):
    if drive == stock or drive == nve:
        return False
    if nve != stock:
        raise ValueError(f"Conflicting changes to {label}")
    return True


def value(node):
    return None if node is None else ET.tostring(node).strip()


def vehicles(stock, drive, nve):
    roots = [ET.fromstring(data) for data in (stock, drive, nve)]
    # The Heists file contains two velum2 entries. Preserve both in their original order.
    models = [[item.findtext("modelName") for item in r.find("InitDatas")] for r in roots]
    if not models[0] == models[1] == models[2]:
        raise ValueError("Heists vehicle lists differ")
    for root in roots:
        ET.indent(root)
    for base, mod, out in zip(*(r.find("InitDatas") for r in roots)):
        for tag in dict.fromkeys(field.tag for row in (base, mod) for field in row):
            old, field, current = (row.find(tag) for row in (base, mod, out))
            label = f"{mod.findtext('modelName')}/{tag}"
            if use_drive(value(old), value(field), value(current), label):
                if field is None:
                    out.remove(current)
                elif current is None:
                    out.append(field)
                else:
                    out[list(out).index(current)] = field
    return ET.tostring(roots[2], encoding="utf-8", xml_declaration=True)


# Legacy PSO data blocks. Offsets in PMAP are absolute, array pointers are block-relative.
KIT = 0x287AB4AA   # CVehicleKit, 120 bytes, statMods descriptor at +56
STAT = 0x0E84E473  # CVehicleModStat, 32 bytes


def blocks(data):
    magic, pos = unpack_from(">4sI", data)
    tag, size = unpack_from(">4sI", data, pos)
    if magic != b"PSIN" or tag != b"PMAP" or data[-20:-16] != b"CHKS":
        raise ValueError("Expected Legacy carcols PSO")
    return list(iter_unpack(">4I", data[pos + 16:pos + size]))


def kits(data):
    if unpack_from(">II", data, len(data) - 12) != (len(data), checksum(data)):
        raise ValueError("Invalid carcols checksum or length")
    table = blocks(data)
    by_type = {key: (offset, length) for key, offset, _, length in table}
    start, length = by_type[KIT]
    stats, size = by_type[STAT]
    block_id = next(i for i, row in enumerate(table, 1) if row[0] == STAT)
    result = {}
    used = 0
    for pos in range(start, start + length, 120):
        kit = unpack_from(">H", data, pos + 12)[0]
        pointer, count, capacity = unpack_from(">I4xHH", data, pos + 56)
        if kit in result or count != capacity or pointer != ((used << 12 | block_id) if count else 0):
            raise ValueError(f"Unexpected statMods layout for kit {kit}")
        result[kit] = data[stats + used:stats + used + 32 * count]
        used += 32 * count
    if used != size or length != len(result) * 120:
        raise ValueError("Unexpected carcols block size")
    return result


def checksum(data):
    # RAGE PSO checksum over signed bytes with the size and checksum fields cleared.
    data = bytearray(data)
    data[-12:-4] = bytes(8)
    h = 0x3FAC7125
    for byte in memoryview(data).cast("b"):
        h = ((h + byte) * 1025) & 0xFFFFFFFF
        h ^= h >> 6
    h = (h * 9) & 0xFFFFFFFF
    return ((h ^ (h >> 11)) * 32769) & 0xFFFFFFFF


def carcols(stock, drive, nve):
    base, mod, merged = map(kits, (stock, drive, nve))
    if not base.keys() == mod.keys() == merged.keys():
        raise ValueError("Vehicle kit IDs differ")
    for kit in merged:
        if use_drive(base[kit], mod[kit], merged[kit], f"kit {kit} statMods"):
            merged[kit] = mod[kit]

    out = bytearray(nve)
    table = blocks(nve)
    start = next(row[1] for row in table if row[0] == KIT)
    index = next(i for i, row in enumerate(table) if row[0] == STAT)
    _, offset, _, size = table[index]
    stats = bytearray()
    for i, records in enumerate(merged.values()):
        count = len(records) // 32
        pointer = (len(stats) << 12 | (index + 1)) if count else 0
        pack_into(">I4xHH", out, start + 120 * i + 56, pointer, count, count)
        stats.extend(records)

    # Extra suspension levels grow PSIN and shift the following blocks and PMAP.
    out[offset:offset + size] = stats
    delta = len(stats) - size
    pmap = unpack_from(">I", nve, 4)[0] + delta
    pack_into(">I", out, 4, pmap)
    for i, (key, pos, _, _) in enumerate(table):
        entry = pmap + 16 + 16 * i
        if pos > offset:
            pack_into(">I", out, entry + 4, pos + delta)
        if key == STAT:
            pack_into(">I", out, entry + 12, len(stats))
    pack_into(">II", out, len(out) - 12, len(out), checksum(out))
    if kits(bytes(out)) != merged:
        raise ValueError("Merged carcols failed verification")
    return out


if __name__ == "__main__":
    with ZipFile(sys.argv[1]) as stock, ZipFile(sys.argv[2]) as drive, ZipFile(sys.argv[3]) as nve:
        def inputs(path, nve_path):
            return stock.read(path), drive.read(path), nve.read("content/mod/" + nve_path)
        xml = vehicles(*inputs("content/heist/vehicles.meta", "dlc_patch/mpheist/vehicles.meta"))
        ymt = carcols(*inputs("content/carcols.ymt", "carcols.ymt"))
    with ZipFile(sys.argv[4], "w") as package:
        # Fixed timestamps keep repeated builds byte-identical.
        for name, data in [("assembly.xml", Path(__file__).with_name("assembly.xml").read_bytes()),
                           ("content/vehicles.meta", xml), ("content/carcols.ymt", ymt)]:
            package.writestr(ZipInfo(name), data, compress_type=ZIP_DEFLATED)
