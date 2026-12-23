"""Add private customer interest glyph; preserve every previous non-script asset."""
from pathlib import Path
import hashlib,json,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B))
from package_mod import script_resource,write_dbpf
from dbpf import read_index,read_resource
PREVIOUS=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.14.1/Elanvr_OpenForBusiness_TS3.package')
SHA='d88b677e5980442e52fc22a3b7ffec717037ab47eb26f44a8a32c2ff7c913f62'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.14.2')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def normalized(d):return {k.replace('\\','/'):v for k,v in d.items()}
def main():
 if digest(PREVIOUS)!=SHA:raise ValueError('Previous installed baseline changed')
 dll=B/'build/Elanvr_OpenForBusiness.dll';compile=json.loads((B/'build/compile_manifest.json').read_text());stamp=json.loads((B/'build/verification_stamp.json').read_text());reports=json.loads((B/'build/test_report.json').read_text())
 sources={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'src').glob('*.cs'))};tests={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'tests').glob('*'))if p.suffix in('.cs','.py','.tsv')}
 if compile['version']!='0.14.2.0' or normalized(compile['sources'])!=sources or compile['assembly_sha256']!=digest(dll) or stamp['assembly_sha256']!=digest(dll) or normalized(stamp['tests'])!=tests or stamp['report_sha256']!=digest(B/'build/test_report.json') or len(reports)!=56 or any(r['exit_code']for r in reports):raise ValueError('Changed or unverified production build')
 original=normalized(json.loads((PREVIOUS.parent/'compile_manifest.json').read_text())['sources']);allowed={'src/'+n+'.cs'for n in ('Bootstrap','BusinessSession','CustomerBehaviour','CustomerIndicators','PurchaseInterestMeter')}
 changed_sources={k for k in original.keys()|sources.keys()if original.get(k)!=sources.get(k)}
 if changed_sources!=allowed:raise ValueError('Unexpected source changes: '+str(changed_sources))
 audit=json.loads((B/'build/purchase_glyph_audit.json').read_text());ui=json.loads((B/'build/ui_tracker_audit.json').read_text())
 for report in (audit,ui):
  if report['status']!='PASS' or any(digest(B/p)!=sha for p,sha in report['files'].items()):raise ValueError('Audited inputs changed')
 old={e[:3]:read_resource(PREVIOUS,e)for e in read_index(PREVIOUS)}
 if len(old)!=944:raise ValueError('Unexpected baseline resource count')
 script=next(k for k in old if k[0]==0x073faa07);new=dict(old);new[script]=script_resource(dll.read_bytes());m=json.loads((B/'local_ts3_customer_indicator/manifest.json').read_text())
 for r in m['resources']:
  key=(r['type'],r['group'],r['instance']);p=B/'local_ts3_customer_indicator'/r['file']
  if key in old or digest(p)!=r['sha256']:raise ValueError('Glyph collision or checksum mismatch')
  new[key]=p.read_bytes()
 if len(new)!=953:raise ValueError('Unexpected candidate resource count')
 OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,v)for k,v in new.items()]);actual={e[:3]:read_resource(package,e)for e in read_index(package)}
 if actual!=new or any(actual[k]!=v for k,v in old.items()if k!=script):raise ValueError('Previous artwork/motion/object assets changed')
 result=dict(version='0.14.2',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=digest(package),assembly_sha256=digest(dll),previous_sha256=SHA,resources=len(actual),test_suites=len(reports),previous_non_script_resources_byte_identical=943,changed_sources=sorted(changed_sources),added=m['resources'],added_resource_bytes=sum(len(actual[(r['type'],r['group'],r['instance'])])for r in m['resources']),features=['Original TS2 buyBarSimolean 587-triangle mesh, native TS3 rigid skin and independent rotary object Jazz','Original green diffuse adapted to untextured native solid material; no donor shadow','Purchase interest only; no queue patience display','Immediate removal at purchase decision and BeginCheckout; completed/departed/canceled ownership cleanup','Custom native ProgressMeter subclass disposes glyph when native interaction cleans the meter','World shutdown releases without waiting for graph Exit; load clears only private scene objects','Foreign native skill meters preserved; retail/restock/restaurant coreography assets byte-identical'],limitations=m['limitations']+['Native TS3 factory/FX slot attachment, rendering and scale require user in-game confirmation'],game_controlled=False,saves_changed=False)
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2),encoding='utf8')
 for name in ('compile_manifest.json','verification_stamp.json','test_report.json','purchase_glyph_audit.json'):shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'build/purchase_glyph_preview.png',OUT/'Vista_estatica_simoleon.png');shutil.copyfile(B/'docs/INTERES_CLIENTE_0_14_2.md',OUT/'LEEME.md')
 for name in ('Recoger_diagnostico.cmd','Recoger_diagnostico.ps1'):
  text=(PREVIOUS.parent/name).read_text(encoding='utf-8-sig').replace('business_0_14_1','business_0_14_2').replace('0.14.1','0.14.2');(OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:v for k,v in result.items()if k not in('added','features','limitations')},indent=2))
if __name__=='__main__':main()
