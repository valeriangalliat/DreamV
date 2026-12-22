# DriveV Bike Traction Control

Patch `.oiv` for Drive V 7.5 that keeps all Drive V handling (cars, bikes, ATVs), and on motorcycles only clears handling flag `0x2000000` (`HF_FORCE_NO_TC_OR_SC` — *"Disables traction control for motorcycles"*) so traction control is enabled again.

- Drive V sets `0x2000000` on story-era bikes (`BATI`, `BAGGER`, `AKUMA`, `SANCHEZ`, etc.); most DLC bikes already have traction control enabled.
- Patches `common/data/handling.meta` and `dlc_patch/mp2025_01/common/data/handling.meta` inside `update/update.rpf` from Drive V's `Install.oiv`.
- Does not touch InversePower or `materials.dat`.

## Install

Run `make` from the repo root to build `drivev-bike-tc/DriveV-BikeTC.oiv`. After installing Drive V 7.5, run `make drivev-bike-tc` to install the patch.
