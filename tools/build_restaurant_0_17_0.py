"""Incremental restaurant candidate; verified 0.16 baseline stays recoverable."""
from pathlib import Path
import hashlib,json,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import script_resource,write_dbpf
from dbpf import read_index,read_resource
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.16.0/Elanvr_OpenForBusiness_TS3.package')
SHA='267428d8a006c68948b39708fda487c5194d8a0e2810d173e41df8d593404004'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.0')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return {k.replace('\\','/'):v for k,v in d.items()}
def main():
 if digest(OLD)!=SHA:raise ValueError('Baseline package changed')
 compile=json.loads((B/'build/compile_manifest.json').read_text());stamp=json.loads((B/'build/verification_stamp.json').read_text());reports=json.loads((B/'build/test_report.json').read_text())
 sources={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'src').glob('*.cs'))}
 tests={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'tests').glob('*'))if p.suffix in ('.cs','.py','.tsv')}
 dll=B/'build/Elanvr_OpenForBusiness.dll'
 if compile['version']!='0.17.0.0' or norm(compile['sources'])!=sources or compile['assembly_sha256']!=digest(dll):raise ValueError('Source/assembly mismatch')
 if stamp['assembly_sha256']!=digest(dll) or norm(stamp['tests'])!=tests or stamp['report_sha256']!=digest(B/'build/test_report.json'):raise ValueError('Changed verification inputs')
 if len(reports)!=72 or any(r['exit_code']for r in reports):raise ValueError('Required 72 suites did not pass')
 required={'RestaurantBatchProductionTests','RestaurantTipProductionTests','RestaurantCourseProductionTests','RestaurantCompletionResourceAudit'}
 if not required<={r['name']for r in reports}:raise ValueError('Missing new production-method suites')
 previous=norm(json.loads((OLD.parent/'compile_manifest.json').read_text())['sources'])
 allowed={'src/'+n+'.cs'for n in ['Bootstrap','RestaurantAccounting','RestaurantDiagnostics','RestaurantFlow','RestaurantInteractions','RestaurantMenu','RestaurantModel','RestaurantNative','RestaurantReception']}
 expected_added={'src/'+n+'.cs'for n in ['RestaurantBatchRules','RestaurantCourses','RestaurantPeers','RestaurantServerPractice','RestaurantService','RestaurantServiceScenes','RestaurantSocialEvents']}
 changed={k for k in previous if previous[k]!=sources.get(k)};added=sources.keys()-previous.keys()
 if changed!=allowed or added!=expected_added:raise ValueError('Unexpected source scope '+str(changed|added))
 protected=['Checkout.cs','CheckoutScene.cs','CheckoutResult.cs','ShoppingBagPosture.cs','TradeAnimationSession.cs']
 for n in protected:
  if sources['src/'+n]!=previous['src/'+n]:raise ValueError('Protected source changed '+n)
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};new=dict(old);scripts=[k for k in old if k[0]==0x073faa07]
 if len(scripts)!=1:raise ValueError('Unexpected script count')
 script=scripts[0];new[script]=script_resource(dll.read_bytes())
 assets=json.loads((B/'local_ts3_restaurant_completion/manifest.json').read_text());keys=set();overlaps=set()
 for r in assets['resources']:
  p=B/'local_ts3_restaurant_completion'/r['file'];key=r['type'],r['group'],r['instance']
  if key in keys or digest(p)!=r['sha256']:raise ValueError('Stale or duplicate scene resource '+r['file'])
  if key in old:overlaps.add(r['file'])
  keys.add(key);new[key]=p.read_bytes()
 if overlaps!={'Stove.rig','Stove.rslt'}:raise ValueError('Only additive stove rig and slots may overlap baseline')
 if len(keys)!=232 or len(assets['clips'])!=164:raise ValueError('Unexpected restaurant resource count')
 if {k for k in old if new[k]!=old[k]}-{script}-keys:raise ValueError('Unrelated baseline asset changed')
 audit=json.loads((B/'build/restaurant_completion_audit.json').read_text())
 if audit['status']!='PASS' or audit['resources']!=232 or audit['clips']!=164:raise ValueError('Missing serialized-resource audit')
 OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,v)for k,v in new.items()])
 actual={e[:3]:read_resource(package,e)for e in read_index(package)}
 if actual!=new:raise ValueError('Package readback differs')
 manifest=dict(version='0.17.0',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=digest(package),assembly_sha256=digest(dll),previous_sha256=SHA,
  resources=len(actual),test_suites=len(reports),restaurant_clips=164,restaurant_resources=232,restaurant_resource_checks=audit['checks'],
  previous_resources_byte_identical=sum(new[k]==v for k,v in old.items()),changed_non_script_resources=sum(new[k]!=v for k,v in old.items()if k!=script),new_resources=len(new.keys()-old.keys()),
  changed_sources=sorted(changed),new_sources=sorted(added),protected_sources=protected,game_controlled=False,saves_changed=False,
  features=['Group preparation and waiter service with original tray/dome/spoon/shaker/water glass meshes, skins and animations',
   'Original kitchen object markers trigger actual tray readiness; original service event 131 places exact real food plates',
   'All selected dishes are physically served before any group member starts eating',
   'Original welcome, seated menu/water, tips, paired tray-drop and caught-diner body scenes',
   'Native TS3 real queue-head synchronization for paired scenes; owned props and carry driver cleanup',
   'Actual native dining wishes/events after food consumption, once per visit',
   'Original waiter practice table adapted to native Athletic points',
   'Multiple courses retain exact earlier unpaid prices; waiter clears existing plates before next course',
   'Persisted receipts prevent repeated bills, supply costs, tips and tray-drop consequences',
   'Existing retail, clothing, badge and UI resources byte-identical; only additive stove rig/slots replaced'],
  limitations=['Not executed in TS3; routing, SACS, prop anchoring, group synchronization and save/load require runtime validation',
   'Original voice/audio and facial morph channels are not converted',
   'Original TS2 date score, wants/fears and memory token system is not fully emulated; native TS3 dining events are used',
   'Native TS3 eating and dish cleanup, recipes, traits, skill gain and mood/Comfort adaptation remain',
   'Child tray-drop reaction is adapted from the original adult scene onto the child skeleton',
   'Existing persisted pre-0.17 visits keep legacy service until they finish; new visits opt into original group scenes'])
 (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf8')
 for name in ('compile_manifest.json','verification_stamp.json','test_report.json','restaurant_completion_audit.json'):shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'local_ts3_restaurant_completion/manifest.json',OUT/'restaurant_asset_manifest.json')
 shutil.copyfile(B/'docs/RESTAURANTE_0_17_0.md',OUT/'LEEME.md');shutil.copyfile(B/'docs/INVESTIGACION_RESTAURANTE_0_17_0.md',OUT/'INVESTIGACION.md')
 for name in ('Recoger_diagnostico.cmd','Recoger_diagnostico.ps1'):
  content=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('badges_0_16_0','restaurant_0_17_0').replace('0.16.0','0.17.0')
  (OUT/name).write_text(content,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:manifest[k]for k in ['version','sha256','assembly_sha256','resources','test_suites','new_resources','changed_non_script_resources','previous_resources_byte_identical']},indent=2))
if __name__=='__main__':main()
