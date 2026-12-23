"""Package admission fixes and preset IDs; preserve every other 0.21.1 resource."""
from pathlib import Path
import sys,json,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from dbpf import read_index,read_resource
from package_mod import write_dbpf,script_resource
from verify_ticket_0_21_2 import inputs
from build_preset_id_repairs import OLD,BASELINE,OUT as ASSETS
OUT=OLD.parent.parent/'Abren_Negocios_TS3_0.21.2'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def normalized(d):return{k.replace(chr(92),'/'):v for k,v in d.items()}
def package(p):return{e[:3]:read_resource(p,e)for e in read_index(p)}
def main():
 assert sha(OLD)==BASELINE
 compiled=json.loads((B/'build/compile_manifest.json').read_text());sources={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'src').glob('*.cs'))}
 assert compiled['version']=='0.21.2.0'and normalized(compiled['sources'])==sources and compiled['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 previous=normalized(json.loads((OLD.parent/'compile_manifest.json').read_text())['sources'])
 changed={k for k in sources if sources[k]!=previous.get(k)}
 allowed={'src/'+s+'.cs'for s in ['Bootstrap','BusinessCatalogCollection','Registry','BusinessUI','ClothingDiagnostics','CommercialBusiness','CommercialObjects','BusinessSession','MixedBusiness','TicketAdmission','TicketAdmissionRules','TicketVenueValue']}
 assert set(previous)<=set(sources)and changed<=allowed,changed
 stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text());tests=json.loads((B/'build/ticket_0_21_2_tests.json').read_text())
 assert stamp['status']=='PASS'and stamp['assembly_sha256']==compiled['assembly_sha256']and stamp['inputs']==inputs()
 assert len(tests)==59 and all(r['exit_code']==0 for r in tests)
 old=package(OLD);actual=dict(old);assets=json.loads((ASSETS/'manifest.json').read_text());changedkeys=set()
 for r in assets['resources']:
  key=r['type'],r['group'],r['instance'];p=ASSETS/r['file'];assert key[0]==0x319e4f1d and sha(p)==r['sha256']and hashlib.sha256(old[key]).hexdigest()==r['previous_sha256']
  actual[key]=p.read_bytes();changedkeys.add(key)
 script=next(k for k in actual if k[0]==0x073faa07);actual[script]=script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes());changedkeys.add(script)
 OUT.mkdir(exist_ok=True);candidate=OUT/'Elanvr_OpenForBusiness_TS3.package'
 write_dbpf(candidate,[(*k,v)for k,v in actual.items()]);back=package(candidate);assert back==actual and set(old)==set(back)
 assert all(old[k]==back[k]for k in old if k not in changedkeys)
 result=dict(version='0.21.2',candidate=True,package_sha256=sha(candidate),baseline_sha256=BASELINE,resources=len(back),changed_resource_count=sum(old[k]!=back[k]for k in old),unchanged_resources=sum(old[k]==back[k]for k in old),source_changes=sorted(changed),regression_suites=len(tests),asset_audit_pending=True,in_game_tested=False,saves_changed=False,caches_changed=False,game_controlled=False)
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2))
 for name in ['compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json','ticket_oracle_tests.json','ticket_venue_tests.json','commercial_admission_tests.json','fixture_runtime_tests.json']:shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(ASSETS/'manifest.json',OUT/'preset_id_assets.json')
 print(json.dumps(result,indent=2))
if __name__=='__main__':main()
