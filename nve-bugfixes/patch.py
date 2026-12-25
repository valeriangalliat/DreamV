"""Repair the NVE Legacy Carbonizzare roof without replacing its light glass."""
import argparse
from hashlib import sha256
from pathlib import Path
import struct
from zipfile import ZipFile
import zlib

from vegetation.conifers import entries

# The offsets and geometry ordering below apply only to these decoded NVE YFTs.
HASHES = {
    "carbonizzare.yft": "bf9048e49a98f21d36e4a38f766847d1182aebc6eb8d269fb0a9ca8aa335968f",
    "carbonizzare_hi.yft": "88ce1cfb2727315318656c3ec057b7aa98a50b62cdb09dc61065db2bf1a8aa79",
}
BASE = 0x50000000  # RSC7 system block
ROOF_SLOT = 3
INTERIOR_SLOT = 8
EMISSIVE_STRIDE = 52
INTERIOR_STRIDE = 44
ROOF_VERTICES = 279
ROOF_INDICES = 966
LIGHT_VERTICES = 13
LIGHT_INDICES = 27


def repair(name, original):
    if sha256(original).hexdigest() != HASHES[name]:
        raise ValueError(f"Unknown {name}. Review the roof geometry before patching.")
    data = bytearray(original)

    def ptr(offset):
        return struct.unpack_from("<Q", data, offset)[0] - BASE

    def write(offset, fmt, *values):
        struct.pack_into("<" + fmt, data, offset, *values)

    # Follow the fragment's drawable and its high-detail model list to
    # the first model in each YFT. Recheck the slots against the roof bones
    # and carbonizzare_interior_1024 texture when NVE changes.
    high = name == "carbonizzare_hi.yft"
    drawable = ptr(0x30)
    models = ptr(drawable + 0x50)
    model = ptr(ptr(models))
    table = ptr(model + 8)
    mapping = ptr(model + 32)
    geom = ptr(table + ROOF_SLOT * 8)
    interior = ptr(table + INTERIOR_SLOT * 8)
    material = struct.unpack_from("<H", data, mapping + INTERIOR_SLOT * 2)[0]
    declaration = ptr(ptr(interior + 24) + 48)
    vb, ib = ptr(geom + 24), ptr(geom + 56)
    vertices, indices = ptr(vb + 16), ptr(ib + 16)

    # Standard YFT also has 13 unrelated emissive vertices (9 triangles).
    # Leave these in the original draw call and split the roof into its own.
    skip = 0 if high else LIGHT_VERTICES
    start = vertices + skip * EMISSIVE_STRIDE
    end = start + ROOF_VERTICES * EMISSIVE_STRIDE
    roof = bytearray()
    for pos in range(start, end, EMISSIVE_STRIDE):
        # Drop the second UV channel and restore opaque vertex alpha as on
        # Rockstar's soft_3, flap_l and flap_r. Preserve position and skinning.
        roof.extend(original[pos:pos+35] + b"\xff" + original[pos+36:pos+INTERIOR_STRIDE])

    if high:
        write(mapping + ROOF_SLOT * 2, "H", material)
    else:
        # Pack the extra records into the space reclaimed from UV2. All
        # allocations stay within the old vertex buffer and its resource page.
        start = (start + 15) & ~15
        cursor = start + len(roof)

        def store(block):
            nonlocal cursor
            offset = (cursor + 15) & ~15
            cursor = offset + len(block)
            if cursor > end:
                raise ValueError("Roof split exceeds original vertex allocation")
            data[offset:cursor] = block
            return offset

        # Copy the geometry including its 81 bone IDs and the two buffer headers.
        new_geom = store(original[geom:geom+160+81*2])
        new_vb = store(original[vb:vb+128])
        new_ib = store(original[ib:ib+96])
        roof_indices = indices + LIGHT_INDICES * 2
        triangles = struct.unpack_from(f"<{ROOF_INDICES}H", original, roof_indices)
        # The roof indices already fit in the original index buffer. Move
        # the small prefix out first to keep both index lists aligned.
        prefix = store(original[indices:roof_indices])
        write(ib + 16, "Q", BASE + prefix)
        write(indices, f"{ROOF_INDICES}H", *(i-skip for i in triangles))
        write(geom + 88, "IIH", LIGHT_INDICES, LIGHT_INDICES // 3, skip)
        write(vb + 24, "I", skip)
        write(ib + 8, "I", LIGHT_INDICES)

        # Append a 17th geometry, keeping the original conservative bounds
        # for both parts. The first bounds record encloses the entire model.
        bounds = ptr(model + 24)
        maps = store(original[mapping:mapping+32] + struct.pack("<H", material))
        geos = store(original[table:table+128] + struct.pack("<Q", BASE + new_geom))
        roof_bounds = bounds + (ROOF_SLOT + 1) * 32
        boxes = store(original[bounds:bounds+17*32] + original[roof_bounds:roof_bounds+32])
        write(model + 8, "QHH", BASE + geos, 17, 17)
        write(model + 24, "QQ", BASE + boxes, BASE + maps)
        write(model + 46, "H", 17)
        geom, vb, ib = new_geom, new_vb, new_ib
        write(geom + 24, "Q", BASE + vb)
        write(geom + 56, "Q", BASE + ib)
        write(geom + 104, "Q", BASE + geom + 160)
        write(geom + 88, "IIH", ROOF_INDICES, ROOF_INDICES // 3, ROOF_VERTICES)
        write(vb + 24, "I", ROOF_VERTICES)
        write(ib + 8, "I", ROOF_INDICES)

    data[start:start+len(roof)] = roof
    write(geom + 112, "H", INTERIOR_STRIDE)
    write(geom + 120, "Q", BASE + start)
    write(vb + 8, "H", INTERIOR_STRIDE)
    write(vb + 16, "Q", BASE + start)
    write(vb + 32, "Q", BASE + start)
    write(vb + 48, "Q", BASE + declaration)
    return data


def models(dlc):
    vehicles, _ = entries(dlc)["x64/vehicles.rpf"]
    files = entries(dlc, vehicles)
    for name in HASHES:
        offset, size = files[name]
        yield name, dlc[offset:offset+size]


def build(source, output, restore):
    with ZipFile(source) as installer:
        dlc = installer.read("content/mod/NVE_vehicles/dlc.rpf")
    with ZipFile(output, "w") as out:
        out.write(Path(__file__).with_name("assembly.xml"), "assembly.xml")
        for name, raw in models(dlc):
            if not restore:
                fixed = repair(name, zlib.decompress(raw[16:], -15))
                encoder = zlib.compressobj(wbits=-15)
                raw = raw[:16] + encoder.compress(fixed) + encoder.flush()
            out.writestr("content/" + name, raw)


def verify(source, package):
    with ZipFile(package) as patch:
        for name, raw in models(source.read_bytes()):
            expected = patch.read("content/" + name)
            if raw[:16] != expected[:16] or zlib.decompress(raw[16:], -15) != zlib.decompress(expected[16:], -15):
                raise ValueError(f"Installed {name} differs from package")
            print("Verified", name)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--verify", action="store_true")
    parser.add_argument("--restore", action="store_true")
    parser.add_argument("source", type=Path)
    parser.add_argument("package", type=Path)
    args = parser.parse_args()
    if args.verify:
        verify(args.source, args.package)
    else:
        build(args.source, args.package, args.restore)
