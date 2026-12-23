"""0.38.35 on the EXACT 0.38.34 package (user, 12/12/2026: «Los iconos se ven demaciado grandes dentro del botón. Cambia
el orden y pon primero el de la caja registradora y luego el del reloj»):
- Elanvr.OpenForBusiness.TownBar: icons drawn at 0.65 of the glass (was 0.9); information (cash register) first, schedule
  (stopwatch) second (tools/build_town_business_ui_03833.py, output town_business_ui_0_38_35).
- Bootstrap.cs: version 0.38.35.
Resources: replaces the DLL and the TownBar layout; every other resource of 0.38.34 stays byte-identical.
Dry run: OFB_PACKAGE_OUT=<scratch dir> packs and checks there, without docs, checkpoint or delivery files.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/town_icon_0_38_35');R=Path(os.environ.get('OFB_PACKAGE_OUT')or'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.35')
UI=Path('D:/TS3_Modding_Build/OFB/town_business_ui_0_38_35');NAMES=['Elanvr.OpenForBusiness.TownBar','Elanvr.OpenForBusiness.BusinessInfo'];LAYOUT=0x025c95b6;STBL=0x220557da
DRY=bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.34/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='4daf0699d9d24e00c5482b962a43ef8b40875779c8064da78a6e55f9a1bbe0e8'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs'}
EXPECTED_ADDED=set()
EVIDENCE=os.environ.get('OFB_BENCH_EVIDENCE')or'bench pending; offline: compile, 59-suite gate, clothing booth managed flow (tests/run_clothing_booth_tests.py)'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 basehash=sha(BASE);assert basehash==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if n in prior and prior[n]!=h);added=sorted(set(sources)-set(prior))
 assert set(changed)==EXPECTED_CHANGED and set(added)==EXPECTED_ADDED and set(prior)<=set(sources),(changed,added)
 writer.BASE=BASE;writer.VERSION='0.38.35.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 import verify_text_catalog_03626 as catalog_check
 assert catalog_check.main()==0,'Localizable literal missing from the catalog'
 import verify_massage_lemonade_0370 as ml_check
 assert ml_check.main([])==0,'Massage/lemonade contract failed'
 import verify_massage_fixes_0372 as fix_check
 assert fix_check.main([])==0,'0.37.2 massage/lemonade fix contract failed'
 import verify_workbench_uv_selectors_03631 as uv_check
 import verify_workbench_cutouts_03632 as cut_check
 import subprocess
 booth=subprocess.run([sys.executable,str(B/'tests/run_clothing_booth_tests.py')],capture_output=True,text=True,cwd=str(B))
 assert booth.returncode==0 and 'managed flow PASS' in booth.stdout,booth.stdout[-2000:]+booth.stderr[-2000:]
 booth_line=booth.stdout.strip().splitlines()[-1]
 kept=dict(original);extra={}
 base=open(BASE,'rb')
 def raw_of(key):e=original[key];base.seek(e[3]);return base.read(e[4])
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 from package_mod import fnv
 import re as _re
 ui=read(UI/'manifest.json');assert ui['version']=='0.38.35'and ui['layouts']==NAMES and len(ui['resources'])==25
 import native_image_index as nii
 idx=nii.index();layouts={}
 for lr in ui['resources']:
  lkey=(lr['type'],lr['group'],lr['instance']);lraw=(UI/lr['file']).read_bytes();assert hashlib.sha256(lraw).hexdigest()==lr['sha256']
  assert lkey in original,('0.38.34 resource missing',lkey)
  if lr['sha256']==lr['replaces_sha256']:assert raw_of(lkey)==lraw,('should be byte-identical',lkey);continue
  assert lr['type']==LAYOUT and lr['name']==NAMES[0],('only the bar layout changes',lr.get('name'),lr.get('locale'))
  assert hashlib.sha256(raw_of(lkey)).hexdigest()==lr['replaces_sha256'],'0.38.34 bar layout differs from its manifest'
  used=set(_re.findall(r'2f7d0004:[0-9a-f]{8}:([0-9a-f]{16})',lraw.decode('utf8')));assert all(u in idx for u in used),sorted(u for u in used if u not in idx)
  assert 'cba619a263e282f8'in used and '4ad04f6aa2cb1d11'not in used and lraw.decode('utf8').count('value="0.65"')==2
  del kept[lkey];extra[lkey]=lraw;layouts[lr['name']]=dict(sha256=lr['sha256'],replaces_sha256=lr['replaces_sha256'],controls=lr['controls'])
 assert list(layouts)==[NAMES[0]]
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,extra,script,replacement,pending)
 count=writer.round_trip(pending,kept,extra,script,replacement);assert count==len(original),(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.35',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.35.0',resources=count,
  replaced_resources=2,replaced=dict(dll=1,layouts=layouts),added_resources=0,removed_resources=0,unchanged_previous_resources=len(original)-2,
  base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],booth_flow_tests=booth_line,
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,strings=dict(added=[],tables_changed=0),
  fixes=['Edit Town business strip: smaller icons (0.65 of the glass); cash register first, stopwatch second'],
  native_game_executed='test bench (lab DLL)' if os.environ.get('OFB_BENCH_EVIDENCE') else 'not yet (bench pending)')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 if DRY:print('DRY RUN PASS:',count,'resources;',report['package_sha256']);return
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 prev=BASE.parent
 for f in prev.iterdir():
  if f.is_file()and f.suffix=='.md'and f.name!='LEEME.md':shutil.copy2(f,R/f.name)
 doc=B/'docs/NEGOCIO_EDITAR_CIUDAD_0_38_35.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL and TownBar layout replaced; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
