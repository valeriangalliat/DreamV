# NaturalVision Evolved for GTA V Legacy

## Native clouds

Run `make nve/NVE-Clouds.oiv` from the project root to build the patch without installing it. Make extracts the November 2026 single-player packages into `downloads/NVE/` and `downloads/NVEClassic/`. It removes each ZIP after extraction. To use existing downloads, place the official ZIPs here before running Make.

- `downloads/NVE.zip` — full edition (~15.9 GB)
- `downloads/NVEClassic.zip` — Classic Edition (~585 MB)

[clouds.py](clouds.py) reads six weather XML files from Classic and copies its native cloud presets and cloud fields into full NVE. This restores clouds without ReShade while keeping full NVE’s lighting and water. Cloudy retains Classic’s original density values.

## Install

Close GTA V first. Allow about 32 GB for the initial download and extraction. The extracted packages take about 16.5 GB afterward. Leave additional room for the game’s modded archives.

- `make nve` installs the three November 2026 NVE packages, the native cloud patch, Parallax Roads and Pavement, Extra Vegetation (Heavy), High-Quality Weapon Decals and the NaturalVision Sounds Pack.
- `make nve-weapons` adds just the weapon textures and sounds to an existing NVE installation. The standard sound pack changes weapon sounds, sirens and some vehicle audio.

## CrossOver

The [graphics settings](../settings/settings.xml) use native 4K fullscreen with DXMT and FXAA enabled. MSAA and motion blur are off.

- **ReShade** — Volumetric clouds worked under CrossOver, but frame rates dropped to about 7 FPS in testing. This setup uses native clouds instead.
- **Fullscreen** — In borderless windowed mode, GTA V immediately takes focus back after Alt+Tab and traps the cursor.
- **Underwater performance** — `make nve` finishes with the [underwater fix](../README.md#underwater-performance).
