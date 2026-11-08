"""Size, voxel count, pieces, and mirror symmetry of .vox parts, to compare a sketch with accepted new-detail parts.

Run from the project root: python .claude/tools/character-study/part_sizes.py [file or folder ...]
Without arguments it lists every part in ArtSource/Characters (the accepted 1/32 m parts).
Sizes are in file axes: x (width), y (depth, front is +y), z (up).
"""
import glob
import os
import sys

sys.path.insert(0, os.path.join("Tools", "Vox"))
from character_study_import import read_vox

NEIGHBOURS = ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))


def pieces(cells):
    left = set(cells)
    count = 0
    while left:
        count += 1
        stack = [left.pop()]
        while stack:
            x, y, z = stack.pop()
            for dx, dy, dz in NEIGHBOURS:
                neighbour = (x + dx, y + dy, z + dz)
                if neighbour in left:
                    left.discard(neighbour)
                    stack.append(neighbour)
    return count


def describe(path):
    size, voxels, palette = read_vox(path)
    colors = {(x, y, z): palette[index - 1] for x, y, z, index in voxels}
    mirrored = all(colors.get((size[0] - 1 - x, y, z)) == color for (x, y, z), color in colors.items())
    return "%-60s %-14s %6d voxels  pieces %d  %s" % (
        path.replace("\\", "/"), "x".join(str(axis) for axis in size), len(voxels), pieces(colors),
        "symmetric" if mirrored else "not symmetric")


def main():
    targets = sys.argv[1:] or [os.path.join("ArtSource", "Characters")]
    for target in targets:
        files = sorted(glob.glob(os.path.join(target, "**", "*.vox"), recursive=True)) if os.path.isdir(target) else [target]
        for path in files:
            print(describe(path))


if __name__ == "__main__":
    main()
