"""Regression checks for mirrored face details in the orc generator."""

import unittest

import character_orc
import character_human


class OrcSymmetryTests(unittest.TestCase):
    def assert_mirrored(self, voxels):
        mismatches = [cell for cell, color in voxels.items()
                      if voxels.get((23 - cell[0], cell[1], cell[2])) != color]
        self.assertEqual(0, len(mismatches), "%d cells differ from their mirror" % len(mismatches))

    def test_eye_shapes_and_colors_are_mirrored_for_both_genders(self):
        for female in (False, True):
            for style in ("Calm", "Bright", "Stern"):
                with self.subTest(female=female, style=style):
                    self.assert_mirrored(character_orc.eyes(style, female))

    def test_unbroken_tusks_are_mirrored(self):
        for style in ("Small", "Large"):
            with self.subTest(style=style):
                self.assert_mirrored(character_orc.tusks(style))

    def test_pupils_are_centered_between_the_eye_edges(self):
        for female in (False, True):
            for style in ("Calm", "Bright", "Stern"):
                with self.subTest(female=female, style=style):
                    voxels = character_orc.eyes(style, female)

                    for left_eye in (True, False):
                        iris = [x for (x, y, z), color in voxels.items()
                                if color == character_orc.ORC_IRIS and (x < 12) == left_eye]
                        opening = [x for (x, y, z), color in voxels.items()
                                   if color == character_orc.EYE_WHITE and (x < 12) == left_eye]
                        self.assertEqual(min(opening) + max(opening), min(iris) + max(iris))

    def test_every_head_combination_has_face_contacts(self):
        for female in (False, True):
            for hair in ("Mohawk", "Topknot", "Bald"):
                for eyes in ("Calm", "Bright", "Stern"):
                    for tusks in ("Small", "Large", "Broken"):
                        with self.subTest(female=female, hair=hair, eyes=eyes, tusks=tusks):
                            cells = set(character_orc.head(female))
                            cells.update(character_human.doubled(character_orc.hairstyle(hair)))
                            cells.update(character_orc.eyes(eyes, female))

                            cells.update(character_orc.tusks(tusks))

                            visited = {next(iter(cells))}
                            pending = list(visited)

                            while pending:
                                x, y, z = pending.pop()

                                for dx, dy, dz in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)):
                                    neighbor = (x + dx, y + dy, z + dz)

                                    if neighbor in cells and neighbor not in visited:
                                        visited.add(neighbor)
                                        pending.append(neighbor)

                            self.assertEqual(len(cells), len(visited), "Detached head detail")

    def test_both_tusks_start_above_the_lip_without_overlapping_skin(self):
        for female in (False, True):
            for style in ("Small", "Large", "Broken"):
                with self.subTest(female=female, style=style):
                    jaw = character_orc.head(female)
                    tusks = character_orc.tusks(style)
                    self.assertFalse(set(jaw).intersection(tusks), "Overlapping surfaces can flicker")
                    self.assertTrue(all(z > character_orc.LOWER_JAW_TOP for x, y, z in tusks))
                    roots = [(x, y, z) for x, y, z in tusks
                             if z == character_orc.LOWER_JAW_TOP + 1]
                    self.assertTrue(any(x < 12 for x, y, z in roots))
                    self.assertTrue(any(x >= 12 for x, y, z in roots))
                    for x, y, z in roots:
                        self.assertEqual(character_orc.LIGHT, jaw.get((x, y, z - 1)))
                        self.assertLessEqual(y, character_orc.JAW_FRONT)

    def test_forward_projection_is_limited_to_the_lower_jaw(self):
        for female in (False, True):
            with self.subTest(female=female):
                head = character_orc.head(female)
                lower = [y for (x, y, z) in head if 6 <= x <= 17 and 1 <= z <= 4]
                skin_upper = [y for (x, y, z), color in head.items()
                              if 6 <= x <= 17 and 5 <= z <= 6 and color == character_orc.LIGHT]
                self.assertEqual(20, max(skin_upper), "Area above the marked jaw was pushed forward")
                self.assertEqual(character_orc.JAW_FRONT, max(lower))


if __name__ == "__main__":
    unittest.main()
