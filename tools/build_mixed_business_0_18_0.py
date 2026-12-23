"""Replace only the script in the immutable installed 0.17.5 asset baseline."""
from pathlib import Path
import hashlib,json,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource,write_dbpf
from verify_mixed_business_0_18_0 import inputs,CASES,EXTRAS
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.5/Elanvr_OpenForBusiness_TS3.package')
OLD_SHA='7dae4c8aa5b2269d246682b42b404bb3510c6351c7ec9e80ee4f71abeb5f2ee1'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.18.0')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return{k.replace('\\','/'):v for k,v in d.items()}
def main():
 if sha(OLD)!=OLD_SHA:raise ValueError('Changed 0.17.5 asset baseline')
 compiled=json.loads((B/'build/compile_manifest.json').read_text());stamp=json.loads((B/'build/mixed_business_0_18_0_stamp.json').read_text());report=B/'build/mixed_business_0_18_0_tests.json';tests=json.loads(report.read_text());dll=B/'build/Elanvr_OpenForBusiness.dll'
 sources={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'src').glob('*.cs'))}
 if compiled['version']!='0.18.0.0'or norm(compiled['sources'])!=sources or compiled['assembly_sha256']!=sha(dll):raise ValueError('Stale compile')
 if stamp['status']!='PASS'or stamp['assembly_sha256']!=sha(dll)or stamp['inputs']!=inputs()or stamp['report_sha256']!=sha(report):raise ValueError('Stale tests')
 if len(tests)!=len(CASES)+len(EXTRAS)or any(t['exit_code']for t in tests)or {t['name']for t in tests}!=CASES|{name for name,file in EXTRAS}:raise ValueError('Missing/failed feature regressions')
 previous=norm(json.loads((OLD.parent/'compile_manifest.json').read_text())['sources']);changed={k for k in previous if previous[k]!=sources.get(k)};added=set(sources)-set(previous)
 expected={'src/'+name+'.cs'for name in ['BusinessModel','BusinessSession','BusinessUI','BusinessDialog','Market','RestaurantFlow','RestaurantInteractions','RestaurantDiagnostics','Crafting','Services','CustomerWindowShopping','ClothingRetail','ClothingInteractions','ClothingSuggest','Interactions','Bootstrap','CheckoutDiagnostics']}
 if changed!=expected or added!={'src/MixedBusiness.cs','src/MixedBusinessRules.cs'}or set(previous)-set(sources):raise ValueError('Unexpected source scope '+str(changed)+str(added))
 protected=['Checkout','CheckoutScene','CheckoutResult','TradeAnimationSession','Transaction','RegisterRules','RegisterRouting','ShoppingBagPosture','RestaurantService','RestaurantServiceScenes','RestaurantAnimationBridge','RestaurantNative','RestaurantReception']
 for name in protected:
  key='src/'+name+'.cs'
  if key in previous and previous[key]!=sources[key]:raise ValueError('Changed protected implementation '+key)
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};new=dict(old);scripts=[k for k in old if k[0]==0x073faa07]
 if len(scripts)!=1:raise ValueError('Unexpected script count')
 script=scripts[0];new[script]=script_resource(dll.read_bytes())
 OUT.mkdir(parents=True,exist_ok=True);pkg=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(pkg,[(*k,v)for k,v in new.items()]);actual={e[:3]:read_resource(pkg,e)for e in read_index(pkg)}
 if actual!=new or set(actual)!=set(old)or{k for k in old if actual[k]!=old[k]}!={script}:raise ValueError('Packed resource delta/readback failed')
 result=dict(version='0.18.0',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=sha(pkg),assembly_sha256=sha(dll),previous_sha256=OLD_SHA,resources=len(actual),test_suites=len(tests),mixed_runtime_checks=60,changed_sources=sorted(changed),added_sources=sorted(added),new_resources=0,changed_non_script_resources=0,previous_resources_byte_identical=len(old)-1,clips_changed=0,meshes_changed=0,carry_resources_changed=0,game_controlled=False,saves_changed=False,
  features=['One business per lot offers all services by facilities, no exclusive type picker or conversion','Retail, dining, styling and optional hourly admission coexist with shared staff/accounts/loyalty','Service selection persists per visitor; unpaid basket/checkout precedes other services','Paid autonomous shoppers/diners/styling clients can continue to another offered service','Retail and restaurant price controls remain independent','Legacy Kind retained solely for migration; saved venues retain paid admission','Model-only diagnostics include visitor activity, completed services and accepted admission'],
  limitations=['Native TS3 routing/scheduling and save serialization must still be tested by the user','Styling still uses the existing native TS3 styling station; this is not a new TS2 salon asset port','Paid admission retains the existing hourly implementation; a TS2 ticket machine and interest flow remain pending','Other missing functionality from the functional audit is not claimed complete'])
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
 for name in ['compile_manifest.json','mixed_business_0_18_0_tests.json','mixed_business_0_18_0_stamp.json','mixed_business_runtime_tests.json']:shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'docs/NEGOCIOS_MIXTOS_0_18_0.md',OUT/'LEEME.md')
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  text=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('animations_0_17_5','mixed_0_18_0').replace('0.17.5','0.18.0');(OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:result[k]for k in ['version','sha256','assembly_sha256','resources','test_suites','previous_resources_byte_identical','changed_non_script_resources']},indent=2))
if __name__=='__main__':main()
