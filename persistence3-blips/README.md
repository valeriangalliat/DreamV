# Persistence3 Blips

Persistence3 removes distant markers. Raising `StreamDistance` would keep more
cars loaded just to show them on the map, so we disable its markers and draw our own.

Persistence3 1.1.2 exposes `Instance` and `CarData`, but keeps its `vehicles`
dictionary private. We use reflection to read that one field. Check its name
and type when upgrading Persistence3.

Markers follow the live car and keep its last known position after despawn.
Reloading scripts resets markers to saved positions.
