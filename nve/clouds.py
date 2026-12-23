"""Build the native-cloud overlay for November 2026 NVE Legacy without ReShade."""

import re
import sys
import xml.etree.ElementTree as ET
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

WEATHERS = ("clouds", "clearing", "overcast", "rain", "thunder")
CLOUD_FIELD = re.compile(rb"<(\w*cloud\w*)>[^<]*</\1>")


def presets(data):
    items = ET.fromstring(data).findall("WeatherTypes/Item")
    return {item.findtext("Name"): item.findtext("CloudSettingsName") for item in items}


def weather(full, classic):
    # Leave full NVE's water, lighting and weather cycles alone.
    targets = presets(classic)
    changed = {k for k, v in presets(full).items() if targets.get(k) != v}
    if changed != {"CLOUDS", "OVERCAST", "RAIN", "THUNDER"}:
        raise ValueError("Unexpected cloud presets. Check the NVE release.")

    def replace(match):
        name = match[1].decode()
        if name not in changed:
            return match[0]
        return match[0].replace(b"SUNNYclouds", targets[name].encode())

    result = re.sub(rb"<Name>(\w+)</Name>(?:(?!</Item>).)*?</CloudSettingsName>", replace, full, flags=re.S)
    if presets(result) != targets:
        raise ValueError("Could not match Classic cloud presets")
    return result


def cloud_fields(full, classic):
    # Match each region separately, retaining the formatting of unrelated fields.
    fields = list(CLOUD_FIELD.finditer(classic))
    if [m[1] for m in fields] != [m[1] for m in CLOUD_FIELD.finditer(full)]:
        raise ValueError("Mismatched timecycle cloud fields")
    source = iter(fields)
    return CLOUD_FIELD.sub(lambda _: next(source)[0], full)


def build(full, classic, output):
    manifest = ET.parse(Path(__file__).with_name("assembly.xml"))
    archive = manifest.find("content/archive")
    path = "content/mod/"
    files = {"levels/gta5/weather.xml": weather(
        full.read(path + "weather.xml"), classic.read(path + "weather.xml")
    )}
    for name in WEATHERS:
        filename = f"w_{name}.xml"
        original = full.read(path + filename)
        patched = cloud_fields(original, classic.read(path + filename))
        if patched != original:
            files["timecycle/" + filename] = patched

    with ZipFile(output, "w", ZIP_DEFLATED) as package:
        for target, data in files.items():
            ET.fromstring(data)
            name = Path(target).name
            ET.SubElement(archive, "add", source=name).text = "common/data/" + target
            package.writestr("content/" + name, data)
        package.writestr("assembly.xml", ET.tostring(manifest.getroot(), encoding="utf-8", xml_declaration=True))


if __name__ == "__main__":
    with ZipFile(sys.argv[1]) as full, ZipFile(sys.argv[2]) as classic:
        with full.open("1. NaturalVision Installer - PART ONE.oiv") as base, classic.open("NaturalVision Classic - Installer.oiv") as native:
            with ZipFile(base) as regular, ZipFile(native) as fallback:
                build(regular, fallback, sys.argv[3])
