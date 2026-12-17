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

## Custom OIV patches

- [drivev-optional-ai](drivev-optional-ai/README.md) — wraps Drive V's optional AI `vehicleaihandlinginfo.meta` for OIV Installer
- [drivev-bike-tc](drivev-bike-tc/README.md) — re-enables motorcycle traction control on top of Drive V
