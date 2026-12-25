#!/usr/bin/env python3
"""Re-enable motorcycle traction control while keeping Drive V’s handling.

Drive V disables traction control on story-era motorcycles. Most DLC bikes
already have it enabled.
"""

import sys
import xml.etree.ElementTree as ET
import zipfile
from pathlib import Path

HF_FORCE_NO_TC_OR_SC = 0x2000000
HANDLING_FILES = ("content/handling.meta", "content/mp25/handling.meta")


def is_motorcycle(item):
    if item.find(".//Item[@type='CBikeHandlingData']") is None:
        return False
    if item.find(".//Item[@type='CBoatHandlingData']") is not None:
        return False
    flags = int((item.findtext("strModelFlags") or "0").strip() or "0", 16)
    if flags & 0x1000:  # bicycle / inductor
        return False
    name = (item.findtext("handlingName") or "").strip().upper()
    return bool(flags & 0x400000) or name == "CHIMERA"


def patch_handling(xml_bytes):
    root = ET.fromstring(xml_bytes)
    for item in root.findall("./HandlingData/Item[@type='CHandlingData']"):
        if not is_motorcycle(item):
            continue
        el = item.find("strHandlingFlags")
        if el is None:
            continue
        flags = int((el.text or "0").strip() or "0", 16)
        if flags & HF_FORCE_NO_TC_OR_SC:
            flags &= ~HF_FORCE_NO_TC_OR_SC
            el.text = format(flags, "X") if flags else "0"
    ET.indent(root, space="  ")
    return '<?xml version="1.0" encoding="UTF-8"?>\n' + ET.tostring(root, encoding="unicode") + "\n"


def main():
    src_oiv, out_oiv = Path(sys.argv[1]), Path(sys.argv[2])
    assembly = Path(__file__).with_name("assembly.xml")

    with zipfile.ZipFile(src_oiv) as zin, zipfile.ZipFile(out_oiv, "w", zipfile.ZIP_DEFLATED) as zout:
        zout.write(assembly, "assembly.xml")
        for member in HANDLING_FILES:
            zout.writestr(member, patch_handling(zin.read(member)))


if __name__ == "__main__":
    main()
