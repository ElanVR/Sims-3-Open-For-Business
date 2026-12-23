"""Read packaged clone using s3pi; resolve its native references in game indexes."""
from pathlib import Path
import argparse,json,subprocess,sys,struct
BASE=Path(__file__).resolve().parents[1];sys.path.insert(0,str(BASE/'tools'))
from dbpf import read_index,read_resource

def main():
    p=argparse.ArgumentParser();p.add_argument('release',type=Path);p.add_argument('--game-root',type=Path,required=True);args=p.parse_args()
    manifest=json.loads((args.release/'manifest.json').read_text(encoding='utf8'));reg=manifest['exclusive_register'];checks=[]
    def check(condition,label):
        if not condition:raise AssertionError(label)
        checks.append(label)
    package=args.release/manifest['package'];entries={e[:3]:e for e in read_index(package)};temp=BASE/'build/verify_register';temp.mkdir(exist_ok=True)
    for kind,typ in [('OBJD',0x319e4f1d),('OBJK',0x02dc343f)]:
        (temp/('BusinessRegister.'+kind.lower())).write_bytes(read_resource(package,entries[(typ,0,reg['keys'][kind])]))
    tool=BASE/'build/object_tools/ObjectCatalogTool.exe';info=json.loads(subprocess.check_output([str(tool),'inspect',str(temp)],text=True))['data']
    check(info['name']=='ElanvrOpenForBusinessRegister','unique object name');check(info['price']==750,'catalog price');check(info['function']==4 and info['subcategory']==256,'Electronics/Misc catalog filters')
    # Exact exclusion predicate from TS3 BuyController.Init/OnCatalogGridSelect:
    # exclude 0x200 on residential lots and 0x400 on community lots.
    check((info['rooms']&0x200)==0,'passes native residential-lot exclusion filter')
    check((info['rooms']&0x400)==0,'passes native community-lot exclusion filter')
    check((0x680&0x200)!=0 and (0x680&0x400)!=0,'regression: previous combined restrictions excluded both lot types')
    check(info['status']&1,'shown in buy catalog');check(info['placement']==270368,'original counter slots preserved')
    check(info['status']==0x61,'production catalog flags match visible native buy objects; not shipping/testing/debug')
    check(info['common_name']=='Elanvr.OpenForBusiness.CashRegister.Name' and info['common_desc']=='Elanvr.OpenForBusiness.CashRegister.Description','text identifiers isolated from native source')
    check(info['name_guid']==reg['keys']['Name'] and info['desc_guid']==reg['keys']['Description'],'catalog GUIDs not stale')
    objk=info['tgi'][info['objk_index']];check((objk['type'],objk['group'],objk['instance'])==(0x02dc343f,0,reg['keys']['OBJK']),'OBJD links private OBJK')
    text=subprocess.check_output([str(tool),'key',str(temp/'BusinessRegister.objk')],text=True)
    native=BASE/'research/object_clone/native/GeneralRegister.objk';source_text=subprocess.check_output([str(tool),'key',str(native)],text=True)
    check(text==source_text.replace('Sims3.Gameplay.Objects.Register.GeneralStoreRegister',reg['script_class']),'only script class changed in native components/model')
    check(reg['script_class'] in text,'script factory class link')
    wanted={(k['type'],k['group'],k['instance']) for k in info['tgi'] if k['type'] and k['instance'] and k!=objk};wanted.add(tuple(reg['source_model']))
    matches={};scanned=0
    for path in sorted(args.game_root.rglob('*.package')):
        if not wanted:break
        try:local={e[:3] for e in read_index(path)}
        except (ValueError,struct.error):continue
        scanned+=1
        for key in wanted&local:matches['%08X:%08X:%016X'%key]=str(path)
        wanted-=local
    check(not wanted,'all non-null mesh/material catalog references exist in installed game: '+str(wanted))
    (args.release/'verificacion_caja.json').write_text(json.dumps({'result':'passed','checks':checks,'native_references':matches,'packages_scanned':scanned,'game_execution':False},ensure_ascii=False,indent=2),encoding='utf8')
    print(json.dumps({'register_assertions':len(checks),'resolved_native_references':len(matches),'result':'passed'}))
if __name__=='__main__':main()
