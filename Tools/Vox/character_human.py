"""Human parts: heads, eyes, and torsos per gender, hairstyles, beards, and blush. Drawn in grays for color groups."""

import os

from character_voxels import *

FOLDER = os.path.join(PARTS_DIR, "Human")


JAW_STEPS = 2
FACE_Y = SKULL_Y[-1] * 2 + 1
NOSE_ROWS = {6: (11, 12), 7: (10, 11, 12, 13), 8: (11, 12)}
MOUTH_CELLS = [(x, 3) for x in range(10, 14)]
MALE_BROWS = [(x, 14) for x in list(range(5, 9)) + list(range(15, 19))]
FEMALE_BROWS = [(x, 14) for x in list(range(5, 8)) + list(range(16, 19))] + [(4, 13), (19, 13)]
BLUSH_CELLS = [(x, z) for x in (5, 6, 17, 18) for z in (6, 7)]
MALE_SHOULDER_LAYERS = range(TORSO_HEIGHT - 4, TORSO_HEIGHT - 1)
BUST_ROWS = {7: (1, 7), 8: (1, 7), 9: (2, 6)}
HIP_LAYERS = range(0, TORSO_BELT)
HIP_COLUMNS = range(2, 7)


def skull():
    """The head in body voxels: one skin tone, a flat face, jaw corners cut in steps, ears on the sides."""
    voxels = {}

    for x in SKULL_X:
        for y in SKULL_Y:
            for z in SKULL_Z:
                cut = JAW_STEPS - z
                is_jaw_corner = cut > 0 and (x < SKULL_X[0] + cut or x > SKULL_X[-1] - cut)

                if is_skull(x, y, z, jaw_layers=0) and is_jaw_corner is False:
                    voxels[(x, y, z)] = LIGHT

    for ear_x in (0, 11):
        for y in (4, 5):
            for z in (3, 4, 5):
                voxels[(ear_x, y, z)] = LIGHT

    return voxels


def doubled(voxels):
    return {(x * 2 + dx, y * 2 + dy, z * 2 + dz): color
            for (x, y, z), color in voxels.items() for dx in (0, 1) for dy in (0, 1) for dz in (0, 1)}


def head(brows):
    """The shared head at half voxels: a round nose two voxels out, a short mouth, and the gender's brows."""
    voxels = doubled(skull())

    for z, columns in NOSE_ROWS.items():
        for x in columns:
            voxels[(x, FACE_Y + 1, z)] = LIGHT
            voxels[(x, FACE_Y + 2, z)] = LIGHT

    for x, z in MOUTH_CELLS:
        voxels[(x, FACE_Y, z)] = MOUTH

    for x, z in brows:
        voxels[(x, FACE_Y, z)] = BROW

    return voxels


def blush():
    """Cheek blush on the face surface, under the outer eye corners."""
    voxels = {(x, FACE_Y, z): BLUSH for x, z in BLUSH_CELLS}

    return half_voxel_attachment(voxels)


def half_voxel_attachment(voxels):
    shift = tuple(-min(cell[axis] for cell in voxels) for axis in range(3))
    shifted = {(x + shift[0], y + shift[1], z + shift[2]): color for (x, y, z), color in voxels.items()}
    pivot = (HEAD_PIVOT_IN_FILE[0] * 2 + shift[0], HEAD_PIVOT_IN_FILE[2] * 2 + shift[2], HEAD_PIVOT_IN_FILE[1] * 2 + shift[1])

    return shifted, pivot


def calm_face():
    voxels = {}

    def put(x, z, color):
        voxels[(x, 0, z)] = color

    for left_x, right_x in ((4, 15), (5, 14)):
        for z in (9, 10, 11):
            put(left_x, z, IRIS)
            put(right_x, z, IRIS)

    for left_x, right_x in ((3, 16), (4, 15), (5, 14)):
        put(left_x, 12, LID)
        put(right_x, 12, LID)

    put(4, 11, EYE_WHITE)
    put(14, 11, EYE_WHITE)

    return voxels


def is_above_short_hairline(x, y, z):
    """Hair grows above the forehead and ears, and lower at the back of the head."""
    is_front = y >= SKULL_Y[-1]
    is_face_side_lock = x <= SKULL_X[0] or x >= SKULL_X[-1]

    if is_front:
        return z >= (5 if is_face_side_lock else 9)

    if y <= 1:
        return z >= (3 if x % 3 == 1 else 2)

    return z >= 6


def short_hair_reach(x, y, z):
    """Hair reach from the skull: close at the neck, fuller toward the crown, domed on top."""
    if z >= SKULL_Z[-1]:
        crown = 1.0 - ((x - 5.5) / 6.5) ** 2 - ((y - 4.0) / 6.5) ** 2
        return 1.7 + 1.3 * max(crown, 0.0)

    return 1.0 + 0.2 * max(z - 6, 0)


def short_hair():
    voxels = hair_cap(with_fringe=True)

    for x, y in ((4, 7), (7, 5), (5, 2)):
        column_top = max(z for (cx, cy, z) in voxels if cx == x and cy == y)
        voxels[(x, y, column_top + 1)] = HAIR_TOP
        voxels[(x, y - 1, column_top + 1)] = HAIR_TOP

    shaded = {}

    for (x, y, z), color in voxels.items():
        is_hem = (x, y, z - 1) not in voxels and is_above_short_hairline(x, y, z - 1) is False
        is_fringe_tip = y == 10 and (x, y, z - 1) not in voxels
        is_strand = (x % 3 == 0 and y <= 1) or (y % 3 == 0 and (x <= 0 or x >= 11))

        if is_hem or is_fringe_tip or (is_strand and z <= 9):
            shade = HAIR_DARK
        elif color == HAIR_TOP or z >= 11:
            shade = HAIR_TOP
        else:
            shade = HAIR

        shaded[(x, y, z)] = shade

    return head_attachment(shaded)


def torso(width_at):
    """A clothed torso: each layer spans the columns width_at(z) gives, with cut vertical edges, a belt, and a collar."""
    voxels = {}

    for z in range(TORSO_HEIGHT):
        left, right = width_at(z)

        for x in range(left, right + 1):
            for y in range(TORSO_DEPTH):
                is_vertical_edge = x in (left, right) and y in (0, TORSO_DEPTH - 1)

                if is_vertical_edge:
                    continue

                is_side = x in (left, right) or y == 0

                if z == TORSO_BELT:
                    shade = BELT
                elif z == 0:
                    shade = HEM
                elif z < TORSO_BELT:
                    shade = DEEP if is_side else SHADE
                else:
                    shade = SIDE if is_side else LIGHT

                voxels[(x, y, z)] = shade

    front = TORSO_DEPTH - 1
    voxels[(4, front, TORSO_BELT)] = BUCKLE

    for x in range(2, 7):
        voxels[(x, front, TORSO_HEIGHT - 1)] = DEEP

    for x in range(3, 6):
        voxels[(x, front, TORSO_HEIGHT - 2)] = SHADE

    return voxels


def male_width(z):
    """Sloped shoulders: three layers one voxel wider on each side, under a top layer of normal width."""
    if z in MALE_SHOULDER_LAYERS:
        return -1, TORSO_WIDTH

    return 0, TORSO_WIDTH - 1


def male_torso():
    voxels = torso(male_width)
    shoulder_bottom = MALE_SHOULDER_LAYERS[0]

    for x, y, z in voxels:
        is_shoulder_underside = z == shoulder_bottom and x in (-1, TORSO_WIDTH)

        if is_shoulder_underside:
            voxels[(x, y, z)] = DEEP

    return {(x + 1, y, z): color for (x, y, z), color in voxels.items()}


def female_width(z):
    """Hourglass: narrow shoulders, belt, and waist, full width at the chest and hips."""
    is_shoulder = z >= TORSO_HEIGHT - 2
    is_waist = TORSO_BELT <= z <= TORSO_BELT + 2

    if is_shoulder or is_waist:
        return 1, TORSO_WIDTH - 2

    return 0, TORSO_WIDTH - 1


def female_torso():
    """The hourglass torso with a bust one voxel in front over a shaded layer just as wide, and hips one voxel fuller front and back."""
    voxels = torso(female_width)
    bust_y = TORSO_DEPTH

    for z, (left, right) in BUST_ROWS.items():
        for x in range(left, right + 1):
            voxels[(x, bust_y, z)] = LIGHT

    bust_bottom = min(BUST_ROWS)
    left, right = BUST_ROWS[bust_bottom]

    for x in range(left, right + 1):
        voxels[(x, bust_y, bust_bottom)] = SIDE
        voxels[(x, bust_y - 1, bust_bottom - 1)] = SHADE

    for z in HIP_LAYERS:
        for x in HIP_COLUMNS:
            voxels[(x, -1, z)] = HEM if z == 0 else DEEP
            voxels[(x, bust_y, z)] = HEM if z == 0 else SHADE

    return {(x, y + 1, z): color for (x, y, z), color in voxels.items()}


def shaded_hair(voxels, is_strand):
    shaded = {}

    for (x, y, z), color in voxels.items():
        if color != HAIR:
            shaded[(x, y, z)] = color
        elif is_strand(x, y, z) or (x, y, z - 1) not in voxels:
            shaded[(x, y, z)] = HAIR_DARK
        elif z >= 11 or (x, y, z + 1) not in voxels:
            shaded[(x, y, z)] = HAIR_TOP
        else:
            shaded[(x, y, z)] = HAIR

    return shaded


def hair_cap(with_fringe):
    head_cells = skull()
    cells = shell_around(
        skull_cells(),
        lambda x, y, z: (x, y, z) not in head_cells and is_above_short_hairline(x, y, z),
        short_hair_reach,
        ((-3, 15), (-3, 12), (0, 17))
    )
    voxels = {cell: HAIR for cell in cells}

    if with_fringe:
        for x, bottom in zip(range(2, 10), (9, 8, 9, 8, 8, 9, 8, 9)):
            for z in range(bottom, 11):
                voxels[(x, 10, z)] = HAIR
    else:
        for cell in [cell for cell in voxels if cell[1] >= SKULL_Y[-1] and 2 <= cell[0] <= 9]:
            del voxels[cell]

    return voxels


def long_hair():
    voxels = hair_cap(with_fringe=True)
    head_cells = skull()

    # Below the skull the hair bends in under the head, so it stays close to the back.
    for x in range(0, 12):
        for z in range(-3, 6):
            back = -1 if z >= 0 else 1
            is_cut_corner = z == -3 and x in (0, 11)

            for y in range(back, back + 2):
                if (x, y, z) not in head_cells and is_cut_corner is False:
                    voxels[(x, y, z)] = HAIR

    for side_x, inner_x in ((-1, 0), (12, 11)):
        for y in range(0, 9):
            for z in range(-2, 9):
                is_front_tip = z == -2 and y >= 6

                if is_front_tip is False:
                    voxels[(side_x, y, z)] = HAIR

                if (inner_x, y, z) not in head_cells and z < 6:
                    voxels[(inner_x, y, z)] = HAIR

    shaded = shaded_hair(voxels, lambda x, y, z: (x + y) % 4 == 0 and z <= 4)

    return head_attachment(shaded)


def ponytail():
    voxels = hair_cap(with_fringe=False)

    for x in (5, 6):
        for z in (7, 8):
            voxels[(x, -2, z)] = BELT

    for z in range(-3, 7):
        for y in (-3, -2):
            for x in (5, 6):
                voxels[(x, y, z)] = HAIR

            if 0 <= z <= 5:
                voxels[(4, y, z)] = HAIR
                voxels[(7, y, z)] = HAIR

    for x in (5, 6):
        voxels[(x, -2, -4)] = HAIR

    shaded = shaded_hair(voxels, lambda x, y, z: x in (4, 7) and z <= 2)

    return head_attachment(shaded)


def bright_face():
    voxels = {}

    def put(x, z, color):
        voxels[(x, 0, z)] = color

    for left_x, right_x in ((4, 15), (5, 14)):
        for z in (8, 9, 10, 11):
            put(left_x, z, IRIS)
            put(right_x, z, IRIS)

    put(5, 11, EYE_WHITE)
    put(14, 11, EYE_WHITE)

    for left_x, right_x in ((3, 16), (4, 15), (5, 14), (6, 13)):
        put(left_x, 12, LID)
        put(right_x, 12, LID)

    return voxels


def stern_face():
    voxels = {}

    def put(x, z, color):
        voxels[(x, 0, z)] = color

    for left_x, right_x in ((3, 16), (4, 15), (5, 14)):
        put(left_x, 10, IRIS)
        put(right_x, 10, IRIS)
        put(left_x, 11, LID)
        put(right_x, 11, LID)

    put(3, 10, EYE_WHITE)
    put(16, 10, EYE_WHITE)

    return voxels


def with_lashes(eyes):
    """Female eyes: the outer lid corner drops one row into a lash, or one column further out when the eye fills that row."""
    voxels = dict(eyes)
    lids = [cell for cell, color in eyes.items() if color == LID]
    middle = FACE_SIZE[0] / 2.0

    for outward in (-1, 1):
        side = [cell for cell in lids if (cell[0] - middle) * outward > 0]
        top = max(cell[2] for cell in side)
        corner_x = max((cell[0] for cell in side if cell[2] == top), key=lambda x: x * outward)
        lash = (corner_x, 0, top - 1)
        is_eye_below = lash in voxels

        if is_eye_below:
            voxels[(corner_x + outward, 0, top - 1)] = LID
        else:
            del voxels[(corner_x, 0, top)]
            voxels[lash] = LID

    return voxels


def stubble():
    """A half-voxel layer over the jaw and cheeks, just in front of the skull, with gaps for the mouth and nose."""
    voxels = {}
    front_y = 21

    for x in range(3, 21):
        for z in range(0, 6):
            is_mouth = 9 <= x <= 14 and 2 <= z <= 4
            is_nose = 10 <= x <= 13 and z >= 5

            if is_mouth is False and is_nose is False:
                voxels[(x, front_y, z)] = HAIR_DARK

    for y in range(12, 21):
        for z in range(0, 9):
            side_offset = 0 if z >= 4 else 2
            voxels[(1 + side_offset, y, z)] = HAIR_DARK
            voxels[(22 - side_offset, y, z)] = HAIR_DARK

    return half_voxel_attachment(voxels)


def full_beard():
    voxels = {}
    head_cells = skull()

    def put(x, y, z, color=HAIR):
        if (x, y, z) not in head_cells:
            voxels[(x, y, z)] = color

    # The beard narrows toward its tip: each row is the x range of the front layer.
    rows = {3: (1, 10), 2: (1, 10), 1: (1, 10), 0: (1, 10), -1: (1, 10), -2: (2, 9), -3: (3, 8), -4: (4, 7)}

    for z, (left, right) in rows.items():
        for x in range(left, right + 1):
            is_mouth = 4 <= x <= 7 and z == 1
            is_under_nose = x in (5, 6) and z >= 3

            if is_mouth is False and is_under_nose is False:
                put(x, 10, z, HAIR_DARK if z == -4 else HAIR)

    for side_x in (1, 10):
        for y in range(5, 10):
            for z in range(0, 2):
                put(side_x, y, z)

    for side_x in (0, 11):
        for y in range(6, 10):
            for z in range(-1, 6):
                put(side_x, y, z, HAIR_DARK)

    return head_attachment(voxels)


def head_part(name, voxels):
    groups = all_in(GROUP_SKIN, voxels, (MOUTH, BROW))
    groups[BROW] = GROUP_HAIR

    return Part(name, voxels, PIVOT_CUSTOM, detail=DETAIL_DOUBLE, pivot=(HEAD_PIVOT[0] * 2, 0.0, HEAD_PIVOT[2] * 2),
                groups=groups)


def torso_part(name, voxels):
    """The pivot sits under the middle of the belt, so a bust or fuller hips do not shift the body."""
    belt = [(x, y) for x, y, z in voxels if z == TORSO_BELT]
    middle_x = (min(x for x, y in belt) + max(x for x, y in belt) + 1) / 2.0
    middle_depth = (min(y for x, y in belt) + max(y for x, y in belt) + 1) / 2.0
    pivot = (middle_x, 0.0, middle_depth)

    return Part(name, voxels, PIVOT_CUSTOM, pivot=pivot, groups=all_in(GROUP_CLOTHING, voxels, (BELT, BUCKLE)))


def hair_part(name, drawn):
    voxels, pivot = drawn

    return Part(name, voxels, PIVOT_CUSTOM, pivot=pivot, groups=all_in(GROUP_HAIR, voxels, (BELT,)))


def face_part(name, voxels):
    return Part(name, voxels, PIVOT_CUSTOM, detail=DETAIL_DOUBLE, pivot=FACE_PIVOT,
                groups={IRIS: GROUP_EYES, BROW: GROUP_HAIR}, size=FACE_SIZE)


def stubble_part(name, drawn):
    voxels, pivot = drawn

    return Part(name, voxels, PIVOT_CUSTOM, detail=DETAIL_DOUBLE, pivot=pivot, groups=all_in(GROUP_HAIR, voxels))


def blush_part(name, drawn):
    voxels, pivot = drawn

    return Part(name, voxels, PIVOT_CUSTOM, detail=DETAIL_DOUBLE, pivot=pivot)


def parts():
    return [
        head_part("MaleHead", head(MALE_BROWS)),
        head_part("FemaleHead", head(FEMALE_BROWS)),
        torso_part("MaleTorso", male_torso()),
        torso_part("FemaleTorso", female_torso()),
        hair_part("HairShort", short_hair()),
        hair_part("HairLong", long_hair()),
        hair_part("HairPonytail", ponytail()),
        face_part("MaleEyesCalm", calm_face()),
        face_part("MaleEyesBright", bright_face()),
        face_part("MaleEyesStern", stern_face()),
        face_part("FemaleEyesCalm", with_lashes(calm_face())),
        face_part("FemaleEyesBright", with_lashes(bright_face())),
        face_part("FemaleEyesStern", with_lashes(stern_face())),
        blush_part("Blush", blush()),
        stubble_part("BeardStubble", stubble()),
        hair_part("BeardFull", full_beard()),
    ]
