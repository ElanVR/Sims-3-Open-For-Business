"""Native clothing lifecycle candidate; script-only delta from failed 0.15.1."""
from pathlib import Path
import hashlib,json,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import script_resource,write_dbpf
from dbpf import read_index,read_resource
PREVIOUS=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.15.1/Elanvr_OpenForBusiness_TS3.package')
SHA='317c5d90d49a3b202714b338628cab7facafd3aa77a250c9fe6c10a2b010c814'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.15.2')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def normal(d):return {k.replace('\\','/'):v for k,v in d.items()}
def main():
 if digest(PREVIOUS)!=SHA:raise ValueError('Previous installed build changed')
 dll=B/'build/Elanvr_OpenForBusiness.dll';compile=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/verification_stamp.json').read_text(encoding='utf8'));reports=json.loads((B/'build/test_report.json').read_text(encoding='utf8'))
 sources={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'src').glob('*.cs'))};tests={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'tests').glob('*'))if p.suffix in('.cs','.py','.tsv')}
 if compile['version']!='0.15.2.0' or normal(compile['sources'])!=sources or compile['assembly_sha256']!=digest(dll) or stamp['assembly_sha256']!=digest(dll) or normal(stamp['tests'])!=tests or stamp['report_sha256']!=digest(B/'build/test_report.json') or len(reports)!=63 or any(r['exit_code']for r in reports):raise ValueError('Changed or unverified build')
 original=normal(json.loads((PREVIOUS.parent/'compile_manifest.json').read_text(encoding='utf8'))['sources']);allowed={'src/'+n+'.cs'for n in ['Bootstrap','ClothingAnimationSession','ClothingBoothSocials','ClothingDiagnostics','ClothingOutfits']};changed={k for k in original if original[k]!=sources.get(k)}
 if changed!=allowed or sources.keys()!=original.keys():raise ValueError('Unexpected source changes '+str(changed))
 for file in ('Checkout.cs','CheckoutScene.cs','CheckoutResult.cs','ShoppingBagPosture.cs','TradeAnimationSession.cs'):
  if original['src/'+file]!=sources['src/'+file]:raise ValueError('Protected retail source changed '+file)
 old={e[:3]:read_resource(PREVIOUS,e)for e in read_index(PREVIOUS)}
 if len(old)!=1330:raise ValueError('Unexpected previous resource table')
 script=next(k for k in old if k[0]==0x073faa07);new=dict(old);new[script]=script_resource(dll.read_bytes())
 OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,v)for k,v in new.items()]);actual={e[:3]:read_resource(package,e)for e in read_index(package)}
 if actual!=new or {k for k in old if actual[k]!=old[k]}!={script}:raise ValueError('Package changed unrelated resource')
 manifest=dict(version='0.15.2',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=digest(package),assembly_sha256=digest(dll),previous_sha256=SHA,previous_user_test='failed: clothing selection cancels; booth romance native crash 2026-10-14 00:44:44',resources=len(actual),test_suites=len(reports),booth_flow_checks=133,session_checks=87,native_source_checks=16,previous_resources_byte_identical=1329,changed_sources=sorted(changed),new_sources=[],changed_non_script_resources=0,game_controlled=False,saves_changed=False,
 features=['Fully constructed and published scenes before yielding native Acquire','Owning interaction acquires and roots driver; partial initialization/world switch cleanup','Shared booth scene released before Done and native partner completion','Hidden garments parented before binding; visibility-only script callbacks','Native request overload and flushing matching the approved checkout','CAS/initialization/readiness diagnostics and immediate retained-history dump on failure'],
 limitations=['Native crash location does not reveal exact managed caller or prove a unique root cause','Candidate has not executed inside TS3; in-game verification remains required','Existing clothing-port limitations remain'])
 (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf8')
 for name in ('compile_manifest.json','verification_stamp.json','test_report.json','clothing_native_lifecycle_audit.json','clothing_objects_audit.json','clothing_animation_audit.json'):shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'docs/PROBADORES_CRASH_0_15_2.md',OUT/'LEEME.md');shutil.copyfile(B/'docs/ROPA_PROBADORES_0_15_0.md',OUT/'LIMITES_ROPA.md')
 for name in ('Recoger_diagnostico.cmd','Recoger_diagnostico.ps1'):
  content=(PREVIOUS.parent/name).read_text(encoding='utf-8-sig').replace('clothing_0_15_1','clothing_0_15_2').replace('0.15.1','0.15.2');(OUT/name).write_text(content,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps(manifest,indent=2))
if __name__=='__main__':main()
