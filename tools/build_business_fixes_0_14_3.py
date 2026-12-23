"""Runtime HUD/tools/value/glyph corrections; all previous artwork stays intact."""
from pathlib import Path
import hashlib,json,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B))
from package_mod import script_resource,write_dbpf
from dbpf import read_index,read_resource
PREVIOUS=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.14.2/Elanvr_OpenForBusiness_TS3.package')
SHA='cf6ccde93603edfe3937433579115f7c46edb78a87ec00be0098949e67201749'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.14.3')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def normal(d):return {k.replace('\\','/'):v for k,v in d.items()}
def main():
 if digest(PREVIOUS)!=SHA:raise ValueError('Previous installed candidate changed')
 dll=B/'build/Elanvr_OpenForBusiness.dll';compile=json.loads((B/'build/compile_manifest.json').read_text());stamp=json.loads((B/'build/verification_stamp.json').read_text());reports=json.loads((B/'build/test_report.json').read_text())
 sources={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'src').glob('*.cs'))};tests={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'tests').glob('*'))if p.suffix in('.cs','.py','.tsv')}
 if compile['version']!='0.14.3.0' or normal(compile['sources'])!=sources or compile['assembly_sha256']!=digest(dll) or stamp['assembly_sha256']!=digest(dll) or normal(stamp['tests'])!=tests or stamp['report_sha256']!=digest(B/'build/test_report.json') or len(reports)!=56 or any(r['exit_code']for r in reports):raise ValueError('Changed or unverified build')
 original=normal(json.loads((PREVIOUS.parent/'compile_manifest.json').read_text())['sources']);allowed={'src/'+n+'.cs'for n in ('Bootstrap','BusinessHud','BusinessBuildTools','BusinessPresentation','CustomerIndicators','PurchaseInterestMeter','PurchaseInterestDiagnostics')}
 changed={k for k in original.keys()|sources.keys()if original.get(k)!=sources.get(k)}
 if changed!=allowed:raise ValueError('Unexpected source changes '+str(changed))
 for name in ('purchase_glyph_audit.json','ui_tracker_audit.json'):
  audit=json.loads((B/'build'/name).read_text())
  if audit['status']!='PASS' or any(digest(B/p)!=sha for p,sha in audit['files'].items()):raise ValueError('Audited input changed '+name)
 old={e[:3]:read_resource(PREVIOUS,e)for e in read_index(PREVIOUS)}
 if len(old)!=953:raise ValueError('Unexpected original resource table')
 script=next(k for k in old if k[0]==0x073faa07);new=dict(old);new[script]=script_resource(dll.read_bytes())
 OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,v)for k,v in new.items()]);actual={e[:3]:read_resource(package,e)for e in read_index(package)}
 if actual!=new or any(actual[k]!=v for k,v in old.items()if k!=script):raise ValueError('Previous assets changed')
 manifest=dict(version='0.14.3',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=digest(package),assembly_sha256=digest(dll),previous_sha256=SHA,resources=len(actual),test_suites=len(reports),previous_non_script_resources_byte_identical=952,changed_sources=sorted(changed),added_resources=0,features=['Live tracker attaches to actual native Puck/SimDisplay NewHUD category; BuildBuy parent retained in editing','Construction button opens native Buy and immediately enables for-sale picking; tag-off/Esc/native exit closes tools panel','Full tracker collapse hides puck, tool/perk buttons and all panes; only rank tube and arrow remain; hidden world hit areas pass clicks','Community value = furnished lot + 10000 per rank; residential value = 10000 per rank','Glyph uses nonoccupying animated-pose FX attachment after transform-driver startup; native success/already-attached codes accepted','Restaurant companions with actual menu consideration may display interest even if visit arrival phase remains','Bounded factory/anchor/display diagnostics appended to runtime dump and final world-cleanup trace'],limitations=['Native TS3 rendering, layer visibility and real FX slot playback still require the user runtime test','Glyph uses original mesh but native SolidPhong and adapted two-second clock; original cel effect shader/timing not certified'],game_controlled=False,saves_changed=False)
 (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
 for name in ('compile_manifest.json','verification_stamp.json','test_report.json','purchase_glyph_audit.json','ui_tracker_audit.json'):shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'docs/CORRECCIONES_UI_INTERES_0_14_3.md',OUT/'LEEME.md')
 for name in ('Recoger_diagnostico.cmd','Recoger_diagnostico.ps1'):
  content=(PREVIOUS.parent/name).read_text(encoding='utf-8-sig').replace('business_0_14_2','business_0_14_3').replace('0.14.2','0.14.3');(OUT/name).write_text(content,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:v for k,v in manifest.items()if k not in ('features','limitations')},indent=2))
if __name__=='__main__':main()
