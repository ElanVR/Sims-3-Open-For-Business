"""Patch immutable 0.18.0; protect every approved mesh/rig/old animation."""
from pathlib import Path
import hashlib,json,sys,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource,write_dbpf,fnv
from verify_clothing_0_19_0 import inputs,FEATURES
from verify_mixed_business_0_18_0 import CASES,EXTRAS
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.18.0/Elanvr_OpenForBusiness_TS3.package');OLD_SHA='f156eb5aeb3590743cde0543cfac580e249808c26408e0b6507f9214cbe0450c'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.0')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return {k.replace('\\','/'):v for k,v in d.items()}
def main():
 if sha(OLD)!=OLD_SHA:raise ValueError('Changed immutable asset baseline')
 dll=B/'build/Elanvr_OpenForBusiness.dll';compiled=json.loads((B/'build/compile_manifest.json').read_text());stamp=json.loads((B/'build/clothing_0_19_0_stamp.json').read_text());report=B/'build/clothing_0_19_0_tests.json';tests=json.loads(report.read_text())
 sources={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'src').glob('*.cs'))}
 if compiled['version']!='0.19.0.0'or norm(compiled['sources'])!=sources or compiled['assembly_sha256']!=sha(dll):raise ValueError('Stale real-game compilation')
 if stamp['status']!='PASS'or stamp['assembly_sha256']!=sha(dll)or stamp['inputs']!=inputs()or stamp['report_sha256']!=sha(report):raise ValueError('Stale verification')
 if len(tests)!=len(CASES)+len(EXTRAS)+len(FEATURES)or any(t['exit_code']for t in tests):raise ValueError('Missing/failed suites')
 previous=norm(json.loads((OLD.parent/'compile_manifest.json').read_text())['sources'])
 protected=['Checkout','CheckoutScene','CheckoutResult','TradeAnimationSession','Transaction','RegisterRules','RegisterRouting','ShoppingBagPosture','RestaurantService','RestaurantServiceScenes','RestaurantAnimationBridge','RestaurantNative','RestaurantReception','RestaurantFlow','RestaurantInteractions','BusinessHud','BadgeSkillsPanel','CustomerIndicators','PurchaseInterestMeter']
 for name in protected:
  path='src/'+name+'.cs'
  if path in previous and previous[path]!=sources[path]:raise ValueError('Changed approved implementation '+path)
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};actual=dict(old);scripts=[k for k in old if k[0]==0x073faa07]
 if len(scripts)!=1:raise ValueError('Unexpected script roots')
 script=scripts[0];actual[script]=script_resource(dll.read_bytes());patches=set();added=set()
 for folder in ['local_ts3_clothing_collection','local_ts3_clothing_extensions','local_ts3_clothing_catalog_0_19_0']:
  for r in json.loads((B/folder/'manifest.json').read_text())['resources']:
   key=(r['type'],r['group'],r['instance']);raw=(B/folder/r['file']).read_bytes()
   if hashlib.sha256(raw).hexdigest()!=r['sha256']:raise ValueError('Changed resource')
   if 'catalog'in folder:
    if key not in old or hashlib.sha256(old[key]).hexdigest()!=r['previous_sha256']:raise ValueError('Wrong price baseline')
    patches.add(key)
   else:
    if key in actual:raise ValueError('New resource overrides approved asset')
    added.add(key)
   actual[key]=raw
 layout=B/'assets/Elanvr.OpenForBusiness.ClothingCollection.xml';key=(0x025c95b6,0,fnv(layout.stem))
 if key in actual:raise ValueError('Layout collision')
 actual[key]=layout.read_bytes();added.add(key)
 OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,raw)for k,raw in actual.items()]);readback={e[:3]:read_resource(package,e)for e in read_index(package)}
 changed={k for k in old if old[k]!=readback.get(k)}
 if readback!=actual or changed!={script}|patches or set(readback)-set(old)!=added or set(old)-set(readback):raise ValueError('Independent packed readback/delta failed')
 result=dict(version='0.19.0',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,package_sha256=sha(package),assembly_sha256=sha(dll),baseline_sha256=OLD_SHA,resources=len(actual),test_suites=len(tests),new_resources=len(added),changed_catalog_prices=len(patches),previous_resources_byte_identical=len(old)-len(changed),changed_original_meshes=0,changed_original_rigs=0,changed_original_clips=0,changed_original_jazz=0,game_controlled=False,saves_changed=False,changed_sources=sorted(k for k in previous if previous[k]!=sources.get(k)),added_sources=sorted(set(sources)-set(previous)),limitations=['Native TS3 routing/rendering/UI/save serialization not executed by offline suites','Fitting/autonomy/social/personality/romance adapters retain TS3 engine differences; this is not certified exact TS2 executable behavior','Unloaded travel worlds require explicit visit/cleanup; unknown never-registered custom objects cannot be inspected while unloaded','Facial animation/audio and some existing booth materials remain adapted; native TS3 wardrobe UI thumbnails replace TS2 live mannequin controls'])
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
 for name in ['compile_manifest.json','clothing_0_19_0_tests.json','clothing_0_19_0_stamp.json','clothing_collection_tests.json','mod_removal_tests.json','clothing_extensions_0_19_0_tests.json','clothing_native_lifecycle_audit.json','clothing_graph_topology_audit.json']:
  shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'docs/ROPA_ADQUIRIDA_Y_RETIRADA_0_19_0.md',OUT/'LEEME.md')
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  text=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('mixed_0_18_0','clothing_0_19_0').replace('0.18.0','0.19.0');(OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:result[k]for k in ['version','package_sha256','resources','test_suites','new_resources','changed_catalog_prices','previous_resources_byte_identical']},indent=2))
if __name__=='__main__':main()
