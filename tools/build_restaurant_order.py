"""Selective TS2 take-order ANIM conversion, with independent private IDs.

Imports the original dining pad and shared TS2 pen under restaurant-only IDs.
Does not regenerate or overwrite validated checkout/carry resources.
"""
import hashlib,json,sys,inspect,struct
from pathlib import Path
from ts2_reader import Package
from animation_retarget import BASE
sys.path.insert(0,str(BASE))
from package_mod import fnv
import build_trade_animations as trade
import build_trade_objects as objects
import restaurant_motion

SOURCES=BASE/'research/restaurant_native/order_sources'
OUT=BASE/'local_ts3_restaurant_order'
ASSETS=BASE/'research/restaurant_native/order_assets'

def extract_props():
    ASSETS.mkdir(exist_ok=True);root=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP3/TSData/Res/3D');records=[]
    for filename,typ,key,name in [
        ('Objects02.package',0x49596978,0x3b66f2d5ff6f97ac,'accessoryrestaurantcheck_surface_txmt'),
        ('Objects03.package',0xac4f8687,0x49c83d23ffe5d45e,'accessoryRestaurantCheck_root_rot_gmdc'),
        ('Objects05.package',0xe519c933,0xf28d73e9ff625631,'accessoryRestaurantCheck_cres'),
        ('Objects06.package',0x1c4a276c,0xb1597018ffb2f353,'accessoryrestaurantcheck-surface_txtr'),
        ('Objects07.package',0xed534136,0x06c0e7d1ff7839c9,'accessoryrestaurantcheck-surface0_lifo')]:
        package=Package(root/filename);entry=next(e for e in package.entries if e[:3]==(typ,0x1c0532fa,key));raw=package.read(entry)
        if name.lower().encode()not in raw.lower():raise ValueError('Wrong original restaurant prop resource')
        file=f'{typ:08X}_1C0532FA_{key:016X}.bin';(ASSETS/file).write_bytes(raw)
        records.append(dict(package=str(root/filename),tgi=list(entry[:3]),name=name,file=file,sha256=hashlib.sha256(raw).hexdigest()))
    # The TS2 event creates GUID 6DC13E11, the shared accessoryPen, and
    # GUID 6F75034B, accessoryRestaurantCheck. The pad is not a clipboard.
    for r in json.loads((BASE/'research/register_port/assets.json').read_text(encoding='utf8')):
        if r['name'].lower().startswith('accessorypen'):
            raw=(BASE/'research/register_port'/r['file']).read_bytes();(ASSETS/r['file']).write_bytes(raw);records.append(dict(r,sha256=hashlib.sha256(raw).hexdigest()))
    (ASSETS/'assets.json').write_text(json.dumps(records,indent=2),encoding='utf8')

def original(name):
    r=next(r for r in json.loads((ASSETS/'assets.json').read_text(encoding='utf8'))if r['name'].lower()==name.lower())
    return ASSETS/r['file']

def extract():
    SOURCES.mkdir(parents=True,exist_ok=True)
    catalogue=json.loads((BASE/'research/animations/ts2_catalog.json').read_text())
    items=[r for r in catalogue if 'takeorder' in r['name'].lower()]
    package=None;path=None
    for r in items:
        if path!=r['package']:path=r['package'];package=Package(path)
        tgi=tuple(int(v,16) for v in r['tgi'])
        raw=package.read(next(e for e in package.entries if e[:3]==tgi))
        if hashlib.sha256(raw).hexdigest()!=r['sha256']:raise ValueError('Source changed: '+r['name'])
        (SOURCES/(r['name']+'.bin')).write_bytes(raw)
    (SOURCES/'sources.json').write_text(json.dumps(items,indent=2))

def main():
    extract();extract_props();OUT.mkdir(exist_ok=True)
    objects.OUT=OUT;objects.original=original
    pad=objects.build_one('RestaurantNotepad','accessoryRestaurantCheck_cres','accessoryRestaurantCheck_root_rot_gmdc',objects.texture('accessoryrestaurantcheck-surface_txtr'))
    pen=objects.build_one('RestaurantPen','accessoryPen_cres','accessoryPen_root_rot_gmdc',objects.texture('accessorypen_txtr'))
    props=[pad,pen];prop_resources=[r for o in props for r in o['resources']]
    raw=struct.pack('<II',1,len(props))+b''.join(struct.pack('<QQ',fnv(o['name']),o['keys']['OBJD'])for o in props)
    (OUT/'RestaurantOrderProps.ngmp').write_bytes(raw);prop_resources.append(dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OpenForBusiness.Restaurant.Order.Products'),file='RestaurantOrderProps.ngmp',sha256=hashlib.sha256(raw).hexdigest()))
    trade.A=SOURCES;trade.OUT=OUT;trade.CACHE={};trade.RESOURCES=[];trade.CLIPS=[]
    trade.original=original;trade.source_pose=restaurant_motion.source_pose
    trade.CONVERSION_FINGERPRINT=hashlib.sha256((trade.CONVERSION_FINGERPRINT+hashlib.sha256(Path(restaurant_motion.__file__).read_bytes()).hexdigest()).encode()).hexdigest()
    code=inspect.getsource(trade.object_clip).replace("'Cash':'cashRegisterBills_cres'","'Cash':'cashRegisterBills_cres','RestaurantNotepad':'accessoryRestaurantCheck_cres','RestaurantPen':'accessoryPen_cres'")
    exec(code,trade.__dict__)
    graphs=[]
    for tier in ('lowScale','upScale'):
        source='a-takeOrder-'+tier;duration=trade.source(source)['duration_ms']
        states={'Enter':{},'Start':{
            'x':trade.body_clip(source,'x',duration=duration),
            'clipboard':trade.object_clip('o2a-takeOrder-'+tier+'-notepad','RestaurantNotepad','clipboard','l_hand_grip',duration=duration),
            'pen':trade.object_clip('o2a-takeOrder-'+tier+'-pen','RestaurantPen','pen','r_hand_grip',duration=duration)},'Exit':{}}
        name='ElanvrOFBRestaurantOrder'+('High'if tier=='upScale'else'Low')
        raw=trade.graph(name,['x','clipboard','pen'],states);file=name+'.jazz';(OUT/file).write_bytes(raw)
        trade.RESOURCES.append(dict(type=0x02d5df13,group=0,instance=fnv(name),file=file,name=name,sha256=hashlib.sha256(raw).hexdigest()))
        graphs.append(dict(name=name,duration_ms=duration,phase='Start',events=[101,111,102,112]))
    manifest=dict(resources=prop_resources+trade.RESOURCES,objects=props,clips=trade.CLIPS,graphs=graphs,
        sources=json.loads((SOURCES/'sources.json').read_text()),in_game_tested=False,
        object_reuse='Original TS2 accessoryRestaurantCheck and shared accessoryPen; private restaurant instances, original take-order object clips and grip transforms.',
        limitations=['Original facial/sound channels not converted','Retarget interpolation remains the validated trade converter reconstruction; this take-order animation needs game comparison'])
    (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2))
    print('Restaurant order resources:',len(manifest['resources']))

if __name__=='__main__':main()
