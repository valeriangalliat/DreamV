# NVE bug fixes

`make nve` installs these fixes automatically. With GTA closed, run
`make nve-bugfixes` to apply them to an existing NVE Legacy install or
`make nve-bugfixes-restore` to restore the original files from NVE Part One.
Both commands verify the installed models. They replace both Carbonizzare
models, including any edits from other mods.

To build without installing, run `make nve-bugfixes/NVE-Bugfixes.oiv`.

## Carbonizzare roof

**Symptom.** In daylight, a bright white glow behind the seats could hide
the driver's head when viewed from above. It appeared with the roof up or
down and disappeared when the car blocked the camera's view of the panels.
We couldn't reproduce it on the other cars we tried. Changing emergency
light brightness, corona settings or the bokeh threshold didn't clear it.

**Cause.** Comparing the two NVE models with Rockstar's originals showed
that NVE assigned the light-emitting shader (`vehicle_lightsemissive`) to
279 vertices on three moving roof parts (`soft_3`, `flap_l`, `flap_r`).
Rockstar used the cabin material (`vehicle_interior2`) on those same parts.

**Fix.** The [patch](patch.py) restores the interior shader
and opaque vertex alpha on those 279 vertices in both the standard and
high-detail models. In the standard model, it separates 13 other vertices
that should stay lit. NVE's headlight and tail light glass stays intact.
We confirmed in-game that the white glow disappeared.

To check in game, view the car from above in daylight, cycle the roof
and check the lights at night.

### How the patch works

The builder reads both YFTs from NVE Part One and checks their decompressed
SHA-256 hashes before editing them. It follows the model pointers, repacks
the roof vertices in the existing buffer and writes both complete models
to the OIV. The restore package copies the original YFTs unchanged.

If a new NVE release fails the hash check, compare the roof bones, shader
assignments and vertex and index ranges in both models before updating
the hashes. The geometry slots and buffer layouts depend on this release.
