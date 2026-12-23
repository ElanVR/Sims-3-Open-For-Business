"""Repair only five prop proxies and managed restaurant failure recovery."""
from pathlib import Path
import hashlib,json,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import script_resource,write_dbpf
from dbpf import read_index,read_resource
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.0/Elanvr_OpenForBusiness_TS3.package')
SHA='053e3d8b757b05fdb71402c8c6e769c2b25042f43c3b9be8e6b7b79afee939dd'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.1')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return {k.replace('\\','/'):v for k,v in d.items()}
def main():
 if sha(OLD)!=SHA:raise ValueError('Changed 0.17.0 baseline')
 compile=json.loads((B/'build/compile_manifest.json').read_text());stamp=json.loads((B/'build/verification_stamp.json').read_text());reports=json.loads((B/'build/test_report.json').read_text())
 sources={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'src').glob('*.cs'))};tests={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'tests').glob('*'))if p.suffix in('.cs','.py','.tsv')};dll=B/'build/Elanvr_OpenForBusiness.dll'
 if compile['version']!='0.17.1.0'or norm(compile['sources'])!=sources or compile['assembly_sha256']!=sha(dll):raise ValueError('Stale compiled sources')
 if stamp['assembly_sha256']!=sha(dll)or norm(stamp['tests'])!=tests or stamp['report_sha256']!=sha(B/'build/test_report.json'):raise ValueError('Changed test inputs')
 if len(reports)!=73 or any(r['exit_code']for r in reports)or 'RestaurantPropLinkTests'not in[r['name']for r in reports]:raise ValueError('Required 73 suites did not pass')
 previous=norm(json.loads((OLD.parent/'compile_manifest.json').read_text())['sources']);changed={k for k in previous if previous[k]!=sources.get(k)}
 if changed!={'src/'+n+'.cs'for n in['Bootstrap','RestaurantDiagnostics','RestaurantService','RestaurantServiceScenes']}or sources.keys()!=previous.keys():raise ValueError('Unexpected source changes '+str(changed))
 assets=B/'local_ts3_restaurant_completion';m=json.loads((assets/'manifest.json').read_text());proof=m['proxy_slot_fix'];audit=json.loads((B/'build/restaurant_prop_link_audit.json').read_text())
 if audit['status']!='PASS'or audit['asset_manifest_sha256']!=sha(assets/'manifest.json'):raise ValueError('Prop link audit does not match current assets')
 if not all(o['baseline_broken_reproduced']for o in audit['objects']):raise ValueError('Missing baseline failure reproduction')
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};new=dict(old);scripts=[k for k in old if k[0]==0x073faa07]
 if len(scripts)!=1:raise ValueError('Unexpected script count')
 script=scripts[0];new[script]=script_resource(dll.read_bytes());allowed=set()
 for change in proof['resources']:
  record=next(r for r in m['resources']if r['file']==change['file']);key=record['type'],record['group'],record['instance'];path=assets/record['file']
  if hashlib.sha256(old[key]).hexdigest()!=change['before']or sha(path)!=change['after']or record['sha256']!=change['after']:raise ValueError('Proxy delta mismatch '+change['file'])
  allowed.add(key);new[key]=path.read_bytes()
 if len(allowed)!=5 or {k for k in old if new[k]!=old[k]}!=allowed|{script}:raise ValueError('Only script and five proxies may change')
 OUT.mkdir(exist_ok=True,parents=True);pkg=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(pkg,[(*k,v)for k,v in new.items()]);actual={e[:3]:read_resource(pkg,e)for e in read_index(pkg)}
 if actual!=new:raise ValueError('Packed readback mismatch')
 manifest=dict(version='0.17.1',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=sha(pkg),assembly_sha256=sha(dll),previous_sha256=SHA,resources=len(actual),test_suites=len(reports),new_resources=0,changed_non_script_resources=5,previous_resources_byte_identical=sum(old[k]==actual[k]for k in old),changed_sources=sorted(changed),proxy_slot_fix=proof,game_controlled=False,saves_changed=False,
  regression_reproduction='All five 0.17.0 VPXYs fail the real requested-RSLT reachability check. All five repaired proxies pass.',
  features=['Replace active donor RSLT link; preserve VPXY TGI table serialization',
   'Retry original unparented dome after failed placement without creating another accessory',
   'Validate actual tray/dome relationships, avoiding SuccessAlreadyAttached bool trap',
   'Pin native parenting codes and preparation failure stages outside rolling event log'],
  limitations=['User must validate this candidate inside TS3; no game simulation was executed',
   'Unchanged 0.17.0 body/object animation clips and remaining restaurant limitations apply'])
 (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf8')
 for name in['compile_manifest.json','test_report.json','verification_stamp.json','restaurant_prop_link_audit.json','restaurant_completion_audit.json']:shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(assets/'manifest.json',OUT/'restaurant_asset_manifest.json');shutil.copyfile(B/'docs/RESTAURANTE_0_17_1.md',OUT/'LEEME.md')
 for name in['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  text=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('restaurant_0_17_0','restaurant_0_17_1').replace('0.17.0','0.17.1');(OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:manifest[k]for k in['version','sha256','assembly_sha256','resources','test_suites','new_resources','changed_non_script_resources','previous_resources_byte_identical']},indent=2))
if __name__=='__main__':main()
