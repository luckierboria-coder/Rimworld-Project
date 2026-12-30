import base64,zlib,subprocess,json,xml.etree.ElementTree as ET
from pathlib import Path
def pack(data):
 return base64.b64encode(zlib.compress(data)[2:-4]).decode()
def unpack(e):
 return zlib.decompress(base64.b64decode(e.text),-15)
def li(items):
 return ''.join(f'<li>{i}</li>' for i in items)
def fixture(r=3):
 levels=[0]+[k for i in range(1,r+1) for k in (-i,i)]
 z=2+34*r
 n=z*3
 m=f"""<li><uniqueID>0</uniqueID><mapInfo><size>(3,1,{z})</size>
 <trueLevels.surfaceZ>2</trueLevels.surfaceZ><trueLevels.gutter>15</trueLevels.gutter>
 <trueLevels.bandLevels>{li(levels)}</trueLevels.bandLevels></mapInfo>
 <terrainGrid><topGridDeflate>{pack(bytes(range(256))*(n*2//256)+bytes(range(n*2%256)))}</topGridDeflate></terrainGrid>
 <fogGrid><fogGridDeflate>{pack(bytes([255]*((n+7)//8)))}</fogGridDeflate></fogGrid>
 <pollutionGrid><grid><mapSizeX>3</mapSizeX><mapSizeZ>{z}</mapSizeZ><arrDeflate>{pack(bytes((n+7)//8))}</arrDeflate></grid></pollutionGrid>
 <things><thing><def>Human</def><pos>(1,0,1)</pos></thing></things>
 <components><li Class="WaterInfo"><riverFlowMapDeflate>{pack(bytes(i%241 for i in range(n*8)))}</riverFlowMapDeflate></li>
 <li Class="TrueLevels.OreDeposits"><laidOutLevels>{li(levels)}</laidOutLevels>
 <deposits><keys>{li(['(1,0,1)',f'(1,0,{z-1})'])}</keys><values>{li(['A','B'])}</values></deposits></li></components></li>"""
 return f'<savegame><meta><gameVersion>1.7.5028</gameVersion><modIds>{li(["Core","TrueLevels.Mod","Allen.TLME"])}</modIds></meta><game><maps>{m}</maps></game></savegame>'
def run(inputs,id='',permit=''):
 p=subprocess.run(['node',str(Path(__file__).with_name('trim-test.cjs')),id,permit],input=json.dumps(inputs),text=True,capture_output=True,check=True)
 return list(map(json.loads,p.stdout.splitlines()))
s=fixture()
m=s.split('<maps>')[1].split('</maps>')[0]
multi=s.replace('</maps>',m.replace('ID>0','ID>5')+'</maps>')
bad=[multi,s.replace('(1,0,1)','(1,0,103)'),s.replace('<things>','<things><thing><def>TLME_Lift</def><pos>(1,0,1)</pos><carLevel>-3</carLevel></thing>'),s.replace(li([-2,2,-3,3]),li([-2,3,-3,2])),s.replace('3,1,104','3,1,105'),s.replace('<things>','<unknownDeflate>!!!!</unknownDeflate><things>'),s.replace('TrueLevels.Mod','Other'),s.replace('<components>','<components><li Class="TrueLevels.LevelPortals"><a>(2,0,88)</a></li>')]
for r,x in enumerate(run([fixture(i) for i in [1,2,3]]),1):
 assert 'out' in x,x.get('error')
 d=ET.fromstring(x['out'])
 z=34*r+2
 k=z-34
 assert d.findtext('.//size')==f'(3, 1, {k})'
 assert d.findtext('.//mapSizeZ')==str(k)
 assert len(d.find('.//trueLevels.bandLevels'))==2*r-1
 assert len(d.find('.//laidOutLevels'))==2*r-1 and len(d.find('.//values'))==1
 assert unpack(d.find('.//riverFlowMapDeflate'))==bytes((i*z*8+j)%241 for i in range(3) for j in range(k*8))
 assert unpack(d.find('.//topGridDeflate'))==bytes(i%256 for i in range(6*k))
 assert int.from_bytes(unpack(d.find('.//fogGridDeflate')),'little')==(1<<(3*k))-1
 assert 'TrueLevels.Mod' in x['out'] and 'Human' in x['out']
 print(2*r+1,'->',2*r-1,'OK')
for x in run(bad):
 assert 'error' in x
 print(x['error'])
assert run([multi],'5')[0]['out'].count('(3,1,104)')==1
print('PASS')
import struct
def history(index):
 return pack(struct.pack('<BIIBIB',1,1,index,1,1000,4))
n=312
cut=210
data=bytearray(2*n)
struct.pack_into('<H',data,2*cut,321)
sample=s.replace('</terrainGrid>',f'<NAF_CoverColorGridDeflate>{pack(bytes(n*2))}</NAF_CoverColorGridDeflate></terrainGrid>')
sample=sample.replace('<components>',f'''<gasGrid><cycleIndexDiffusion>298</cycleIndexDiffusion></gasGrid>
<compressedThingMapDeflate>{pack(data)}</compressedThingMapDeflate>
<components><li Class="Weathering.Upkeep.MapComponent_WeatheringUpkeep">
<floorLaidDeflate>{pack(bytes(n*4))}</floorLaidDeflate>
<placePastDeflate>{history(59)}</placePastDeflate></li>''')
for code in ['', '321-2', '322-1']:
 assert '321-1' in run([sample],permit=code)[0]['error']
tests=[sample,sample.replace(history(59),history(cut)),sample.replace(history(59),pack(b'xx'))]
result=run(tests,permit='321-1')
assert all('error' in x for x in result[1:])
doc=ET.fromstring(result[0]['out'])
assert len(unpack(doc.find('.//NAF_CoverColorGridDeflate')))==cut*2
assert len(unpack(doc.find('.//floorLaidDeflate')))==cut*4
assert doc.findtext('.//placePastDeflate')==history(59)
assert doc.findtext('.//cycleIndexDiffusion')=='0'
assert unpack(doc.find('.//compressedThingMapDeflate'))==bytes(cut*2)
print('0.2.1 PASS')
