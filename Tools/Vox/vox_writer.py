"""Write a MagicaVoxel .vox file: one model with size, voxels, and palette.

All generators share this format; geometry and palette recipes stay
in their own scripts. Importing this module has no side effects.

Format trap: voxel color indices start at one, but RGBA palette entries start
at zero, so color index i uses entry i - 1.
"""

import struct

VERSION = 150
PALETTE_SIZE = 256
WHITE = (255, 255, 255, 255)


def chunk(chunk_id, content, children=b""):
    return chunk_id + struct.pack("<ii", len(content), len(children)) + content + children


def palette_with(colors_by_index):
    """Full RGBA palette: white except for supplied colors. Keys are voxel color indices, starting at one."""
    palette = [WHITE] * PALETTE_SIZE

    for index, color in colors_by_index.items():
        palette[index - 1] = color

    return palette


def size_of(voxels):
    """Model bounds from occupied cells: largest coordinate + 1 on each axis."""
    return tuple(max(point[axis] for point in voxels) + 1 for axis in range(3))


def write_vox(path, size, records, palette):
    """records: (x, y, z, color index) in file axes; palette: 256 RGBA colors."""
    body = chunk(b"SIZE", struct.pack("<iii", *size))
    body += chunk(b"XYZI", struct.pack("<i", len(records)) + b"".join(bytes(record) for record in records))
    body += chunk(b"RGBA", b"".join(bytes(color) for color in palette))

    with open(path, "wb") as file:
        file.write(b"VOX " + struct.pack("<i", VERSION) + chunk(b"MAIN", b"", body))
