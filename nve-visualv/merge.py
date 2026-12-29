"""Merge VisualV lighting and native clouds with NVE weather effects for GTA V Legacy."""

from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET
from zipfile import ZIP_DEFLATED, ZipFile

HERE = Path(__file__).resolve().parent
DATA = "common/data/"
LEVELS = DATA + "levels/gta5/"
TC = DATA + "timecycle/"
NVE_SETTINGS_KEYS = (
    b"rain.NumberParticles",
    b"car.sirens.SpecularFade",
    b"car.sirens.ShadowFade",
    b"vehicle.lights.fadeDistance.sirens",
    b"car.sirenlight.day.emissive.off",
    b"car.sirenlight.night.emissive.off",
    b"car.defaultlight.day.emissive.on",
    b"car.defaultlight.night.emissive.on",
    b"pedlight.coronaHDR",
)
# Replace the shared weather timecycles and preserve the special weather files.
CYCLES = ("blizzard clear clearing clouds extrasunny foggy halloween neutral "
          "overcast rain smog snow snowlight thunder xmas").split()
EXTRA_CLOUDS = {"FOGGY_DEEP": "MEDIUMclouds", "HURRICANE": "HEAVYclouds",
                "SANDSTORM": "LIGHTclouds"}


def xml(root):
    return ET.tostring(root, encoding="utf-8", xml_declaration=True)


def weather(nve, visualv, keyframes):
    # Keep every NVE weather type and effect. Change only cloud references and rotation.
    base, donor = ET.fromstring(nve), ET.fromstring(visualv)
    presets = {item.findtext("Name"): item.findtext("CloudSettingsName")
               for item in donor.find("WeatherTypes")}
    valid = {item.findtext("Name") for item in ET.fromstring(keyframes).find("SettingsMap")}
    types = base.find("WeatherTypes")
    names = {item.findtext("Name") for item in types}
    if presets.keys() - names or names - presets.keys() != EXTRA_CLOUDS.keys():
        raise ValueError("Weather types changed. Review the three NVE cloud mappings.")
    presets.update(EXTRA_CLOUDS)
    if not set(presets.values()) <= valid:
        raise ValueError("Cloud preset absent from VisualV cloudkeyframes.xml")
    for item in types:
        item.find("CloudSettingsName").text = presets[item.findtext("Name")]
    rotation = donor.find("WeatherCycles")
    if rotation is None or len(rotation) == 0 or any(i.findtext("CycleName") not in names for i in rotation):
        raise ValueError("Invalid VisualV weather rotation")
    base.remove(base.find("WeatherCycles"))
    base.append(rotation)
    return xml(base)


def settings(nve, visualv):
    # Preserve VisualV formatting. Use the standalone performance patch as the source of truth.
    puddles = re.compile(rb"(?im)^(puddles\.[\w.]+)([ \t]+)([^\s#]+)")
    nve_fields = puddles.findall(nve)
    values = {key.lower(): value for key, _, value in nve_fields}
    keys = [m[1].lower() for m in puddles.finditer(visualv)]
    if not values or len(nve_fields) != len(values) or len(keys) != len(values) or set(keys) != values.keys():
        raise ValueError("Expected matching, unique puddle settings in NVE and VisualV")
    result = puddles.sub(lambda m: m[1] + m[2] + values[m[1].lower()], visualv)
    for key in NVE_SETTINGS_KEYS:
        field = re.compile(rb"(?m)^(" + re.escape(key) + rb"[ \t]+)([^\s#]+)")
        matches = field.findall(nve)
        if len(matches) != 1 or len(field.findall(result)) != 1:
            raise ValueError(f"Expected one setting for {key!r}")
        result = field.sub(lambda m: m[1] + matches[0][1], result)
    fix = ET.parse(HERE.parent / "underwater-perf-fix/assembly.xml")
    line = fix.findtext(".//replace[@line='bokeh.cocThreshold']").encode()
    result, count = re.subn(rb"(?m)^bokeh\.cocThreshold[ \t]+[^\r\n]*", lambda _: line, result)
    if count != 1:
        raise ValueError("Expected one bokeh.cocThreshold in VisualV")
    return result


def build(nve, visualv, output):
    def read_nve(name):
        return nve.read("content/mod/" + name)

    def read_visualv(path):
        return visualv.read("content/update.rpf/" + path)

    paths = [DATA + "clouds.xml", DATA + "cloudkeyframes.xml", LEVELS + "time.xml",
             DATA + "effects/vfxlightningsettings.xml", DATA + "watertune.xml", TC + "underwater_deep.xml",
             "x64/levels/gta5/cloudhats/v_clouds.rpf"]
    paths.extend(DATA + f"lensflare_{character}.xml" for character in ("f", "m", "t"))
    paths.extend(TC + f"w_{sky}.xml" for sky in CYCLES)
    files = {path: read_visualv(path) for path in paths}
    files["x64/textures/graphics.ytd"] = read_nve("graphics.ytd")
    settings_path = DATA + "visualsettings.dat"
    weather_path = LEVELS + "weather.xml"
    files[settings_path] = settings(read_nve("visualsettings.dat"), read_visualv(settings_path))
    files[weather_path] = weather(
        read_nve("weather.xml"), read_visualv(weather_path), files[DATA + "cloudkeyframes.xml"]
    )

    # A shared modifier can live in different files in the two mods.
    names = [f"timecycle_mods_{i}.xml" for i in range(1, 5)]
    mods = {name: ET.fromstring(read_visualv(TC + name)) for name in names}
    known = {m.attrib["name"].lower() for doc in mods.values() for m in doc}
    for name, doc in mods.items():
        for modifier in ET.fromstring(read_nve(name)):
            key = modifier.attrib["name"]
            if key.lower() in known:
                continue
            if key == "WATER_lab_cooling":  # NVE declares 95 fields but supplies 96.
                modifier.set("numMods", str(len(modifier)))
            doc.append(modifier)
        files[TC + name] = xml(doc)

    manifest = ET.parse(HERE / "assembly.xml").getroot()
    archive = manifest.find("content/archive")
    with ZipFile(output, "w", ZIP_DEFLATED) as package:
        for path, raw in sorted(files.items()):
            name = Path(path).name
            ET.SubElement(archive, "add", source=name).text = path
            package.writestr("content/" + name, raw)
        package.writestr("assembly.xml", xml(manifest))


if __name__ == "__main__":
    with ZipFile(sys.argv[1]) as nve, ZipFile(sys.argv[2]) as visualv:
        build(nve, visualv, sys.argv[3])
