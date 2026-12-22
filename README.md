# GTA V Mods

> My GTA V Legacy mod setup.

Requires `unar` (`brew install unar`).

```sh
# Download & extract all mods/OIVs and build custom OIV patches
make

# Install all script/ASI mods (with config tweaks) + OIV packages
make install

# Manage OIV packages separately
make oiv-list
make oiv-uninstall
make oiv
```

## Custom patches & scripts

- [drivev-optional-ai](drivev-optional-ai/README.md) — wraps Drive V's optional AI `vehicleaihandlinginfo.meta` for OIV Installer
- [drivev-bike-tc](drivev-bike-tc/README.md) — re-enables motorcycle traction control on top of Drive V
- [ammunation](ammunation/README.md) — adds a weapon crate to each existing Ammu-Nation using ScriptHookVDotNet alone
- [persistence3-blips](persistence3-blips/README.md) — keeps map blips permanently visible for all Persistence3 vehicles without raising `StreamDistance`

## Notes

- **ENT weather reset on save load:** `make ent` (or `make ent-db`) adds SQLite triggers to `ent.db` so Enhanced Native Trainer stops persisting `featureSnow=0`, which otherwise triggers `"Snow Disabled"` and resets weather to `CLEAR` on every save load (without touching saved vehicles). On a fresh bottle, re-run `make ent-db` after launching GTA V once.
