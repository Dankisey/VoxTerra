"""Lizardfolk heads, separate head ornaments, starting clothes, and a three-part tail."""

import json
from pathlib import Path

import character_human
from character_voxels import (
    PARTS_DIR, PIVOT_CENTER, PIVOT_CUSTOM, DETAIL_BASE,
    GROUP_NONE, GROUP_SKIN, GROUP_EYES, GROUP_CLOTHING,
    GROUP_SKIN_LIGHT, GROUP_SKIN_DARK, GROUP_SKIN_HORN,
    Part, gray, hand, write_parts,
)

FOLDER = str(Path(PARTS_DIR) / 'Lizard')
DATA_PATH = Path(__file__).with_name('lizard_parts.json')

SKIN_COLORS = (
    (152,179,136), (125,162,103), (81,105,67),
    (168,171,122), (147,151,83), (96,98,54),
    (199,179,142), (190,162,111), (124,105,72),
    (121,173,161), (82,154,137), (53,100,89),
    (143,162,178), (112,139,161), (73,90,105),
    (187,142,128), (174,111,91), (113,72,59),
    (170,138,194), (150,105,183), (98,68,119),
    (194,117,113), (184,76,71), (120,49,46),
    (232,234,226), (153,163,166),
    (218,200,116), (216,191,75), (140,124,49),
    (110,136,199), (66,103,190), (43,67,124),
)
EYE_COLORS = ((224,173,65), (232,123,48), (171,214,83), (100,201,224), (211,87,75), (173,125,221))

SKIN = (125,162,103)
PALE = (161,180,123)
RIDGE = (105,139,85)
PUPIL = (35,43,29)
EYE = (224,173,65)
HORN_COLORS = ((66,86,57), (55,79,48), (75,105,60))

PART_NAMES = (
    'MaleHeadNeutral', 'MaleHeadOpen', 'FemaleHeadNeutral', 'FemaleHeadOpen',
    'MaleHorns', 'FemaleHorns', 'MaleFrill', 'FemaleFrill',
    'MaleWebbedCrest', 'FemaleWebbedCrest', 'MaleTorso', 'FemaleTorso',
    'TailBase', 'TailMiddle', 'TailTip', 'HandLeft', 'HandRight',
)


def authored_models():
    data = json.loads(DATA_PATH.read_text(encoding='utf-8'))
    palette = [tuple(color) for color in data['palette']]
    models = {}
    for name, model in data['models'].items():
        cells = {}
        for y,z,start,end,color in model['rows']:
            for x in range(start,end+1):
                cells[x,y,z] = palette[color]
        models[name] = (cells, tuple(model['pivot']), model['detail'])
    return models


def color_group(color):
    if color == SKIN:
        return gray(255), GROUP_SKIN
    if color == PALE:
        return gray(254), GROUP_SKIN_LIGHT
    if color == RIDGE:
        return gray(253), GROUP_SKIN_DARK
    if color in HORN_COLORS:
        return gray(252), GROUP_SKIN_HORN
    if color == (67,87,55):
        return gray(202), GROUP_SKIN_HORN
    if color == EYE:
        return gray(251), GROUP_EYES
    if color == (143,165,91):
        return gray(248), GROUP_SKIN
    if color == (111,139,78):
        return gray(210), GROUP_SKIN
    if color == (82,105,70):
        return gray(195), GROUP_SKIN_DARK
    if color == (109,139,91):
        return gray(253), GROUP_SKIN_DARK
    if color == (151,158,113):
        return gray(215), GROUP_SKIN_LIGHT
    return color, GROUP_NONE


def grouped(cells):
    result = {}
    groups = {}
    for position,color in cells.items():
        drawn,group = color_group(color)
        if drawn in groups and groups[drawn] != group:
            raise ValueError('Color is used by two palette groups')
        groups[drawn] = group
        result[position] = drawn
    return result,groups


def torso_part(name):
    female = name.startswith('Female')
    cells = character_human.female_torso() if female else character_human.male_torso()
    shared = character_human.torso_part(name,cells)
    center_x,_,center_y = shared.pivot
    back = min(y for x,y,z in cells)
    groups = {}
    result = {}
    for (x,y,z),color in cells.items():
        neck = y >= center_y+1 and ((z == 11 and abs(x+0.5-center_x)<=2.5) or (z == 10 and abs(x+0.5-center_x)<=1.5))
        tail = y == back and z <= 2 and abs(x+0.5-center_x)<=1.5
        if neck or tail:
            drawn,group = gray(254),GROUP_SKIN
        elif color == character_human.BELT:
            drawn,group = (62,52,45),GROUP_NONE
        elif color == character_human.BUCKLE:
            drawn,group = (193,181,139),GROUP_NONE
        else:
            drawn,group = color,GROUP_CLOTHING
        result[x,y,z] = drawn
        groups[drawn] = group
    return Part(name,result,PIVOT_CUSTOM,DETAIL_BASE,shared.pivot,groups)


def parts():
    models = authored_models()
    result = []
    for name in PART_NAMES:
        if name.endswith('Torso'):
            result.append(torso_part(name))
        elif name.startswith('Hand'):
            cells = {position:gray(255) for position in hand()}
            result.append(Part(name,cells,PIVOT_CENTER,groups={gray(255):GROUP_SKIN}))
        else:
            cells,pivot,detail = models[name]
            cells,groups = grouped(cells)
            result.append(Part(name,cells,PIVOT_CUSTOM,detail,pivot,groups))
    return result


def importer_settings():
    return [dict(name=part.name,pivot_mode=part.pivot_mode,detail=part.detail,pivot=part.pivot)
            for part in parts()]


def write_vox_parts():
    write_parts(FOLDER,parts(),write_metadata=False)
    write_manifest()


def write_manifest():
    specs = []
    for part in parts():
        pivot = part.pivot or (0,0,0)
        specs.append(dict(name=part.name,detail=part.detail,pivotMode=part.pivot_mode,
                          pivotX=pivot[0],pivotY=pivot[1],pivotZ=pivot[2]))
    colors = lambda values: [dict(r=r,g=g,b=b) for r,g,b in values]
    manifest = dict(parts=specs,skinColors=colors(SKIN_COLORS),eyeColors=colors(EYE_COLORS))
    Path(FOLDER).mkdir(parents=True,exist_ok=True)
    (Path(FOLDER)/'LizardParts.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')


if __name__ == '__main__':
    write_vox_parts()
