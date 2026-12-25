# Ammu-Nation

Run `make ammunation` from the repo root to build and install `AmmuNation.dll` in the GTA V Legacy scripts folder. The normal `make install` includes it. It uses the repo's ScriptHookVDotNet 3 nightly and no UI library.

Press `]` in Story Mode to reload **all** .NET scripts. As Michael, Franklin or Trevor, look for a crate with a display rifle on top in any of the 11 original stores and press **E** or right on the D-pad. The regular counter stays available.

- Browse with the up/down arrows or D-pad. Use Enter/A to select and Escape, Backspace or B to return.
- Select a weapon to inspect it. **Buy weapon** spends the current character’s money. New firearms come with four times the shop’s base ammo quantity. Refills cost the full pack price even when only a few rounds fit. For Mk II weapons, the fitted magazine determines both the ammo type and refill quantity. Special rounds use the weapon’s usual pack price.
- Selecting a priced part or tint buys and fits it. **Remove** takes off a fitted attachment or restores its standard replacement. **Fit** and **Apply** let you reuse owned parts and tints for free. Choose the first tint to restore the original finish. The shop offers named firearm tints, with up to 32 Mk II finishes and seven ray weapon colours. Melee weapons, throwables, equipment and the Snowball Launcher have no tint menu.
- The shop skips weapons without a usable model, localized name or price. Legacy registers El Strickler, but [Rockstar lists it as Enhanced only](https://www.rockstargames.com/newswire/article/9k3545a9717113/solve-dilemmas-for-mr-faber-s-clients-and-get-double-rewards) on PC, so the shop excludes it. When a DLC weapon shares a name with a base-game or Story DLC weapon, the Online variant gets an `(Online)` suffix.
- The camera looks across the crate from the side you approached. Your character is hidden during the preview. The weapon keeps rotating at the same speed while you customize it. Owned weapons show their current tint and fitted parts. The display always previews the highlighted attachment or tint. After you remove a part, the row changes to **Fit** and the display still shows that part until you move away. If a preview fails or takes over two seconds to load, the display clears. Backing out discards a trial. Confirmed purchases take effect immediately. The panel shows the game’s localized description and base stats when available. The display rifle on the crate is a prop and cannot be picked up.

## Why replace AddonWeapons?

AddonWeapons built its catalogue from DLC weapons alone, so it missed base-game weapons like the knife. It also charged more for the Homing Launcher than the regular counter did. The in-game phone’s button prompts intermittently broke while AddonWeapons was installed. We suspected its UI library, LemonUI 2.2, but never confirmed the cause.

## Equipment and extras

The nine extras below use custom prices before shooting range discounts.

- **Melee** includes the Knuckle Duster and other weapons in the unarmed group. Bare hands stay off the menu. The baseball bat, crowbar and golf club cost $100 each.
- **Throwables** sells snowballs for $1, balls for $5, flares for $25, Molotovs for $100 and BZ gas for $150 each.
- **Equipment** sells a full fire extinguisher for $50. A full refill costs $25.
- **Parachute** costs $100 under Equipment before discounts. The rotating pack is the original store display prop. Buying one grants the current character a parachute with their saved canopy style, the standard pack and smoke settings, and a reserve if unlocked. After use, you can buy another. Use the original counter to buy colours and smoke trails.

## Prices and discounts

The shop uses [Story Mode prices and purchase IDs](https://github.com/calamity-inc/GTA-V-Decompiled-Scripts/blob/senpai/decompiled_scripts/gunclub_shop.c) and reads other weapon and component prices from the general DLC catalogue. Online-exclusive weapons can share generic prices. The shop does not enforce mission unlocks, special edition entitlements or Online promotions.

The shop verifies the debit before handing over a purchase. If delivery fails, it tries to refund the debit and warns you if it cannot verify your balance.

An attachment must be compatible with the weapon and have a Story Mode or DLC catalogue price to be sold. The SMG and Assault Rifle drum magazines and Carbine Rifle box magazine have no local price. You can remove and refit them if your character has the purchase flag.

When the crate opens, the script reads the current character’s 18 [shooting range high scores](https://github.com/calamity-inc/GTA-V-Decompiled-Scripts/blob/senpai/decompiled_scripts/range_modern.c). The lowest medal in the applicable challenges gives a 10%, 15% or 25% discount for bronze, silver or gold. The original counter assigns specific guns to six categories. Other weapons use the lowest medal across all six. A missing score counts as no medal.

## Purchase history and inventory

The shop remembers what each character paid for. [Online Weapon Persistent Save](https://www.gta5-mods.com/scripts/online-weapon-persistent-save) remembers what each character carries. For example, if you buy a suppressor and take it off, the mod restores the rifle without the suppressor. The shop still lets you refit it for free.

For mapped parts and tints, the shop reads and updates the current protagonist’s Story Mode purchase flags. A failed stat read disables that purchase. Removing an attachment leaves the purchase flag intact. A fitted part alone does not establish a purchase.

The shop records other part and tint purchases in `scripts/AmmuNation.owned`, keyed by protagonist, weapon and part or tint. These include two tints that share the same native flag. This file is shared across save slots and does not roll back with a save. Back it up with your saves.

Story Mode can lose Online-exclusive weapons even if you save immediately after buying them. We use Online Weapon Persistent Save to restore each character’s weapons, attachments, tints and ammo.

### Why we enable automatic snapshots

Entering the shooting range before saving can cause newly purchased weapons to disappear. The mod normally refreshes the loadout on character switches and saves. We enable `AutoSnapshotWeapons=True` so it also captures newly acquired weapons when the weapon count changes.

Phone saves, safehouse saves and autosaves write snapshots to disk.

Fresh installs enable automatic snapshots and disable the manual save and mod toggle shortcuts. To match these settings on an existing install, edit `scripts/WeaponVehicleSavingSystem/OnlineWeaponPersistentSave.ini`.

```ini
AutoSnapshotWeapons=True
ManualSaveKeyBinding=None
StartStopKeyBinding=None
```

## Uninstall

Move `AmmuNation.dll` out of the scripts directory and reload. Keep `AmmuNation.owned` if you plan to reinstall.
