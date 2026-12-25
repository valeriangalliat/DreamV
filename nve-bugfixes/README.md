# Carbonizzare roof glow

In daylight, a white glow behind the seats could hide the driver's head.
NVE gave three moving roof parts the same shader as the lights. The
[patch](patch.py) restores the cabin material and opaque alpha on 279 vertices
while keeping the lights intact. We confirmed in game that the glow disappeared.

The patch replaces both Carbonizzare models, including other mods' edits.
If a new NVE release fails the hash check, inspect the roof bones, shaders
and buffer layout before changing the hashes. The patch relies on those offsets.
