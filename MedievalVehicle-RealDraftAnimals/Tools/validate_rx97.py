"""Offline fixture check; requires lxml. Does not execute RimWorld or VF."""
import argparse
from copy import deepcopy
from pathlib import Path, PurePosixPath
from zipfile import ZipFile
from lxml import etree as E


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('rx97', type=Path)
    p.add_argument('legacy', type=Path)
    p.add_argument('patch', type=Path)
    p.add_argument('--assets', type=Path, help='Optional local staging root; copy clean graphics only')
    a = p.parse_args()
    data = E.Element('root')
    defs = E.SubElement(data, 'Defs')
    with ZipFile(a.rx97) as z:
        for name in z.namelist():
            if name.startswith('1.6/Defs/') and name.endswith('.xml'):
                defs.extend(E.fromstring(z.read(name)))
    before = deepcopy(data)
    ops = E.parse(str(a.patch)).getroot().findall('Operation')
    for op in ops:
        selector = op.findtext('xpath')
        nodes = data.xpath(selector)
        assert len(nodes) == 1, (selector, len(nodes))
        node = nodes[0]
        kind = op.get('Class')
        if kind == 'PatchOperationRemove':
            node.getparent().remove(node)
        elif kind == 'PatchOperationReplace':
            assert len(op.find('value')) == 1
            node.getparent().replace(node, deepcopy(op.find('value')[0]))
        elif kind == 'PatchOperationAdd':
            node.extend(deepcopy(list(op.find('value'))))
        else:
            raise AssertionError(kind)
    def definition(tree, cls, name):
        return tree.xpath(f'Defs/{cls}[defName="{name}"]')[0]
    def values(tree, xpath):
        return tree.xpath(xpath)
    def same(x, y):
        return E.tostring(x, method='c14n') == E.tostring(y, method='c14n')
    with ZipFile(a.legacy) as old:
        copied = set()
        for name, clean, keys in [('HorseCart','HorseCart',['Horse1','Horse2']), ('YackCart','YakCart',['Yack1','Yack2'])]:
            original = definition(before, 'Vehicles.VehicleDef', 'RX97_'+name)
            patched = definition(data, 'Vehicles.VehicleDef', 'RX97_'+name)
            build = definition(data, 'Vehicles.VehicleBuildDef', 'RX97_'+name+'_Blueprint')
            assert values(original, 'components/li/key/text()') == values(patched, 'components/li/key/text()')
            assert len(values(patched, 'components/li')) == 7
            for key in keys:
                part = patched.xpath(f'components/li[key="{key}"]')[0]
                assert part.find('categories') is None and part.find('reactors') is None
            assert not patched.xpath('comps/li[@Class="Vehicles.CompProperties_FueledTravel"]')
            for node in ['vehicleStats', 'size', 'drawProperties']:
                assert same(original.find(node), patched.find(node)), node
            roles = patched.xpath('properties/roles/li')
            assert [r.findtext('key') for r in roles] == ['driver','passanger','MVRDA_DraftAnimalLeft','MVRDA_DraftAnimalRight']
            assert all(same(x,y) for x,y in zip(original.xpath('properties/roles/li'),roles[:2]))
            for role, key in zip(roles[2:], keys):
                assert role.findtext('slots') == role.findtext('slotsToOperate') == '1'
                assert role.findtext('handlingTypes/li') == 'Movement'
                assert role.findtext('exposed') == 'true'
                assert values(role,'hitbox/cells/li/text()') == values(original.xpath(f'components/li[key="{key}"]')[0],'hitbox/cells/li/text()')
                assert all(role.find('pawnRenderer/drawOffset'+d) is not None for d in ['North','East','South','West'])
            tex = patched.findtext('graphicData/texPath')
            assert tex == build.findtext('graphicData/texPath')
            for suffix in ['', '_north', '_east', '_south', '_northm', '_eastm', '_southm']:
                rel = f'Textures/{tex}{suffix}.png'
                hits = [n for n in old.namelist() if n.endswith('/'+rel)]
                assert len(hits) == 1, rel
                raw = old.read(hits[0])
                assert raw.startswith(b'\x89PNG\r\n\x1a\n')
                copied.add(rel)
                if a.assets:
                    dest = a.assets.joinpath(*PurePosixPath(rel).parts)
                    dest.parent.mkdir(parents=True, exist_ok=True)
                    dest.write_bytes(raw)
            print(f'PASS {name}: 7 component keys, 4 roles, unchanged stats/overlays, 7 texture paths')
        assert len(copied) == 14
    for name in ['RX97_Cammel','RX97_Cammel_Blueprint']:
        cls = 'Vehicles.VehicleBuildDef' if name.endswith('Blueprint') else 'Vehicles.VehicleDef'
        assert same(definition(before,cls,name), definition(data,cls,name)), name
    print(f'PASS {len(ops)} XPath operations each matched exactly one node; human cart unchanged; {len(copied)} PNGs present.')
    print('Offline XML/asset fixture only. No game loader, compilation, rendering or gameplay validation.')


if __name__ == '__main__':
    main()
