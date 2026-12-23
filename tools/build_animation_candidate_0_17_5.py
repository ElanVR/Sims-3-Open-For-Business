"""Package verified native handoff/blend changes against immutable 0.17.4."""
from pathlib import Path
import hashlib,json,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource,write_dbpf
from verify_animation_transitions_0_17_5 import inputs,CASES,EXTRAS
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.4/Elanvr_OpenForBusiness_TS3.package')
SHA='ed7304a58645b6a026418645f6b4f7913da65de56d021a47fd313d9f494f7ff8'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.5')

def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return{k.replace('\\','/'):v for k,v in d.items()}

def main():
 if sha(OLD)!=SHA:raise ValueError('Changed immutable 0.17.4 baseline')
 compiled=json.loads((B/'build/compile_manifest.json').read_text());stamp=json.loads((B/'build/animation_transitions_0_17_5_stamp.json').read_text());tests=json.loads((B/'build/animation_transitions_0_17_5_tests.json').read_text());dll=B/'build/Elanvr_OpenForBusiness.dll'
 sources={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'src').glob('*.cs'))}
 if compiled['version']!='0.17.5.0'or norm(compiled['sources'])!=sources or compiled['assembly_sha256']!=sha(dll):raise ValueError('Stale compiled inputs')
 if stamp['status']!='PASS'or stamp['assembly_sha256']!=sha(dll)or stamp['inputs']!=inputs()or stamp['report_sha256']!=sha(B/'build/animation_transitions_0_17_5_tests.json'):raise ValueError('Stale focused verification')
 if len(tests)!=21 or any(t['exit_code']for t in tests)or{t['name']for t in tests}!=CASES|{name for name,file in EXTRAS}:raise ValueError('Required focused suites missing/failed')
 previous=norm(json.loads((OLD.parent/'compile_manifest.json').read_text())['sources']);changed={k for k in previous if previous[k]!=sources.get(k)};added=set(sources)-set(previous)
 if changed!={'src/'+n+'.cs'for n in['Bootstrap','RestaurantDiagnostics','RestaurantNative','RestaurantReception','RestaurantServiceScenes']}or added!={'src/RestaurantAnimationBridge.cs'}or set(previous)-set(sources):raise ValueError('Unexpected source scope '+str(changed)+str(added))
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};new=dict(old);scripts=[k for k in old if k[0]==0x073faa07]
 if len(scripts)!=1:raise ValueError('Unexpected script count')
 script=scripts[0];new[script]=script_resource(dll.read_bytes());assets=B/'local_ts3_animation_transitions';m=json.loads((assets/'manifest.json').read_text())
 audit=json.loads((B/'build/animation_transitions_audit.json').read_text());bridge=json.loads((B/'build/restaurant_animation_bridge_audit.json').read_text())
 if audit['status']!='PASS'or bridge['status']!='PASS'or audit['asset_manifest_sha256']!=sha(assets/'manifest.json')or audit['graphs']!=51:raise ValueError('Stale asset/lifecycle audit')
 keys=set()
 for r in m['resources']:
  key=r['type'],r['group'],r['instance'];file=assets/r['file']
  if key in keys or key not in old or key[0]!=0x02d5df13 or key[1]!=0 or sha(file)!=r['sha256']or hashlib.sha256(old[key]).hexdigest()!=r['previous_sha256']:raise ValueError('Unexpected graph '+r['file'])
  keys.add(key);new[key]=file.read_bytes()
 delta={k for k in old if new[k]!=old[k]}
 if delta!={script}|keys or len(keys)!=51 or set(new)!=set(old):raise ValueError('Unexpected package delta')
 OUT.mkdir(parents=True,exist_ok=True);pkg=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(pkg,[(*k,v)for k,v in new.items()]);actual={e[:3]:read_resource(pkg,e)for e in read_index(pkg)}
 if actual!=new:raise ValueError('Packed resource readback failed')
 result=dict(version='0.17.5',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=sha(pkg),assembly_sha256=sha(dll),previous_sha256=SHA,resources=len(actual),test_suites=len(tests),test_scope='Focused native managed request, restaurant scene ownership/cleanup and service, reception decisions, checkout/carry/clothing regressions, serialized graph deltas and independent s3pi roundtrip; no engine rendering',changed_sources=sorted(changed),added_sources=sorted(added),new_resources=0,changed_non_script_resources=len(keys),previous_resources_byte_identical=len(old)-len(delta),changed_graphs=[r['file']for r in m['resources']],maximum_blend_seconds=8/30,clips_changed=0,meshes_changed=0,carry_resources_changed=0,game_controlled=False,saves_changed=False,
  features=['Native standing posture consumes outgoing restaurant scene Exit through BridgeOrigin while driver is alive','Standing menu now runs its normal Exit before cleanup','Tray carry survives yielding acquisition/helper creation until serving actors are ready','Force native crossfade between finite converted phases, capped to one third of short gestures','Original motion, timestamps, payment/serving events, graph states/edges and object placements preserved'],
  limitations=['Intermittent T pose not reproduced inside TS3; animation driver gaps are the code-level diagnosis, not visual runtime certification','Actual visual blending, native bridge scheduling and short gestures require the user to test in TS3','Source TS2 expression amplitude, motion duration, facial/audio limitations remain'])
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
 for name in['compile_manifest.json','animation_transitions_0_17_5_tests.json','animation_transitions_0_17_5_stamp.json','animation_transitions_audit.json','restaurant_animation_bridge_audit.json']:shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(assets/'manifest.json',OUT/'animation_asset_manifest.json');shutil.copyfile(B/'docs/ANIMACIONES_0_17_5.md',OUT/'LEEME.md');shutil.copyfile(B/'research/animation_transitions_0_17_5/findings.json',OUT/'observed_findings.json')
 for name in['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  text=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('restaurant_0_17_4','animations_0_17_5').replace('0.17.4','0.17.5');(OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:result[k]for k in['version','sha256','assembly_sha256','resources','test_suites','new_resources','changed_non_script_resources','previous_resources_byte_identical']},indent=2))
if __name__=='__main__':main()
