"""0.38.39 on the EXACT 0.38.38 package (formal employment, 13/12/2026):
- Every employee holds a formal post (EmployeeOccupation) while he works for a business: his career panel shows the
  business, the post (Empleado / Gerente) and the wage, and story progression (NRaas) no longer sees him unemployed, so
  it stops giving him a skill profession that the job exclusivity took back again and again, with the native notice.
- Business tracker: clicking the puck cycles Level, Value and Profit again with the real mouse (it never received
  the click: the caption refresh ignored the mouse and the view panels covered it).
- The post goes when he stops working there (fired, resigned, business ended); a native quit of a Sim the player controls
  is resigning; mod removal strips it from every Sim.
- Dream-job offer (user, 13/12/2026): when world progression gives an employee his dream job he resigns; the owner
  can convince him without a raise (50 %), offer a raise (70 %) or let him go; NPC owners try without a raise. One who
  stays is not tempted for a week. Retirement ends the employment, with a notice.
Resources: replaces the DLL and the 23 main STBL (+10 rows each); every other resource of 0.38.38 stays byte-identical.
Dry run: OFB_PACKAGE_OUT=<scratch dir> packs and checks there, without docs, checkpoint or delivery files.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/formal_job_0_38_39');R=Path(os.environ.get('OFB_PACKAGE_OUT')or'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.39')
DRY=bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.38/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='d7c782333166d900ec7c5fddff3e077d6de95860db355a3ae70ac2dcf56f731f'
EXPECTED_CHANGED={'modules/core/business/Market.cs','ui/business_hud/scripts/BusinessHud.cs','modules/core/lifecycle/Bootstrap.cs','modules/core/lifecycle/ModRemoval.cs','modules/shared/employees/EmployeeEmployment.cs','modules/core/business/BusinessModel.cs','modules/shared/localization/OFBLocalization.cs'}
EXPECTED_ADDED={'modules/shared/employees/EmployeeOccupation.cs','modules/shared/employees/EmployeeOffers.cs'}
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
 writer.BASE=BASE;writer.VERSION='0.38.39.0';dll,dllhash,stamp=writer.check_build()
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
 from localize_dream_offers_03839 import STRINGS
 assert st['version']=='0.38.39' and set(st['added_keys'])==set(STRINGS),st['added_keys']
 for r in st['resources']:
  key=(r['type'],r['group'],r['instance']);raw=(S/r['file']).read_bytes();assert hashlib.sha256(raw).hexdigest()==r['sha256'],r['file']
  assert r['type']==0x220557da and key in original and hashlib.sha256(raw_of(key)).hexdigest()==r['replaces_sha256'],('STBL differs from 0.38.38',key)
  del kept[key];extra[key]=raw
 base.close()
 assert st['runtime_sha256']==sha(B/'modules/shared/localization/OFBLocalization.cs'),'key tree changed after the strings step'
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,extra,script,replacement,pending)
 count=writer.round_trip(pending,kept,extra,script,replacement);assert count==len(original),(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.39',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.39.0',resources=count,
  replaced_resources=24,replaced=dict(dll=1,stbl=23),added_resources=0,removed_resources=0,unchanged_previous_resources=len(original)-24,
  base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],booth_flow_tests=booth_line,
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,strings=dict(added=st['added_keys'],tables_changed=23),
  fixes=['Formal employment: employees hold EmployeeOccupation while they work for a business (NRaas no longer reassigns skill professions)','Post released on firing, resignation, end of business and mod removal; never left in QuitCareers or as a pension','Business tracker: the puck (Level/Value/Profit) takes real mouse clicks again (captions set IgnoreMouse; view panels covered it)','Dream-job offer: owner chooses convince (50 %), raise (70 %) or let go; NPC owners convince; a week of loyalty after staying','Retirement ends the employment with a notice (no pension from the post)'],
  native_game_executed='test bench (lab DLL)' if os.environ.get('OFB_BENCH_EVIDENCE') else 'not yet (bench pending)')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 if DRY:print('DRY RUN PASS:',count,'resources;',report['package_sha256']);return
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 prev=BASE.parent
 for f in prev.iterdir():
  if f.is_file()and f.suffix=='.md'and f.name!='LEEME.md':shutil.copy2(f,R/f.name)
 doc=B/'docs/EMPLEO_FORMAL_0_38_39.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL + 23 STBL replaced; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
