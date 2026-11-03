"""Turn accepted source parts (baked Duel256 colors) into production parts with color groups and ramp steps.

Run from the project root: python Tools/Vox/character_study_import.py human
Sources live in ArtSource/Characters/<Race>/<Part>.vox, outside Assets, and are edited in MagicaVoxel.
Each race lists its parts with import pivots in (x, up, depth) voxels, part roles, and palettes.
Every grouped voxel becomes white in the row of its color group, at the place of its ramp step,
so the shader paints it with the selected ramp.
Baked colors keep their RGB in the none row. A color a part does not know stops the import.
The Editor menu VoxTerra > Characters > Build <Race> Content then reads the written manifest.
"""

import json
import os
import struct
import sys

import vox_writer

SOURCE_ROOT = os.path.join("ArtSource", "Characters")
PARTS_ROOT = os.path.join("Assets", "_Project", "Art", "Parts")

GROUP_NONE = 0
GROUP_SKIN = 1
GROUP_HAIR = 2
GROUP_EYES = 3
GROUP_CLOTHING = 4
GROUP_ROW_SIZE = 32
COLORS_PER_RAMP_STEP = 8
RAMP_STEP_COUNT = 4
WHITE = (255, 255, 255)
OPAQUE = 255

DETAIL_DOUBLE = 2
PIVOT_CUSTOM = 2

SKIN = {
    (251, 170, 132): (GROUP_SKIN, 0),
    (229, 154, 124): (GROUP_SKIN, 1),
    (213, 141, 107): (GROUP_SKIN, 2),
    (210, 141, 122): (GROUP_SKIN, 3),
}
HAIR = {
    (136, 80, 65): (GROUP_HAIR, 0),
    (97, 74, 60): (GROUP_HAIR, 1),
    (88, 49, 38): (GROUP_HAIR, 2),
}
CLOTHING = {
    (35, 50, 77): (GROUP_CLOTHING, 0),
    (29, 44, 67): (GROUP_CLOTHING, 1),
    (24, 31, 47): (GROUP_CLOTHING, 2),
}
EYES = {
    (64, 151, 234): (GROUP_EYES, 0),
}
FACE_BAKED = {
    (255, 243, 214): (GROUP_NONE, 0),
    (0, 0, 0): (GROUP_NONE, 0),
    (69, 49, 37): (GROUP_NONE, 0),
    (113, 43, 59): (GROUP_NONE, 0),
}
SOLE_BAKED = {
    (97, 74, 60): (GROUP_NONE, 0),
}


HAND_PIECES = (
    "ThumbProximal", "ThumbDistal",
    "IndexProximal", "IndexIntermediate", "IndexDistal",
    "MiddleProximal", "MiddleIntermediate", "MiddleDistal",
    "LittleProximal", "LittleIntermediate", "LittleDistal",
)
PHALANX_PIVOT = [1, 2, 1]


def hand_pieces(part_name, side):
    """Finger phalanges of one hand: each hangs from its joint at the top center of the piece."""
    return [
        {"name": part_name + piece, "bone": side + piece, "pivot": PHALANX_PIVOT}
        for piece in HAND_PIECES
    ]


def roles(*tables):
    merged = {}

    for table in tables:
        merged.update(table)

    return merged


HUMAN = {
    "race": {
        "id": 1,
        "name": "Human",
        "asset": "Assets/_Project/Settings/Characters/Races/Human.asset",
        "hairstyleTitle": "Hairstyle",
        "faceTitle": "Face",
        "featureTitle": "Feature",
        "hands": ["HumanHandLeft", "HumanHandRight"],
        "feet": ["HumanFootLeft", "HumanFootRight"],
        "bodyAttachments": ["BrowLeft", "BrowRight"],
        "hairstyles": [
            ["Short", "HairShort"], ["Long", "HairLong"], ["Ponytail", "HairPonytail"], ["Bald", ""],
            ["Bun", "HairBun"], ["Bob", "HairBob"], ["Messy", "HairMessy"],
        ],
        "genders": [
            {
                "name": "Male", "head": "MaleHead", "torso": "MaleTorso",
                "faces": [["Default", "MaleHead"]],
                "features": [["None", ""], ["Stubble", "BeardStubble"], ["Beard", "BeardFull"]],
            },
            {
                "name": "Female", "head": "FemaleHead", "torso": "FemaleTorso",
                "faces": [["Default", "FemaleHead"]],
                "features": [],
            },
        ],
    },
    "folder": "Human",
    "removed": [
        ["MaleEyesCalm", 7], ["MaleEyesBright", 13], ["MaleEyesStern", 14],
        ["FemaleEyesCalm", 31], ["FemaleEyesBright", 32], ["FemaleEyesStern", 33], ["Blush", 30],
    ],
    "parts": [
        {"name": "MaleHead", "id": 1, "slot": "Head", "bone": "Head", "pivot": [12, 0, 11], "roles": roles(SKIN, EYES, FACE_BAKED)},
        {"name": "MaleTorso", "id": 2, "slot": "Torso", "bone": "Hips", "pivot": [11, 0, 6], "roles": roles(SKIN, CLOTHING)},
        {"name": "HairShort", "id": 8, "slot": "Attachment", "bone": "Head", "pivot": [12, -8, 13], "roles": HAIR},
        {"name": "FemaleHead", "id": 9, "slot": "Head", "bone": "Head", "pivot": [12, 0, 11], "roles": roles(SKIN, EYES, FACE_BAKED)},
        {"name": "FemaleTorso", "id": 10, "slot": "Torso", "bone": "Hips", "pivot": [9, 0, 8], "roles": roles(SKIN, CLOTHING)},
        {"name": "HairLong", "id": 11, "slot": "Attachment", "bone": "Head", "pivot": [15, 10, 17], "roles": HAIR},
        {"name": "HairPonytail", "id": 12, "slot": "Attachment", "bone": "Head", "pivot": [12, 10, 20], "roles": roles(HAIR, CLOTHING)},
        {"name": "BeardStubble", "id": 15, "slot": "Attachment", "bone": "Head", "pivot": [11, 1, -1], "roles": HAIR},
        {"name": "BeardFull", "id": 16, "slot": "Attachment", "bone": "Head", "pivot": [12, 4, 1], "roles": HAIR},
        {"name": "HairBun", "id": 34, "slot": "Attachment", "bone": "Head", "pivot": [12, -8, 23], "roles": HAIR},
        {"name": "HairBob", "id": 35, "slot": "Attachment", "bone": "Head", "pivot": [14, -2, 14], "roles": HAIR},
        {"name": "HairMessy", "id": 36, "slot": "Attachment", "bone": "Head", "pivot": [12, 0, 13], "roles": HAIR},
        {"name": "BrowLeft", "id": 97, "slot": "Attachment", "bone": "Head", "pivot": [8, -13, -9], "roles": HAIR},
        {"name": "BrowRight", "id": 98, "slot": "Attachment", "bone": "Head", "pivot": [-3, -13, -9], "roles": HAIR},
        {"name": "HumanHandLeft", "id": 99, "slot": "HandLeft", "bone": "LeftHand", "offset": [-0.0625, 0, 0], "pivot": [1, 2, 3.5], "roles": SKIN,
         "pieces": hand_pieces("HumanHandLeft", "Left")},
        {"name": "HumanHandRight", "id": 100, "slot": "HandRight", "bone": "RightHand", "offset": [0.0625, 0, 0], "pivot": [1, 2, 3.5], "roles": SKIN,
         "pieces": hand_pieces("HumanHandRight", "Right")},
        {"name": "HumanFootLeft", "id": 101, "slot": "FootLeft", "bone": "LeftFoot", "pivot": [4, 4, 4], "roles": roles(SKIN, CLOTHING, SOLE_BAKED)},
        {"name": "HumanFootRight", "id": 102, "slot": "FootRight", "bone": "RightFoot", "pivot": [4, 4, 4], "roles": roles(SKIN, CLOTHING, SOLE_BAKED)},
    ],
    "palettes": {
        "skin": [
            [(251, 170, 132), (229, 154, 124), (213, 141, 107), (210, 141, 122)],
            [(255, 226, 207), (235, 189, 157), (212, 174, 170), (213, 163, 154)],
            [(213, 141, 107), (193, 126, 122), (173, 110, 81), (172, 111, 110)],
            [(173, 110, 81), (172, 111, 110), (154, 98, 76), (152, 89, 90)],
            [(136, 80, 65), (124, 75, 71), (115, 61, 59), (99, 52, 50)],
        ],
        "hair": [
            [(136, 80, 65), (97, 74, 60), (88, 49, 38)],
            [(45, 49, 54), (34, 35, 35), (29, 29, 33)],
            [(232, 203, 130), (204, 169, 110), (178, 144, 98)],
            [(191, 90, 62), (148, 93, 79), (156, 51, 39)],
            [(171, 174, 190), (132, 135, 149), (115, 115, 127)],
            [(245, 247, 250), (166, 174, 186), (205, 210, 218)],
        ],
        "eyes": [
            [(64, 151, 234)],
            [(126, 97, 68)],
            [(73, 137, 96)],
            [(130, 139, 152)],
            [(186, 136, 46)],
        ],
        "clothing": [
            [(35, 50, 77), (29, 44, 67), (24, 31, 47)],
            [(82, 116, 197), (81, 101, 174), (61, 80, 131)],
            [(205, 94, 70), (182, 77, 70), (148, 54, 58)],
            [(73, 137, 96), (65, 116, 85), (50, 92, 64)],
            [(232, 210, 75), (209, 170, 57), (186, 136, 46)],
            [(121, 100, 186), (100, 101, 157), (88, 74, 127)],
            [(132, 135, 149), (115, 115, 127), (91, 92, 105)],
            [(245, 247, 250), (205, 210, 218), (166, 174, 186)],
        ],
    },
}

RACES = {"human": HUMAN}


def read_vox(path):
    """(size, [(x, y, z, color index)], palette of 256 RGB) from a single-model .vox file."""
    with open(path, "rb") as file:
        data = file.read()

    found = {}

    def walk(start, end):
        position = start

        while position < end:
            chunk_id = data[position:position + 4]
            content_size, children_size = struct.unpack("<ii", data[position + 4:position + 12])
            content = data[position + 12:position + 12 + content_size]

            if chunk_id == b"SIZE":
                found["size"] = struct.unpack("<iii", content)
            elif chunk_id == b"XYZI":
                count = struct.unpack("<i", content[:4])[0]
                found["voxels"] = [tuple(content[4 + 4 * i:8 + 4 * i]) for i in range(count)]
            elif chunk_id == b"RGBA":
                found["palette"] = [tuple(content[4 * i:4 * i + 3]) for i in range(vox_writer.PALETTE_SIZE)]

            children_start = position + 12 + content_size
            walk(children_start, children_start + children_size)
            position = children_start + children_size

    walk(8, len(data))

    if "palette" not in found:
        raise ValueError("%s has no palette chunk" % path)

    return found["size"], found["voxels"], found["palette"]


def index_of(group, step):
    return group * GROUP_ROW_SIZE + step * COLORS_PER_RAMP_STEP + 1


def convert(voxels, palette, part_roles, name):
    """Records with production color indexes and the production palette, keyed by color index."""
    baked_places = {}
    colors_by_index = {}
    records = []

    for x, y, z, source_index in voxels:
        color = palette[source_index - 1]

        if color not in part_roles:
            raise ValueError("%s: color %s has no role" % (name, color))

        group, step = part_roles[color]

        if group == GROUP_NONE:
            if color not in baked_places:
                if len(baked_places) >= GROUP_ROW_SIZE:
                    raise ValueError("%s: more than %d baked colors" % (name, GROUP_ROW_SIZE))

                baked_places[color] = len(baked_places) + 1

            index = baked_places[color]
            colors_by_index[index] = color + (OPAQUE,)
        else:
            index = index_of(group, step)
            colors_by_index[index] = WHITE + (OPAQUE,)

        records.append((x, y, z, index))

    return records, colors_by_index


def ramp_of(colors):
    steps = list(colors) + [colors[-1]] * (RAMP_STEP_COUNT - len(colors))
    return [{"r": r, "g": g, "b": b} for r, g, b in steps]


def convert_file(race, folder, name, part_roles):
    """Writes one production file from its source file."""
    source = os.path.join(SOURCE_ROOT, race["folder"], name + ".vox")
    size, voxels, palette = read_vox(source)
    records, colors_by_index = convert(voxels, palette, part_roles, name)
    target = os.path.join(folder, name + ".vox")
    vox_writer.write_vox(target, size, records, vox_writer.palette_with(colors_by_index))
    print("  %s: %d voxels" % (name, len(records)))


def build(race):
    folder = os.path.join(PARTS_ROOT, race["folder"])
    parts = []

    for part in race["parts"]:
        convert_file(race, folder, part["name"], part["roles"])
        pivot = part["pivot"]
        offset = part.get("offset", [0, 0, 0])
        pieces = []

        for piece in part.get("pieces", []):
            convert_file(race, folder, piece["name"], part["roles"])
            piece_pivot = piece["pivot"]
            piece_offset = piece.get("offset", [0, 0, 0])
            pieces.append({
                "name": piece["name"], "bone": piece["bone"],
                "pivotX": piece_pivot[0], "pivotY": piece_pivot[1], "pivotZ": piece_pivot[2],
                "offsetX": piece_offset[0], "offsetY": piece_offset[1], "offsetZ": piece_offset[2],
            })

        parts.append({
            "id": part["id"], "name": part["name"], "slot": part["slot"], "bone": part["bone"],
            "detail": DETAIL_DOUBLE, "pivotMode": PIVOT_CUSTOM,
            "pivotX": pivot[0], "pivotY": pivot[1], "pivotZ": pivot[2],
            "offsetX": offset[0], "offsetY": offset[1], "offsetZ": offset[2],
            "pieces": pieces,
        })

    for name, part_id in race["removed"]:
        for path in (os.path.join(folder, name + ".vox"), os.path.join(folder, name + ".vox.meta")):
            if os.path.isfile(path):
                os.remove(path)

    manifest = dict(race["race"])
    manifest["genders"] = [
        {
            "name": gender["name"], "head": gender["head"], "torso": gender["torso"],
            "faces": [{"name": n, "part": p} for n, p in gender["faces"]],
            "features": [{"name": n, "part": p} for n, p in gender["features"]],
        }
        for gender in race["race"]["genders"]
    ]
    manifest["hairstyles"] = [{"name": n, "part": p} for n, p in race["race"]["hairstyles"]]
    manifest["parts"] = parts
    manifest["removedParts"] = [{"name": name, "id": part_id} for name, part_id in race["removed"]]
    manifest["palettes"] = {key: [{"steps": ramp_of(ramp)} for ramp in ramps] for key, ramps in race["palettes"].items()}
    manifest_path = os.path.join(folder, race["race"]["name"] + "Parts.json")

    with open(manifest_path, "w", encoding="utf-8", newline="\n") as file:
        json.dump(manifest, file, indent=1)
        file.write("\n")

    print("  manifest %s" % manifest_path)


def main():
    if len(sys.argv) != 2 or sys.argv[1] not in RACES:
        raise SystemExit("usage: python Tools/Vox/character_study_import.py <%s>" % "|".join(RACES))

    build(RACES[sys.argv[1]])


if __name__ == "__main__":
    main()
