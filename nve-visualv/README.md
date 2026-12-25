# NVE + VisualV for GTA V Legacy

VisualV controls lighting, native clouds and weather rotation. NaturalVision
Evolved (NVE) supplies the world, weather intensities, precipitation, water
and puddles. The game runs without ReShade.

## Install

The [Makefile](../Makefile) downloads full NVE for Legacy and VisualV.
It reads selected files from VisualV's installer.
Installing the full VisualV package afterwards would overwrite the mix.

- `make nve-visualv/NVE-VisualV.oiv` builds the overlay without installing it.
- `make nve` installs all three parts of NVE, the add-ons, the overlay, the conifer patch and the [NVE bug fixes](../nve-bugfixes/README.md), which remove the white glow behind the Carbonizzare’s seats.
- `make nve-visualv` reapplies just the overlay to an existing NVE install.
- `make oiv` also installs the rest of the repo's OIV setup, including
  vegetation and the [DriveV compatibility patch](../drivev-nve/README.md).
  After a separate `make nve`, reapply `make drivev-nve` if using DriveV.

The add-ons are Parallax Roads and Pavement, Extra Vegetation (Heavy),
High-Quality Weapon Decals and the NaturalVision Sounds Pack. The last two
can be installed separately with `make nve-weapons`.

Allow about 32 GB for the NVE download and extraction, plus space for the
installed mods. Make can reuse an existing `downloads/NVE.zip`. Keep
generated OIVs local.

## Vehicle lighting

We compared three settings in game. VisualV's emergency lights looked too
dim, while NVE's Brighter Emergency Lights add-on looked too bright.
Stock NVE looked the most natural.

The overlay takes eight values from NVE's `visualsettings.dat` for sirens,
daytime and nighttime vehicle lights, and pedestrian coronas. VisualV
still controls scene lighting and exposure.

### Volumetric Headlights

The beams looked better when we compared the effect on and off. We left
the add-on out because we weren't sure we'd notice the difference during
normal driving. We didn't benchmark its impact on frame rate.

## Conifer detail distances

NVE’s detailed tree models slowed down daytime driving in the dense forests
added by Forests of San Andreas. At 75% LOD distances, we saw no noticeable
loss of detail while driving. Average frame rate rose from 23.79 to 25.28 FPS
on the same daytime forest route at 4K with ambient occlusion set to Normal.

The [conifer patch](../vegetation/conifers.py) makes 12 NVE pine and cedar
models switch from high to medium detail and from medium to low detail at
75% of the original distances. Pine 02 now switches at 37.5 and 90 metres
instead of 50 and 120. The patch keeps the meshes, textures, tree placements
and final draw distances intact. Both NVE vegetation packs stay enabled.

`make nve` applies this after the vegetation add-on and verifies the installed
models. To update just the trees on an existing NVE install, close GTA and
run `make nve-conifers`. To build without installing, run
`make vegetation/NVE-Conifers.oiv`. The builder always starts from NVE Part
One, so repeated installs never compound the reduction.

## What each mod controls

[The builder](merge.py) overlays selected files in `mods/update/update.rpf`.
NVE's DLC packs, skydome, rain particles, water textures and tuning stay
in place.

| Files | Source and purpose |
|---|---|
| `timecycle/w_*.xml` | VisualV lighting, colours, fog rendering and cloud generation for the shared weather types. |
| `time.xml` | VisualV daylight timing. |
| `clouds.xml`, `cloudkeyframes.xml`, `v_clouds.rpf` | VisualV cloud layers, preset definitions, models and textures stay together. |
| `graphics.ytd` | NVE graphics textures, including `noise16_p` and `puddle_layout`. This dictionary is separate from the cloud archive. |
| `weather.xml` | NVE weather types, sun, cloud, wind, fog, rain, wetness, effects, ocean and ripple values. VisualV supplies the rotation and the cloud preset for each shared type. |
| `visualsettings.dat` | VisualV global settings with NVE's `puddles.*` values, five siren settings, day and night default light intensity, pedestrian corona HDR and the [underwater fix](../README.md#underwater-performance). |
| `timecycle_mods_1.xml` through `_4.xml` | VisualV definitions take priority across all four files. The builder appends missing NVE definitions in their original files. |

### Why the files are merged

**Weather and clouds.** Each weather type selects a named preset in
`cloudkeyframes.xml`. NVE selects `SUNNYclouds` even for Cloudy, Overcast,
Rain and Thunder. VisualV has no preset of that name. The overlay uses
VisualV's assignments and rotation while preserving NVE's weather effects.
Three NVE types sit outside that rotation. Deep fog uses `MEDIUMclouds`,
hurricane uses `HEAVYclouds` and sandstorm uses `LIGHTclouds`.

**Puddles.** Both mods use the same puddle layout texture. Their settings
differ, so NVE's puddle response stays with its rain, wetness and ripple
values.

**Area lighting.** NVE maps and interiors refer to lighting modifiers
missing from VisualV, including ones for car parks, gas stations and
police stations. Keeping those names lets the maps use their intended
lighting while VisualV controls shared definitions.

### Why this works without ReShade

NVE's volumetric clouds use a custom ReShade plugin. VisualV provides a
complete native sky for GTA to render. NVE's world assets, textures,
precipitation and water settings work through the game itself. The full
NVE package still installs its own ASI.

VisualV's lighting keeps the sky and scene exposure consistent with its
clouds. Its weather rotation includes the `CLOUDS` weather type, which
NVE defines but leaves out of its regular rotation.
