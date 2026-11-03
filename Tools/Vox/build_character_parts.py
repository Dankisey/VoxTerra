"""Write the generated character parts: shared hands and feet, then each listed race's parts into its own folder.

Run from the project root: python Tools/Vox/build_character_parts.py
Human parts come from accepted study files through character_study_import.py; character_human.py
stays as the shape library the other races draw from.
Lizardfolk importer settings come from its manifest through the Editor content builder.
Other races retain their existing metadata authoring workflow.
"""

import character_orc
import character_wolf
import character_lizard
from character_voxels import PARTS_DIR, hands_and_feet, write_parts

RACES = [character_orc, character_wolf, character_lizard]


def main():
    write_parts(PARTS_DIR, hands_and_feet())

    for race in RACES:
        write_parts(race.FOLDER, race.parts(), write_metadata=race is not character_lizard)

        if race is character_lizard:
            race.write_manifest()


if __name__ == "__main__":
    main()
