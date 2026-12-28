"""Specification model for target-facing contact (not a RimWorld runtime test)."""
import unittest

def facing(cell, rect):
    x, z = cell
    x0, z0, x1, z1 = rect
    return max(x0, min(x1, x)), max(z0, min(z1, z))

def allowed(targets, rect, wet, reach=1):
    valid = []
    for x, z in targets:
        a, b = facing((x, z), rect)
        valid.append(((x-a)**2 + (z-b)**2, (a,b) not in wet))
    if not valid:
        return True
    eligible = [dry for d, dry in valid if d <= max(2, reach**2)]
    return any(eligible) if eligible else any(dry for d,dry in valid if d == min(v[0] for v in valid))

class FacingRules(unittest.TestCase):
    def test_corner(self):
        rect = (0, 0, 1, 1)
        wet = {(1,0)}
        blocked = {(2,0), (2,-1), (1,-1)}
        ring = {(x,z) for x in range(-1,3) for z in range(-1,3) if (x,z) not in {(0,0),(0,1),(1,0),(1,1)}}
        self.assertEqual({c for c in ring if not allowed([c],rect,wet)},blocked)
    def test_arbitrary_size(self):
        for n in range(2,9):
            rect = (0,0,n-1,n-1)
            for x in range(n):
                self.assertFalse(allowed([(x,-1)],rect,{(x,0)}))
                self.assertTrue(allowed([(x,n)],rect,{(x,0)}))
            self.assertFalse(allowed([(n,-1)],rect,{(n-1,0)}))
    def test_multicell(self):
        rect=(0,0,1,1)
        self.assertTrue(allowed([(2,0),(2,1)],rect,{(1,0)}))
        self.assertFalse(allowed([(2,0),(3,0)],rect,{(1,0)}))
    def test_all_wet_and_dry(self):
        for n in range(2,6):
            rect=(0,0,n-1,n-1)
            wet={(x,z) for x in range(n) for z in range(n)}
            self.assertFalse(allowed([(n,0)],rect,wet))
            self.assertTrue(allowed([(n,0)],rect,set()))
    def test_hypothetical_root(self):
        self.assertFalse(allowed([(12,10)],(10,10,11,11),{(11,10)}))
        self.assertTrue(allowed([(12,11)],(10,10,11,11),{(11,10)}))
    def test_extended(self):
        self.assertFalse(allowed([(3,0)],(0,0,1,1),{(1,0)},reach=2))
        self.assertTrue(allowed([(3,1)],(0,0,1,1),{(1,0)},reach=2))
if __name__ == "__main__":
    unittest.main()
