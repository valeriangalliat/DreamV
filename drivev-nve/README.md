# Drive V + NVE

Both mods replace the Heists DLC's `vehicles.meta` and the global `carcols.ymt`.
The [merge](merge.py) uses Drive V's `Uninstall.oiv` as the stock reference.
It keeps changes from both mods and stops if they disagree on a vehicle
field or a kit's upgrade stats.

The Gang Burrito keeps Drive V's `GBURRITO` handling profile and NVE's rear
plate setting. The Tornado keeps its extra suspension levels.

## Why patch the binary directly?

We tried converting `carcols.ymt` to XML for editing.
[rage-cli v0.31.1](https://github.com/VIRUXE/rage-cli/releases/tag/v0.31.1)
lost nested `Wheels` data on export and rejected the strict rebuild.
CodeWalker's OIV installer also rejected a rebuilt PSO file after an unrelated
`modShopLabel` changed.

We considered two other tools. [FiveFury](https://github.com/Hancapo/fivefury) 0.5.1 needs a native build on macOS,
and [CommonFury.NET](https://github.com/Hancapo/CommonFury.NET) would need a .NET 10 wrapper.

The script now patches upgrade stats in NVE's binary `carcols.ymt`, preserving
its lights, sirens and plates.
