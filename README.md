# GTA V Mods

> My GTA V mod setup.

Requires `unar` (`brew install unar`).

```sh
# Download & extract all mods/OIVs and build DriveV-BikeTC.oiv
make

# Install script/ASI mods (with config tweaks) into the GTA V bottle
make install
```

## OIV install order

Run `downloads/OIVPackageInstaller/CodeWalker.OIVInstaller.exe` in the `Grand Theft Auto V` bottle and install in order:

1. `downloads/DriveV/Install.oiv`
2. `downloads/DriveV-Optional-AI.oiv` ([details](drivev-optional-ai/README.md))
3. `downloads/DriveV-BikeTC.oiv` ([details](drivev-bike-tc/README.md))
4. `downloads/VisualV/installation via modPackage/VisualV.oiv`
