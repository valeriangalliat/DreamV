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

Make keeps extracted mods in `downloads/` and removes each archive after successful extraction. Leave those directories unchanged so you can reinstall and rebuild patches offline. To refresh a mod, remove its directory and run `make` again. If extraction stops midway, rerun Make. NVE reuses its saved ZIP. Smaller mods download again.

Installs use CodeWalker’s `--skip_backup`. To rebuild, run `make oiv-uninstall && make oiv`. Move any manually installed content out of `mods/` first. Cleanup preserves separately installed scripts and ASIs, including ScriptHookV’s `dinput8.dll`. It leaves old CodeWalker backups in place and cannot restore overwritten files.

Make uses the .NET Framework compiler (`csc.exe`) in the existing `Grand Theft Auto V` CrossOver bottle to compile the scripts against the pinned ScriptHookVDotNet 3 nightly. Make recompiles each local script when the source or ScriptHookVDotNet3.dll changes.

After editing a script, run `make landmarks`, `make ammunation`, `make random-plates`, or `make persistence3` to build and install it. Press `]` in Story Mode to reload all .NET scripts. If a reload fails, check `ScriptHookVDotNet.log` before restarting GTA V. This setup has had one reload fail during native memory initialization.

[Landmarks](landmarks/Landmarks.cs) adds 121 fixed map markers at startup. We omit ATMs to reduce clutter and use white [native radar icons](https://docs.fivem.net/docs/game-references/blips/) at 75% scale to match CollectiblesOnMap. Icons appear on the minimap only at close range.

Landmark locations come from [Advanced Custom Blips](https://www.gta5-mods.com/scripts/advanced-custom-blips-fe7d9d03-1fc1-4088-9fae-005dc2b1a270), [The Photographer’s Guide to Los Santos](https://gta5.photography/manuals/teleporting), and [gg_lib map data](https://github.com/GGStudioCFX/gg_lib/tree/main/data/places).

If upgrading from Advanced Custom Blips, move `AdvancedCustomBlips.dll` out of `scripts/` before installing Landmarks to avoid duplicate markers. Landmarks ignores the old JSON files and needs neither LemonUI nor INIFileParser.

Run `make online-weapon-persistent-save` to install [Online Weapon Persistent Save](https://www.gta5-mods.com/scripts/online-weapon-persistent-save) alone. It restores each character’s loadout across game restarts and character switches. Fresh installs enable [automatic snapshots](ammunation/README.md#why-we-enable-automatic-snapshots). Reinstalling preserves your settings and snapshots.

Run `make gameplayfixesv` to install [GameplayFixesV](https://www.gta5-mods.com/scripts/gameplayfixesv) alone with ScriptHookV already installed. We keep assisted movement, unexplored map shading, separate health and armor bars, and the original NPC injury and ground shooting behavior. The minimap speedometer is off. All other settings use the bundled defaults. Restart GTA V to load the ASI.

## Graphics

The default Legacy setup is [NVE + VisualV](nve-visualv/README.md) without ReShade. VisualV handles lighting, native clouds and weather rotation. [NaturalVision Evolved](https://razedmods.com/gtavlegacy) supplies the world, weather intensities, rain, water and puddles. The [file breakdown](nve-visualv/README.md#what-each-mod-controls) explains where they overlap. The full setup also includes V Remastered and both Forests of San Andreas packs.

- The [game settings](settings/settings.xml) are based on the recommendations in [this GTA V graphics guide](https://youtu.be/y2uOB1AQE0I).
- Under CrossOver with DXMT, the game runs at native 4K fullscreen with FXAA. MSAA and motion blur are off. In borderless mode, GTA can take focus back immediately after Alt+Tab.
- Keep **Shadow Quality** on High to avoid severe frame drops in tunnels and some interiors. **Grass Quality** on High gives a smaller performance boost in dense vegetation.
- Lowering **Reflection Quality** from Very High to High gained about 1 FPS at night, clear or rainy, and 0.2 FPS during the day in our 4K forest benchmark.
- `make nve` installs full NVE, the selected add-ons, the VisualV overlay with stock NVE vehicle lighting values and [75% conifer LOD distances](nve-visualv/README.md#conifer-detail-distances). Use `make nve-visualv` to reapply just the overlay to a full NVE install.
- `make nve-bugfixes` applies the [NVE bug fixes](nve-bugfixes/README.md) included in `make nve`.
- `make nve-weapons` installs only the weapon decals and sound pack.
- For a fresh VisualV install, comment out the NVE pair of `all` and `oiv` lines in the Makefile and uncomment the VisualV pair. Both include Remastered and Forests.

### Rockstar Social Club CPU usage

1. **One-time setup.** Press **Home** (**Fn + ←** on a MacBook) in GTA V to open the Social Club overlay. Set **Settings → Overlay Animations** to **Minimal**, then close the overlay.
2. **After every game restart**, press **Home** to open the overlay and press it again to close it. A Social Club startup bug can keep the saved **Minimal** setting from taking effect until you do this, even though the menu already shows **Minimal**. Leave the setting as is.

In our CrossOver test, opening and closing the overlay after a restart dropped `SocialClubHelper.exe` from 63.8–74.8% CPU to 0.0%.

### Underwater performance

On an M1 Pro at 4K with CrossOver 26.3 and DXMT, deep water could drop the pause menu to about 1 FPS. Raising `bokeh.cocThreshold` from `0.1` to `1000.0` fixed the slowdown in NVE while retaining Very High Post FX, depth of field and the underwater light effects. The threshold applies globally and can suppress out-of-focus highlights, though we saw no visual difference in testing.

PC players have [reported similar underwater FPS drops since 2015](https://steamcommunity.com/app/271590/discussions/0/613957600529121417/). The fix remains unverified on native Windows.

The NVE + VisualV overlay includes the fix directly. Standalone `make visualv` applies the [OIV patch](underwater-perf-fix/assembly.xml) afterwards. For other graphics mods, run `make underwater-perf-fix`. It replaces the line starting with `bokeh.cocThreshold` in `common/data/visualsettings.dat` and requires no extra plugin. To undo, restore that line from your graphics mod (stock, VisualV and NVE use `0.1`).

## Custom patches & scripts

- The Forests of San Andreas South installer includes a script that teleports the player through the shelter entrance and exit on foot. After installing the original South OIV, Make compiles the installed source into `FoSAShelter.dll` and removes the source on success.
- [Vegetation DLC registration](vegetation/assembly.xml) runs last in `make vegetation`. The 6.0-SP downloads include Legacy OIVs for [Remastered 5.6](https://www.gta5-mods.com/maps/gta-v-remastered-enhanced) and [Forests 5.7](https://www.gta5-mods.com/maps/forests-of-san-andreas-revised). CodeWalker processes their XML additions before removals, so the final package restores all three DLC entries.
- [DriveV + NVE](drivev-nve/README.md) merges Heists vehicle settings and upgrade stats. It runs last in `make oiv`. Run `make drivev-nve` again after reinstalling either mod separately.
- [drivev-optional-ai](drivev-optional-ai/README.md) — wraps Drive V's optional AI `vehicleaihandlinginfo.meta` for OIV Installer
- [drivev-bike-tc](drivev-bike-tc/README.md) — re-enables motorcycle traction control on top of Drive V
- [ammunation](ammunation/README.md) — adds a weapon crate to each existing Ammu-Nation using ScriptHookVDotNet alone
- [Random Plates](#random-plates) prevents vehicles with the recurring plate `46EEK572` from sharing a Persistence3 save.
- [persistence3-blips](persistence3-blips/README.md) — keeps map blips permanently visible for all Persistence3 vehicles without raising `StreamDistance`

### Random Plates

[Trainer-spawned vehicles often share the plate `46EEK572`](https://thegta.wiki/wiki/vehicle-features/). Persistence3 identifies vehicles by plate, so it can mistake a new vehicle for one you already saved. [Random Plates](random-plates/RandomPlates.cs) replaces `46EEK572` when you take the driver's seat.

## Notes

- **ENT weather reset on save load:** `make ent` (or `make ent-db`) adds an SQLite `AFTER INSERT` trigger to `ent.db` so Enhanced Native Trainer stops persisting `featureSnow=0`, which otherwise triggers `"Snow Disabled"` and resets weather to `CLEAR` on every save load (without touching saved vehicles). On a fresh bottle, re-run `make ent-db` after launching GTA V once.
