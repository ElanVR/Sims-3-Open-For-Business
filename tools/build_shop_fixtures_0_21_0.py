"""Append private verified fixtures; preserve every prior resource except the script."""
from pathlib import Path
import sys,json,shutil,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource,write_dbpf,string_table,fnv
from verify_shop_fixtures_0_21_0 import inputs,FEATURES
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.20.0/Elanvr_OpenForBusiness_TS3.package');OLD_SHA='3c7dd02ce94672d81b612b2e36b09a943be0b0407024c24d165dea365f727bc0';OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.0')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return{k.replace(chr(92),'/'):v for k,v in d.items()}
def main():
 if sha(OLD)!=OLD_SHA:raise ValueError('Immutable baseline changed')
 dll=B/'build/Elanvr_OpenForBusiness.dll';compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/shop_fixtures_0_21_0_stamp.json').read_text(encoding='utf8'));report=B/'build/shop_fixtures_0_21_0_tests.json';tests=json.loads(report.read_text(encoding='utf8'));sources={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'src').glob('*.cs'))}
 if compiled['version']!='0.21.0.0'or norm(compiled['sources'])!=sources or compiled['assembly_sha256']!=sha(dll):raise ValueError('Stale compilation')
 if stamp['status']!='PASS'or stamp['assembly_sha256']!=sha(dll)or stamp['inputs']!=inputs()or stamp['report_sha256']!=sha(report):raise ValueError('Stale verification')
 expected={r['name']for r in json.loads((OLD.parent/'commercial_0_20_0_tests.json').read_text(encoding='utf8'))}|{n for n,*_ in FEATURES}
 if {r['name']for r in tests}!=expected or len(tests)!=len(expected)or any(r['exit_code']for r in tests):raise ValueError('Missing or failed suites')
 previous=norm(json.loads((OLD.parent/'compile_manifest.json').read_text(encoding='utf8'))['sources']);changed={k for k in previous if previous[k]!=sources.get(k)};added=set(sources)-set(previous)
 allowed={'src/'+n+'.cs'for n in ['Bootstrap','Registry','CommercialBusiness','Interactions','Market','ModRemoval','ClothingDiagnostics','CommercialObjects']};new_sources={'src/'+n+'.cs'for n in ['ShopFixtures','DisplayFood','FixtureMotion','BusinessCatalogCollection','FixtureCatalog']}
 if changed-allowed or added!=new_sources or set(previous)-set(sources):raise ValueError('Unexpected source changes '+str(changed)+' added '+str(added))
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};actual=dict(old);scripts=[k for k in old if k[0]==0x073faa07];assert len(scripts)==1;actual[scripts[0]]=script_resource(dll.read_bytes());new=set();manifests={}
 for folder in ['local_ts3_shop_fixtures','local_ts3_fixture_motion']:
  m=json.loads((B/folder/'manifest.json').read_text(encoding='utf8'));manifests[folder]=m
  for r in m['resources']:
   key=r['type'],r['group'],r['instance'];file=B/folder/r['file']
   if sha(file)!=r['sha256']or key in actual:raise ValueError('Invalid/conflicting '+r['file'])
   actual[key]=file.read_bytes();new.add(key)
 fix=json.loads((B/'local_ts3_car_display_fix/manifest.json').read_text(encoding='utf8'));manifests['local_ts3_car_display_fix']=fix;overrides=set()
 for r in fix['resources']:
  key=r['type'],r['group'],r['instance'];file=B/'local_ts3_car_display_fix'/r['file']
  if key not in old or hashlib.sha256(old[key]).hexdigest()!=r['previous_sha256']or sha(file)!=r['sha256']:raise ValueError('Invalid car display override')
  actual[key]=file.read_bytes();overrides.add(key)
 if {k[0]for k in overrides}!={0x8eaf13de,0xd3044521}or len(overrides)!=2:raise ValueError('Unexpected car display resource changes')
 strings=manifests['local_ts3_shop_fixtures']['strings'];root=fnv('Elanvr.OpenForBusiness.Fixtures.Strings')&0x00ffffffffffffff
 for language in [0,13,14]:
  key=0x220557da,0,root|(language<<56);assert key not in actual;actual[key]=string_table(strings);new.add(key)
 OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,raw)for k,raw in actual.items()]);readback={e[:3]:read_resource(package,e)for e in read_index(package)}
 if readback!=actual or set(readback)-set(old)!=new or set(old)-set(readback)or{k for k in old if old[k]!=readback[k]}!={scripts[0]}|overrides:raise ValueError('Independent resource preservation/readback failed')
 result=dict(version='0.21.0',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,package_sha256=sha(package),assembly_sha256=sha(dll),baseline_sha256=OLD_SHA,resources=len(actual),new_resources=len(new),previous_resources_byte_identical=len(old)-3,test_suites=len(tests),fixture_objects=22,visible_fixtures=18,collection_visible_objects=124,changed_original_meshes=0,changed_original_rigs=1,changed_original_slots=1,changed_original_clips=0,changed_original_jazz=0,changed_original_ui=0,game_controlled=False,saves_changed=False,changed_sources=sorted(changed),added_sources=sorted(added),limitations=['Native TS3 render/contact/routes/counter automatic corners require user game validation','Original TS2 grocery UI, facial morphs and sound channels are not converted','Native TS3 ingredients/prepared meals use existing retail escrow/checkout; additional pickups preserve the existing carry posture'])
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
 for name in ['compile_manifest.json','shop_fixtures_0_21_0_tests.json','shop_fixtures_0_21_0_stamp.json','fixture_runtime_tests.json','fixture_assets_audit.json','fixture_dds_audit.json','fixture_catalog.json','car_display_fix_audit.json']:shutil.copyfile(B/'build'/name,OUT/name)
 for folder,m in manifests.items():(OUT/(folder+'_manifest.json')).write_text(json.dumps(m,indent=2,ensure_ascii=False),encoding='utf8')
 shutil.copyfile(B/'docs/EXPOSITORES_0_21_0.md',OUT/'LEEME.md');shutil.copyfile(OLD.parent/'LEEME.md',OUT/'OBJETOS_COMERCIALES_0_20_0.md')
 for file in OLD.parent.glob('*.md'):
  if file.name!='LEEME.md':shutil.copyfile(file,OUT/file.name)
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  text=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('commercial_0_20_0','shop_fixtures_0_21_0').replace('0.20.0','0.21.0');(OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:result[k]for k in ['version','package_sha256','resources','new_resources','test_suites','previous_resources_byte_identical']},indent=2))
if __name__=='__main__':main()
