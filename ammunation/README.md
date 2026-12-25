# Ammu-Nation

Press **E** or **D-pad right** at the rifle crate in any original store.
The regular counter stays available.

We replaced AddonWeapons because it missed base weapons like the knife and
charged more for the Homing Launcher than the regular counter. Phone button
prompts also broke intermittently with AddonWeapons installed. We suspected
its UI library, LemonUI 2.2, but never confirmed the cause.

Legacy registers El Strickler, but the shop skips it because
[Rockstar lists it as Enhanced only](https://www.rockstargames.com/newswire/article/9k3545a9717113/solve-dilemmas-for-mr-faber-s-clients-and-get-double-rewards) on PC.

## Prices

The shop uses [Story Mode prices and purchase IDs](https://github.com/calamity-inc/GTA-V-Decompiled-Scripts/blob/senpai/decompiled_scripts/gunclub_shop.c)
where available, then falls back to the DLC catalog. It ignores mission unlocks.
The lowest [shooting range medal](https://github.com/calamity-inc/GTA-V-Decompiled-Scripts/blob/senpai/decompiled_scripts/range_modern.c)
in the weapon's category sets the discount. Weapons outside those categories
use the lowest medal across all six.

## Purchases and loadouts

The shop remembers what each character bought, even after they remove a part.
It uses Story Mode purchase flags where possible. **Back up `scripts/AmmuNation.owned`
with your saves.** It holds purchases without a unique flag and applies across
save slots. Loading an older save won't roll it back.

Story Mode can lose Online weapons even after a save. Online Weapon Persistent
Save restores what each character carried. We enable `AutoSnapshotWeapons`
because entering the shooting range before saving can wipe new purchases.
Reinstalling preserves the existing INI and snapshots.
