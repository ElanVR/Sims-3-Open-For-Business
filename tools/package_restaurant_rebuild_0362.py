"""Full replacement; keep all pre-existing resources except DLL and 23 core STBL."""
from pathlib import Path
import sys,json,hashlib,shutil,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource,fnv
from dbpf import read_resource
from build_localization_stbl_0300 import read_table
S=Path('D:/TS3_Modding_Build/OFB/restaurant_rebuild_0_36_2');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.2')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.1/Elanvr_OpenForBusiness_TS3.package');BASEHASH='43f9a6650ed1fc4ae555ba450d4619872606a73c424a2f3ad06006556f1f9864'
EXPECTED={'Bootstrap.cs','RestaurantCourses.cs','RestaurantFlow.cs','RestaurantInteractions.cs','RestaurantModel.cs','RestaurantNative.cs','RestaurantPeers.cs','RestaurantService.cs','RestaurantServiceScenes.cs','OFBLocalization.cs','RestaurantCoupons.cs'}
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return writer.digest(p)
def freeze():
 files={B/r['new']for r in project.current_sources()};files.update([B/'docs/RESTAURANTE_FLUJO_ORIGINAL_0_36_2.md',B/'resources/localization/catalog.json']);files.update((B/'resources/localization/locales').glob('*.json'))
 for folder in ['tools','tests']:
  files.update(p for p in(B/folder).rglob('*')if p.is_file()and p.suffix in ('.py','.cs')and '__pycache__'not in p.parts)
 dump(S/'frozen_inputs.json',{p.relative_to(B).as_posix():sha(p)for p in sorted(files)})
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE);assert len(original)==7063
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes'];sources={r['new']:sha(B/r['new'])for r in project.current_sources()};assert set(sources)==set(prior) and len(sources)==284
 changed=[n for n,h in sources.items()if prior.get(n)!=h];assert {Path(n).name for n in changed}==EXPECTED,changed
 assert sha(BASE.with_suffix('.manifest.json'))==read(S/'base_reference.json')['manifest_sha256']
 proof=read(S/'tests/ordering.json');assert proof['status']=='PASS'and len(proof['negative_controls'])==4 and all(sha(B/'src'/n)==h for n,h in proof['sources'].items())
 coupon=read(S/'tests/coupons.json');assert coupon['status']=='PASS' and len(coupon['negative_controls'])==3 and sha(B/'src/RestaurantCoupons.cs')==coupon['production_sha256']
 carrier=read(S/'tests/coupon_carrier.json');assert carrier['status']=='PASS' and carrier['production_sha256']==coupon['production_sha256']
 greeting=read(S/'handshake_tests/report.json');assert greeting['status']=='PASS' and greeting['production_sha256']==sha(B/'src/RestaurantPeers.cs')
 binding=read(S/'tests/binding.json');assert binding['status']=='PASS' and binding['production_sha256']==sha(B/'src/RestaurantInteractions.cs')
 recipe=read(S/'tests/recipe_menu.json');assert recipe['status']=='PASS' and len(recipe['negative_controls'])==2 and all(sha(B/'src'/n)==h for n,h in recipe['sources'].items())
 writer.BASE=BASE;writer.VERSION='0.36.2.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 extra={};loc=read(S/'localization_manifest.json')
 for row in loc['resources']:
  key=row['type'],row['group'],row['instance'];p=S/row['file'];assert key in original and sha(p)==row['sha256'];extra[key]=p.read_bytes()
  old=read_table(read_resource(BASE,original[key]));new=read_table(extra[key]);assert len(new)==len(old)+6 and all(new[k]==v for k,v in old.items())
 assert len(extra)==23
 for name in ['ElanvrOFB0340HandshakeAdult','ElanvrOFB0340HandshakeChild']:assert (0x02d5df13,0,fnv(name))in original
 frozen=read(S/'frozen_inputs.json');assert all(sha(B/n)==h for n,h in frozen.items())
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack({k:e for k,e in original.items()if k not in extra},extra,script,replacement,pending);count=writer.round_trip(pending,original,extra,script,replacement);assert count==7063
 assert all(sha(B/n)==h for n,h in frozen.items())
 report=dict(status='PASS',version='0.36.2',package_sha256=sha(pending),assembly_sha256=dllhash,resources=count,replaced_resources=24,added_resources=0,unchanged_previous_resources=7039,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,changed_source_files=changed,production_source_hashes=sources,visitor_tests=proof,coupon_tests=coupon,coupon_carrier_tests=carrier,greeting_tests=greeting,binding_tests=binding,recipe_menu_tests=recipe,localized_messages=6,locale_tables_changed=23,other_locale_tables_unchanged=69,all_models_clips_jazz_unchanged=True,frozen_inputs_sha256=sha(S/'frozen_inputs.json'))
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];assert os.path.samefile(src,B/r['old']);dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in ['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 shutil.copy2(B/'docs/RESTAURANTE_FLUJO_ORIGINAL_0_36_2.md',R/'LEEME.md');dump(S/'delivery.json',report)
 print('PASS: 7063 resources, 7039 byte-identical; DLL and 23 main STBL updated; 59 suites.');print(report['package_sha256'])
if __name__=='__main__':
 if '--freeze' in sys.argv:freeze()
 else:main()
