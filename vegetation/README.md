# Tree detail distances

Forests of San Andreas and V Remastered add tree placements. NVE supplies
the models, so the patch affects those trees wherever they appear on the map.

The [tree patch](tree_lod.py) switches 12 conifers and 21 palms
to lower detail at 75% of NVE's original distances. Draw distances stay unchanged.

On the same daytime forest drive at 4K with ambient occlusion set to Normal,
the conifer patch alone raised average FPS from 23.79 to 25.28. We saw no
loss of detail while driving.
