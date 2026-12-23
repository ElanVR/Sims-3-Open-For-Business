"""Append verified private commercial resources to the immutable 0.19.8 package."""
from pathlib import Path
import sys,json,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource,write_dbpf,string_table,fnv
from verify_commercial_0_20_0 import inputs,FEATURES
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.8/Elanvr_OpenForBusiness_TS3.package');OLD_SHA='631d46d7cc6edc5d75697762ba3c7cd1a0bafb71f2639b13593c51e045d464a4'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.20.0')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return{k.replace(chr(92),'/'):v for k,v in d.items()}
def main():
 if sha(OLD)!=OLD_SHA:raise ValueError('Immutable baseline changed')
 dll=B/'build/Elanvr_OpenForBusiness.dll';compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/commercial_0_20_0_stamp.json').read_text(encoding='utf8'));report=B/'build/commercial_0_20_0_tests.json';tests=json.loads(report.read_text(encoding='utf8'));sources={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'src').glob('*.cs'))}
 if compiled['version']!='0.20.0.0'or norm(compiled['sources'])!=sources or compiled['assembly_sha256']!=sha(dll):raise ValueError('Stale compilation')
 if stamp['status']!='PASS'or stamp['version']!='0.20.0'or stamp['assembly_sha256']!=sha(dll)or stamp['inputs']!=inputs()or stamp['report_sha256']!=sha(report):raise ValueError('Stale verification')
 expected={r['name']for r in json.loads((OLD.parent/'restaurant_0_19_8_tests.json').read_text(encoding='utf8'))}|{n for n,*_ in FEATURES}
 if {r['name']for r in tests}!=expected or len(tests)!=len(expected)or any(r['exit_code']for r in tests):raise ValueError('Missing or failed suites')
 previous=norm(json.loads((OLD.parent/'compile_manifest.json').read_text(encoding='utf8'))['sources']);changed={k for k in previous if previous[k]!=sources.get(k)};added=set(sources)-set(previous)
 allowed={'src/'+n+'.cs'for n in ['Bootstrap','BusinessModel','BusinessSession','CustomerDuty','CustomerIndicators','CustomerProductSelection','Market','Interactions','ClothingInteractions','RestaurantInteractions','ClothingDiagnostics','ModRemoval']}
 if changed-allowed or added!={'src/'+n+'.cs'for n in ['CommercialObjects','CommercialBusiness','TicketAdmissionRules','TicketAdmission']}or set(previous)-set(sources):raise ValueError('Unexpected source delta '+str(changed)+' added '+str(added))
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};actual=dict(old);scripts=[k for k in old if k[0]==0x073faa07]
 if len(scripts)!=1:raise ValueError('Unexpected script roots')
 actual[scripts[0]]=script_resource(dll.read_bytes());new=set();asset_manifests={}
 for folder in ['local_ts3_commercial_objects','local_ts3_commercial_animations']:
  m=json.loads((B/folder/'manifest.json').read_text(encoding='utf8'));asset_manifests[folder]=m
  for r in m['resources']:
   key=r['type'],r['group'],r['instance'];file=B/folder/r['file']
   if sha(file)!=r['sha256']or key in actual:raise ValueError('Invalid or conflicting resource '+r['file'])
   actual[key]=file.read_bytes();new.add(key)
 strings=asset_manifests['local_ts3_commercial_objects']['strings'];root=fnv('Elanvr.OpenForBusiness.Commercial.Strings')&0x00ffffffffffffff
 for language in [0,13,14]:
  key=0x220557da,0,root|(language<<56)
  if key in actual:raise ValueError('String table collision')
  actual[key]=string_table(strings);new.add(key)
 OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,raw)for k,raw in actual.items()]);readback={e[:3]:read_resource(package,e)for e in read_index(package)}
 if readback!=actual or set(readback)-set(old)!=new or set(old)-set(readback)or{k for k in old if old[k]!=readback[k]}!={scripts[0]}:raise ValueError('Independent package readback/preservation failed')
 result=dict(version='0.20.0',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,package_sha256=sha(package),assembly_sha256=sha(dll),baseline_sha256=OLD_SHA,resources=len(actual),new_resources=len(new),previous_resources_byte_identical=len(old)-1,test_suites=len(tests),commercial_objects=104,awning_styles=13,awning_modules=91,changed_original_meshes=0,changed_original_rigs=0,changed_original_clips=0,changed_original_jazz=0,changed_original_ui=0,game_controlled=False,saves_changed=False,changed_sources=sorted(changed),added_sources=sorted(added),limitations=asset_manifests['local_ts3_commercial_objects']['limitations']+asset_manifests['local_ts3_commercial_animations']['limitations']+['Initial admission price valuation uses existing mod shopping interest; TS3 mood replaces unavailable Comfort motive in renewal','Admission, rotation, object contact, routes and vehicle ownership require native TS3 user validation'])
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
 for name in ['compile_manifest.json','commercial_0_20_0_tests.json','commercial_0_20_0_stamp.json','commercial_admission_tests.json','commercial_vehicle_tests.json','commercial_assets_audit.json','commercial_dds_audit.json']:shutil.copyfile(B/'build'/name,OUT/name)
 for folder,m in asset_manifests.items():(OUT/(folder+'_manifest.json')).write_text(json.dumps(m,indent=2,ensure_ascii=False),encoding='utf8')
 shutil.copyfile(B/'docs/OBJETOS_COMERCIALES_0_20_0.md',OUT/'LEEME.md');shutil.copyfile(OLD.parent/'LEEME.md',OUT/'RESTAURANTE_0_19_8.md')
 for file in OLD.parent.glob('*.md'):
  if file.name!='LEEME.md':shutil.copyfile(file,OUT/file.name)
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  text=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('restaurant_0_19_8','commercial_0_20_0').replace('0.19.8','0.20.0');(OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:result[k]for k in ['version','package_sha256','resources','new_resources','test_suites','previous_resources_byte_identical']},indent=2))
if __name__=='__main__':main()
