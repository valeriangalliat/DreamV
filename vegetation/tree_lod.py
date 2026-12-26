"""Build and verify the 75% conifer and palm LOD patch for GTA V Legacy."""
from pathlib import Path
import argparse
import struct
import xml.etree.ElementTree as ET
from zipfile import ZipFile, ZipInfo
import zlib

LOD_SCALE = 0.75
PROPS = 'x64/veg_props.rpf'
CONIFERS = {f'prop_tree_cedar_0{i}' for i in (2, 3, 4)} | {
    f'prop_tree_cedar_s_0{i}' for i in (1, 2, 4, 5, 6)
} | {'prop_tree_pine_01', 'prop_tree_pine_02', 'test_tree_cedar_trunk_001', 'prop_w_r_cedar_01'}


# Fan 03A and Plant 01C have no second mesh. Huge 01B's separate _lod
# drawable starts with a single triangle and is already a distance proxy.
PALMS = {'palm_01', 'palm_02', 'palm_03', 'palm_04', 'prop_fan_palm_01a'} | {
    'prop_palm_' + suffix for suffix in (
        'fan_03_b', 'fan_03_c', 'fan_03_c_graff', 'fan_03_d', 'fan_03_d_graff', 'fan_04_d',
        'huge_01a', 'huge_01b', 'med_01a', 'med_01b', 'med_01c', 'med_01d',
        'sm_01a', 'sm_01d', 'sm_01e', 'sm_01f',
    )
}
TARGETS = CONIFERS | PALMS


def entries(data, base=0):
    magic, count, size, mode = struct.unpack_from('<4sII4s', data, base)
    if (magic, mode) != (b'7FPR', b'OPEN'):
        raise ValueError('Expected open RPF7')
    table = base + 16
    names = data[table + count*16:table + count*16 + size]

    def walk(i, prefix):
        flags, a, b = struct.unpack_from('<QII', data, table + i*16)
        path = prefix + names[flags & 65535:].split(b'\0', 1)[0].decode()
        if flags >> 32 == 0x7fffff00:
            for j in range(a, a+b):
                yield from walk(j, path+'/' if path else '')
        else:
            start = base + ((flags >> 40) & 0x7fffff)*512
            yield path, (start, (flags >> 16 & 0xffffff) or a)
    return dict(walk(0, ''))


def models(data):
    base, _ = entries(data)[PROPS]
    files = entries(data, base)
    for stem in sorted(TARGETS):
        name = stem + '.ydr'
        start, size = files[name]
        raw = data[start:start+size]
        if raw[:4] != b'RSC7':
            raise ValueError(name)
        yield name, raw[:16], zlib.decompress(raw[16:], -15)


def scale(data):
    # Legacy DrawableBase: four model pointers at 0x50, four LOD floats at 0x70.
    tiers = struct.unpack_from('<4Q', data, 0x50)
    high, med, low, last = struct.unpack_from('<4f', data, 0x70)
    if all(tiers[:2]) and not any(tiers[2:]) and 0 < high <= 200 and med == low == last == 9998:
        return data[:112] + struct.pack('<f', high * LOD_SCALE) + data[116:]
    if not (all(tiers[:3]) and not tiers[3] and 0 < high < med < 200 and low == last == 9998):
        raise ValueError('Unexpected drawable layout')
    return data[:112] + struct.pack('<2f', high * LOD_SCALE, med * LOD_SCALE) + data[120:]


def build(installer, output):
    root = ET.parse(Path(__file__).with_suffix('.xml')).getroot()
    archive = root.find('content/archive/archive')
    with ZipFile(installer) as src:
        data = src.read('content/mod/NVE_vegetation/dlc.rpf')
    with ZipFile(output, 'w') as package:
        for name, header, drawable in models(data):
            compressor = zlib.compressobj(wbits=-15)
            payload = compressor.compress(scale(drawable)) + compressor.flush()
            package.writestr(ZipInfo('content/' + name), header + payload)
            ET.SubElement(archive, 'add', source=name).text = name
        package.writestr(ZipInfo('assembly.xml'), ET.tostring(root, encoding='utf-8', xml_declaration=True))


def verify(installed, patch):
    with ZipFile(patch) as package:
        for name, header, drawable in models(installed.read_bytes()):
            raw = package.read('content/' + name)
            if header != raw[:16] or drawable != zlib.decompress(raw[16:], -15):
                raise ValueError('Installed tree differs from patch: ' + name)
    print(f'Verified {len(CONIFERS)} installed NVE conifers and {len(PALMS)} palms')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verify', action='store_true', help='Compare the installed DLC with an existing patch')
    parser.add_argument('source', type=Path, help='NVE Part One installer or installed dlc.rpf for --verify')
    parser.add_argument('patch', type=Path)
    args = parser.parse_args()
    if args.verify:
        verify(args.source, args.patch)
    else:
        build(args.source, args.patch)
