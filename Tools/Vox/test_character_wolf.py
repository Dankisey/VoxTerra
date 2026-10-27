"""Accepted wolf silhouettes, attachment contacts, and color-group regressions."""
import hashlib
import json
import unittest

import character_wolf as wolf


def signature(cells):
    data = sorted((list(p),list(c)) for p,c in cells.items())
    return hashlib.sha256(json.dumps(data,separators=(',',':')).encode()).hexdigest()


def connected(cells):
    remaining = set(cells)
    pending = [remaining.pop()]
    while pending:
        x,y,z = pending.pop()
        for dx,dy,dz in ((1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)):
            p = (x+dx,y+dy,z+dz)
            if p in remaining:
                remaining.remove(p)
                pending.append(p)
    return not remaining


class WolfContentTests(unittest.TestCase):
    def test_accepted_heads_are_preserved(self):
        expected = {'Classic':'1a7976cfe1ade1f9bcd2b32cd764ea9bc74f1a295dacaf06ed85b264fdb0bcca',
                    'DarkCrown':'9c4c4cef1b4e25ff54d304c62477e9d6e4e5babf9d4990bc6307d3495f4eda33',
                    'PaleCheeks':'d96ab6bdefcc2d47918afa56e8b19789563e0fcb13607aadf3a2044a1e897cf6'}
        for pattern,digest in expected.items():
            self.assertEqual(digest,signature(wolf.face(pattern)))

    def test_accepted_manes_are_preserved(self):
        expected = {'Crest':'8ef3d4483667f674c3b481a0e2a282c91c5f0342a1e28dc450e197e5e65fc8e9',
                    'SideSweep':'9f453b7df3493dd2d741dcbc963dd0654ea0b992a334eee1b1d1b2ce0de4596b',
                    'Tousled':'5a203e39f4d41b8f6403b8169653c87b7679e6fbe6338d062e04cb6c32bbc2a0'}
        for style,digest in expected.items():
            self.assertEqual(digest,signature(wolf.mane(style)))

    def test_every_face_and_mane_combination_is_connected(self):
        for female in (False,True):
            for pattern in ('Classic','DarkCrown','PaleCheeks'):
                for stern in (False,True):
                    head = wolf.face(pattern,stern,female)
                    self.assertTrue(all(head.get((19-x,y,z))==c for (x,y,z),c in head.items()))
                    for style in ('Smooth','Crest','SideSweep','Tousled'):
                        cells = dict(head)
                        cells.update(wolf.mane(style))
                        self.assertTrue(connected(cells),(female,pattern,stern,style))

    def test_female_adds_only_four_contact_lash_cells(self):
        for pattern in ('Classic','DarkCrown','PaleCheeks'):
            for stern in (False,True):
                male = wolf.face(pattern,stern)
                female = wolf.face(pattern,stern,True)
                self.assertEqual({(x,20,z) for x in (3,16) for z in (12,13)},set(female)-set(male))
                self.assertTrue(all(female[p]==c for p,c in male.items()))

    def test_tails_have_the_accepted_terminal_rows(self):
        for bushy,count in ((False,45),(True,111)):
            cells = wolf.tail(bushy)
            self.assertEqual(count,len(cells))
            self.assertTrue(connected(cells))
            self.assertTrue(all(cells.get((-x,y,z))==c for (x,y,z),c in cells.items()))
            end = min(p[1] for p in cells)
            rows = sorted({p[2] for p in cells if p[1]==end},reverse=True)
            self.assertEqual([1,3,3,1],[sum(y==end and z==row for x,y,z in cells) for row in rows])

    def test_parts_use_the_intended_groups_and_resolutions(self):
        parts = wolf.parts()
        self.assertEqual(19,len(parts))
        for part in parts:
            self.assertTrue(part.voxels)
            self.assertTrue(all(min(p)>=0 for p in part.voxels))
            self.assertIn(wolf.GROUP_EYES,part.groups.values()) if 'Calm' in part.name or 'Stern' in part.name else None
            expected = wolf.DETAIL_BASE if part.name.startswith(('Tail','Hand')) else wolf.DETAIL_DOUBLE
            self.assertEqual(expected,part.detail)


if __name__ == '__main__':
    unittest.main()
