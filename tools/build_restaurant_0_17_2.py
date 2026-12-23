"""Package only scoped service-cycle/hand-contact changes against 0.17.1."""
from pathlib import Path
import hashlib,json,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import script_resource,write_dbpf
from dbpf import read_index,read_resource
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.1/Elanvr_OpenForBusiness_TS3.package')
SHA='8cc0b8d953736336ff9ea45261293af0caaaa51ab898c4cbb84fb8fb3b502cd2'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.2')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return{k.replace('\\','/'):v for k,v in d.items()}
def main():
 if sha(OLD)!=SHA:raise ValueError('Changed immutable 0.17.1 baseline')
 compiled=json.loads((B/'build/compile_manifest.json').read_text());stamp=json.loads((B/'build/verification_stamp.json').read_text());tests=json.loads((B/'build/test_report.json').read_text());dll=B/'build/Elanvr_OpenForBusiness.dll'
 sources={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'src').glob('*.cs'))};inputs={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'tests').glob('*'))if p.suffix in('.cs','.py','.tsv')}
 if compiled['version']!='0.17.2.0'or norm(compiled['sources'])!=sources or compiled['assembly_sha256']!=sha(dll):raise ValueError('Stale compiled inputs')
 if stamp['assembly_sha256']!=sha(dll)or norm(stamp['tests'])!=inputs or stamp['report_sha256']!=sha(B/'build/test_report.json'):raise ValueError('Stale verification inputs')
 if len(tests)!=75 or any(t['exit_code']for t in tests):raise ValueError('Required 75 suites did not pass')
 required={'RestaurantServiceCycleTests','RestaurantGripContactTests','RestaurantPropLinkTests','RestaurantBatchProductionTests','RestaurantSeatedTests'}
 if not required<={t['name']for t in tests}:raise ValueError('Missing relevant production/asset regression tests')
 previous=norm(json.loads((OLD.parent/'compile_manifest.json').read_text())['sources']);changed={k for k in previous if previous[k]!=sources.get(k)}
 if changed!={'src/'+n+'.cs'for n in['Bootstrap','RestaurantDiagnostics','RestaurantNative','RestaurantServiceScenes']}or previous.keys()!=sources.keys():raise ValueError('Unexpected managed source scope '+str(changed))
 assets=B/'local_ts3_restaurant_completion';m=json.loads((assets/'manifest.json').read_text());old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};new=dict(old);scripts=[k for k in old if k[0]==0x073faa07]
 if len(scripts)!=1:raise ValueError('Unexpected script count')
 script=scripts[0];new[script]=script_resource(dll.read_bytes());files={}
 for r in m['resources']:
  key=r['type'],r['group'],r['instance'];p=assets/r['file']
  if sha(p)!=r['sha256']:raise ValueError('Stale resource '+r['file'])
  new[key]=p.read_bytes();files[key]=r['file']
 expected={'ElanvrOFBRestaurantSeated'+kind+suffix+'.jazz'for kind in('Menu','Water')for suffix in('','Bar','Child','ChildBar')}|{'ElanvrOFBRestaurantCook1.jazz'}|{'a_elanvrOFB_industrialStove_cook_version'+str(v)+'_x.clip'for v in(1,2,3)}
 delta={k for k in old if new[k]!=old[k]and k!=script};added=set(new)-set(old)
 if{files[k]for k in delta}!=expected:raise ValueError('Unexpected changed assets '+str({files.get(k,k)for k in delta}))
 if{files[k]for k in added}!={'a2o_elanvrOFB_industrialStove_spiceShaker_lh_shakerCook1.clip','c2o_elanvrOFB_industrialStove_spiceShaker_lh_shakerCook1.clip'}:raise ValueError('Unexpected added assets')
 audits={name:json.loads((B/'build'/name).read_text())for name in['restaurant_service_cycle_audit.json','restaurant_grip_contact_audit.json','restaurant_prop_link_audit.json','restaurant_completion_audit.json']}
 if any(a['status']!='PASS'for a in audits.values()):raise ValueError('Failed detailed regression audit')
 if audits['restaurant_prop_link_audit.json']['asset_manifest_sha256']!=sha(assets/'manifest.json'):raise ValueError('Prop proxy audit stale')
 OUT.mkdir(exist_ok=True,parents=True);pkg=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(pkg,[(*k,v)for k,v in new.items()]);actual={e[:3]:read_resource(pkg,e)for e in read_index(pkg)}
 if actual!=new:raise ValueError('Packed resource readback mismatch')
 result=dict(version='0.17.2',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=sha(pkg),assembly_sha256=sha(dll),previous_sha256=SHA,resources=len(actual),test_suites=len(tests),new_resources=len(added),changed_non_script_resources=len(delta),previous_resources_byte_identical=sum(old[k]==actual[k]for k in old),changed_sources=sorted(changed),changed_assets=sorted(expected),added_assets=sorted(files[k]for k in added),game_controlled=False,saves_changed=False,
  diagnostic_input='D:/TS3_Modding_Diagnostics/restaurant_0_17_1/20261015_231745_464.zip',
  features=['Original variant-one spoon right/shaker left with original left-hand prop pose','Finite seated menu/water phases, then original stop/put-away before queued native eating','External kitchen grips recalibrated for canonical native CAS hand slot and BOND','Explicit seated scene start/end diagnostic events'],
  limitations=['No game simulation executed; candidate still requires user runtime validation','Source arm contacts are clamped to native segment reach, never stretched; largest remaining canonical sample 1.75 cm on variant-three right arm','Visual contact varies with CAS body morphs','Existing facial/audio limitations remain'])
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
 for name in['compile_manifest.json','test_report.json','verification_stamp.json']+list(audits):shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(assets/'manifest.json',OUT/'restaurant_asset_manifest.json');shutil.copyfile(B/'docs/RESTAURANTE_0_17_2.md',OUT/'LEEME.md')
 for name in['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  text=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('restaurant_0_17_1','restaurant_0_17_2').replace('0.17.1','0.17.2');(OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:result[k]for k in['version','sha256','assembly_sha256','resources','test_suites','new_resources','changed_non_script_resources','previous_resources_byte_identical']},indent=2))
if __name__=='__main__':main()
