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
GROUP_SKIN_LIGHT = 5
PALE_FUR_STEP = 1
PALE_FUR_SHADE_STEP = 2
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
        "displayName": "Human",
        "asset": "Assets/_Project/Settings/Characters/Races/Human.asset",
        "hasClothing": True,
        "hasHair": True,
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
# Orc clothing is hide: the loincloth, the female chest band, boot wraps, and hair ties.
ORC_HIDE = {
    (126, 97, 68): (GROUP_CLOTHING, 0),
    (97, 74, 60): (GROUP_CLOTHING, 1),
    (69, 49, 37): (GROUP_CLOTHING, 2),
}
# The fur hem keeps its natural sand color; the leather belt and its bone toggle are baked too.
LOINCLOTH_BAKED = {
    (221, 191, 154): (GROUP_NONE, 0),
    (192, 165, 136): (GROUP_NONE, 0),
    (49, 34, 42): (GROUP_NONE, 0),
    (29, 29, 33): (GROUP_NONE, 0),
}
# Option 0 keeps the drawn hide; the rest go from light rawhide to near black.
ORC_HIDE_RAMPS = [
    ramp("7e6144", "614a3c", "453125"), ramp("c0a588", "9e8a6e", "7e6c54"), ramp("b29062", "997951", "7e6144"), ramp("ad6e51", "9a624c", "885041"),
    ramp("9a624c", "885041", "733d3b"), ramp("9e8c79", "857565", "625d54"), ramp("5e4646", "4a353c", "31222a"), ramp("48474d", "2d3136", "1d1d21"),
]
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
        "displayName": "Orc",
        "asset": "Assets/_Project/Settings/Characters/Races/Orc.asset",
        "hasClothing": True,
        "hasHair": True,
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
        {"name": "OrcMaleTorso", "id": 38, "slot": "Torso", "bone": "Hips", "pivot": [13, 7, 7], "roles": roles(ORC_SKIN, ORC_HIDE, LOINCLOTH_BAKED, TUSK_BAKED)},
        {"name": "OrcFemaleHead", "id": 42, "slot": "Head", "bone": "Head", "pivot": [17, 0, 11], "roles": roles(ORC_SKIN, ORC_EYES, ORC_FACE_BAKED)},
        {"name": "OrcFemaleTorso", "id": 43, "slot": "Torso", "bone": "Hips", "pivot": [10, 6, 8], "roles": roles(ORC_SKIN, ORC_HIDE, LOINCLOTH_BAKED, TUSK_BAKED)},
        {"name": "OrcHairMohawk", "id": 47, "slot": "Attachment", "bone": "Head", "pivot": [2, -19, 10], "roles": ORC_HAIR},
        {"name": "OrcHairTopknot", "id": 48, "slot": "Attachment", "bone": "Head", "pivot": [5, -19, 14], "roles": roles(ORC_HAIR, ORC_HIDE)},
        {"name": "OrcTusksSmall", "id": 50, "slot": "Attachment", "bone": "Head", "pivot": [7, -6, -11], "roles": TUSK_BAKED},
        {"name": "OrcTusksLarge", "id": 51, "slot": "Attachment", "bone": "Head", "pivot": [8, -6, -10], "roles": TUSK_BAKED},
        {"name": "OrcTusksBroken", "id": 52, "slot": "Attachment", "bone": "Head", "pivot": [8, -6, -11], "roles": TUSK_BAKED},
        {"name": "OrcMaleBrows", "id": 103, "slot": "Attachment", "bone": "Head", "pivot": [8, -13, -9], "roles": ORC_HAIR},
        {"name": "OrcFemaleBrows", "id": 104, "slot": "Attachment", "bone": "Head", "pivot": [8, -14, -9], "roles": ORC_HAIR},
        {"name": "OrcFootLeft", "id": 105, "slot": "FootLeft", "bone": "LeftFoot", "pivot": [4, 4, 4], "roles": roles(ORC_SKIN, ORC_HIDE, BOOT_BAKED)},
        {"name": "OrcFootRight", "id": 106, "slot": "FootRight", "bone": "RightFoot", "pivot": [4, 4, 4], "roles": roles(ORC_SKIN, ORC_HIDE, BOOT_BAKED)},
    ],
    "palettes": {
        "skin": ORC_SKIN_RAMPS,
        "hair": ORC_HAIR_RAMPS,
        "eyes": EYE_RAMPS,
        "clothing": ORC_HIDE_RAMPS,
    },
}

WOLF_FUR = {
    (142, 153, 164): (GROUP_SKIN, 0),
    (120, 130, 143): (GROUP_SKIN, 1),
    (92, 100, 114): (GROUP_SKIN, 2),
    (52, 61, 80): (GROUP_SKIN, 3),
}
WOLF_MANE = {
    (72, 84, 104): (GROUP_HAIR, 0),
    (52, 61, 80): (GROUP_HAIR, 1),
}
WOLF_EYES = {
    (218, 157, 54): (GROUP_EYES, 0),
}
# The shader mixes the chosen fur toward white on these steps of the light skin row.
WOLF_PALE_FUR = {
    (222, 224, 220): (GROUP_SKIN_LIGHT, PALE_FUR_STEP),
    (196, 200, 200): (GROUP_SKIN_LIGHT, PALE_FUR_SHADE_STEP),
}
WOLF_BAKED = {
    (70, 52, 60): (GROUP_NONE, 0),
    (36, 40, 49): (GROUP_NONE, 0),
    (214, 170, 168): (GROUP_NONE, 0),
    (48, 51, 60): (GROUP_NONE, 0),
    (239, 236, 218): (GROUP_NONE, 0),
    (245, 240, 222): (GROUP_NONE, 0),
    (30, 26, 28): (GROUP_NONE, 0),
}
WOLF_BODY_ROLES = roles(WOLF_FUR, WOLF_PALE_FUR, WOLF_EYES, WOLF_BAKED)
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


WOLF_MARKINGS = ("DarkCrown", "PaleCheeks")
WOLF_MARKING_NAMES = {"DarkCrown": "Dark Crown", "PaleCheeks": "Pale Cheeks"}
WOLF_MARKED_HAND_FILES = ("", "IndexProximal", "MiddleProximal", "LittleProximal")
WOLF_TAIL_FLAME_PIECES = (("2", "TailMiddle", [5.5, 6, 16]), ("3", "TailTip", [5.5, 6, 10]))
WOLF_GENDER_PIVOTS = {"Male": {"head": [14, 1, 12], "torso": [11, 0, 7]}, "Female": {"head": [14, 0, 10], "torso": [9, 0, 7]}}
WOLF_FOOT_PIVOT = [4.5, 4, 4]
WOLF_HAND_PIVOT = [1, 2, 4.5]
WOLF_TAIL_FLAME_PIVOT = [4.5, 5, 14]
WOLF_TAIL_SHORT_PIVOT = [4.5, 5, 11]
WOLF_HAND_OFFSET = 0.0625
WOLF_FIRST_CLASSIC_ID = 109
WOLF_FIRST_MARKED_ID = 120
WOLF_MARKED_PART_COUNT = 10

# Fur steps: base, shade, dark edge (brows, tail tip), deep core (Dark Crown). Option 0 keeps the drawn colors;
# the gray row and the warm row take their steps from Duel256.
WOLF_DRAWN_FUR = [(142, 153, 164), (120, 130, 143), (92, 100, 114), (52, 61, 80)]
WOLF_DRAWN_MANE = [(72, 84, 104), (52, 61, 80)]
WOLF_FUR_RAMPS = [
    WOLF_DRAWN_FUR, ramp("f5f7fa", "cdd2da", "a6aeba", "626871"), ramp("cdd2da", "a6aeba", "828b98", "48474d"), ramp("828b98", "626871", "434549", "222323"),
    ramp("8690b2", "7a7799", "615f84", "3a4568"), ramp("5b5c69", "48474d", "2d3136", "1d1d21"), ramp("434549", "2d3136", "222323", "1d1d21"), ramp("2d3136", "222323", "1d1d21", "1d1d21"),
    ramp("fff3d6", "eadbc9", "ccc3b1", "9e8c79"), ramp("aea189", "9e8c79", "857565", "625d54"), ramp("e8cb82", "cca96e", "b29062", "7e6144"), ramp("b29062", "997951", "7e6144", "453125"),
    ramp("d58d6b", "ad6e51", "9a624c", "733d3b"), ramp("9a624c", "885041", "733d3b", "583126"), ramp("7e6144", "614a3c", "453125", "31222a"), ramp("5e4646", "4a353c", "31222a", "1d1d21"),
]
WOLF_MANE_RAMPS = [
    WOLF_DRAWN_MANE, ramp("f5f7fa", "cdd2da"), ramp("cdd2da", "a6aeba"), ramp("a6aeba", "828b98"),
    ramp("828b98", "626871"), ramp("5b5c69", "48474d"), ramp("434549", "222323"), ramp("2d3136", "1d1d21"),
    ramp("96b2d9", "8690b2"), ramp("8690b2", "7a7799"), ramp("615f84", "3a4568"), ramp("4a5280", "323558"),
    ramp("366b8a", "25466b"), ramp("2d3d72", "28335d"), ramp("3a4568", "282b4a"), ramp("23324d", "181f2f"),
    ramp("fff3d6", "eadbc9"), ramp("ddbf9a", "c0a588"), ramp("e8cb82", "cca96e"), ramp("cca96e", "b29062"),
    ramp("997951", "7e6144"), ramp("7e6144", "614a3c"), ramp("5e4646", "4a353c"), ramp("31222a", "1d1d21"),
    ramp("d58d6b", "ad6e51"), ramp("ad6e51", "885041"), ramp("bf5a3e", "9c3327"), ramp("e98627", "bf5a3e"),
    ramp("9c3327", "721c03"), ramp("733d3b", "583126"), ramp("975475", "663659"), ramp("7964ba", "584a7f"),
]


def wolf_hand(name, part_id, side, pieces):
    offset = -WOLF_HAND_OFFSET if side == "Left" else WOLF_HAND_OFFSET
    turn = WOLF_LEFT_THUMB_TURN if side == "Left" else mirrored_turn(WOLF_LEFT_THUMB_TURN)

    return {"name": name, "id": part_id, "slot": "Hand" + side, "bone": side + "Hand", "offset": [offset, 0, 0], "pivot": WOLF_HAND_PIVOT,
            "thumbTurn": turn, "roles": WOLF_BODY_ROLES, "pieces": pieces}


def marked_hand_pieces(side, marking):
    """A marked hand takes the palm and the furred proximal phalanges from its own files and every other piece from Classic."""
    pieces = []

    for piece in wolf_hand_pieces("WolfHand" + side, side):
        is_marked = piece["name"][len("WolfHand" + side):] in WOLF_MARKED_HAND_FILES
        pieces.append(dict(piece, name=piece["name"] + marking) if is_marked else piece)

    return pieces


def tail_flame(name, part_id):
    pieces = [{"name": name + number, "bone": bone, "pivot": pivot} for number, bone, pivot in WOLF_TAIL_FLAME_PIECES]

    return {"name": name + "1", "id": part_id, "slot": "Attachment", "bone": "Tail", "pivot": WOLF_TAIL_FLAME_PIVOT,
            "roles": WOLF_BODY_ROLES, "pieces": pieces}


def wolf_body_parts(marking, first_id):
    """Heads, torsos, paws, hands, and tails of one marking; Classic is the empty marking."""
    ids = iter(range(first_id, first_id + WOLF_MARKED_PART_COUNT))
    parts = []

    for gender, pivots in WOLF_GENDER_PIVOTS.items():
        parts.append({"name": "Wolf" + gender + "Head" + marking, "id": next(ids), "slot": "Head", "bone": "Head",
                      "pivot": pivots["head"], "roles": WOLF_BODY_ROLES})

    for gender, pivots in WOLF_GENDER_PIVOTS.items():
        parts.append({"name": "Wolf" + gender + "Torso" + marking, "id": next(ids), "slot": "Torso", "bone": "Hips",
                      "pivot": pivots["torso"], "roles": WOLF_BODY_ROLES})

    for side in ("Left", "Right"):
        parts.append({"name": "WolfFoot" + side + marking, "id": next(ids), "slot": "Foot" + side, "bone": side + "Foot",
                      "pivot": WOLF_FOOT_PIVOT, "roles": WOLF_BODY_ROLES})

    if marking:
        for side in ("Left", "Right"):
            parts.append(wolf_hand("WolfHand" + side + marking, next(ids), side, marked_hand_pieces(side, marking)))

    parts.append(tail_flame("WolfTailFlame" + marking, next(ids)))
    parts.append({"name": "WolfTailShort" + marking, "id": next(ids), "slot": "Attachment", "bone": "Tail",
                  "pivot": WOLF_TAIL_SHORT_PIVOT, "roles": WOLF_BODY_ROLES})

    return parts


def wolf_marking_swaps(gender, marking):
    """Parts a marking puts in place of the Classic ones for this gender; the head comes from the option itself."""
    names = ["Wolf" + gender + "Torso", "WolfFootLeft", "WolfFootRight", "WolfHandLeft", "WolfHandRight", "WolfTailShort"]
    swaps = [[name, name + marking] for name in names]
    swaps.append(["WolfTailFlame1", "WolfTailFlame" + marking + "1"])

    return swaps


def wolf_gender(name):
    return {
        "name": name, "head": "Wolf" + name + "Head", "torso": "Wolf" + name + "Torso",
        "faces": [["Classic", "Wolf" + name + "Head"]] + [[WOLF_MARKING_NAMES[m], "Wolf" + name + "Head" + m] for m in WOLF_MARKINGS],
        "faceSwaps": {WOLF_MARKING_NAMES[m]: wolf_marking_swaps(name, m) for m in WOLF_MARKINGS},
        "featureTitle": "Tail",
        "features": [["Long", "WolfTailFlame1"], ["Short", "WolfTailShort"]],
        "bodyAttachments": [],
    }


def wolf_parts():
    hands = [wolf_hand("WolfHandLeft", 107, "Left", wolf_hand_pieces("WolfHandLeft", "Left")),
             wolf_hand("WolfHandRight", 108, "Right", wolf_hand_pieces("WolfHandRight", "Right"))]
    classic = wolf_body_parts("", WOLF_FIRST_CLASSIC_ID)
    manes = [
        {"name": "WolfManeCrest", "id": 117, "slot": "Attachment", "bone": "Head", "pivot": [7, -4, 14], "roles": WOLF_MANE},
        {"name": "WolfManeSideSweep", "id": 118, "slot": "Attachment", "bone": "Head", "pivot": [6, -13, 9], "roles": WOLF_MANE},
        {"name": "WolfManeTousled", "id": 119, "slot": "Attachment", "bone": "Head", "pivot": [4, -17, 11], "roles": WOLF_MANE},
    ]
    marked = []

    for index, marking in enumerate(WOLF_MARKINGS):
        marked += wolf_body_parts(marking, WOLF_FIRST_MARKED_ID + index * WOLF_MARKED_PART_COUNT)

    return hands + classic + manes + marked


WOLF_OLD_PARTS = [
    ["WolfMaleClassicCalm", 53], ["WolfMaleClassicStern", 54], ["WolfMaleDarkCrownCalm", 55], ["WolfMaleDarkCrownStern", 56],
    ["WolfMalePaleCheeksCalm", 57], ["WolfMalePaleCheeksStern", 58], ["WolfFemaleClassicCalm", 59], ["WolfFemaleClassicStern", 60],
    ["WolfFemaleDarkCrownCalm", 61], ["WolfFemaleDarkCrownStern", 62], ["WolfFemalePaleCheeksCalm", 63], ["WolfFemalePaleCheeksStern", 64],
    ["WolfManeCrest", 65], ["WolfManeSideSweep", 66], ["WolfManeTousled", 67], ["WolfTailShort", 68], ["WolfTailBushy", 69],
]

WOLF = {
    "race": {
        "id": 3,
        "name": "WolfBeastfolk",
        "displayName": "Beastfolk",
        "asset": "Assets/_Project/Settings/Characters/Races/WolfBeastfolk.asset",
        "hasClothing": False,
        "hasHair": True,
        "hairstyleTitle": "Mane",
        "faceTitle": "Markings",
        "hands": ["WolfHandLeft", "WolfHandRight"],
        "feet": ["WolfFootLeft", "WolfFootRight"],
        "hairstyles": [["Smooth", ""], ["Crest", "WolfManeCrest"], ["Side Sweep", "WolfManeSideSweep"], ["Tousled", "WolfManeTousled"]],
        "genders": [wolf_gender("Male"), wolf_gender("Female")],
    },
    "folder": "Beastfolk",
    "removed": WOLF_OLD_PARTS,
    "parts": wolf_parts(),
    "palettes": {
        "skin": WOLF_FUR_RAMPS,
        "hair": WOLF_MANE_RAMPS,
        "eyes": EYE_RAMPS,
        "clothing": CLOTHING_RAMPS,
    },
}

LIZARD_SCALES = {
    (73, 137, 96): (GROUP_SKIN, 0),
    (65, 116, 85): (GROUP_SKIN, 1),
    (50, 92, 64): (GROUP_SKIN, 2),
}
# The light band along the belly and the frill and fin membranes are derived from the chosen scales.
LIZARD_LIGHT_SCALES = {
    (113, 149, 125): (GROUP_SKIN_LIGHT, 0),
    (145, 218, 161): (GROUP_SKIN_LIGHT, 0),
}
LIZARD_EYES = {
    (255, 188, 78): (GROUP_EYES, 0),
}
# The pale belly, throat, palms, and soles stay cream for every scale color.
LIZARD_PALE = {
    (254, 223, 177): (GROUP_NONE, 0),
}
LIZARD_FACE_BAKED = {
    (49, 34, 42): (GROUP_NONE, 0),
    (45, 49, 54): (GROUP_NONE, 0),
    (255, 243, 214): (GROUP_NONE, 0),
}
LIZARD_DARK_TIPS = {
    (45, 49, 54): (GROUP_NONE, 0),
}
LIZARD_GOLD = {
    (232, 203, 130): (GROUP_NONE, 0),
}
# Red dyed fiber follows the clothing color; the beige fiber sash, gold, and jade keep their colors.
LIZARD_DYED_FIBER = {
    (148, 54, 58): (GROUP_CLOTHING, 0),
    (102, 43, 41): (GROUP_CLOTHING, 1),
}
LIZARD_GEAR_BAKED = {
    (153, 121, 81): (GROUP_NONE, 0),
    (178, 144, 98): (GROUP_NONE, 0),
    (207, 175, 142): (GROUP_NONE, 0),
    (0, 81, 98): (GROUP_NONE, 0),
    (0, 130, 121): (GROUP_NONE, 0),
    (0, 160, 135): (GROUP_NONE, 0),
}
LIZARD_HEAD_ROLES = roles(LIZARD_SCALES, LIZARD_LIGHT_SCALES, LIZARD_EYES, LIZARD_PALE, LIZARD_FACE_BAKED)
LIZARD_TORSO_ROLES = roles(LIZARD_SCALES, LIZARD_LIGHT_SCALES, LIZARD_PALE, LIZARD_DYED_FIBER, LIZARD_GOLD, LIZARD_GEAR_BAKED)
LIZARD_LIMB_ROLES = roles(LIZARD_SCALES, LIZARD_LIGHT_SCALES, LIZARD_PALE, LIZARD_DARK_TIPS)
LIZARD_EXTRA_ROLES = roles(LIZARD_SCALES, LIZARD_LIGHT_SCALES, LIZARD_DARK_TIPS, LIZARD_GOLD)
LIZARD_GENDER_PIVOTS = {
    "Male": {"head": [10, 0, 10], "torso": [12, 0, 9], "horns": [12, -10, 16], "frill": [14, -3, 19], "twoFins": [15, -2, 15], "tallFins": [15, -1, 16]},
    "Female": {"head": [10, 0, 10], "torso": [9, 0, 7], "horns": [12, -10, 16], "frill": [13, -3, 18], "twoFins": [15, -3, 15], "tallFins": [15, -2, 16]},
}
LIZARD_EXTRAS = (("Horns", "Horns", "horns"), ("Frill", "Frill", "frill"), ("Two fins", "TwoFins", "twoFins"), ("Tall fins", "TallFins", "tallFins"))
LIZARD_FOOT_PIVOT = [5.5, 4, 2.5]
LIZARD_HAND_PIVOT = [1, 2, 3.5]
LIZARD_HAND_OFFSET = 0.0625
LIZARD_TAIL_PIVOT = [4.5, 5, 13]
LIZARD_TAIL_PIECES = (("2", "TailMiddle", [3.5, 4, 12]), ("3", "TailTip", [2.5, 2, 11]))
# Parts that keep their names keep their IDs; renamed and new parts take fresh IDs from here.
LIZARD_KEPT_IDS = {
    "LizardMaleHorns": 84, "LizardFemaleHorns": 85, "LizardMaleFrill": 86, "LizardFemaleFrill": 87,
    "LizardMaleTorso": 90, "LizardFemaleTorso": 91, "LizardHandLeft": 95, "LizardHandRight": 96,
}
LIZARD_NEW_IDS = {
    "LizardMaleHead": 140, "LizardFemaleHead": 141, "LizardMaleTwoFins": 142, "LizardFemaleTwoFins": 143,
    "LizardMaleTallFins": 144, "LizardFemaleTallFins": 145, "LizardFootLeft": 146, "LizardFootRight": 147, "LizardTail1": 148,
}
# The earlier generated lizardfolk parts and the shared cube hands and boots no race uses any more.
LIZARD_OLD_PARTS = [
    ["LizardMaleHeadNeutral", 80], ["LizardMaleHeadOpen", 81], ["LizardFemaleHeadNeutral", 82], ["LizardFemaleHeadOpen", 83],
    ["LizardMaleWebbedCrest", 88], ["LizardFemaleWebbedCrest", 89], ["LizardTailBase", 92], ["LizardTailMiddle", 93], ["LizardTailTip", 94],
    ["HandLeft", 3], ["HandRight", 4], ["FootLeft", 5], ["FootRight", 6],
]

# Scale palette: the earlier 32 lizardfolk scale colors as ramp bases, the accepted base first in place of the old moss base.
# Shades keep the accepted base-to-shade ratios per channel, so option 0 gives the drawn scales exactly.
LIZARD_DRAWN_SCALES = [(73, 137, 96), (65, 116, 85), (50, 92, 64)]
LIZARD_SCALE_BASES = [
    (73, 137, 96), (152, 179, 136), (81, 105, 67),
    (168, 171, 122), (147, 151, 83), (96, 98, 54),
    (199, 179, 142), (190, 162, 111), (124, 105, 72),
    (121, 173, 161), (82, 154, 137), (53, 100, 89),
    (143, 162, 178), (112, 139, 161), (73, 90, 105),
    (187, 142, 128), (174, 111, 91), (113, 72, 59),
    (170, 138, 194), (150, 105, 183), (98, 68, 119),
    (194, 117, 113), (184, 76, 71), (120, 49, 46),
    (232, 234, 226), (153, 163, 166),
    (218, 200, 116), (216, 191, 75), (140, 124, 49),
    (110, 136, 199), (66, 103, 190), (43, 67, 124),
]


def scale_ramp(base):
    drawn_base = LIZARD_DRAWN_SCALES[0]
    shades = [
        tuple((base[channel] * shade[channel] + drawn_base[channel] // 2) // drawn_base[channel] for channel in range(3))
        for shade in LIZARD_DRAWN_SCALES[1:]
    ]

    return [base] + shades


LIZARD_SCALE_RAMPS = [scale_ramp(base) for base in LIZARD_SCALE_BASES]
# A temporary dyed fiber palette: option 0 keeps the drawn red band and its darker edge.
LIZARD_FIBER_RAMPS = [
    ramp("94363a", "662b29"), ramp("b63c35", "82211d"), ramp("bf5a3e", "9c3327"), ramp("e98627", "bf5a3e"),
    ramp("ba882e", "854f12"), ramp("008279", "005162"), ramp("3d5083", "28335d"), ramp("975475", "663659"),
]
LIZARD_HAIR_RAMPS = [ramp("ffffff")]


def lizard_part(name, slot, bone, pivot, part_roles):
    part_id = LIZARD_KEPT_IDS.get(name) or LIZARD_NEW_IDS[name]

    return {"name": name, "id": part_id, "slot": slot, "bone": bone, "pivot": pivot, "roles": part_roles}


def lizard_hand(side):
    name = "LizardHand" + side
    offset = -LIZARD_HAND_OFFSET if side == "Left" else LIZARD_HAND_OFFSET
    hand = lizard_part(name, "Hand" + side, side + "Hand", LIZARD_HAND_PIVOT, LIZARD_LIMB_ROLES)
    hand.update({"offset": [offset, 0, 0], "pieces": hand_pieces(name, side)})

    return hand


def lizard_tail():
    tail = lizard_part("LizardTail1", "Attachment", "Tail", LIZARD_TAIL_PIVOT, LIZARD_LIMB_ROLES)
    tail["pieces"] = [{"name": "LizardTail" + number, "bone": bone, "pivot": pivot} for number, bone, pivot in LIZARD_TAIL_PIECES]

    return tail


def lizard_parts():
    parts = []

    for gender, pivots in LIZARD_GENDER_PIVOTS.items():
        parts.append(lizard_part("Lizard" + gender + "Head", "Head", "Head", pivots["head"], LIZARD_HEAD_ROLES))
        parts.append(lizard_part("Lizard" + gender + "Torso", "Torso", "Hips", pivots["torso"], LIZARD_TORSO_ROLES))

        for option, file_name, pivot_key in LIZARD_EXTRAS:
            parts.append(lizard_part("Lizard" + gender + file_name, "Attachment", "Head", pivots[pivot_key], LIZARD_EXTRA_ROLES))

    for side in ("Left", "Right"):
        parts.append(lizard_hand(side))
        parts.append(lizard_part("LizardFoot" + side, "Foot" + side, side + "Foot", LIZARD_FOOT_PIVOT, LIZARD_LIMB_ROLES))

    parts.append(lizard_tail())

    return parts


def lizard_gender(name):
    return {
        "name": name, "head": "Lizard" + name + "Head", "torso": "Lizard" + name + "Torso",
        "faces": [],
        "featureTitle": "Extra",
        "features": [[option, "Lizard" + name + file_name] for option, file_name, pivot_key in LIZARD_EXTRAS],
        "bodyAttachments": ["LizardTail1"],
    }


LIZARDFOLK = {
    "race": {
        "id": 4,
        "name": "Lizardfolk",
        "displayName": "Lizardfolk",
        "asset": "Assets/_Project/Settings/Characters/Races/Lizardfolk.asset",
        "hasClothing": True,
        "hasHair": False,
        "hairstyleTitle": "Hairstyle",
        "faceTitle": "Face",
        "hands": ["LizardHandLeft", "LizardHandRight"],
        "feet": ["LizardFootLeft", "LizardFootRight"],
        "hairstyles": [],
        "genders": [lizard_gender("Male"), lizard_gender("Female")],
    },
    "folder": "Lizardfolk",
    "removed": LIZARD_OLD_PARTS,
    "parts": lizard_parts(),
    "palettes": {
        "skin": LIZARD_SCALE_RAMPS,
        "hair": LIZARD_HAIR_RAMPS,
        "eyes": EYE_RAMPS,
        "clothing": LIZARD_FIBER_RAMPS,
    },
}

RACES = {"human": HUMAN, "orc": ORC, "beastfolk": WOLF, "lizardfolk": LIZARDFOLK}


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


def swaps_of(gender, option):
    return [{"from": source, "to": target} for source, target in gender.get("faceSwaps", {}).get(option, [])]


def build(race):
    folder = os.path.join(PARTS_ROOT, race["folder"])
    os.makedirs(folder, exist_ok=True)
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

    written = {part["name"] for part in race["parts"]} | {piece["name"] for part in race["parts"] for piece in part.get("pieces", [])}

    for name, part_id in race["removed"]:
        if name in written:
            continue

        for path in (os.path.join(folder, name + ".vox"), os.path.join(folder, name + ".vox.meta")):
            if os.path.isfile(path):
                os.remove(path)

    manifest = dict(race["race"])
    manifest["genders"] = [
        {
            "name": gender["name"], "head": gender["head"], "torso": gender["torso"],
            "faces": [{"name": n, "part": p, "swaps": swaps_of(gender, n)} for n, p in gender["faces"]],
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
