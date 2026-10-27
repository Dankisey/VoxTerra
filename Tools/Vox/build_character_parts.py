"""Write every playable character part: shared hands and feet, then each race's parts into its own folder.

Run from the project root: python Tools/Vox/build_character_parts.py
New files need one Unity import to get a .meta, then a second run to write pivots and color groups.
"""

import character_human
import character_orc
import character_wolf
from character_voxels import PARTS_DIR, hands_and_feet, write_parts

RACES = [character_human, character_orc, character_wolf]


def main():
    write_parts(PARTS_DIR, hands_and_feet())

    for race in RACES:
        write_parts(race.FOLDER, race.parts())


if __name__ == "__main__":
    main()
