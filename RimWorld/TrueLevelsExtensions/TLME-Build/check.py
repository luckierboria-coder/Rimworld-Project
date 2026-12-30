from itertools import product
from pathlib import Path
import xml.etree.ElementTree as ET
root=Path(__file__).parent/'TLME'
cells=set(product([10,11],[20,21]))
for dx,dz in [(1,0),(-1,0),(0,1),(0,-1)]:
    old={(x+dx,z+dz) for x,z in cells}-cells
    new={(x-dx,z-dz) for x,z in cells}-cells
    assert new=={(21-x,41-z) for x,z in old} and len(new)==2 and not old&new
    print((dx,dz),sorted(new))
for node in ET.parse(root/'1.7/Defs/Lift.xml').iter('texPath'):
    assert (root/'Textures'/(node.text+'.png')).exists()
