# GTA V Mods

> My GTA V Legacy mod setup.

Requires CrossOver for macOS, Python 3 and `unar` (`brew install unar`).

```sh
# Download mods and build custom OIV patches and script DLLs
make

# Install all script/ASI mods (with config tweaks) + OIV packages
make install

# Manage OIV packages separately
make vegetation  # Install only Remastered and Forests of San Andreas (North and South)
make oiv-uninstall  # Deletes the entire mods/ directory and known OIV extras
make oiv            # Install the selected OIV setup
```

Make keeps extracted mods in `downloads/` and removes each archive after successful extraction. Leave those directories unchanged so you can reinstall and rebuild patches offline. To refresh a mod, remove its directory and run `make` again. If extraction stops midway, rerun Make. The two NVE packages reuse their saved ZIPs. Smaller mods download again.

Close GTA V before changing OIVs. Installs use CodeWalker’s `--skip_backup`. To rebuild, run `make oiv-uninstall && make oiv`. Move any manually installed content out of `mods/` first. Cleanup preserves separately installed scripts and ASIs, including ScriptHookV’s `dinput8.dll`. It leaves old CodeWalker backups in place and cannot restore overwritten files.

Make uses the .NET Framework compiler (`csc.exe`) in the existing `Grand Theft Auto V` CrossOver bottle to compile the scripts against the pinned ScriptHookVDotNet 3 nightly. Make recompiles each local script when the source or ScriptHookVDotNet3.dll changes.

After editing a script, run `make ammunation` or `make persistence3` to build and install it. Press `]` in Story Mode to reload all .NET scripts.

## Graphics

The default Legacy setup installs V Remastered and both Forests of San Andreas packs, followed by [NaturalVision Evolved](https://razedmods.com/gtavlegacy) without ReShade. Close GTA V before installing. Use a clean graphics setup when switching overhauls.

- [Game settings](settings/settings.xml)
- `make nve` installs [NVE with native clouds and optional add-ons](nve/README.md).
- `make nve-weapons` installs only the weapon decals and sound pack.
- For a fresh VisualV install, comment out the NVE pair of `all` and `oiv` lines in the Makefile and uncomment the VisualV pair. Both include Remastered and Forests.

## Custom patches & scripts

- The Forests of San Andreas South installer includes a script that teleports the player through the shelter entrance and exit on foot. After installing the original South OIV, Make compiles the installed source into `FoSAShelter.dll` and removes the source on success.
- [Vegetation DLC registration](vegetation/assembly.xml) runs last in `make vegetation`. The 6.0-SP downloads include Legacy OIVs for [Remastered 5.6](https://www.gta5-mods.com/maps/gta-v-remastered-enhanced) and [Forests 5.7](https://www.gta5-mods.com/maps/forests-of-san-andreas-revised). CodeWalker processes their XML additions before removals, so the final package restores all three DLC entries. Run the full target with the game closed.
- [DriveV + NVE](drivev-nve/README.md) merges Heists vehicle settings and upgrade stats. It runs last in `make oiv`. Run `make drivev-nve` again after reinstalling either mod separately.
- [drivev-optional-ai](drivev-optional-ai/README.md) — wraps Drive V's optional AI `vehicleaihandlinginfo.meta` for OIV Installer
- [drivev-bike-tc](drivev-bike-tc/README.md) — re-enables motorcycle traction control on top of Drive V
- [ammunation](ammunation/README.md) — adds a weapon crate to each existing Ammu-Nation using ScriptHookVDotNet alone
- [persistence3-blips](persistence3-blips/README.md) — keeps map blips permanently visible for all Persistence3 vehicles without raising `StreamDistance`

## Notes

- **ENT weather reset on save load:** `make ent` (or `make ent-db`) adds SQLite triggers to `ent.db` so Enhanced Native Trainer stops persisting `featureSnow=0`, which otherwise triggers `"Snow Disabled"` and resets weather to `CLEAR` on every save load (without touching saved vehicles). On a fresh bottle, re-run `make ent-db` after launching GTA V once.
