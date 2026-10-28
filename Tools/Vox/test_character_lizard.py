"""Geometry and palette contracts for the approved lizardfolk parts."""

import struct
import tempfile
import unittest
from collections import deque
from pathlib import Path

import character_human
import character_lizard as lizard
from character_voxels import GROUP_SKIN, GROUP_SKIN_LIGHT, GROUP_EYES, GROUP_CLOTHING, gray, write_vox


def authored(cells,pivot):
    return {(x-pivot[0],y-pivot[2],z-pivot[1]):color for (x,y,z),color in cells.items()}


def connected(cells):
    seen = {next(iter(cells))}
    queue = deque(seen)
    while queue:
        x,y,z = queue.popleft()
        for dx,dy,dz in ((1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)):
            point = x+dx,y+dy,z+dz
            if point in cells and point not in seen:
                seen.add(point)
                queue.append(point)
    return len(seen) == len(cells)


class LizardPartsTests(unittest.TestCase):
    def setUp(self):
        self.parts = {part.name:part for part in lizard.parts()}

    def test_all_head_and_extra_combinations_touch_without_duplicate_cells(self):
        for gender in ('Male','Female'):
            for face in ('Neutral','Open'):
                for extra in ('Horns','Frill','WebbedCrest'):
                    with self.subTest(gender=gender,face=face,extra=extra):
                        head_part = self.parts[gender+'Head'+face]
                        extra_part = self.parts[gender+extra]
                        head = authored(head_part.voxels,head_part.pivot)
                        addition = authored(extra_part.voxels,extra_part.pivot)
                        self.assertFalse(head.keys() & addition.keys())
                        combined = dict(head)
                        combined.update(addition)
                        self.assertTrue(connected(combined))

    def test_parts_keep_mirrored_geometry_and_colors(self):
        for name,part in self.parts.items():
            center = part.pivot[0] if part.pivot else 2
            for (x,y,z),color in part.voxels.items():
                with self.subTest(part=name,position=(x,y,z)):
                    opposite = round(center*2-1-x),y,z
                    self.assertEqual(color,part.voxels.get(opposite))

    def test_eye_surfaces_remain_flush_with_vertical_pupils(self):
        for gender in ('Male','Female'):
            for style,eye_count,pupil_count in [('Neutral',20,4),('Open',26,6)]:
                part = self.parts[gender+'Head'+style]
                cells = authored(part.voxels,part.pivot)
                eyes = {p for p,c in cells.items() if c == gray(251) or c == lizard.PUPIL}
                pupils = {p for p,c in cells.items() if c == lizard.PUPIL}
                self.assertEqual(eye_count,len(eyes))
                self.assertEqual(pupil_count,len(pupils))
                self.assertEqual({3},{p[1] for p in eyes})
                self.assertTrue(all(not any((x,depth,z) in cells for depth in range(4,17)) for x,y,z in eyes))

    def test_torso_shapes_and_pivots_match_shared_clothes(self):
        for gender,draw in [('Male',character_human.male_torso),('Female',character_human.female_torso)]:
            part = self.parts[gender+'Torso']
            expected = character_human.torso_part('Expected',draw())
            self.assertEqual(expected.pivot,part.pivot)
            self.assertEqual(expected.voxels.keys(),part.voxels.keys())
            self.assertTrue(connected(part.voxels))
            self.assertIn(GROUP_SKIN,part.groups.values())
            self.assertIn(GROUP_CLOTHING,part.groups.values())

    def test_three_tail_sections_preserve_odd_width_and_contact(self):
        combined = {}
        for name,origin,count in [('Base',0,67),('Middle',-4.5,39),('Tip',-9.5,8)]:
            part = self.parts['Tail'+name]
            self.assertEqual(count,len(part.voxels))
            self.assertTrue(connected(part.voxels))
            local = authored(part.voxels,part.pivot)
            global_cells = {(x,y+origin,z):c for (x,y,z),c in local.items()}
            self.assertFalse(combined.keys() & global_cells.keys())
            combined.update(global_cells)
        self.assertEqual(114,len(combined))
        self.assertTrue(connected(combined))
        for y in {p[1] for p in combined}:
            columns = [x for x,depth,z in combined if depth == y]
            self.assertEqual(1,(round(max(columns)-min(columns))+1)%2)
        for depth,expected in [(-5.5,9),(-10.5,2)]:
            self.assertEqual(expected,sum(1 for x,y,z in combined if y == depth and (x,y+1,z) in combined))

    def test_palettes_have_the_accepted_choices(self):
        self.assertEqual(32,len(lizard.SKIN_COLORS))
        self.assertEqual(32,len(set(lizard.SKIN_COLORS)))
        self.assertIn((232,234,226),lizard.SKIN_COLORS)
        self.assertIn((153,163,166),lizard.SKIN_COLORS)
        self.assertNotIn((247,247,239),lizard.SKIN_COLORS)
        self.assertEqual(6,len(lizard.EYE_COLORS))
        self.assertEqual(17,len(self.parts))

    def test_written_palette_rows_preserve_each_voxel_group(self):
        with tempfile.TemporaryDirectory() as directory:
            for name,part in self.parts.items():
                path = Path(directory)/(name+'.vox')
                write_vox(str(path),part.voxels,part.size,part.groups)
                data = path.read_bytes()
                offset = 20
                records = None
                while offset < len(data):
                    kind,size,children = struct.unpack_from('<4sII',data,offset)
                    if kind == b'XYZI':
                        records = data[offset+12:offset+12+size]
                    offset += 12+size+children
                self.assertIsNotNone(records)
                for index in range(4,len(records),4):
                    x,y,z,color_index = records[index:index+4]
                    source_group = part.groups.get(part.voxels[x,y,z],0)
                    self.assertEqual(source_group,(color_index-1)//32)


if __name__ == '__main__':
    unittest.main()
