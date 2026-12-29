# DreamV

These are my favorite GTA V Legacy mods and settings. Running on a M1 Pro Mac with [CrossOver](#crossover-notes).

The name is a nod to DreamIV, a GTA IV graphics and realism mod pack I put together around 2011.

[![YouTube showcase](https://raw.githubusercontent.com/valeriangalliat/DreamV/media/preview.jpg)](https://youtu.be/ZUirQRhztTg)

<table>
  <tr>
    <td width="50%"><img src="https://raw.githubusercontent.com/valeriangalliat/DreamV/media/screenshots/sawmill.jpg" alt="Pickup approaching the sawmill through the trees"></td>
    <td width="50%"><img src="https://raw.githubusercontent.com/valeriangalliat/DreamV/media/screenshots/lake-parachute.jpg" alt="Blue parachute above a mountain lake"></td>
  </tr>
  <tr>
    <td width="50%"><img src="https://raw.githubusercontent.com/valeriangalliat/DreamV/media/screenshots/cabins.jpg" alt="Speedboat passing lakeside cabins"></td>
    <td width="50%"><img src="https://raw.githubusercontent.com/valeriangalliat/DreamV/media/screenshots/colored-reflections.jpg" alt="Colorful facade reflected on North Rockford Drive"></td>
  </tr>
  <tr>
    <td width="50%"><img src="https://raw.githubusercontent.com/valeriangalliat/DreamV/media/screenshots/valley-sunrise.jpg" alt="White station wagon overlooking a forested valley at sunrise"></td>
    <td width="50%"><img src="https://raw.githubusercontent.com/valeriangalliat/DreamV/media/screenshots/helicopter-sunset.jpg" alt="Helicopter above the city at sunset"></td>
  </tr>
</table>

[View all screenshots](https://github.com/valeriangalliat/DreamV/tree/media#readme) | [YouTube showcase](https://youtu.be/ZUirQRhztTg)

## Mods

**Graphics and scenery**

- [VisualV](https://www.gta5-mods.com/misc/visualv) sets the overall atmosphere through lighting, clouds, fog, lightning and underwater visibility.
- [NaturalVision Evolved](https://razedmods.com/gtavlegacy) overhauls world textures, models and vegetation. The [merge with VisualV](nve-visualv/README.md) keeps NVE's rain and vehicle lighting.
  - My [tree LOD patch](vegetation/README.md) switches distant trees to simpler models sooner to improve performance in forests.
- [GTA V Remastered: Enhanced](https://www.gta5-mods.com/maps/gta-v-remastered-enhanced) adds trees and other vegetation around Los Santos.
- [Forests of San Andreas: Revised](https://www.gta5-mods.com/maps/forests-of-san-andreas-revised) adds denser forests across the countryside.

**Driving and vehicles**

- [Drive V](https://www.gta5-mods.com/vehicles/drive-v-realistic-driving-car-handling) reworks vehicle handling and damage for more realistic driving.
  - Drive V requires [InversePower](https://www.gta5-mods.com/scripts/inversepower) for power oversteer.
  - Drive V and NVE modify the same vehicle files. The makefile [merges their changes](drivev-nve/README.md) automatically.
- [All MP Vehicles in SP](https://www.gta5-mods.com/scripts/all-mp-vehicles-in-sp) adds GTA Online vehicles to Story Mode traffic and parking lots.
- [Persistence3](https://www.gta5-mods.com/vehicles/persistence3) saves vehicles so you can find them where you left them.

**Gameplay and utilities**

- [GameplayFixesV](https://www.gta5-mods.com/scripts/gameplayfixesv) adds gameplay tweaks that can be toggled individually, including:
  - Hold stealth to crouch, hold jump to grab ledges midair, or tap jump in front of a pedestrian to shove them.
  - Tap the exit button to leave the engine running or hold it to shut it off, like in GTA IV.
  - Park with the wheels turned. Brake lights stay on while you're stopped.
  - You can't steer a car in midair or flip it back onto its wheels. High-speed crashes no longer automatically trigger explosions.
  - Point a gun at a driver and they might get out and run away on foot, like in GTA IV.
  - Your character reacts to gunshots with the same physics as NPCs. A shot to the hand can disarm you or an NPC.
  - You can drop your weapon when you fall. It keeps its attachments and shows up on the minimap.
  - Skip the intro screens.
- [Enhanced Native Trainer](https://www.gta5-mods.com/scripts/enhanced-native-trainer-zemanez-and-others)
- [Online Weapon Persistent Save](https://www.gta5-mods.com/scripts/online-weapon-persistent-save) automatically saves and restores your weapon loadout, including GTA Online weapons.
- [Collectibles on Map & Radar](https://www.gta5-mods.com/scripts/collectibles-on-map-radar-for-gta-v) marks uncollected items on the map. I use [my fork](collectibles-on-map/README.md) for better peyote and Epsilon tract tracking.
  - [Blip Limit Fix](https://www.gta5-mods.com/scripts/blip-limit-fix) keeps collectible markers from blocking new mission markers.

**Custom scripts**

- [Ammu-Nation](ammunation/README.md) lets you buy weapons from Story Mode and GTA Online at a separate crate in each Ammu-Nation, regardless of story progress.
- [Persistence3 Blips](persistence3-blips/README.md) replaces Persistence3's built-in markers, which only show nearby cars. My version keeps every saved vehicle on the map, no matter how far away it is.
- [Random Plates](random-plates/RandomPlates.cs) replaces the trainer's default plate (`46EEK572`) when you take the wheel so Persistence3 can tell cars apart.
- [Landmarks](landmarks/README.md) marks points of interest on the map.

**Tools**

- [Script Hook V](https://www.dev-c.com/gtav/scripthookv/)
- [ScriptHookVDotNet Nightly](https://github.com/scripthookvdotnet/scripthookvdotnet-nightly)
- [RageOpenV](https://www.gta5-mods.com/tools/rageopenv)
- [OIV Package Installer](https://www.gta5-mods.com/tools/oiv-package-installer)

## Installation

The [makefile](Makefile) downloads, installs and configures everything for my own CrossOver setup. It should be fairly easy to adapt to yours.

It assumes a CrossOver bottle named `Grand Theft Auto V` and requires Git, Python 3, Zig and `unar`.

```sh
brew install zig unar
make
```

- After the first launch, run `make ent-db`. Changing an unrelated setting in Enhanced Native Trainer can make it save `featureSnow=0` even if you've never touched snow.
  Every time you load a save, the trainer treats that value as a command to disable snow, shows "Snow Disabled" and resets the weather to clear.
  `make ent-db` removes that entry and keeps it from coming back without affecting saved vehicles.
- Press `]` in Story Mode to reload all .NET scripts.

## CrossOver notes

### Bottle setup

- **DXMT:** Switch the graphics backend from DXVK (the default for the Grand Theft Auto V Legacy Edition profile) to DXMT.
- **High Resolution Mode:** Enable it for 4K. With it off, I could only move the mouse over a quarter of the screen.
- **.NET Framework 4.8:** Install it separately in the bottle before running `make`. ScriptHookVDotNet requires it.
- **ASI loader:** Add the following line under `[EnvironmentVariables]` in the bottle's `cxbottle.conf`, then restart the bottle. This makes Wine try Script Hook V's DLLs first.

  ```ini
  "WINEDLLOVERRIDES" = "dinput8=n,b;xinput1_4=n,b"
  ```

### Performance

I tested on an M1 Pro with CrossOver 26.3 and [my 4K settings](settings/settings.xml).

- **DXMT vs. D3DMetal:** Across four scripted camera runs, DXMT averaged 37 FPS and D3DMetal averaged 33.4 FPS. No frames took longer than 50 ms with DXMT. With D3DMetal, 22 did, including 18 downtown at night in the rain. In a brief DXVK test, I saw dips to 12 FPS or less and severe stutter when turning the camera.
- **Graphics:** I based my settings on [this GTA V graphics guide](https://youtu.be/y2uOB1AQE0I). I use 5/6 frame scaling (3200x1800 on a 4K display) for some extra headroom. Setting shadows to High helped avoid severe frame drops in tunnels and some interiors (even in the stock game). Setting grass to High helped in dense forests.
- **Fullscreen:** I use fullscreen because GTA took focus back every time I pressed Alt+Tab in DXMT borderless mode. Alt+Tab worked reliably when I tested D3DMetal in windowed mode.
- **Reflections:** I use High because I saw little visual difference from Very High. On a forest drive at native 4K, switching to High gained about 1 FPS at night in clear weather or rain and 0.2 FPS during the day.
- **Underwater:** In deep water, the pause menu could drop to 1 FPS with DXMT. Raising `bokeh.cocThreshold` from 0.1 to 1000 in the [overlay](nve-visualv/merge.py) fixed the slowdown with Very High Post FX and depth of field still on. The change applies globally, but I saw no visual difference in testing. PC players have [reported similar slowdowns since 2015](https://steamcommunity.com/app/271590/discussions/0/613957600529121417/).
- **Social Club:** Set Overlay Animations to Minimal once. After each restart, press Home twice (Fn + Left Arrow on a MacBook) to open and close the overlay, even if the menu already shows Minimal. In my test, this dropped `SocialClubHelper.exe` CPU usage from 63.8-74.8% to 0.0%.

### FPS counter

To enable the Metal HUD, add the following line under `[EnvironmentVariables]` in the bottle's `cxbottle.conf`, then restart the bottle.

```ini
"MTL_HUD_ENABLED" = "1"
```

The shortcuts only work with `MTL_HUD_ENABLED` set to `1`, so the HUD always starts visible.

- **Shift + F9** shows or hides the HUD.
- **Shift + F10** cycles through the layouts, including a simple FPS counter.
