# NVE + VisualV

NVE's volumetric clouds need ReShade. VisualV supplies a native sky and
matching lighting. The [overlay](merge.py) takes selected files from VisualV.
Installing full VisualV afterward would overwrite the mix.

Allow about 32 GB for the NVE download and extraction, plus room for the
installed mods. Use `make nve-visualv` to reapply just the overlay.

## What each mod controls

| Files | Why |
|---|---|
| `timecycle/w_*.xml`, `time.xml` | VisualV sets exposure, daylight timing and fog to match its sky. |
| `clouds.xml`, `cloudkeyframes.xml`, `v_clouds.rpf` | VisualV's cloud presets, models and textures need to stay together. |
| `weather.xml` | VisualV sets the rotation and cloud presets because NVE references `SUNNYclouds`, which VisualV lacks. NVE keeps its rain, wind, wetness and ocean effects. |
| `graphics.ytd`, `visualsettings.dat` | Both mods use the same puddle layout texture but different settings. We keep NVE's puddle settings with its rain. VisualV supplies global settings with the [underwater fix](../README.md#crossover-notes) and NVE vehicle lights and pedestrian coronas. |
| `timecycle_mods_1.xml` through `_4.xml` | VisualV wins for shared names. NVE maps and interiors still need the definitions unique to NVE. |

We kept stock NVE vehicle lighting after comparing all three options in game.
VisualV's emergency lights looked too dim, and NVE's Brighter Emergency
Lights add-on looked too bright. Stock NVE looked the most natural.

We left out Volumetric Headlights. The beams looked better when we toggled
the effect on, but we weren’t sure we’d notice while driving. We didn’t measure
the impact on frame rate.

The full install also includes the [Carbonizzare roof fix](../nve-bugfixes/README.md).

## Forest performance

The [conifer patch](../vegetation/conifers.py) switches 12 NVE pine and cedar
models to lower detail at 75% of the usual distances. Trees remain visible
just as far away. On the same daytime forest drive at 4K with ambient occlusion set to Normal, average frame rate
rose from 23.79 to 25.28 FPS with no visible loss of detail while driving.

`make nve-conifers` always starts from NVE Part One, so reinstalling never
compounds the reduction.
