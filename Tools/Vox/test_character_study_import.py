"""Run from Tools/Vox: python -m unittest test_character_study_import"""

import os
import unittest

import character_study_import as study

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))


def project_path(*parts):
    return os.path.join(PROJECT_ROOT, *parts)


class PartStudyImportChecks:
    race = None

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

    def test_EveryOwnHandPiece_HasAPivotAndASourceFile_OnItsOwnSide(self):
        own_hands = [part for part in self.race["parts"] if part["name"] in self.race["race"]["hands"]]

        for part in own_hands:
            name = part["name"]
            side = part["bone"][:-len("Hand")]
            bones = [piece["bone"] for piece in part["pieces"] if piece.get("kind", "Regular") == "Regular"]

            self.assertEqual(sorted(bones), sorted(side + piece for piece in study.HAND_PIECES), name)

            for piece in part["pieces"]:
                self.assertEqual(len(piece["pivot"]), 3, piece["name"])
                self.assertTrue(os.path.isfile(self.source_of(piece)), piece["name"])

    def test_PartIdsAndNames_AreUnique(self):
        ids = [part["id"] for part in self.race["parts"]]
        names = [part["name"] for part in self.race["parts"]]

        self.assertEqual(len(ids), len(set(ids)))
        self.assertEqual(len(names), len(set(names)))

    def test_EveryRowPart_IsAnImportedPart(self):
        names = {part["name"] for other in study.RACES.values() for part in other["parts"]}
        race = self.race["race"]
        referenced = set(race["hands"] + race["feet"])
        referenced.update(part for name, part in race["hairstyles"] if part)

        for gender in race["genders"]:
            referenced.update([gender["head"], gender["torso"]] + gender["bodyAttachments"])
            referenced.update(part for name, part in gender["faces"] + gender["features"] if part)

            for swaps in gender.get("faceSwaps", {}).values():
                referenced.update(name for swap in swaps for name in swap)

        self.assertEqual(referenced - names, set())


class RaceStudyImportChecks(PartStudyImportChecks):
    palette_counts = {}
    shared_palettes = ()

    def test_EachPalette_HoldsTheAcceptedStudyLook(self):
        palettes = self.race["palettes"]
        roles_by_group = {}

        for part in self.race["parts"]:
            for color, (group, step) in part["roles"].items():
                if group != study.GROUP_NONE:
                    roles_by_group.setdefault(group, {})[step] = color

        groups = {"skin": study.GROUP_SKIN, "hair": study.GROUP_HAIR, "eyes": study.GROUP_EYES, "clothing": study.GROUP_CLOTHING}
        expected = {key: roles_by_group[group] for key, group in groups.items() if group in roles_by_group and key not in self.shared_palettes}

        for key, steps in expected.items():
            accepted = [steps[step] for step in sorted(steps)]
            self.assertIn(accepted, [ramp[:len(accepted)] for ramp in palettes[key]], key)

    def test_Palettes_HaveTheEditorCounts_AndValidSteps(self):
        for key, count in self.palette_counts.items():
            ramps = self.race["palettes"][key]
            self.assertEqual(len(ramps), count, key)

            for ramp in ramps:
                self.assertGreater(len(ramp), 0, key)
                self.assertLessEqual(len(ramp), study.RAMP_STEP_COUNT, key)

                for color in ramp:
                    self.assertTrue(all(0 <= value <= 255 for value in color), key)


class HairShadeChecks:
    drawn_hair = []

    def test_HairShades_KeepTheBrightnessRatiosOfTheDrawnHair(self):
        drawn = study.ramp(*self.drawn_hair)

        for hair_ramp in self.race["palettes"]["hair"]:
            if hair_ramp == drawn:
                continue

            base = hair_ramp[0]

            for shade, drawn_shade in zip(hair_ramp[1:], drawn[1:]):
                ratio = study.brightness_of(drawn_shade) / study.brightness_of(drawn[0])

                for channel, base_channel in zip(shade, base):
                    self.assertLessEqual(abs(channel - min(255, base_channel * ratio)), 0.51, hair_ramp)

    def test_DrawnHairRamp_IsInThePalette(self):
        self.assertIn(study.ramp(*self.drawn_hair), self.race["palettes"]["hair"])


class HumanStudyImportTests(HairShadeChecks, RaceStudyImportChecks, unittest.TestCase):
    drawn_hair = study.HUMAN_DRAWN_HAIR
    race = study.HUMAN
    palette_counts = {"skin": 16, "hair": 32, "eyes": 32, "clothing": 32}


class OrcStudyImportTests(HairShadeChecks, RaceStudyImportChecks, unittest.TestCase):
    drawn_hair = study.ORC_DRAWN_HAIR
    race = study.ORC
    palette_counts = {"skin": 16, "hair": 32, "eyes": 32, "clothing": 8}
    shared_palettes = ("eyes",)

    def test_Eyes_UseTheSharedPalette(self):
        self.assertEqual(self.race["palettes"]["eyes"], study.HUMAN["palettes"]["eyes"])

    def test_Clothing_IsTheOrcHidePalette_StartingWithTheDrawnHide(self):
        self.assertEqual(self.race["palettes"]["clothing"], study.ORC_HIDE_RAMPS)
        self.assertEqual(self.race["palettes"]["clothing"][0], sorted(study.ORC_HIDE, key=lambda color: study.ORC_HIDE[color][1]))

    def test_BootLeather_StaysBaked_WhileTheWrapsFollowTheHide(self):
        for name in ("OrcFootLeft", "OrcFootRight"):
            part = next(part for part in self.race["parts"] if part["name"] == name)

            self.assertEqual(part["roles"][(97, 74, 60)], (study.GROUP_NONE, 0), name)
            self.assertEqual(part["roles"][(126, 97, 68)], (study.GROUP_CLOTHING, 0), name)


class WolfStudyImportTests(RaceStudyImportChecks, unittest.TestCase):
    race = study.WOLF
    palette_counts = {"skin": 16, "hair": 32, "eyes": 32, "clothing": 32}
    shared_palettes = ("eyes",)

    def part(self, name):
        return next(part for part in self.race["parts"] if part["name"] == name)

    def hands(self):
        return [part for part in self.race["parts"] if part["slot"] in ("HandLeft", "HandRight")]

    def claws(self):
        return [piece for part in self.hands() for piece in part["pieces"] if piece.get("kind") == "Claw"]

    def test_EveryFinger_HasOneClaw_OnItsDistalBone(self):
        for part in self.hands():
            side = part["bone"][:-len("Hand")]
            claw_bones = sorted(piece["bone"] for piece in part["pieces"] if piece.get("kind") == "Claw")

            self.assertEqual(claw_bones, sorted(side + finger + "Distal" for finger in study.WOLF_FINGER_PHALANGES), part["name"])

    def test_ClawPivot_IsTheCenterOfTheClawBase_SoTheClawGrowsFromTheFingerTip(self):
        for claw in self.claws():
            size, voxels, palette = study.read_vox(self.source_of(claw))
            width, depth, height = size

            self.assertEqual(claw["pivot"], [width / 2, height, depth / 2], claw["name"])

    def test_ClawOffset_KeepsTheClawWhereTheSourceDrawingPutsIt(self):
        for claw in self.claws():
            finger = next(name for name in study.WOLF_CLAW_SOURCE_PIVOTS if claw["name"].endswith(name + "Claw"))
            source = study.WOLF_CLAW_SOURCE_PIVOTS[finger]
            moved = [(claw["pivot"][axis] - source[axis]) * study.ART_VOXEL for axis in range(3)]

            self.assertEqual(claw["offset"], moved, claw["name"])

    def test_RightThumbTurn_IsTheMirrorOfTheLeft(self):
        x, y, z = self.part("WolfHandLeft")["thumbTurn"]

        self.assertEqual(self.part("WolfHandRight")["thumbTurn"], [x, -y, -z])

    def test_MarkedHand_TakesOnlyThePalmAndFurredPhalangesFromItsOwnFiles(self):
        for marking in study.WOLF_MARKINGS:
            for side in ("Left", "Right"):
                classic = self.part("WolfHand" + side)["pieces"]
                marked = self.part("WolfHand" + side + marking)["pieces"]

                for plain, own in zip(classic, marked):
                    is_furred = plain["name"].endswith("Proximal") and "Thumb" not in plain["name"]
                    expected = plain["name"] + marking if is_furred else plain["name"]

                    self.assertEqual(own["name"], expected)
                    self.assertEqual(own["pivot"], plain["pivot"], own["name"])

    def test_FlameTail_HangsItsSectionsOnTheThreeTailBones(self):
        for marking in ("",) + study.WOLF_MARKINGS:
            tail = self.part("WolfTailFlame" + marking + "1")

            self.assertEqual([tail["bone"]] + [piece["bone"] for piece in tail["pieces"]], ["Tail", "TailMiddle", "TailTip"])

    def test_EveryMarking_SwapsTheSameClassicPartsInBothGenders(self):
        for gender in self.race["race"]["genders"]:
            swaps = gender["faceSwaps"]

            self.assertEqual(sorted(swaps), sorted(study.WOLF_MARKING_NAMES.values()))

            for marking, name in study.WOLF_MARKING_NAMES.items():
                for source, target in swaps[name]:
                    self.assertEqual(self.part(source)["slot"], self.part(target)["slot"], target)
                    self.assertIn(marking, target)

    def test_Palettes_StartWithTheDrawnColors(self):
        self.assertEqual(self.race["palettes"]["skin"][0], study.WOLF_DRAWN_FUR)
        self.assertEqual(self.race["palettes"]["hair"][0], study.WOLF_DRAWN_MANE)

    def test_Eyes_UseTheSharedPalette(self):
        self.assertEqual(self.race["palettes"]["eyes"], study.EYE_RAMPS)

    def test_PaleFur_FollowsTheChosenFurOnTheLightSkinRow(self):
        torso = study.WOLF_BODY_ROLES

        self.assertEqual(torso[(222, 224, 220)], (study.GROUP_SKIN_LIGHT, study.PALE_FUR_STEP))
        self.assertEqual(torso[(196, 200, 200)], (study.GROUP_SKIN_LIGHT, study.PALE_FUR_SHADE_STEP))


class LizardfolkStudyImportTests(RaceStudyImportChecks, unittest.TestCase):
    race = study.LIZARDFOLK
    palette_counts = {"skin": 32, "hair": 1, "eyes": 32, "clothing": 8}
    shared_palettes = ("eyes",)

    def part(self, name):
        return next(part for part in self.race["parts"] if part["name"] == name)

    def color_role(self, part_name, hex_color):
        return self.part(part_name)["roles"][tuple(study.ramp(hex_color)[0])]

    def test_DefaultPalettes_GiveTheAcceptedColors(self):
        palettes = self.race["palettes"]

        self.assertEqual(palettes["skin"][0], study.ramp("498960", "417455", "325c40"))
        self.assertEqual(palettes["clothing"][0], study.ramp("94363a", "662b29"))

    def test_EveryScaleRamp_KeepsItsOldBase_AndDarkensTowardTheShades(self):
        for base, scale_ramp in zip(study.LIZARD_SCALE_BASES, self.race["palettes"]["skin"]):
            self.assertEqual(scale_ramp[0], base)

            for shade in scale_ramp[1:]:
                self.assertTrue(all(shade[channel] <= base[channel] for channel in range(3)), scale_ramp)

    def test_Eyes_UseTheSharedPalette(self):
        self.assertEqual(self.race["palettes"]["eyes"], study.EYE_RAMPS)

    def test_ScaleColors_LandOnTheirSkinSteps_AndLightScalesOnTheDerivedRow(self):
        for name in ("LizardMaleHead", "LizardFemaleTorso", "LizardTail1", "LizardFootLeft", "LizardHandRight"):
            self.assertEqual(self.color_role(name, "498960"), (study.GROUP_SKIN, 0), name)
            self.assertEqual(self.color_role(name, "417455"), (study.GROUP_SKIN, 1), name)
            self.assertEqual(self.color_role(name, "325c40"), (study.GROUP_SKIN, 2), name)
            self.assertEqual(self.color_role(name, "71957d"), (study.GROUP_SKIN_LIGHT, 0), name)

    def test_ExtrasFollowTheScales_ExceptDarkTipsAndGoldBumps(self):
        for gender in ("Male", "Female"):
            frill = "Lizard" + gender + "Frill"
            fins = "Lizard" + gender + "TwoFins"
            horns = "Lizard" + gender + "Horns"

            self.assertEqual(self.color_role(horns, "325c40"), (study.GROUP_SKIN, 2))
            self.assertEqual(self.color_role(frill, "417455"), (study.GROUP_SKIN, 1))
            self.assertEqual(self.color_role(frill, "91daa1"), (study.GROUP_SKIN_LIGHT, 0))
            self.assertEqual(self.color_role(fins, "91daa1"), (study.GROUP_SKIN_LIGHT, 0))
            self.assertEqual(self.color_role(frill, "e8cb82"), (study.GROUP_NONE, 0))
            self.assertEqual(self.color_role(fins, "2d3136"), (study.GROUP_NONE, 0))

    def test_RedFiberFollowsTheClothing_WhileTheSashGoldAndJadeStayBaked(self):
        for name in ("LizardMaleTorso", "LizardFemaleTorso"):
            self.assertEqual(self.color_role(name, "94363a"), (study.GROUP_CLOTHING, 0), name)
            self.assertEqual(self.color_role(name, "662b29"), (study.GROUP_CLOTHING, 1), name)

            for baked in ("fedfb1", "997951", "b29062", "cfaf8e", "e8cb82", "005162", "008279", "00a087"):
                self.assertEqual(self.color_role(name, baked), (study.GROUP_NONE, 0), name + " " + baked)

    def test_HeadEyes_FollowTheEyeColor_AndTheFaceDetailsStayBaked(self):
        for name in ("LizardMaleHead", "LizardFemaleHead"):
            self.assertEqual(self.color_role(name, "ffbc4e"), (study.GROUP_EYES, 0), name)

            for baked in ("fedfb1", "31222a", "2d3136", "fff3d6"):
                self.assertEqual(self.color_role(name, baked), (study.GROUP_NONE, 0), name + " " + baked)

    def test_Tail_HangsItsSectionsOnTheThreeTailBones(self):
        tail = self.part("LizardTail1")

        self.assertEqual([tail["bone"]] + [piece["bone"] for piece in tail["pieces"]], ["Tail", "TailMiddle", "TailTip"])
        self.assertEqual(self.race["race"]["genders"][0]["bodyAttachments"], ["LizardTail1"])

    def test_Extras_OfferTheFourOrnaments_WithoutNone(self):
        for gender in self.race["race"]["genders"]:
            self.assertEqual([name for name, part in gender["features"]], ["Horns", "Frill", "Two fins", "Tall fins"])
            self.assertTrue(all(part for name, part in gender["features"]))
            self.assertEqual(gender["faces"], [])

    def test_HairColorRow_IsHidden_AndHasOneColor(self):
        self.assertFalse(self.race["race"]["hasHair"])
        self.assertEqual(self.race["race"]["hairstyles"], [])

    def test_NewIds_DoNotReuseRemovedOrOtherRacesIds(self):
        other_ids = {part["id"] for key, other in study.RACES.items() if other is not self.race for part in other["parts"]}
        removed_ids = {part_id for name, part_id in self.race["removed"]}
        own_ids = {part["id"] for part in self.race["parts"]}

        self.assertEqual(own_ids & other_ids, set())
        self.assertEqual(own_ids & removed_ids, set())


if __name__ == "__main__":
    unittest.main()
