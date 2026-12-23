"""Script-only patch of immutable 0.19.1; every approved asset is preserved."""
from pathlib import Path
import sys,json,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource,write_dbpf
from verify_clothing_0_19_2 import inputs,FEATURES
from verify_clothing_0_19_1 import FEATURES as UI_FEATURES
from verify_clothing_0_19_0 import FEATURES as PRIOR_FEATURES
from verify_mixed_business_0_18_0 import CASES,EXTRAS
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.1/Elanvr_OpenForBusiness_TS3.package');OLD_SHA='b406f8c81649ed282a51c6235cbacc7095e7e7fcd78fef43d152cc3099d4055f';OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.2')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return {k.replace('\\','/'):v for k,v in d.items()}
def main():
 if sha(OLD)!=OLD_SHA:raise ValueError('Immutable baseline changed')
 dll=B/'build/Elanvr_OpenForBusiness.dll';compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/clothing_0_19_2_stamp.json').read_text(encoding='utf8'));report=B/'build/clothing_0_19_2_tests.json';tests=json.loads(report.read_text(encoding='utf8'));sources={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'src').glob('*.cs'))}
 if compiled['version']!='0.19.2.0'or norm(compiled['sources'])!=sources or compiled['assembly_sha256']!=sha(dll):raise ValueError('Stale real-game compilation')
 if stamp['status']!='PASS'or stamp['version']!='0.19.2'or stamp['assembly_sha256']!=sha(dll)or stamp['inputs']!=inputs()or stamp['report_sha256']!=sha(report):raise ValueError('Stale verification')
 expected=CASES|{n for n,*_ in EXTRAS+PRIOR_FEATURES+UI_FEATURES+FEATURES}
 if {t['name']for t in tests}!=expected or len(tests)!=len(expected)or any(t['exit_code']for t in tests):raise ValueError('Missing/failed suites')
 previous=norm(json.loads((OLD.parent/'compile_manifest.json').read_text(encoding='utf8'))['sources']);changed={k for k in previous if previous[k]!=sources.get(k)};allowed={'src/'+n+'.cs'for n in ['Bootstrap','ClothingDiagnostics','ModRemoval','ShoppingBagPosture','CustomerBasket','ClothingInteractions','ClothingFittingJourney','ClothingTryOn']};added={'src/ClothingRackUse.cs','src/ClothingTrialSelection.cs'}
 if changed-allowed or set(sources)-set(previous)!=added or set(previous)-set(sources):raise ValueError('Unexpected source changes '+str(changed))
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};actual=dict(old);scripts=[k for k in old if k[0]==0x073faa07]
 if len(scripts)!=1:raise ValueError('Unexpected script roots')
 script=scripts[0];actual[script]=script_resource(dll.read_bytes());OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,raw)for k,raw in actual.items()]);readback={e[:3]:read_resource(package,e)for e in read_index(package)}
 if readback!=actual or set(readback)!=set(old)or{k for k in old if old[k]!=readback[k]}!={script}:raise ValueError('Independent resource delta/readback failed')
 result=dict(version='0.19.2',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,package_sha256=sha(package),assembly_sha256=sha(dll),baseline_sha256=OLD_SHA,resources=len(actual),test_suites=len(tests),new_resources=0,previous_resources_byte_identical=len(old)-1,changed_original_meshes=0,changed_original_rigs=0,changed_original_clips=0,changed_original_jazz=0,changed_original_ui=0,game_controlled=False,saves_changed=False,changed_sources=sorted(changed),added_sources=sorted(added),limitations=['Native routing/rendering/animation requires the user to test in TS3','Rack clips use their authored south approach; a blocked approach fails and releases its claim','Autonomous visual outfit preview is an explicit TS3 adaptation of the original skip-editor branch','Existing clothing preview uses native TS3 thumbnails; no live rotating mannequin'])
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
 for name in ['compile_manifest.json','clothing_0_19_2_tests.json','clothing_0_19_2_stamp.json','clothing_trial_selection_tests.json','clothing_carry_recovery_tests.json','clothing_rack_contacts_tests.json']:
  shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'docs/ROPA_PERCHEROS_PRUEBAS_BOLSA_0_19_2.md',OUT/'LEEME.md')
 for name in ['LEEME.md','FUNCIONES_Y_RETIRADA_0_19_0.md']:
  shutil.copyfile(OLD.parent/name,OUT/('UI_Y_RENDIMIENTO_0_19_1.md'if name=='LEEME.md'else name))
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  text=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('clothing_0_19_1','clothing_0_19_2').replace('0.19.1','0.19.2');(OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:result[k]for k in ['version','package_sha256','resources','test_suites','new_resources','previous_resources_byte_identical']},indent=2))
if __name__=='__main__':main()
