# Collectibles on Map

We use [our fork](https://github.com/valeriangalliat/collectibles-on-map-gta-5)
for better peyote and Epsilon tract tracking. We cross-compile it with Zig
on macOS so we don’t need a Windows development environment.

## Building on macOS

Zig and Microsoft’s C++ compiler give the same function different linker
names. [compat.h](compat.h) tells Zig which names Script Hook V exports.
If a new SDK call fails to link, look up its Microsoft name with
`strings downloads/ScriptHookV-SDK/lib/ScriptHookV.lib`.
