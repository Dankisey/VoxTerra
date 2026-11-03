"""Run from Tools/Vox: python -m unittest test_character_study_import"""

import os
import unittest

import character_study_import as study

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))


def project_path(*parts):
    return os.path.join(PROJECT_ROOT, *parts)


class HumanStudyImportTests(unittest.TestCase):
    def setUp(self):
        self.race = study.HUMAN

    def source_of(self, part):
        return project_path(study.SOURCE_ROOT, self.race["folder"], part["name"] + ".vox")

    def test_EverySourceColor_HasARoleInItsPart(self):
        for part in self.race["parts"]:
            size, voxels, palette = study.read_vox(self.source_of(part))
            study.convert(voxels, palette, part["roles"], part["name"])

    def test_Conversion_KeepsEveryCell_AndPaintsGroupedVoxelsWhite(self):
        for part in self.race["parts"]:
            size, voxels, palette = study.read_vox(self.source_of(part))
            records, colors = study.convert(voxels, palette, part["roles"], part["name"])

            self.assertEqual([record[:3] for record in records], [voxel[:3] for voxel in voxels], part["name"])

            for index, color in colors.items():
                is_grouped = index > study.GROUP_ROW_SIZE

                if is_grouped:
                    self.assertEqual(color[:3], study.WHITE, part["name"])

    def test_EachRole_LandsInTheRowAndPlaceOfItsRampStep(self):
        for part in self.race["parts"]:
            size, voxels, palette = study.read_vox(self.source_of(part))
            records, colors = study.convert(voxels, palette, part["roles"], part["name"])

            for voxel, record in zip(voxels, records):
                group, step = part["roles"][palette[voxel[3] - 1]]
                index = record[3]

                if group == study.GROUP_NONE:
                    self.assertLessEqual(index, study.GROUP_ROW_SIZE, part["name"])
                else:
                    self.assertEqual((index - 1) // study.GROUP_ROW_SIZE, group, part["name"])
                    self.assertEqual((index - 1) % study.GROUP_ROW_SIZE // study.COLORS_PER_RAMP_STEP, step, part["name"])

    def test_EveryPart_HasAPivotAndASourceFile(self):
        for part in self.race["parts"]:
            self.assertEqual(len(part["pivot"]), 3, part["name"])
            self.assertTrue(os.path.isfile(self.source_of(part)), part["name"])

    def test_EveryHandPiece_HasAPivotAndASourceFile_OnItsOwnSide(self):
        for name in self.race["race"]["hands"]:
            part = next(part for part in self.race["parts"] if part["name"] == name)
            side = part["bone"][:-len("Hand")]
            bones = [piece["bone"] for piece in part["pieces"]]

            self.assertEqual(sorted(bones), sorted(side + piece for piece in study.HAND_PIECES), name)

            for piece in part["pieces"]:
                self.assertEqual(len(piece["pivot"]), 3, piece["name"])
                self.assertTrue(os.path.isfile(self.source_of(piece)), piece["name"])

    def test_PartIdsAndNames_AreUnique(self):
        ids = [part["id"] for part in self.race["parts"]]
        names = [part["name"] for part in self.race["parts"]]

        self.assertEqual(len(ids), len(set(ids)))
        self.assertEqual(len(names), len(set(names)))

    def test_FirstRampOfEachPalette_IsTheAcceptedStudyLook(self):
        palettes = self.race["palettes"]
        roles_by_group = {}

        for part in self.race["parts"]:
            for color, (group, step) in part["roles"].items():
                if group != study.GROUP_NONE:
                    roles_by_group.setdefault(group, {})[step] = color

        expected = {
            "skin": roles_by_group[study.GROUP_SKIN],
            "hair": roles_by_group[study.GROUP_HAIR],
            "eyes": roles_by_group[study.GROUP_EYES],
            "clothing": roles_by_group[study.GROUP_CLOTHING],
        }

        for key, steps in expected.items():
            first = palettes[key][0]
            self.assertEqual(first, [steps[step] for step in sorted(steps)], key)

    def test_Palettes_HaveTheEditorCounts_AndValidSteps(self):
        counts = {"skin": 5, "hair": 6, "eyes": 5, "clothing": 8}

        for key, count in counts.items():
            ramps = self.race["palettes"][key]
            self.assertEqual(len(ramps), count, key)

            for ramp in ramps:
                self.assertGreater(len(ramp), 0, key)
                self.assertLessEqual(len(ramp), study.RAMP_STEP_COUNT, key)

                for color in ramp:
                    self.assertTrue(all(0 <= value <= 255 for value in color), key)

    def test_EveryRowPart_IsAnImportedPart(self):
        names = {part["name"] for part in self.race["parts"]}
        race = self.race["race"]
        referenced = set(race["hands"] + race["feet"] + race["bodyAttachments"])
        referenced.update(part for name, part in race["hairstyles"] if part)

        for gender in race["genders"]:
            referenced.update([gender["head"], gender["torso"]])
            referenced.update(part for name, part in gender["faces"] + gender["features"] if part)

        self.assertEqual(referenced - names, set())


if __name__ == "__main__":
    unittest.main()
