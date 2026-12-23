# DriveV + NVE

Both mods replace the same two files in `update.rpf`. Run `make drivev-nve/DriveV-NVE.oiv` to build the patch alone, or `make drivev-nve` to install it after both mods. The default `make oiv` installs it last.

[merge.py](merge.py) compares both installers against DriveV’s `Uninstall.oiv` as the stock reference. The build stops if both mods change the same vehicle field or the same kit’s upgrade stats differently.

- **`vehicles.meta`** merges the Heists DLC’s vehicle entries field by field. For example, the Gang Burrito keeps DriveV’s `GBURRITO` handling profile and NVE’s rear plate setting. The Mule keeps DriveV’s `MULE` profile.
- **`carcols.ymt`** merges each kit’s `statMods` records, including the Tornado’s extra suspension levels. The script updates the binary offsets and checksum while preserving NVE’s lights, sirens and plate definitions.

## Why edit the binary directly?

CodeWalker’s OIV installer rejected a PSO rebuild after an unrelated `modShopLabel` changed. [rage-cli v0.31.1](https://github.com/VIRUXE/rage-cli/releases/tag/v0.31.1) lost the nested `Wheels` data on XML export and rejected the strict rebuild. We also considered [FiveFury](https://github.com/Hancapo/fivefury) and [CommonFury.NET](https://github.com/Hancapo/CommonFury.NET). FiveFury 0.5.1 needs a native build on macOS, and CommonFury would require a .NET 10 wrapper. The current script uses only Python’s standard library.
