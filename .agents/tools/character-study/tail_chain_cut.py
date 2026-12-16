"""Cut a whole straight tail .vox into rigid chain sections joined by beads.

Run from the project root:
    python .agents/tools/character-study/tail_chain_cut.py <whole.vox> <axis_up> <joint,joint> <out_prefix>

The whole tail lies straight back from its root: x is width, y is depth with the root at the front (+y), z is up.
axis_up is the height of the tail axis in voxels (the up value of the whole tail pivot). Joints are distances
from the root in voxels, matching the rig (Tail -> TailMiddle 9, TailMiddle -> TailTip 10 more: "9,19").

Each section keeps the voxels between its joints plus a bead at each of its joints: a spheroid around the
bend axis (x x-radius, depth and up share one radius), measured from the tail cross-section at the joint and
kept one voxel inside it. At rest the bead hides inside the neighbor; when the joint bends about x, the bead
keeps its shape, so the joint stays round and closed. Bead voxels take the whole tail's color at that cell.

Writes <out_prefix>1.vox, 2.vox, ... and prints size, voxels, pieces, symmetry, and the import pivot
(x, up, depth) of each section; the pivot sits on its joint (the first one at the root).
"""
import os
import sys

sys.path.insert(0, os.path.join("Tools", "Vox"))
from character_study_import import read_vox
from vox_writer import palette_with, write_vox

NEIGHBOURS = ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))
BEAD_INSET = 0.4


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


def bead_at(tail, joint, center_x, axis_up):
    """Voxels (x, back, up) of the bead at a joint; back and up are relative to the root and the axis."""
    ring = [key for key in tail if joint - 1 <= key[1] <= joint]
    width = max(abs(x + 0.5 - center_x) for x, _, _ in ring) - BEAD_INSET
    height = min(max(u + 1 for _, _, u in ring), max(-u for _, _, u in ring)) - BEAD_INSET
    reach = int(max(width, height)) + 2
    bead = {}
    xs =range(int(center_x - width) - 1, int(center_x + width) + 2)
    for x in xs:
        for back in range(joint - reach, joint + reach):
            for up in range(-reach, reach):
                along = back + 0.5 - joint
                across = up + 0.5
                side = (x + 0.5 - center_x) / width
                if side * side + (along * along + across * across) / (height * height) <= 1:
                    bead[(x, back, up)] = tail.get((x, back, up))
    return bead


def save(path, cells, palette, joint):
    xs = [key[0] for key in cells]
    backs = [key[1] for key in cells]
    ups = [key[2] for key in cells]
    min_x = min(xs)
    size = (max(xs) - min_x + 1, max(backs) - min(backs) + 1, max(ups) - min(ups) + 1)
    records = [(x - min_x, max(backs) - back, up - min(ups), color) for (x, back, up), color in cells.items()]
    write_vox(path, size, records, palette)
    width = size[0]
    mirrored = all(cells.get((2 * min_x + width - 1 - x, back, up)) == color for (x, back, up), color in cells.items())
    pivot = (width / 2.0, float(-min(ups)), float(max(backs) - joint + 1))
    print("%-60s %2dx%2dx%2d %5d voxels pieces %d %s pivot %s" % (
        path, size[0], size[1], size[2], len(cells), pieces(cells), "mirrored" if mirrored else "NOT MIRRORED", pivot))


def main():
    whole_path, axis_up, joints, prefix = sys.argv[1], float(sys.argv[2]), sys.argv[3], sys.argv[4]
    joints = [int(value) for value in joints.split(",")]
    (size_x, size_y, _), voxels, colors = read_vox(whole_path)
    palette = palette_with({index + 1: tuple(color) + (255,) for index, color in enumerate(colors) if index < 255})
    front = size_y
    tail = {(x, front - 1 - y, int(z - axis_up)): color for x, y, z, color in voxels}
    center_x = size_x / 2.0
    starts = [0] + joints
    ends = joints + [10 ** 6]
    for index, (start, end) in enumerate(zip(starts, ends)):
        section = {key: color for key, color in tail.items() if start <= key[1] < end}
        for joint in ([start] if index > 0 else []) + ([end] if index < len(joints) else []):
            for key, color in bead_at(tail, joint, center_x, axis_up).items():
                if color is not None:
                    section[key] = color
        save("%s%d.vox" % (prefix, index + 1), section, palette, start)


if __name__ == "__main__":
    main()
