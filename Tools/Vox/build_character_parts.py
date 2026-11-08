"""Write the generated character parts: shared hands and feet, then the lizardfolk parts into their own folder.

Run from the project root: python Tools/Vox/build_character_parts.py
Human, orc, and wolf parts come from accepted study files through character_study_import.py; character_human.py
stays as the shape library the lizardfolk draw from.
Lizardfolk importer settings come from its manifest through the Editor content builder.
"""

import character_lizard
from character_voxels import PARTS_DIR, hands_and_feet, write_parts


def main():
    write_parts(PARTS_DIR, hands_and_feet())
    write_parts(character_lizard.FOLDER, character_lizard.parts(), write_metadata=False)
    character_lizard.write_manifest()


if __name__ == "__main__":
    main()
