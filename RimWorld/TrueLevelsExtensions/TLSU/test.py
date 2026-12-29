"""Run with Python, Playwright and Chromium. All fixtures are synthetic."""
from pathlib import Path
import base64,zlib,shutil
import sys,json,subprocess
def packed(b):
    return base64.b64encode(zlib.compress(b)[2:-4]).decode()
def li(items):
    return ''.join(f'<li>{i}</li>' for i in items)
grid=packed(bytes(range(114)))
fog=packed(bytes([255]*8))
def fixture():
    m=f"""<li><mapInfo><size>(3,1,19)</size><trueLevels.surfaceZ>2</trueLevels.surfaceZ>
    <trueLevels.gutter>15</trueLevels.gutter><trueLevels.bandLevels>{li([0,-1])}</trueLevels.bandLevels></mapInfo>
    <terrainGrid><topGridDeflate>{grid}</topGridDeflate></terrainGrid>
    <fogGrid><fogGridDeflate>{fog}</fogGridDeflate></fogGrid>
    <waterInfo><riverFlowMap>{li(range(114))}</riverFlowMap></waterInfo>
    <things><thing><def>Human</def><pos>(1,0,1)</pos></thing></things>
    <components><li Class="TrueLevels.LevelViewState"/></components></li>"""
    return f"""<savegame><meta><gameVersion>1.7.5028</gameVersion>
    <modIds>{li(['Core','TrueLevels.Mod','Allen.TLME','Allen.TLPerf'])}</modIds>
    <modNames>{li(['Core','True Levels','Lift','Perf'])}</modNames></meta>
    <game><world>保留</world><maps>{m}{m}</maps></game></savegame>"""
if __name__=='__main__':
    s=fixture()
    bad=[('(1,0,1)','(1,0,18)'),('Human','TLME_Lift'),(grid,'!!!!'),(fog,packed(b'a')),
        ('1.7.5028','1.6.0'),('3,1,19','3,1,20'),('保留','TL_Ladder'),('保留','TrueLevels.StowedDecks'),
        ('<li>113</li>',''),('<things>','<unknownDeflate>AAA</unknownDeflate><things>'),
        ('<things>','<compressedThingMapDeflate>'+grid+'</compressedThingMapDeflate><things>')]
    if '--node' in sys.argv:
        inputs=[s]+[s.replace(a,b,1) for a,b in bad]
        run=subprocess.run(['node',str(Path(__file__).with_name('test-core.cjs'))],input=json.dumps(inputs),capture_output=True,text=True,check=True)
        results=list(map(json.loads,run.stdout.splitlines()))
        assert len(results)==len(inputs) and 'out' in results[0],results[0].get('error')
        out=results[0]['out']
        for r in results[1:]:
            assert 'error' in r
            print(r['error'])
    else:
        from playwright.sync_api import sync_playwright
        with sync_playwright() as p:
            b=p.chromium.launch(executable_path=shutil.which('chromium'))
            page=b.new_page()
            page.goto(Path(__file__).with_name('TLSU.html').resolve().as_uri())
            s=fixture()
            page.locator('#file').set_input_files(dict(name='demo.rws',mimeType='text/plain',buffer=s.encode()))
            page.click('#scan')
            page.wait_for_function("!document.getElementById('scan').disabled")
            print(page.inner_text('#report'))
            assert page.is_visible('#ack') and not page.is_visible('#save')
            page.check('#ack')
            with page.expect_download() as event: page.click('#save')
            out=event.value.path().read_text()
            for old,new in bad:
                assert old in s
                result=page.evaluate("async s=>{try{await convert(s);return false}catch(e){return e.message}}",s.replace(old,new,1))
                assert result,(old,new)
                print(result)
            b.close()
    assert out.count('(3, 1, 2)')==2 and out.count('Human')==2 and '保留' in out
    assert 'TrueLevels' not in out and 'Allen.' not in out
    assert li([0,1,2,3,38,39,40,41,76,77,78,79]) in out
    import xml.etree.ElementTree as ET
    for k,expected in [('topGridDeflate',bytes(range(12))),('fogGridDeflate',bytes([63]))]:
        for e in ET.fromstring(out).iter(k):
            assert zlib.decompress(base64.b64decode(e.text),-15)==expected
    print("PASS")
