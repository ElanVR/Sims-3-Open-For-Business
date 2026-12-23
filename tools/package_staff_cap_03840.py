"""0.38.40 on the EXACT 0.38.39 package (no staff cap, 13/12/2026):
- User: «Podrías retirar el limite de 8 empleados por negocio?». BusinessPresentation.CanHire no longer caps the staff
  (hiring window, direct hire social, Market.Hire).
- Hiring window: «Personal: N» (staff after the marked hires, TownBusinessText.Staff) instead of «Sims restantes que
  puedes contratar: N» (user's choice).
- Business information window (Edit Town): eight employees per page with the hiring window's ItemGrid pager
  (user's choice «Páginas»); header «Personal: N» without «/8».
- Hire notice: «Empleados contratados: {0}. Personal: {1}.» (new catalog message, 23 locales).
Resources: replaces the DLL, the 23 main STBL (+1 row each), the BusinessInfo layout and the 23 private TownBusiness STBL
(«Staff» without «/8»); every other resource of 0.38.39 stays byte-identical.
Dry run: OFB_PACKAGE_OUT=<scratch dir> packs and checks there, without docs, checkpoint or delivery files.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/staff_cap_0_38_40');R=Path(os.environ.get('OFB_PACKAGE_OUT')or'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.40')
TOWN=Path('D:/TS3_Modding_Build/OFB/town_business_ui_0_38_40/manifest.json')
DRY=bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.39/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='6548129e95239910ea2a8c685e66c87acecd53180834b430ef9b95c60a511327'
EXPECTED_CHANGED={'modules/core/business/Market.cs','modules/core/lifecycle/Bootstrap.cs','modules/shared/localization/OFBLocalization.cs','ui/business_hud/scripts/BusinessPresentation.cs','ui/business_hud/scripts/BusinessUI.cs','ui/business_management/scripts/BusinessDialog.cs','ui/business_town/scripts/BusinessInfoDialog.cs','ui/business_town/scripts/TownBusinessText.cs'}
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
 writer.BASE=BASE;writer.VERSION='0.38.40.0';dll,dllhash,stamp=writer.check_build()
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
 st=read(S/'strings_manifest.json');assert st['base_sha256']==BASEHASH and len(st['resources'])==23
 import localize_staff_cap_03840
 assert st['version']=='0.38.40' and set(st['added_keys'])==set(localize_staff_cap_03840.strings()),st['added_keys']
 for r in st['resources']:
  key=(r['type'],r['group'],r['instance']);raw=(S/r['file']).read_bytes();assert hashlib.sha256(raw).hexdigest()==r['sha256'],r['file']
  assert r['type']==0x220557da and key in original and hashlib.sha256(raw_of(key)).hexdigest()==r['replaces_sha256'],('STBL differs from 0.38.39',key)
  del kept[key];extra[key]=raw
 # Town business UI (tools/build_town_business_ui_03833.py, 0.38.40): the BusinessInfo layout and its private STBL.
 town=read(TOWN);assert town['version']=='0.38.40';town_changed=dict(layout=0,stbl=0)
 for r in town['resources']:
  key=(r['type'],r['group'],r['instance']);raw=(TOWN.parent/r['file']).read_bytes();assert hashlib.sha256(raw).hexdigest()==r['sha256'],r['file']
  assert key in original and hashlib.sha256(raw_of(key)).hexdigest()==r['replaces_sha256'],('town resource differs from 0.38.39',r.get('name')or r.get('locale'))
  if r['sha256']==r['replaces_sha256']:continue
  assert key not in extra;del kept[key];extra[key]=raw;town_changed['layout' if r['type']==0x025c95b6 else 'stbl']+=1
 assert town_changed==dict(layout=1,stbl=23),town_changed
 base.close()
 assert st['runtime_sha256']==sha(B/'modules/shared/localization/OFBLocalization.cs'),'key tree changed after the strings step'
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,extra,script,replacement,pending)
 count=writer.round_trip(pending,kept,extra,script,replacement);assert count==len(original),(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.40',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.40.0',resources=count,
  replaced_resources=48,replaced=dict(dll=1,stbl=23,town_layout=1,town_stbl=23),added_resources=0,removed_resources=0,unchanged_previous_resources=len(original)-48,
  base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],booth_flow_tests=booth_line,
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,strings=dict(added=st['added_keys'],tables_changed=23,town_tables_changed=23,town_text_changed=['Staff']),
  fixes=['No staff cap per business (CanHire): the hiring window, the direct hire social and Market.Hire accept a ninth employee and more','Hiring window: «Personal: N» replaces «Sims restantes que puedes contratar: N»','Business information window: staff card pages eight employees at a time (ItemGrid pager); header «Personal: N»','Hire notice without «/8»'],
  native_game_executed='test bench (lab DLL)' if os.environ.get('OFB_BENCH_EVIDENCE') else 'not yet (bench pending)')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 if DRY:print('DRY RUN PASS:',count,'resources;',report['package_sha256']);return
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 prev=BASE.parent
 for f in prev.iterdir():
  if f.is_file()and f.suffix=='.md'and f.name!='LEEME.md':shutil.copy2(f,R/f.name)
 shutil.copy2(prev/'LEEME.md',R/'EMPLEO_FORMAL.md')
 doc=B/'docs/SIN_LIMITE_EMPLEADOS_0_38_40.md'
 shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL + 23 STBL + BusinessInfo layout + 23 town STBL replaced; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
