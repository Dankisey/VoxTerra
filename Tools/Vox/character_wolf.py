"""Wolf beastfolk: common skull, six faces per gender, three manes, and two tails."""

import os

import character_human as human
from character_voxels import *

FOLDER = os.path.join(PARTS_DIR, "Wolf")
HEAD_PIVOT_HALF = (10.0, 0.0, 13.0)
FUR = (142, 153, 164)
PALE_FUR = (192, 199, 201)
INNER_FUR = (107, 116, 131)
NOSE = (36, 40, 49)
LIP = (83, 88, 96)
EYE = (218, 157, 54)
EYE_LID = (48, 51, 60)
EYE_WHITE_WOLF = (239, 236, 218)
MANE = (85, 101, 120)
MANE_LIGHT = (104, 119, 137)
MANE_SHADOW = (67, 81, 99)
CAP = (98, 111, 124)
CAP_EDGE = (122, 135, 146)
CHEEK_LIGHT = (210, 214, 209)
CHEEK_EDGE = (177, 187, 190)
SKIN_GRAYS = {FUR: 196, PALE_FUR: 255, INNER_FUR: 155, CAP: 145, CAP_EDGE: 177,
              CHEEK_LIGHT: 255, CHEEK_EDGE: 226}
HAIR_GRAYS = {MANE: 180, MANE_LIGHT: 220, MANE_SHADOW: 145}

SKIN_COLORS = [(185,199,213),(217,225,232),(255,253,242),(91,100,113),
               (53,63,76),(184,169,151),(154,125,102),(183,133,94),
               (211,179,123),(232,209,171),(248,231,200),(197,190,180),
               (157,178,194),(122,144,163),(139,145,151),(68,72,80)]
HAIR_COLORS = [(120,143,170),(220,227,233),(249,244,227),(86,95,108),
               (48,58,73),(173,157,140),(131,101,80),(177,115,77),
               (204,167,105),(222,196,149),(241,220,182),(187,179,165),
               (145,166,184),(104,125,149),(130,135,141),(57,62,71)]
EYE_COLORS = [(218,157,54),(221,132,39),(228,181,85),(126,84,47),
              (146,125,67),(126,137,67),(100,151,83),(151,180,135),
              (69,151,148),(167,211,222),(83,149,205),(118,152,174),
              (183,192,195),(176,104,58),(92,65,46),(237,211,142)]


def box(cells, xs, ys, zs, color):
    for x in xs:
        for y in ys:
            for z in zs:
                cells[x, y, z] = color


def skull():
    cells = {}
    for z in range(18):
        left = 4 if z < 4 else 3 if z >= 16 else 2
        for x in range(left, 20 - left):
            for y in range(20):
                corner = z < 16 and x in (left, 19 - left) and y in (0, 19)
                if not corner:
                    cells[x, y, z] = FUR
    return cells


def ears(cells):
    for side in (-1, 1):
        reflect = lambda x: x if side == -1 else 19 - x
        for left, right, bottom, top, back, front in ((1,9,14,18,6,12),(1,7,18,22,7,11),(2,4,22,24,8,10)):
            for x in range(left, right):
                box(cells, [reflect(x)], range(back, front), range(bottom, top), FUR)
        for x in range(2, 8):
            box(cells, [reflect(x)], [12], range(16, 18), INNER_FUR)
        for x in range(2, 6):
            box(cells, [reflect(x)], [11], range(18, 21), INNER_FUR)


def cheek_fur(cells):
    for side in (-1, 1):
        for left, right, back, front, bottom, top in ((0,4,0,13,8,14),(1,5,4,15,3,9)):
            for x in range(left, right):
                box(cells, [x if side == -1 else 19 - x], range(back, front), range(bottom, top), FUR)


def muzzle(cells):
    box(cells, range(5,15), range(18,20), range(6,12), PALE_FUR)
    box(cells, range(8,12), range(19,21), range(12,14), FUR)
    box(cells, range(4,16), [20], range(4,10), PALE_FUR)
    for back, front, half, top in ((21,22,6,10),(22,24,5,10),(24,27,4,9),(27,31,3,8)):
        box(cells, range(10-half,10+half), range(back,front), range(4,top), PALE_FUR)
    for back, front, half, bottom in ((20,22,5,1),(22,24,4,1),(24,27,3,1),(27,31,2,2)):
        box(cells, range(10-half,10+half), range(back,front), range(bottom,4), PALE_FUR)
        for x in (10-half, 9+half):
            box(cells, [x], range(back,front), [3], LIP)
    box(cells, range(8,12), [30], [3], LIP)
    box(cells, range(8,12), range(30,32), range(6,9), NOSE)
    box(cells, range(8,12), [21], range(10,12), FUR)


def head():
    cells = skull()
    cheek_fur(cells)
    ears(cells)
    muzzle(cells)
    for x in list(range(4,8)) + list(range(12,16)):
        box(cells, [x], [20], range(10,16), FUR)
    for x, y, z in list(cells):
        rear = 6 if z < 2 or z >= 16 else 4 if z < 4 or z >= 14 else 2
        front_cut = (16 <= z < 18 and y >= 17) or (14 <= z < 16 and y >= 19)
        if y < rear or front_cut:
            del cells[x,y,z]
    return cells


def face(pattern, stern=False, female=False):
    cells = head()
    for p, color in list(cells.items()):
        x,y,z = p
        if color not in (FUR, PALE_FUR):
            continue
        distance = abs(2*x-19)
        if pattern == 'DarkCrown' and color == FUR:
            edge = 4+2*(min(distance,15)//4) if y < 10 else 10+2*(distance//6) if y < 14 else 14 if 4 <= x < 16 else 16
            bridge = 8 <= x < 12 and y >= 18 and 10 <= z < 14
            if z >= edge+2 or bridge:
                cells[p] = CAP
            elif z >= edge:
                cells[p] = CAP_EDGE
        elif pattern == 'PaleCheeks':
            if color == PALE_FUR:
                cells[p] = CHEEK_LIGHT
            elif y >= 10:
                edge = 8 if 6 <= x < 14 else 10 if 4 <= x < 16 else 12
                inner = x in (6,7,12,13) and y >= 18 and z < 12
                cells[p] = CHEEK_LIGHT if z < edge or inner else CHEEK_EDGE if z < edge+2 else CAP_EDGE if z >= 12 else color
    for x in range(4,8):
        top = 12 if stern and x >= 6 else 13
        for z in range(10,top+1):
            color = EYE_LID if z == top else EYE if x in (5,6) else EYE_WHITE_WOLF
            cells[x,20,z] = color
            cells[19-x,20,z] = color
    if female:
        for x in (3,16):
            box(cells, [x], [20], (12,13), EYE_LID)
    return cells


def mane(style):
    cells = {}
    shape = face('Classic')
    def draw(bounds):
        x0,x1,y0,y1,z0,z1 = bounds
        for x in range(x0,x1):
            for y in range(y0,y1):
                for z in range(z0,z1):
                    if (x,y,z) not in shape:
                        cells[x,y,z] = MANE_LIGHT if z >= z1-2 else MANE_SHADOW if z < z0+2 else MANE
    if style == 'Crest':
        for bounds in ((6,14,4,14,16,20),(7,13,4,12,20,22),(8,12,2,10,22,24),(9,11,2,6,24,26),(8,12,12,16,16,20)):
            draw(bounds)
        cells = {p:c for p,c in cells.items() if p[1] >= (10 if p[2] >= 24 else 8 if p[2] >= 20 else 6)}
    else:
        blocks = {}
        def coarse(bounds):
            x0,x1,y0,y1,z0,z1 = bounds
            for x in range(x0,x1,2):
                for y in range(y0,y1,2):
                    for z in range(z0,z1,2):
                        blocks[x,y,z] = MANE
        if style == 'SideSweep':
            for bounds in ((4,14,4,10,18,22),(6,14,6,12,20,24),(4,14,10,16,18,20),(12,16,12,16,18,20),(4,12,14,18,16,18)):
                coarse(bounds)
            blocks = {p:c for p,c in blocks.items() if not ((p[0] == 12 and p[2] == 22) or (p[0] == 4 and p[2] in (16,20)))}
            for p in ((12,16,16),(6,18,14),(8,18,14)):
                blocks[p] = MANE
        elif style == 'Tousled':
            for bounds in ((6,14,8,14,18,20),(6,10,8,12,20,22),(10,14,10,14,20,22),(8,10,8,10,22,24),(4,8,12,16,16,20),(12,16,12,16,16,18),(4,6,14,18,14,16),(14,16,12,16,14,16)):
                coarse(bounds)
        for (x,y,z), color in blocks.items():
            box(cells, range(x,x+2), range(y,y+2), range(z,z+2), color)
    return cells


def tail(bushy):
    radii = (0,1,2,2,2,2,1,0) if bushy else (0,1,1,1,1,0)
    cells = {}
    for along, radius in enumerate(radii):
        drop = along//2
        for x in range(-radius,radius+1):
            for dz in range(-radius,radius+1):
                if radius == 2 and abs(x) == radius and abs(dz) == radius:
                    continue
                color = gray(155) if dz > 0 else gray(255) if dz < 0 else gray(196)
                if along >= len(radii)-2:
                    color = gray(105) if along == len(radii)-1 else gray(145)
                cells[x,-along,-drop+dz] = color
    end = 1-len(radii)
    bottom = -((len(radii)-1)//2)
    for x, z in ((0,bottom+1),(0,bottom-1),(0,bottom-2),(-1,bottom),(1,bottom),(-1,bottom-1),(1,bottom-1)):
        cells[x,end,z] = gray(105)
    return cells


def normalized_part(name, cells, detail, pivot, groups):
    shift = tuple(-min(p[a] for p in cells) for a in range(3))
    moved = {tuple(p[a]+shift[a] for a in range(3)):c for p,c in cells.items()}
    moved_pivot = (pivot[0]+shift[0],pivot[1]+shift[2],pivot[2]+shift[1])
    return Part(name, moved, PIVOT_CUSTOM, detail, moved_pivot, groups)


def grouped_face(cells):
    result = {}
    groups = {gray(v):GROUP_SKIN for v in SKIN_GRAYS.values()}
    eye_gray = gray(254)
    groups[eye_gray] = GROUP_EYES
    for p,color in cells.items():
        result[p] = gray(SKIN_GRAYS[color]) if color in SKIN_GRAYS else eye_gray if color == EYE else color
    return result, groups


def parts():
    result = []
    for female, gender in ((False,'Male'),(True,'Female')):
        for pattern in ('Classic','DarkCrown','PaleCheeks'):
            for stern, expression in ((False,'Calm'),(True,'Stern')):
                cells, groups = grouped_face(face(pattern,stern,female))
                result.append(normalized_part(gender+pattern+expression,cells,DETAIL_DOUBLE,HEAD_PIVOT_HALF,groups))
    for style in ('Crest','SideSweep','Tousled'):
        cells = {p:gray(HAIR_GRAYS[c]) for p,c in mane(style).items()}
        result.append(normalized_part('Mane'+style,cells,DETAIL_DOUBLE,HEAD_PIVOT_HALF,all_in(GROUP_HAIR,cells)))
    for bushy, name in ((False,'TailShort'),(True,'TailBushy')):
        cells = tail(bushy)
        result.append(normalized_part(name,cells,DETAIL_BASE,(0.5,0.5,0.5),all_in(GROUP_SKIN,cells)))
    for name in ('HandLeft','HandRight'):
        cells = {p:gray(round(c[0]*196/255)) for p,c in hand().items()}
        result.append(Part(name,cells,PIVOT_CENTER,groups=all_in(GROUP_SKIN,cells)))
    return result


if __name__ == '__main__':
    write_parts(FOLDER, parts())
