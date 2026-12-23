"""0.38.31 on the EXACT 0.38.30 package (user, 10/12/2026: «Opción A»):
- StaffJob gains Lemonade and Masseuse (appended; saved values keep their meaning). The lemonade stand and the massage
  table set that task (no more "Ventas" underneath); "Quitar asignación" there leaves the employee "Sin asignar";
  these tasks are given only at their object (employee menu / HUD lists hide them) and the manager never reassigns them.
  Saves from 0.38.30 heal: an employee holding the stand or table under "Ventas" takes the post's task.
- Restaurant assignments (podium, stove, employee "trabajar como") release the old posts and stop the old work at once.
- The stand / table waiting loops stop when the employee is reassigned or the player calls him (orders no longer stall).
- Remote management list shows the post name. Bootstrap.cs: version 0.38.31.
- Direction orders (owner and manager) pass the duty interactions' social block (register, salon chair, stove, podium);
  an idle duty yields, posts do not re-take the employee while the order runs, and an order whose pair cannot meet
  retries up to 3 times after the employee steps into open space.
- Employees lose the full moon's temporary zombie / zombie freeze (user, 11/12/2026); a cut lemonade GetIn plays GetOut
  or returns the operator to the slot.
Resources: replaces only the DLL; every other resource of 0.38.30 stays byte-identical. One complete .package; no DLL in Overrides.
Dry run: OFB_PACKAGE_OUT=<scratch dir> packs and checks there, without docs, checkpoint or delivery files.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/staff_jobs_0_38_31');R=Path(os.environ.get('OFB_PACKAGE_OUT')or'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.31')
DRY=bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.30/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='be34db383e4c59aef16816cdd2e6a24f8b14d0f221c6bc65e89cc42fdeb21c49'
EXPECTED_CHANGED={'modules/restaurant/logic/RestaurantInteractions.cs', 'modules/restaurant/logic/RestaurantFlow.cs', 'modules/services/massage_lemonade/LemonadeInteractions.cs', 'modules/services/massage_lemonade/LemonadeService.cs', 'modules/services/massage_lemonade/MassageService.cs', 'ui/business_hud/scripts/BusinessUI.cs', 'modules/services/massage_lemonade/MassageInteractions.cs', 'modules/shared/employees/BusinessManagers.cs', 'modules/core/lifecycle/Bootstrap.cs', 'modules/core/business/BusinessModel.cs', 'modules/shared/employees/EmployeeManagement.cs', 'modules/shared/employees/EmployeeOrder.cs', 'modules/shared/socials/OriginalBusinessSocial.cs', 'modules/services/massage_lemonade/MassageLemonadeScene.cs', 'modules/core/interactions/Interactions.cs', 'modules/services/logic/SalonWork.cs', 'modules/restaurant/objects/stove/scripts/RestaurantChefDuty.cs', 'modules/restaurant/objects/host_stand/scripts/RestaurantHostDuty.cs', 'modules/core/business/BusinessSession.cs', 'modules/core/business/Market.cs'}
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
 writer.BASE=BASE;writer.VERSION='0.38.31.0';dll,dllhash,stamp=writer.check_build()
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
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,extra,script,replacement,pending)
 count=writer.round_trip(pending,kept,extra,script,replacement);assert count==len(original),(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.31',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.31.0',resources=count,
  replaced_resources=1,replaced=dict(dll=1),added_resources=0,removed_resources=0,unchanged_previous_resources=len(original)-1,
  base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],booth_flow_tests=booth_line,
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,strings=dict(added=[],tables_changed=0),
  fixes=['lemonade stand and massage table are tasks of their own (StaffJob.Lemonade/Masseuse)','restaurant assignments stop the old work','fixed-post loops yield to player orders'],
  native_game_executed='test bench (lab DLL)' if os.environ.get('OFB_BENCH_EVIDENCE') else 'not yet (bench pending)')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 if DRY:print('DRY RUN PASS:',count,'resources;',report['package_sha256']);return
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 prev=BASE.parent
 for f in prev.iterdir():
  if f.is_file()and f.suffix=='.md'and f.name!='LEEME.md':shutil.copy2(f,R/f.name)
 doc=B/'docs/TAREAS_DE_PUESTO_0_38_31.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
