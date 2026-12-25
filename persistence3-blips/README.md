# Persistence3 Blips

Persistence3 hides a vehicle's marker when it despawns. Raising `StreamDistance`
would keep more vehicles loaded just to show them on the map. Instead, we turn
off Persistence3's markers and read saved positions from `scripts/Persistence3/vehicle_*.json`.

GTA can move a parked car without updating its save. The marker follows the live
car when its model and plate identify it uniquely. It keeps the last known position
after despawn. Reloading scripts resets markers to saved positions.
