# NaturalVision Evolved for GTA V Legacy

## Native clouds

Run `make nve/NVE-Clouds.oiv` from the project root to build the patch without installing it. Make downloads the November 2026 single-player archives if missing. You can also save the official ZIPs at these paths.

- `downloads/NVE.zip` — full edition (~15.9 GB)
- `downloads/NVEClassic.zip` — Classic Edition (~585 MB)

[clouds.py](clouds.py) reads six weather XML files from Classic and copies its native cloud presets and cloud fields into full NVE. This restores clouds without ReShade while keeping full NVE’s lighting and water. Cloudy retains Classic’s original density values.

## Install

Close GTA V first. The Makefile uses `unzip` to extract one OIV at a time. Leave room for the game’s modded archives and CodeWalker backups.

- `make nve` installs the three November 2026 NVE packages, the native cloud patch, Parallax Roads and Pavement, Extra Vegetation (Heavy), High-Quality Weapon Decals and the NaturalVision Sounds Pack.
- `make nve-weapons` adds just the weapon textures and sounds to an existing NVE installation. The standard sound pack changes weapon sounds, sirens and some vehicle audio.

## CrossOver

The [graphics settings](../settings/settings.xml) use native 4K fullscreen with DXMT and FXAA enabled. MSAA and motion blur are off.

- **Fullscreen** — In borderless windowed mode, GTA V immediately takes focus back after Alt+Tab and traps the cursor.
- **Shadow Quality** — Testing Normal to see if it reduces severe underwater lag in certain lighting conditions.
