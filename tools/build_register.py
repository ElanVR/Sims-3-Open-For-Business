"""Clone the user's native General Store register with separate catalog/script keys.

Requires the separately installed s3pi wrappers in build/object_tools. No game
file is modified. The private TS2 model retains native counter catalog/routing.
"""
from pathlib import Path
import argparse,json,subprocess,sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from package_mod import fnv
from dbpf import read_index,read_resource
BASE=Path(__file__).resolve().parents[1]

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--game-root',type=Path,required=True);args=parser.parse_args()
    source=args.game_root/'The Sims 3 World Adventures/GameData/Shared/Packages/FullBuildep1.package'
    entries={e[:3]:e for e in read_index(source)}
    native=BASE/'research/object_clone/native';native.mkdir(parents=True,exist_ok=True)
    objd=native/'GeneralRegister.objd';objk=native/'GeneralRegister.objk'
    objd.write_bytes(read_resource(source,entries[(0x319e4f1d,0x08000000,0x989790)]));objk.write_bytes(read_resource(source,entries[(0x02dc343f,0x08000000,0x989790)]))
    helpers=BASE/'build/object_tools';exe=helpers/'ObjectCatalogTool.exe'
    wrappers=['s3pi.CatalogResource.dll','s3pi.ObjKeyResource.dll','s3pi.Interfaces.dll','s3pi.Helpers.dll','s3pi.Settings.dll','System.Custom.dll']
    for name in wrappers:
        if not(helpers/name).exists():raise FileNotFoundError('Install the separate s3pi build dependency: '+name)
    subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/target:exe','/reference:System.Web.Extensions.dll','/out:'+str(exe)]+['/reference:'+str(helpers/n) for n in wrappers]+[str(BASE/'tools/ObjectCatalogTool.cs')],check=True)
    out=BASE/'local_ts3_register';keys={n:fnv('Elanvr.OpenForBusiness.CashRegister.'+n) for n in ['OBJD','OBJK','Name','Description']}
    model_record=next(o for o in json.loads((BASE/'local_ts3_trade_objects/manifest.json').read_text())['objects']if o['label']=='Register')
    model=model_record['model']
    raw=subprocess.check_output([str(exe),'clone',str(objd),str(objk),str(out),f"{keys['Name']:016X}",f"{keys['Description']:016X}",f"{keys['OBJK']:016X}",f'{model:016X}'],text=True)
    info=json.loads(raw);info.update(keys=keys,source_objd=[0x319e4f1d,0x08000000,0x989790],source_model=[0x736884f1,0x18000001,model],script_class='Sims3.Gameplay.Objects.ElanvrBusiness.BusinessRegister',model_provenance='Original local TS2 cash register; native TS3 catalog, counter routes and footprint')
    if 'registration'in model_record:info['registration']=model_record['registration']
    (out/'manifest.json').write_text(json.dumps(info,indent=2),encoding='utf8');print(json.dumps({'catalog':info['name'],'price':info['price'],'output':str(out)}))
if __name__=='__main__':main()
