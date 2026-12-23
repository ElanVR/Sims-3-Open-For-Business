"""Scoped candidate: script and three existing clothing button layouts."""
from pathlib import Path
import sys,json,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource,write_dbpf
from verify_clothing_0_19_5 import inputs,FEATURES
from verify_clothing_0_19_4 import FEATURES as TRANSITION_FEATURES
from verify_clothing_0_19_3 import FEATURES as SELECT_FEATURES
from verify_clothing_0_19_2 import FEATURES as RACK_FEATURES
from verify_clothing_0_19_1 import FEATURES as UI_FEATURES
from verify_clothing_0_19_0 import FEATURES as PRIOR_FEATURES
from verify_mixed_business_0_18_0 import CASES,EXTRAS
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.4/Elanvr_OpenForBusiness_TS3.package');OLD_SHA='1afbdd7bded2da2475484dfc3e8d22b1e60d23c0d1a19b853e6e88fd489ffe4f';OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.5')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return {k.replace(chr(92),'/'):v for k,v in d.items()}
def main():
 if sha(OLD)!=OLD_SHA:raise ValueError('Immutable baseline changed')
 dll=B/'build/Elanvr_OpenForBusiness.dll';compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/clothing_0_19_5_stamp.json').read_text(encoding='utf8'));report=B/'build/clothing_0_19_5_tests.json';tests=json.loads(report.read_text(encoding='utf8'));sources={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'src').glob('*.cs'))}
 if compiled['version']!='0.19.5.0'or norm(compiled['sources'])!=sources or compiled['assembly_sha256']!=sha(dll):raise ValueError('Stale real-game compilation')
 if stamp['status']!='PASS'or stamp['version']!='0.19.5'or stamp['assembly_sha256']!=sha(dll)or stamp['inputs']!=inputs()or stamp['report_sha256']!=sha(report):raise ValueError('Stale verification')
 expected=CASES|{n for n,*_ in EXTRAS+PRIOR_FEATURES+UI_FEATURES+RACK_FEATURES+SELECT_FEATURES+TRANSITION_FEATURES+FEATURES}
 if {t['name']for t in tests}!=expected or len(tests)!=len(expected)or any(t['exit_code']for t in tests):raise ValueError('Missing/failed suites')
 previous=norm(json.loads((OLD.parent/'compile_manifest.json').read_text(encoding='utf8'))['sources']);changed={k for k in previous if previous[k]!=sources.get(k)}
 allowed={'src/'+n+'.cs'for n in ['Bootstrap','ClothingCollection','ClothingCollectionDialog','ClothingCart','ClothingDiagnostics','ModRemoval']};added=set()
 if changed-allowed or set(sources)-set(previous)!=added or set(previous)-set(sources):raise ValueError('Unexpected source changes '+str(changed))
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};actual=dict(old);scripts=[k for k in old if k[0]==0x073faa07]
 if len(scripts)!=1:raise ValueError('Unexpected script roots')
 script=scripts[0];actual[script]=script_resource(dll.read_bytes());assets=B/'local_ts3_clothing_ui_0_19_5';manifest=json.loads((assets/'manifest.json').read_text(encoding='utf8'));changes={script}
 for r in manifest['resources']:
  key=r['type'],r['group'],r['instance'];raw=(assets/r['file']).read_bytes()
  if key not in old or sha(assets/r['file'])!=r['sha256']or hashlib.sha256(old[key]).hexdigest()!=r['previous_sha256']:raise ValueError('Unexpected layout baseline')
  actual[key]=raw;changes.add(key)
 if len(changes)!=4:raise ValueError('Unexpected resource scope')
 OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,raw)for k,raw in actual.items()]);readback={e[:3]:read_resource(package,e)for e in read_index(package)}
 if readback!=actual or set(readback)!=set(old)or{k for k in old if old[k]!=readback[k]}!=changes:raise ValueError('Independent resource delta/readback failed')
 result=dict(version='0.19.5',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,package_sha256=sha(package),assembly_sha256=sha(dll),baseline_sha256=OLD_SHA,resources=len(actual),test_suites=len(tests),new_resources=0,previous_resources_byte_identical=len(old)-4,changed_original_meshes=0,changed_original_rigs=0,changed_original_clips=0,changed_original_jazz=0,changed_original_ui=3,changed_original_images=0,game_controlled=False,saves_changed=False,changed_sources=sorted(changed),added_sources=sorted(added),limitations=['Native TS3 UI rendering and full in-game purchase flow require user validation','Managed tests use native enum values, layout state contracts and simulated pointer dispatch; they do not run the game renderer','Existing clothing UI preview uses TS3 thumbnails; live rotating mannequin remains pending'])
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
 for name in ['compile_manifest.json','clothing_0_19_5_tests.json','clothing_0_19_5_stamp.json','clothing_ui_0_19_5_selection_tests.json','clothing_button_layouts_0_19_5_audit.json']:
  shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'docs/ROPA_UI_CARRITO_0_19_5.md',OUT/'LEEME.md')
 shutil.copyfile(OLD.parent/'LEEME.md',OUT/'ESPEJO_TRANSICIONES_0_19_4.md')
 for name in ['UI_Y_RENDIMIENTO_0_19_1.md','FUNCIONES_Y_RETIRADA_0_19_0.md','PERCHEROS_Y_BOLSA_0_19_2.md','SELECCION_EXACTA_0_19_3.md']:shutil.copyfile(OLD.parent/name,OUT/name)
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  text=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('clothing_0_19_4','clothing_0_19_5').replace('0.19.4','0.19.5');(OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:result[k]for k in ['version','package_sha256','resources','test_suites','new_resources','previous_resources_byte_identical']},indent=2))
if __name__=='__main__':main()
