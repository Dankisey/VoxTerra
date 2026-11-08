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
ART_VOXEL = 1 / 32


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


def ramp(*hex_colors):
    return [tuple(int(value[index:index + 2], 16) for index in (0, 2, 4)) for value in hex_colors]


# Palettes follow the 8-wide rows of the palette picker: each row is one family, ordered by value or hue.
# Shades come from the same Duel256 row; hand-tuned human ramps keep their accepted shades.
HUMAN_SKIN_RAMPS = [
    ramp("ffe2cf", "ebbd9d", "d4aeaa", "d5a39a"), ramp("f4a380", "e59a7c", "d79374", "d28d7a"), ramp("fbaa84", "e59a7c", "d58d6b", "d28d7a"), ramp("d79374", "d28d7a", "bf7e63", "c17e7a"),
    ramp("d58d6b", "c17e7a", "ad6e51", "ac6f6e"), ramp("bf7e63", "c17e7a", "a96d58", "ac6f6e"), ramp("ad6e51", "ac6f6e", "9a624c", "98595a"), ramp("a96d58", "ac6f6e", "945d4f", "98595a"),
    ramp("fbeaa3", "ddbf9a", "e8cb82", "c0a588"), ramp("e8cb82", "c0a588", "cca96e", "9e8a6e"), ramp("cca96e", "9e8a6e", "b29062", "7e6c54"), ramp("b29062", "7e6c54", "997951", "725a51"),
    ramp("997951", "725a51", "7e6144", "5e4646"), ramp("945d4f", "98595a", "784c49", "7c4b47"), ramp("885041", "7c4b47", "733d3b", "633432"), ramp("733d3b", "633432", "583126", "49251c"),
]
HUMAN_HAIR_RAMPS = [
    ramp("1d1d21", "000000", "000000"), ramp("2d3136", "222323", "1d1d21"), ramp("31222a", "1d1d21", "000000"), ramp("4a353c", "31222a", "1d1d21"),
    ramp("5e4646", "4a353c", "31222a"), ramp("725a51", "5e4646", "4a353c"), ramp("885041", "614a3c", "583126"), ramp("9e8a6e", "7e6c54", "725a51"),
    ramp("583126", "1d1d21", "000000"), ramp("9a624c", "885041", "733d3b"), ramp("bf5a3e", "945d4f", "9c3327"), ramp("e37840", "cd5e46", "b64d46"),
    ramp("b29062", "997951", "7e6144"), ramp("cca96e", "b29062", "997951"), ramp("e8cb82", "cca96e", "b29062"), ramp("fbeaa3", "e8cb82", "cca96e"),
    ramp("48474d", "2d3136", "1d1d21"), ramp("5b5c69", "48474d", "2d3136"), ramp("73737f", "5b5c69", "48474d"), ramp("abaebe", "848795", "73737f"),
    ramp("bac7db", "abaebe", "848795"), ramp("cdd2da", "a6aeba", "828b98"), ramp("ebf0f6", "bac7db", "abaebe"), ramp("f5f7fa", "a6aeba", "cdd2da"),
    ramp("b63c35", "82211d", "5e0711"), ramp("f85d80", "d94a69", "9f3b52"), ramp("975475", "663659", "49283d"), ramp("7964ba", "584a7f", "3c3151"),
    ramp("3d5083", "2d3d72", "28335d"), ramp("008279", "006b6d", "005162"), ramp("498960", "417455", "325c40"), ramp("ba882e", "9e6520", "854f12"),
]
ORC_SKIN_RAMPS = [
    ramp("b4aa33", "969a26", "7c831e"), ramp("a6cc34", "7da42d", "518822"), ramp("7fbd39", "789e24", "6b842d"), ramp("969a26", "7c831e", "617308"),
    ramp("789e24", "6b842d", "58712c"), ramp("6b842d", "58712c", "4c5f33"), ramp("518822", "2f690c", "225918"), ramp("498960", "417455", "325c40"),
    ramp("55b67d", "498960", "417455"), ramp("87ae8e", "71957d", "5b7b69"), ramp("71957d", "5b7b69", "47655a"), ramp("00a087", "008279", "006b6d"),
    ramp("848795", "73737f", "5b5c69"), ramp("9e8c79", "857565", "625d54"), ramp("ae6b60", "8a5258", "5a3c45"), ramp("997951", "7e6144", "614a3c"),
]
ORC_HAIR_RAMPS = [
    ramp("1d1d21", "000000"), ramp("2d3136", "000000"), ramp("31222a", "000000"), ramp("4a353c", "1d1d21"),
    ramp("5e4646", "31222a"), ramp("725a51", "4a353c"), ramp("885041", "583126"), ramp("9e8a6e", "725a51"),
    ramp("583126", "000000"), ramp("9a624c", "733d3b"), ramp("bf5a3e", "721c03"), ramp("e37840", "b64d46"),
    ramp("b29062", "7e6144"), ramp("cca96e", "997951"), ramp("e8cb82", "b29062"), ramp("fbeaa3", "cca96e"),
    ramp("48474d", "1d1d21"), ramp("5b5c69", "2d3136"), ramp("73737f", "48474d"), ramp("abaebe", "73737f"),
    ramp("bac7db", "848795"), ramp("cdd2da", "828b98"), ramp("ebf0f6", "abaebe"), ramp("f5f7fa", "a6aeba"),
    ramp("b63c35", "5e0711"), ramp("f85d80", "9f3b52"), ramp("975475", "49283d"), ramp("7964ba", "3c3151"),
    ramp("3d5083", "28335d"), ramp("008279", "005162"), ramp("498960", "325c40"), ramp("ba882e", "854f12"),
]
EYE_RAMPS = [
    ramp("b63c35"), ramp("e45c5f"), ramp("e37840"), ramp("e98627"),
    ramp("ba882e"), ramp("ffb108"), ramp("ffcf05"), ramp("fff64f"),
    ramp("2f690c"), ramp("518822"), ramp("7da42d"), ramp("a6cc34"),
    ramp("498960"), ramp("55b67d"), ramp("91daa1"), ramp("00bfa3"),
    ramp("105da2"), ramp("4097ea"), ramp("6dccff"), ramp("24aed6"),
    ramp("5165ae"), ramp("7964ba"), ramp("9585f1"), ramp("c178aa"),
    ramp("1d1d21"), ramp("614a3c"), ramp("7e6144"), ramp("997951"),
    ramp("5b5c69"), ramp("828b98"), ramp("bac7db"), ramp("ffdbff"),
]
CLOTHING_RAMPS = [
    ramp("434549", "222323", "000000"), ramp("5b5c69", "48474d", "2d3136"), ramp("848795", "73737f", "5b5c69"), ramp("abaebe", "848795", "73737f"),
    ramp("f5f7fa", "cdd2da", "a6aeba"), ramp("725a51", "5e4646", "4a353c"), ramp("9e8c79", "857565", "625d54"), ramp("b29062", "997951", "7e6144"),
    ramp("cd5e46", "b64d46", "94363a"), ramp("b63c35", "82211d", "5e0711"), ramp("904647", "6e2434", "5f0926"), ramp("e98627", "bf5a3e", "9c3327"),
    ramp("e8d24b", "d1aa39", "ba882e"), ramp("d1aa39", "ba882e", "9e6520"), ramp("f85d80", "d94a69", "9f3b52"), ramp("975475", "663659", "49283d"),
    ramp("23324d", "1d2c43", "181f2f"), ramp("5274c5", "5165ae", "3d5083"), ramp("4097ea", "1476c0", "105da2"), ramp("328ca7", "006f89", "0b667f"),
    ramp("008279", "006b6d", "005162"), ramp("8690b2", "7a7799", "615f84"), ramp("7964ba", "64659d", "584a7f"), ramp("7877c1", "64659d", "4a5280"),
    ramp("498960", "417455", "325c40"), ramp("2f690c", "225918", "174a1b"), ramp("7da42d", "518822", "2f690c"), ramp("6b842d", "58712c", "4c5f33"),
    ramp("969a26", "7c831e", "617308"), ramp("71957d", "5b7b69", "47655a"), ramp("385140", "2f3f38", "1a332c"), ramp("00bfa3", "00a087", "008279"),
]

HUMAN = {
    "race": {
        "id": 1,
        "name": "Human",
        "asset": "Assets/_Project/Settings/Characters/Races/Human.asset",
        "hairstyleTitle": "Hairstyle",
        "faceTitle": "Face",
        "hands": ["HumanHandLeft", "HumanHandRight"],
        "feet": ["HumanFootLeft", "HumanFootRight"],
        "hairstyles": [
            ["Short", "HairShort"], ["Long", "HairLong"], ["Ponytail", "HairPonytail"], ["Bald", ""],
            ["Bun", "HairBun"], ["Bob", "HairBob"], ["Messy", "HairMessy"],
        ],
        "genders": [
            {
                "name": "Male", "head": "MaleHead", "torso": "MaleTorso",
                "faces": [],
                "featureTitle": "Beard",
                "features": [["None", ""], ["Stubble", "BeardStubble"], ["Beard", "BeardFull"]],
                "bodyAttachments": ["BrowLeft", "BrowRight"],
            },
            {
                "name": "Female", "head": "FemaleHead", "torso": "FemaleTorso",
                "faces": [],
                "featureTitle": "",
                "features": [],
                "bodyAttachments": ["BrowLeft", "BrowRight"],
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
        "skin": HUMAN_SKIN_RAMPS,
        "hair": HUMAN_HAIR_RAMPS,
        "eyes": EYE_RAMPS,
        "clothing": CLOTHING_RAMPS,
    },
}


ORC_SKIN = {
    (120, 158, 36): (GROUP_SKIN, 0),
    (107, 132, 45): (GROUP_SKIN, 1),
    (88, 113, 44): (GROUP_SKIN, 2),
}
ORC_HAIR = {
    (94, 70, 70): (GROUP_HAIR, 0),
    (49, 34, 42): (GROUP_HAIR, 1),
}
ORC_EYES = {
    (233, 134, 39): (GROUP_EYES, 0),
}
ORC_FACE_BAKED = {
    (255, 243, 214): (GROUP_NONE, 0),
    (0, 0, 0): (GROUP_NONE, 0),
    (69, 49, 37): (GROUP_NONE, 0),
    (67, 23, 41): (GROUP_NONE, 0),
}
TUSK_BAKED = {
    (254, 223, 177): (GROUP_NONE, 0),
    (207, 175, 142): (GROUP_NONE, 0),
}
BOOT_BAKED = {
    (97, 74, 60): (GROUP_NONE, 0),
    (69, 49, 37): (GROUP_NONE, 0),
    (94, 70, 70): (GROUP_NONE, 0),
    (49, 34, 42): (GROUP_NONE, 0),
    (254, 223, 177): (GROUP_NONE, 0),
}
ORC_TUSKS = ("Small", "Large", "Broken")


def orc_gender(name):
    return {
        "name": name, "head": "Orc" + name + "Head", "torso": "Orc" + name + "Torso",
        "faces": [],
        "featureTitle": "Tusks",
        "features": [[style, "OrcTusks" + style] for style in ORC_TUSKS],
        "bodyAttachments": ["Orc" + name + "Brows"],
    }


ORC = {
    "race": {
        "id": 2,
        "name": "Orc",
        "asset": "Assets/_Project/Settings/Characters/Races/Orc.asset",
        "hairstyleTitle": "Hairstyle",
        "faceTitle": "Face",
        "hands": ["HumanHandLeft", "HumanHandRight"],
        "feet": ["OrcFootLeft", "OrcFootRight"],
        "hairstyles": [["Mohawk", "OrcHairMohawk"], ["Topknot", "OrcHairTopknot"], ["Bald", ""]],
        "genders": [orc_gender("Male"), orc_gender("Female")],
    },
    "folder": "Orc",
    "removed": [
        ["OrcMaleEyesCalm", 39], ["OrcMaleEyesBright", 40], ["OrcMaleEyesStern", 41],
        ["OrcFemaleEyesCalm", 44], ["OrcFemaleEyesBright", 45], ["OrcFemaleEyesStern", 46], ["OrcHairBald", 49],
    ],
    "parts": [
        {"name": "OrcMaleHead", "id": 37, "slot": "Head", "bone": "Head", "pivot": [17, 0, 11], "roles": roles(ORC_SKIN, ORC_EYES, ORC_FACE_BAKED)},
        {"name": "OrcMaleTorso", "id": 38, "slot": "Torso", "bone": "Hips", "pivot": [13, 0, 7], "roles": roles(ORC_SKIN, CLOTHING)},
        {"name": "OrcFemaleHead", "id": 42, "slot": "Head", "bone": "Head", "pivot": [17, 0, 11], "roles": roles(ORC_SKIN, ORC_EYES, ORC_FACE_BAKED)},
        {"name": "OrcFemaleTorso", "id": 43, "slot": "Torso", "bone": "Hips", "pivot": [9, 0, 7], "roles": roles(ORC_SKIN, CLOTHING)},
        {"name": "OrcHairMohawk", "id": 47, "slot": "Attachment", "bone": "Head", "pivot": [2, -19, 10], "roles": ORC_HAIR},
        {"name": "OrcHairTopknot", "id": 48, "slot": "Attachment", "bone": "Head", "pivot": [5, -19, 14], "roles": roles(ORC_HAIR, CLOTHING)},
        {"name": "OrcTusksSmall", "id": 50, "slot": "Attachment", "bone": "Head", "pivot": [7, -6, -11], "roles": TUSK_BAKED},
        {"name": "OrcTusksLarge", "id": 51, "slot": "Attachment", "bone": "Head", "pivot": [8, -6, -10], "roles": TUSK_BAKED},
        {"name": "OrcTusksBroken", "id": 52, "slot": "Attachment", "bone": "Head", "pivot": [8, -6, -11], "roles": TUSK_BAKED},
        {"name": "OrcMaleBrows", "id": 103, "slot": "Attachment", "bone": "Head", "pivot": [8, -13, -9], "roles": ORC_HAIR},
        {"name": "OrcFemaleBrows", "id": 104, "slot": "Attachment", "bone": "Head", "pivot": [8, -14, -9], "roles": ORC_HAIR},
        {"name": "OrcFootLeft", "id": 105, "slot": "FootLeft", "bone": "LeftFoot", "pivot": [4, 4, 4], "roles": roles(ORC_SKIN, CLOTHING, BOOT_BAKED)},
        {"name": "OrcFootRight", "id": 106, "slot": "FootRight", "bone": "RightFoot", "pivot": [4, 4, 4], "roles": roles(ORC_SKIN, CLOTHING, BOOT_BAKED)},
    ],
    "palettes": {
        "skin": ORC_SKIN_RAMPS,
        "hair": ORC_HAIR_RAMPS,
        "eyes": EYE_RAMPS,
        "clothing": CLOTHING_RAMPS,
    },
}

WOLF_FUR = {
    (142, 153, 164): (GROUP_SKIN, 0),
}
WOLF_HAND_BAKED = {
    (222, 224, 220): (GROUP_NONE, 0),
    (196, 200, 200): (GROUP_NONE, 0),
    (70, 52, 60): (GROUP_NONE, 0),
    (36, 40, 49): (GROUP_NONE, 0),
}
# Fingers are 3 voxels wide on joints 2.5 voxels apart, so each finger's pieces take its own half-voxel depth shift.
WOLF_FINGER_DEPTHS = {"Thumb": 1.5, "Index": 1.0, "Middle": 1.5, "Little": 2.0}
WOLF_FINGER_PHALANGES = {
    "Thumb": ("Proximal", "Distal"),
    "Index": ("Proximal", "Intermediate", "Distal"),
    "Middle": ("Proximal", "Intermediate", "Distal"),
    "Little": ("Proximal", "Intermediate", "Distal"),
}
# Claw pivot in the source drawing: the distal joint, so a claw file fits its finger tip.
WOLF_CLAW_SOURCE_PIVOTS = {"Thumb": [1, 5, 0.5], "Index": [1, 6, 0], "Middle": [1, 7, 0.5], "Little": [1, 6, 1]}
WOLF_CLAW_LENGTHS = {"Thumb": 3, "Index": 4, "Middle": 5, "Little": 4}
WOLF_CLAW_BASE_DEPTH = 0.5
WOLF_LEFT_THUMB_TURN = [25, 0, 20]


def mirrored_turn(turn):
    """Euler degrees of a turn seen in a mirror across the x plane."""
    return [turn[0], -turn[1], -turn[2]]


def claw_piece(part_name, side, finger):
    """A claw scales around its pivot, so the pivot moves to the claw base and the offset keeps it on the finger tip."""
    source = WOLF_CLAW_SOURCE_PIVOTS[finger]
    base = [source[0], WOLF_CLAW_LENGTHS[finger], WOLF_CLAW_BASE_DEPTH]
    offset = [(base[axis] - source[axis]) * ART_VOXEL for axis in range(3)]
    return {
        "name": part_name + finger + "Claw", "bone": side + finger + "Distal", "pivot": base, "offset": offset, "kind": "Claw",
    }


def wolf_hand_pieces(part_name, side):
    pieces = []

    for finger, phalanges in WOLF_FINGER_PHALANGES.items():
        for phalanx in phalanges:
            pivot = [PHALANX_PIVOT[0], PHALANX_PIVOT[1], WOLF_FINGER_DEPTHS[finger]]
            pieces.append({"name": part_name + finger + phalanx, "bone": side + finger + phalanx, "pivot": pivot})

        pieces.append(claw_piece(part_name, side, finger))

    return pieces


# Only the hands come from accepted study files for now; the rest of the wolf keeps the race asset as it is.
WOLF = {
    "race": {
        "id": 3,
        "name": "WolfBeastfolk",
        "asset": "Assets/_Project/Settings/Characters/Races/WolfBeastfolk.asset",
        "hairstyleTitle": "",
        "faceTitle": "",
        "hands": ["WolfHandLeft", "WolfHandRight"],
        "feet": [],
        "hairstyles": [],
        "genders": [],
    },
    "folder": "Wolf",
    "removed": [["HandLeft", 70], ["HandRight", 71]],
    "parts": [
        {"name": "WolfHandLeft", "id": 107, "slot": "HandLeft", "bone": "LeftHand", "offset": [-0.0625, 0, 0], "pivot": [1, 2, 4.5],
         "thumbTurn": WOLF_LEFT_THUMB_TURN, "roles": roles(WOLF_FUR, WOLF_HAND_BAKED), "pieces": wolf_hand_pieces("WolfHandLeft", "Left")},
        {"name": "WolfHandRight", "id": 108, "slot": "HandRight", "bone": "RightHand", "offset": [0.0625, 0, 0], "pivot": [1, 2, 4.5],
         "thumbTurn": mirrored_turn(WOLF_LEFT_THUMB_TURN), "roles": roles(WOLF_FUR, WOLF_HAND_BAKED), "pieces": wolf_hand_pieces("WolfHandRight", "Right")},
    ],
    "palettes": {"skin": [], "hair": [], "eyes": [], "clothing": []},
}

RACES = {"human": HUMAN, "orc": ORC, "wolf": WOLF}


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
        thumb_turn = part.get("thumbTurn", [0, 0, 0])
        pieces = []

        for piece in part.get("pieces", []):
            convert_file(race, folder, piece["name"], part["roles"])
            piece_pivot = piece["pivot"]
            piece_offset = piece.get("offset", [0, 0, 0])
            pieces.append({
                "name": piece["name"], "bone": piece["bone"], "kind": piece.get("kind", "Regular"),
                "pivotX": piece_pivot[0], "pivotY": piece_pivot[1], "pivotZ": piece_pivot[2],
                "offsetX": piece_offset[0], "offsetY": piece_offset[1], "offsetZ": piece_offset[2],
            })

        parts.append({
            "id": part["id"], "name": part["name"], "slot": part["slot"], "bone": part["bone"],
            "detail": DETAIL_DOUBLE, "pivotMode": PIVOT_CUSTOM,
            "pivotX": pivot[0], "pivotY": pivot[1], "pivotZ": pivot[2],
            "offsetX": offset[0], "offsetY": offset[1], "offsetZ": offset[2],
            "thumbTurnX": thumb_turn[0], "thumbTurnY": thumb_turn[1], "thumbTurnZ": thumb_turn[2],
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
            "featureTitle": gender["featureTitle"],
            "features": [{"name": n, "part": p} for n, p in gender["features"]],
            "bodyAttachments": gender["bodyAttachments"],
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
