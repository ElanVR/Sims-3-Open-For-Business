"""0.36.6 (customer menus on restaurant staff as in TS2) full replacement on the EXACT 0.36.5 package.

Replaces only the DLL and the 23 main STBL (two original TS2 labels added:
Pay Bill with amount, Give Up Seat). Every other resource stays byte-identical.
One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
from build_localization_stbl_0300 import read_table
from dbpf import read_resource
S=Path('D:/TS3_Modding_Build/OFB/restaurant_menus_0_36_6');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.6')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.5/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='2162c0062aa93811f77caa3d5e811dc816db7d80428aae784682b5a7c513ab25'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/restaurant/logic/RestaurantInteractions.cs','modules/restaurant/logic/RestaurantRules.cs','modules/shared/localization/OFBLocalization.cs'}
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return writer.digest(p)
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:sha(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.6.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 proof=read(S/'customer_menus_results.json');assert proof['passed']and all(n['rejected']for n in proof['negative_controls'])
 extra={};loc=read(S/'localization_manifest.json')
 for row in loc['resources']:
  key=row['type'],row['group'],row['instance'];p=S/row['file'];assert key in original and sha(p)==row['sha256'];extra[key]=p.read_bytes()
  old=read_table(read_resource(BASE,original[key]));new=read_table(extra[key]);assert len(new)==len(old)+row['added']and all(new[k]==v for k,v in old.items())
 assert len(extra)==23
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base={k:e for k,e in original.items()if k not in extra}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.6',package_sha256=sha(pending),assembly_sha256=dllhash,resources=count,replaced_resources=24,added_resources=0,
  unchanged_previous_resources=len(original)-24,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  targeted_tests=dict(customer_menus=dict(file=str(S/'customer_menus_results.json'),sha256=sha(S/'customer_menus_results.json'))),
  localized_messages=len(loc['messages']),locale_tables_changed=23,
  limits=['Tests simulate native boundaries; pie menus need in-game validation.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/RESTAURANTE_MENUS_CLIENTE_0_36_6.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL + 23 STBL replaced; previous resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
