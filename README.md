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

After editing a script, run `make ammunation`, `make random-plates`, or `make persistence3` to build and install it. Press `]` in Story Mode to reload all .NET scripts.

Run `make gameplayfixesv` to install [GameplayFixesV](https://www.gta5-mods.com/scripts/gameplayfixesv) alone with ScriptHookV already installed. We keep assisted movement, unexplored map shading, separate health and armor bars, and the original NPC injury and ground shooting behavior. The minimap speedometer is off. All other settings use the bundled defaults. Restart GTA V to load the ASI.

## Graphics

The default Legacy setup installs V Remastered and both Forests of San Andreas packs, followed by [NaturalVision Evolved](https://razedmods.com/gtavlegacy) without ReShade. Close GTA V before installing. Use a clean graphics setup when switching overhauls.

- The [game settings](settings/settings.xml) are based on the recommendations in [this GTA V graphics guide](https://youtu.be/y2uOB1AQE0I).
- On this setup, GTA V can reset **Extended Shadows Distance** to zero and prompt you to apply changes after a restart, even with **Ignore Suggested Limits** on. Check the slider under **Settings → Advanced Graphics** if you want to restore it to maximum.
- `make nve` installs [NVE with native clouds and optional add-ons](nve/README.md).
- `make nve-weapons` installs only the weapon decals and sound pack.
- For a fresh VisualV install, comment out the NVE pair of `all` and `oiv` lines in the Makefile and uncomment the VisualV pair. Both include Remastered and Forests.

### Underwater performance

On an M1 Pro at 4K with CrossOver 26.3 and DXMT, deep water could drop the pause menu to about 1 FPS. Raising `bokeh.cocThreshold` from `0.1` to `1000.0` fixed the slowdown in NVE while retaining Very High Post FX, depth of field and the underwater light effects. The threshold applies globally and can suppress out-of-focus highlights, though we saw no visual difference in testing.

PC players have [reported similar underwater FPS drops since 2015](https://steamcommunity.com/app/271590/discussions/0/613957600529121417/). The fix remains unverified on native Windows.

With GTA closed, run `make underwater-perf-fix` after installing or replacing a graphics mod. Both `make nve` and `make visualv` run it automatically. The [OIV patch](underwater-perf-fix/assembly.xml) replaces the line starting with `bokeh.cocThreshold` in the installed `common/data/visualsettings.dat`. It requires no extra plugin. To undo, restore that line from your graphics mod (stock, VisualV and NVE use `0.1`).

## Custom patches & scripts

- The Forests of San Andreas South installer includes a script that teleports the player through the shelter entrance and exit on foot. After installing the original South OIV, Make compiles the installed source into `FoSAShelter.dll` and removes the source on success.
- [Vegetation DLC registration](vegetation/assembly.xml) runs last in `make vegetation`. The 6.0-SP downloads include Legacy OIVs for [Remastered 5.6](https://www.gta5-mods.com/maps/gta-v-remastered-enhanced) and [Forests 5.7](https://www.gta5-mods.com/maps/forests-of-san-andreas-revised). CodeWalker processes their XML additions before removals, so the final package restores all three DLC entries. Run the full target with the game closed.
- [DriveV + NVE](drivev-nve/README.md) merges Heists vehicle settings and upgrade stats. It runs last in `make oiv`. Run `make drivev-nve` again after reinstalling either mod separately.
- [drivev-optional-ai](drivev-optional-ai/README.md) — wraps Drive V's optional AI `vehicleaihandlinginfo.meta` for OIV Installer
- [drivev-bike-tc](drivev-bike-tc/README.md) — re-enables motorcycle traction control on top of Drive V
- [ammunation](ammunation/README.md) — adds a weapon crate to each existing Ammu-Nation using ScriptHookVDotNet alone
- [Random Plates](#random-plates) prevents vehicles with the recurring plate `46EEK572` from sharing a Persistence3 save.
- [persistence3-blips](persistence3-blips/README.md) — keeps map blips permanently visible for all Persistence3 vehicles without raising `StreamDistance`

### Random Plates

[Trainer-spawned vehicles often share the plate `46EEK572`](https://thegta.wiki/wiki/vehicle-features/). Persistence3 identifies vehicles by plate, so it can mistake a new vehicle for one you already saved. [Random Plates](random-plates/RandomPlates.cs) replaces `46EEK572` when you take the driver's seat.

## Notes

- **ENT weather reset on save load:** `make ent` (or `make ent-db`) adds SQLite triggers to `ent.db` so Enhanced Native Trainer stops persisting `featureSnow=0`, which otherwise triggers `"Snow Disabled"` and resets weather to `CLEAR` on every save load (without touching saved vehicles). On a fresh bottle, re-run `make ent-db` after launching GTA V once.
