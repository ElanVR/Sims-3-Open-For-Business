"""Check serialized object animation capabilities against native TS3 objects.

Reads real OBJK/RIG resources, optionally from the assembled package. This
checks the engine capability declarations which an FK mesh preview cannot test.
It is not an in-game execution test.
"""
import argparse,io,json,struct,hashlib,sys
from pathlib import Path
from build_trade_objects import BASE,SkeletonRig
from s3py.helpers import FNV32
from clip_verify import read_clip
from dbpf import read_index,read_resource
sys.path.insert(0,str(BASE))
from package_mod import fnv

ANIMATION=0xee17c6ad;SACS=0x3ae9a8e7

def components(raw):
    if struct.unpack_from('<I',raw)[0]!=7:raise ValueError('Unknown OBJK format')
    count=raw[12]
    return list(struct.unpack_from('<'+'I'*count,raw,13))

def verify(objects_dir=BASE/'local_ts3_trade_objects',register_key=BASE/'local_ts3_register/BusinessRegister.objk',animations_dir=BASE/'local_ts3_trade_animations',package=None):
    checks=0
    def check(ok,message):
        nonlocal checks
        if not ok:raise AssertionError(message)
        checks+=1
    native_key=(BASE/'research/register_port/NativeAnimatedLitterBox.objk').read_bytes()
    native_rig_raw=(BASE/'research/register_port/NativeAnimatedLitterBox.rig').read_bytes()
    native_components=components(native_key);native_rig=SkeletonRig();native_rig.read(io.BytesIO(native_rig_raw))
    check(ANIMATION in native_components and SACS in native_components,'native animated object supplies both engine components')
    native_flags={b.flags for b in native_rig.bones}
    check(native_flags=={0x23},'native non-mirrored object bone policy')
    check(all(b.opposite is b for b in native_rig.bones),'native non-mirrored bone counterpart is self')
    entries={e[:3]:e for e in read_index(package)}if package else None
    def resource(t,g,i,file):
        if entries is None:return Path(file).read_bytes()
        key=(t,g,i);check(key in entries,'assembled package has '+str(key));return read_resource(package,entries[key])
    objects=json.loads((objects_dir/'manifest.json').read_text())['objects'];byactor={};summary=[]
    for o in objects:
        label=o['label'];is_register=label=='Register'
        key_instance=fnv('Elanvr.OpenForBusiness.CashRegister.OBJK')if is_register else o['keys']['OBJK']
        key_raw=resource(0x02dc343f,0,key_instance,register_key if is_register else objects_dir/(label+'.objk'))
        actual=components(key_raw)
        check(actual.count(ANIMATION)==1 and actual.count(SACS)==1,label+' has native Animation/Sacs exactly once')
        check(actual==native_components,label+' uses native component initialization order')
        raw=resource(0x8eaf13de,0,o['model'],objects_dir/(label+'.rig'));rig=SkeletonRig();rig.read(io.BytesIO(raw))
        check(all(b.flags==0x23 for b in rig.bones),label+' preserves native object translation/rotation flags')
        check(all(b.opposite is b for b in rig.bones),label+' has valid self-counterparts')
        hashes={FNV32.hash(b.name):b for b in rig.bones};check(len(hashes)==len(rig.bones),label+' unique bone hashes')
        check(all(p['hash']in hashes for p in o['palette']),label+' every weighted mesh bone exists in rig')
        byactor.update({a:hashes for a in {'Register':['register'],'Clipboard':['clipboard'],'Pen':['pen'],'Cash':['customerCash','cashierCash']}[label]})
        summary.append(dict(object=label,components=actual,bones=len(rig.bones),bone_flags=sorted({b.flags for b in rig.bones})))
    animations=json.loads((animations_dir/'manifest.json').read_text());object_clips=0
    for c in animations['clips']:
        if not c['source'].startswith('o2'):continue
        raw=resource(c['type'],c['group'],c['instance'],animations_dir/c['file']);clip=read_clip(raw)
        check(clip['actor']in byactor,'object CLIP actor has a real rig')
        hashes=byactor[clip['actor']]
        for bone,kind in clip['curves']:
            check(bone in hashes,'object track hash exists in its active rig')
            check(hashes[bone].flags==0x23,'object track targets a native-enabled bone')
        object_clips+=1
    check(object_clips>0,'object animation clips inspected')
    register_sha=hashlib.sha256(resource(0x02dc343f,0,fnv('Elanvr.OpenForBusiness.CashRegister.OBJK'),register_key)).hexdigest()
    return dict(assertions=checks,objects=summary,object_clips=object_clips,from_package=bool(package),register_objk_sha256=register_sha,native_reference=dict(objk_sha256=hashlib.sha256(native_key).hexdigest(),rig_sha256=hashlib.sha256(native_rig_raw).hexdigest()),in_game_tested=False)

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--objects-dir',type=Path,default=BASE/'local_ts3_trade_objects');parser.add_argument('--register-key',type=Path,default=BASE/'local_ts3_register/BusinessRegister.objk');parser.add_argument('--animations-dir',type=Path,default=BASE/'local_ts3_trade_animations');parser.add_argument('--package',type=Path);args=parser.parse_args()
    print(json.dumps(verify(args.objects_dir,args.register_key,args.animations_dir,args.package),indent=2))
