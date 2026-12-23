"""0.36.4 (0.36.3 animation fixes) full replacement on the EXACT 0.36.2 package.

Same code/strings as 0.36.3 except the version; D1 clips now carry the
original paired IK, the seated base layer and corrected child/table props.

Replaces only the DLL and the 23 main STBL; ADDS the private 0.36.3 resources
(seated menu/glass/simmer scenes, original pot, D1 dining socials and props).
Every previous resource stays byte-identical. One complete .package; no DLL
in Overrides.
"""
from pathlib import Path
import sys,json,shutil,os,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
from build_localization_stbl_0300 import read_table
from dbpf import read_resource
S=Path('D:/TS3_Modding_Build/OFB/restaurant_parity_0_36_3');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.4')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.2/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='a8108209d357d13b7c2f8ca98865c438bc573df9078579395363a3dac32d5598'
ADDITIVE=[B/'local_ts3_restaurant_parity_0363',B/'local_ts3_dining_socials_0363']
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return writer.digest(p)
def proofs():
 out={}
 for name,path,check in [
  ('money',S/'tests_money/money_results.json',lambda d:d['status']=='PASS'),
  ('coordinator',S/'tests/coordinator.json',lambda d:d[0]['exit_code']==0),
  ('wait_cook',S/'tests_wait/wait_cook_results.json',lambda d:d['passed']),
  ('dining_socials',S/'tests_d1/d1_results.json',lambda d:d['passed'])]:
  d=read(path);assert check is None or check(d),name;out[name]=dict(file=str(path),sha256=sha(path))
 return out
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:sha(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);added=sorted(set(sources)-set(prior));removed=sorted(set(prior)-set(sources))
 assert not removed and set(added)=={'modules/restaurant/logic/RestaurantDiningSocials.cs','modules/restaurant/logic/RestaurantDiningSocialRules.cs'},(added,removed)
 writer.BASE=BASE;writer.VERSION='0.36.4.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 tests=proofs()
 extra={};loc=read(S/'localization_manifest.json')
 for row in loc['resources']:
  key=row['type'],row['group'],row['instance'];p=S/row['file'];assert key in original and sha(p)==row['sha256'];extra[key]=p.read_bytes()
  old=read_table(read_resource(BASE,original[key]));new=read_table(extra[key]);assert len(new)==len(old)+row['added']and all(new[k]==v for k,v in old.items())
 assert len(extra)==23
 additions=0
 for folder in ADDITIVE:
  m=read(folder/'manifest.json')
  for r in m['resources']:
   key=(r['type'],r['group'],r['instance']);p=folder/r['file'];raw=p.read_bytes()
   assert hashlib.sha256(raw).hexdigest()==r['sha256'],p
   assert key not in original and key not in extra,('collision',key,p)
   extra[key]=raw;additions+=1
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack({k:e for k,e in original.items()if k not in extra},extra,script,replacement,pending)
 count=writer.round_trip(pending,original,extra,script,replacement);assert count==len(original)+additions
 report=dict(status='PASS',version='0.36.4',package_sha256=sha(pending),assembly_sha256=dllhash,resources=count,replaced_resources=24,added_resources=additions,
  unchanged_previous_resources=len(original)-24,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=added,production_source_hashes=sources,targeted_tests=tests,localized_messages=len(loc['messages']),
  locale_tables_changed=23,additive_manifests=[str(f/'manifest.json')for f in ADDITIVE],
  limits=['Tests simulate native boundaries; menus, routes, SACS scenes, render and saves need in-game validation.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/RESTAURANTE_PARIDAD_0_36_3.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources;',additions,'added; DLL + 23 STBL replaced; previous resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
