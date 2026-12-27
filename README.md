# GTA V Legacy on CrossOver

Close GTA V and run `make install` (or just `make`). This setup uses the
`Grand Theft Auto V` CrossOver bottle on macOS, Git, Python 3, Zig and `unar` (`brew install zig unar`).
The [Makefile](Makefile) lists the mods, install order and settings.

- To update one mod, run its target, e.g. `make ammunation`. Press `]` in Story Mode to reload all .NET scripts. Restart GTA V for ASI changes.
- After the first launch, run `make ent-db`. It stops Enhanced Native Trainer from saving `featureSnow=0`, which triggers “Snow Disabled” and resets the weather to `CLEAR` on every save load. Saved vehicles are unaffected.
- Keep `downloads/` for offline reinstalls.

## Rebuilding the world

**`make oiv-uninstall` deletes the entire game `mods/` folder** and known loose OIV files.
Move any manual additions out first. CodeWalker skips backups, so cleanup can't restore
overwritten files. Run `make oiv` to reinstall the packages.

[VisualV supplies lighting and clouds for NVE](nve-visualv/README.md).
Reinstalling DriveV overwrites the bike traction control patch, so reapply it
with `make drivev-bike-tc`. After reinstalling either DriveV or NVE separately,
run `make drivev-nve` last to
[merge their vehicle changes](drivev-nve/README.md).

V Remastered and both Forests of San Andreas packs each remove and re-add
their entry in `dlclist.xml`. CodeWalker processes additions first, so the
removals erase the new entries. That’s why `make vegetation` installs the
[registration patch](vegetation/assembly.xml) last to restore all three.
`make nve` applies the [tree LOD patch](vegetation/README.md) to NVE’s conifers and palms.

## CrossOver notes

- **DXMT** — Switch from the Grand Theft Auto V Legacy Edition profile’s default DXVK to DXMT. In a brief DXVK test, we saw 12 FPS or less at times and severe stutter when turning the camera. On our M1 Pro with CrossOver 26.3 and [our 4K settings](settings/settings.xml), DXMT averaged 37 FPS across four scripted camera runs versus 33.4 for D3DMetal. DXMT had no frame intervals over 50 ms. D3DMetal had 22, including 18 downtown at night in the rain.
- **High Resolution Mode** — Enable it for 4K. With it off, the mouse only covered a quarter of the screen.
- **.NET Framework 4.8** — Install it separately in the bottle before running `make`. ScriptHookVDotNet requires it.
- **ASI loader** — Set `"WINEDLLOVERRIDES" = "dinput8=n,b;xinput1_4=n,b"` under `[EnvironmentVariables]` in the bottle’s `cxbottle.conf`, then restart the bottle. This makes Wine try ScriptHookV’s DLLs first.
- **Metal FPS counter** — Set `"MTL_HUD_ENABLED" = "1"` under `[EnvironmentVariables]` in the bottle’s `cxbottle.conf`, then restart the bottle. Press **Shift + F10** to cycle layouts until only FPS shows. [Other Mac users report](https://www.reddit.com/r/macgaming/comments/1jcjij4/) that **Shift + F9** toggles visibility and **Shift + F7** moves the HUD. In our test, F9 did nothing with the variable omitted. Hold **Fn** if the function keys control media.
- **Social Club** — Set Overlay Animations to Minimal once. After each restart, press Home twice (Fn + ← on a MacBook) to open and close the overlay, even if the menu already shows Minimal. In our test, this dropped `SocialClubHelper.exe` CPU usage from 63.8–74.8% to 0.0%.
- **Graphics** — We based [our 4K DXMT settings](settings/settings.xml) on [this GTA V graphics guide](https://youtu.be/y2uOB1AQE0I). We use 5/6 frame scaling (3200 × 1800 on a 4K display) for extra performance headroom. High shadows helped avoid severe frame drops in tunnels and some interiors. High grass helped in dense forests. We use fullscreen because GTA sometimes took focus back after Alt+Tab in DXMT borderless mode. Alt+Tab worked reliably in our D3DMetal windowed test.
- **Reflections** — We use High because we saw little visual difference from Very High. On our native 4K forest route, dropping to High gained about 1 FPS at night in clear weather or rain and 0.2 FPS during the day.
- **Underwater** — Deep water could drop the pause menu to 1 FPS on an M1 Pro at 4K with CrossOver 26.3 and DXMT. Raising `bokeh.cocThreshold` from 0.1 to 1000 in the [overlay](nve-visualv/merge.py) fixed the slowdown with Very High Post FX and depth of field still on. The change applies globally, but we saw no visual difference in testing. PC players have [reported similar slowdowns since 2015](https://steamcommunity.com/app/271590/discussions/0/613957600529121417/).

## Scripts

- [Ammu-Nation](ammunation/README.md) tracks purchases separately from weapon loadouts.
- [Persistence3 Blips](persistence3-blips/README.md) shows distant cars without spawning them.
  Persistence3 identifies cars by plate, so [Random Plates](random-plates/RandomPlates.cs)
  replaces the common trainer plate `46EEK572` when you take the wheel.
- [Landmarks](landmarks/README.md) marks points of interest on the map and shows nearby ones on the minimap.
- [Collectibles on Map](collectibles-on-map/README.md) tracks collectibles on the map and minimap.
