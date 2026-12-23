# Persistence3 Blips

Companion ScriptHookVDotNet3 script for Persistence3 that keeps map blips permanently visible for all saved vehicles in `scripts/Persistence3/vehicle_*.json`.

Persistence3 ties its built-in blips to `StreamDistance` (only creating them when a vehicle spawns within 200m and deleting them past 400m). This script decouples blips from spawning so every saved vehicle stays visible on the pause map without increasing `StreamDistance`:

- Watches `scripts/Persistence3/vehicle_*.json` every 2 seconds (no external dependencies)
- Follows loaded vehicles every 250 ms because GTA can move a parked car without updating its saved coordinates. The script checks model and plate matches every 2 seconds. Ambiguous matches and blank plates keep their map position.
- Retains the last live position after despawn until the car returns or its saved coordinates change. Reloading the script starts from saved coordinates.
- Shows character-colored blips (Michael = blue, Franklin = green, Trevor = orange) with vehicle-type sprites and localized model names (e.g. `Carbonizzare (Michael)`)
- Keeps `IsShortRange = true` so blips stay on the pause map without cluttering the minimap edge
- Automatically cleans up blips when vehicles are unlocked or scripts are reloaded

Run `make persistence3` from the repo root to build and install `Persistence3Blips.dll` alongside Persistence3. The target sets `ShowBlips = False` in `Persistence3.ini` to avoid duplicate blips.
