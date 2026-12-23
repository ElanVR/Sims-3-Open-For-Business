"""Patch immutable 0.19.0: script and private original dialog resources only."""
from pathlib import Path
import sys,json,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import fnv,script_resource,write_dbpf
from verify_clothing_0_19_1 import inputs,FEATURES
from verify_clothing_0_19_0 import FEATURES as PRIOR_FEATURES
from verify_mixed_business_0_18_0 import CASES,EXTRAS
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.0/Elanvr_OpenForBusiness_TS3.package');OLD_SHA='43936b7343eedf75ace0011525e11ccf6a728d3c56ea750d3527f3739771613e';OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.1')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return {k.replace('\\','/'):v for k,v in d.items()}
def main():
 if sha(OLD)!=OLD_SHA:raise ValueError('Immutable baseline changed')
 dll=B/'build/Elanvr_OpenForBusiness.dll';compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/clothing_0_19_1_stamp.json').read_text(encoding='utf8'));report=B/'build/clothing_0_19_1_tests.json';tests=json.loads(report.read_text(encoding='utf8'));sources={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'src').glob('*.cs'))}
 if compiled['version']!='0.19.1.0'or norm(compiled['sources'])!=sources or compiled['assembly_sha256']!=sha(dll):raise ValueError('Real-game compilation is stale')
 if stamp['status']!='PASS'or stamp['version']!='0.19.1'or stamp['assembly_sha256']!=sha(dll)or stamp['inputs']!=inputs()or stamp['report_sha256']!=sha(report):raise ValueError('Verification is stale')
 expected=CASES|{n for n,*_ in EXTRAS+PRIOR_FEATURES+FEATURES}
 if {t['name']for t in tests}!=expected or len(tests)!=len(expected)or any(t['exit_code']for t in tests):raise ValueError('Missing/failed suites')
 previous=norm(json.loads((OLD.parent/'compile_manifest.json').read_text(encoding='utf8'))['sources']);changed={k for k in previous if previous[k]!=sources.get(k)}
 allowed={'src/'+n+'.cs'for n in ['Bootstrap','ClothingAccess','ClothingCollection','ClothingCollectionDialog','ClothingCommunity','ClothingDelivery','ClothingDiagnostics','ClothingInteractions','ClothingShoppingFlow','ModRemoval']}
 if changed-allowed or set(sources)-set(previous)!={'src/ClothingCart.cs'}or set(previous)-set(sources):raise ValueError('Unexpected source scope '+str(changed))
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};actual=dict(old);scripts=[k for k in old if k[0]==0x073faa07]
 if len(scripts)!=1:raise ValueError('Unexpected script roots')
 script=scripts[0];actual[script]=script_resource(dll.read_bytes());added=set();folder=B/'local_ts3_clothing_ui_0_19_1';m=json.loads((folder/'manifest.json').read_text(encoding='utf8'))
 for r in m['resources']:
  key=(r['type'],r['group'],r['instance']);raw=(folder/r['file']).read_bytes()
  if sha(folder/r['file'])!=r['sha256']or key in actual:raise ValueError('Changed/colliding image')
  actual[key]=raw;added.add(key)
 for r in m['layouts']:
  key=(0x025c95b6,0,fnv(r['name']))
  if key in actual:raise ValueError('Layout collision')
  actual[key]=(B/r['file']).read_bytes();added.add(key)
 OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,raw)for k,raw in actual.items()]);readback={e[:3]:read_resource(package,e)for e in read_index(package)}
 if actual!=readback or {k for k in old if old[k]!=readback.get(k)}!={script}or set(readback)-set(old)!=added or set(old)-set(readback):raise ValueError('Independent resource readback/delta failed')
 result=dict(version='0.19.1',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,package_sha256=sha(package),assembly_sha256=sha(dll),baseline_sha256=OLD_SHA,resources=len(actual),test_suites=len(tests),new_resources=len(added),original_dialogs=3,original_images=len(m['resources']),previous_resources_byte_identical=len(old)-1,changed_original_meshes=0,changed_original_rigs=0,changed_original_clips=0,changed_original_jazz=0,game_controlled=False,saves_changed=False,changed_sources=sorted(changed),added_sources=sorted(set(sources)-set(previous)),limitations=['Native TS3 rendering/routing and real save execution require user validation','Original TS2 frames, icons, states and controls are ported; preview uses native TS3 outfit/part thumbnails, not a live rotating TS2 mannequin','Installed custom clothing and large households require in-game timing/memory observation; offline native-boundary counts do not measure the game renderer'])
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
 for name in ['compile_manifest.json','clothing_0_19_1_tests.json','clothing_0_19_1_stamp.json','clothing_collection_tests.json','clothing_ui_0_19_1_flow_tests.json','clothing_ui_0_19_1_assets_tests.json']:
  shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'docs/ROPA_RENDIMIENTO_UI_0_19_1.md',OUT/'LEEME.md');shutil.copyfile(B/'docs/ROPA_ADQUIRIDA_Y_RETIRADA_0_19_0.md',OUT/'FUNCIONES_Y_RETIRADA_0_19_0.md')
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  text=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('clothing_0_19_0','clothing_0_19_1').replace('0.19.0','0.19.1');(OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:result[k]for k in ['version','package_sha256','resources','test_suites','new_resources','previous_resources_byte_identical']},indent=2))
if __name__=='__main__':main()
