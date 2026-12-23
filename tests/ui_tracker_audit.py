"""Original tracker geometry/art and native front-to-back composition audit."""
from pathlib import Path
import hashlib, json, sys, xml.etree.ElementTree as E
from PIL import Image

B=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(B/'tools'))
from extract_ts2_ui_assets import walk, key

checks=0
def check(ok,label):
    global checks
    if not ok:raise AssertionError(label)
    checks+=1

def props(o):return {p.get('name'):p.get('value') for p in o.findall('prop')}

g=E.parse(B/'assets/Elanvr.OpenForBusiness.Tracker.xml')
controls={int(props(o)['ControlID'],0)-0xd0fb1000:o for o in g.findall('.//object') if 'ControlID' in props(o)}
native_ids=[int(props(o)["ControlID"],0) for o in g.findall(".//object") if "ControlID" in props(o)]
check(len(native_ids)==len(set(native_ids)),"each tracker control has a unique ID; no cart/star collisions")
source=list(walk(json.loads((B/'local_ts2_ui/screens.json').read_text())['hud']))
original={n['attrs'].get('id'):n for n in source if 'id' in n['attrs']}
mapping={2:'0x0000a005',4:'0x0000a002',10:'0x0000ab04',11:'0x0000ab03',12:'0x0000ab02',13:'0x0000ab01',14:'0x0000ab05',15:'0x0000a006',0x160:'0xcc607037',0x161:'0xcc607038',0x170:'0x506e0939',0x171:'0x506e0940',0x172:'0x506e0941'}
for id,old_id in mapping.items():
    check(list(map(float,props(controls[id])['Area'].split(',')))==original[old_id]['absolute'],f'original geometry {id:x}')
    if controls[id].get('cls')=='Button':
        ref=original[old_id]['attrs']['image'].strip('{}').split(',');group,instance=map(lambda x:int(x,16),ref)
        states=controls[id].find("prop[@name='ButtonDrawable']/object/prop[@name='Image']")
        check(len(states)==8,f'native button state count {id:x}')
        for n,frame in enumerate((1,0,2,3,2,2,2,3)):
            check(states[n].get('key').endswith(key(group,instance,frame)),f'original atlas state {id:x}/{n}')

def order(parent):
    return [int(props(o)['ControlID'],0)-0xd0fb1000 for o in controls[parent].find("prop[@name='Children']")]

root_order=order(0)
check(root_order.index(7)<root_order.index(0x900),'puck above the extended panel')
for n in range(10,16):check(root_order.index(n)<root_order.index(7),'tracker buttons above puck')
for n in range(6):check(order(0x901).index(0x300+n)<order(0x901).index(0x310+n),'cash glass/zero line above cash fill')
for n in range(4):
    check(order(0x902).index(0x110+n)<order(0x902).index(0x120+n),'staff portrait frame above thumbnail')
    check(order(0x903).index(0x210+n)<order(0x903).index(0x220+n),'customer portrait frame above thumbnail')
    check(order(0x903).index(0x280+n)<order(0x903).index(0x210+n),'shopping icon above customer portrait')

manifest=json.loads((B/'local_ts2_ui/converted/resources.json').read_text())
derived=[(k,r)for k,r in manifest.items()if 'sample' in r]
check(len(derived)==402,'cash fills cover two tube widths and all signed percentage steps')
for k,r in derived:
    im=Image.open(B/'local_ts2_ui/converted'/r['file']).convert('RGBA')
    check(im.size==(r['size'][0],98),'cash fill keeps original tube geometry')
    if r['sample']==0:check(not im.getbbox(),'zero cash has no invented fill')
    if r['sample']>0:check(not im.crop((0,49,im.width,98)).getbbox(),'positive fill never below zero')
    if r['sample']<0:check(not im.crop((0,0,im.width,49)).getbbox(),'negative fill never above zero')

native_puck=B/'research/hud_0_14_3/Puck.cs'
check('LoadLayoutAndAddToWindow(resKey, UICategory.NewHUD)'in native_puck.read_text(encoding='utf8'),'actual TS3 native Puck uses NewHUD live category')
check('UICategory.BuildBuy:UICategory.NewHUD'in(B/'src/BusinessHud.cs').read_text(encoding='utf8'),'mod selects native live and BuildBuy categories')
files=['research/hud_0_14_3/Puck.cs','research/hud_0_14_3/SimDisplay.cs','research/hud_0_14_3/UICategory.cs','assets/Elanvr.OpenForBusiness.Tracker.xml','src/BusinessHud.cs','src/Ts2Skin.cs','tools/build_ts2_layouts.py','src/BusinessModel.cs','src/BusinessPresentation.cs','src/EmployeeMarkers.cs']
hashes={f:hashlib.sha256((B/f).read_bytes()).hexdigest() for f in files}
hashes.update({'local_ts2_ui/converted/'+r['file']:hashlib.sha256((B/'local_ts2_ui/converted'/r['file']).read_bytes()).hexdigest() for r in manifest.values()})
report={'status':'PASS','checks':checks,'native_game_executed':False,'scope':'Original TS2 tracker geometry, original atlases, image composition and simulated native-layer contracts','files':hashes}
(B/'build/ui_tracker_audit.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print(json.dumps({k:v for k,v in report.items()if k!='files'}))
