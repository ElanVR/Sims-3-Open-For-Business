"""Private purchase glyph material and lifecycle fix over user-tested 0.14.3."""
from pathlib import Path
import hashlib,json,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B));sys.path.insert(0,str(B/'tools'))
from package_mod import script_resource,write_dbpf
from dbpf import read_index,read_resource
PREVIOUS=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.14.3/Elanvr_OpenForBusiness_TS3.package')
SHA='583964c0461ce8ef39c92a14dea082876c410dc06f0ab2b30a3c83988737f001'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.14.4')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def normal(d):return {k.replace('\\','/'):v for k,v in d.items()}
def main():
 if digest(PREVIOUS)!=SHA:raise ValueError('Previous candidate changed')
 dll=B/'build/Elanvr_OpenForBusiness.dll';compile=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/verification_stamp.json').read_text(encoding='utf8'));reports=json.loads((B/'build/test_report.json').read_text(encoding='utf8'))
 sources={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'src').glob('*.cs'))};tests={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'tests').glob('*'))if p.suffix in('.cs','.py','.tsv')}
 if compile['version']!='0.14.4.0' or normal(compile['sources'])!=sources or compile['assembly_sha256']!=digest(dll) or stamp['assembly_sha256']!=digest(dll) or normal(stamp['tests'])!=tests or stamp['report_sha256']!=digest(B/'build/test_report.json') or len(reports)!=56 or any(r['exit_code']for r in reports):raise ValueError('Changed or unverified build')
 original=normal(json.loads((PREVIOUS.parent/'compile_manifest.json').read_text(encoding='utf8'))['sources']);allowed={'src/Bootstrap.cs','src/PurchaseInterestMeter.cs'}
 changed={k for k in original.keys()|sources.keys()if original.get(k)!=sources.get(k)}
 if changed!=allowed:raise ValueError('Unexpected source changes '+str(changed))
 for name in ('purchase_glyph_audit.json','ui_tracker_audit.json'):
  audit=json.loads((B/'build'/name).read_text(encoding='utf8'))
  if audit['status']!='PASS' or any(digest(B/p)!=sha for p,sha in audit['files'].items()):raise ValueError('Audited input changed '+name)
 old={e[:3]:read_resource(PREVIOUS,e)for e in read_index(PREVIOUS)}
 if len(old)!=953:raise ValueError('Unexpected old table')
 script=next(k for k in old if k[0]==0x073faa07);new=dict(old);new[script]=script_resource(dll.read_bytes())
 glyph=json.loads((B/'local_ts3_customer_indicator/manifest.json').read_text(encoding='utf8'));art_changed=set()
 for r in glyph['resources']:
  key=(r['type'],r['group'],r['instance']);p=B/'local_ts3_customer_indicator'/r['file'];raw=p.read_bytes()
  if digest(p)!=r['sha256']or key not in old:raise ValueError('Changed or unknown private glyph resource')
  if raw!=old[key]:art_changed.add(key)
  new[key]=raw
 expected={ (r['type'],r['group'],r['instance'])for r in glyph['resources']if r['file']in('Glyph.modl','Glyph.mlod')}
 if art_changed!=expected:raise ValueError('Unexpected non-material resources '+str(art_changed))
 OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,v)for k,v in new.items()]);actual={e[:3]:read_resource(package,e)for e in read_index(package)}
 if actual!=new or {k for k in old if actual[k]!=old[k]}!=art_changed|{script}:raise ValueError('Package changed unrelated content')
 manifest=dict(version='0.14.4',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=digest(package),assembly_sha256=digest(dll),previous_sha256=SHA,resources=len(actual),test_suites=len(reports),previous_resources_byte_identical=950,changed_sources=sorted(changed),added_resources=0,changed_resources=[dict(type=k[0],group=k[1],instance=k[2])for k in sorted(art_changed|{script})],original_period_seconds=3,native_rotation_radians_per_second=glyph['rotation_radians_per_second'],rotation_driver=glyph['rotation_driver'],features=['Original TS2 mesh rendered with native Plumbob vertex rotation around Y; source particle lifetime 3 seconds / one complete revolution','Bright green Plumbob diffuse with native colour floor; zero specular/refraction/bobbing','No glyph SACS request can override renderer rotation or wait during cleanup','Shared retail/restaurant interest display ownership and automatic disposal preserved'],limitations=glyph['limitations'],game_controlled=False,saves_changed=False)
 (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
 for name in ('compile_manifest.json','verification_stamp.json','test_report.json','purchase_glyph_audit.json','ui_tracker_audit.json'):shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/glyph['native_rotation_evidence'],OUT/'rotation_evidence.json');shutil.copyfile(B/'docs/CORRECCION_SIMOLEON_0_14_4.md',OUT/'LEEME.md')
 for name in ('Recoger_diagnostico.cmd','Recoger_diagnostico.ps1'):
  content=(PREVIOUS.parent/name).read_text(encoding='utf-8-sig').replace('business_0_14_3','business_0_14_4').replace('0.14.3','0.14.4');(OUT/name).write_text(content,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:v for k,v in manifest.items()if k not in ('features','limitations')},indent=2))
if __name__=='__main__':main()
