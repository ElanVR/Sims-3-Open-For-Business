"""0.38.2 on the EXACT 0.38.1 package: manager parity with TS2 (Employee Management Controller).

User request (6/12/2026): review the manager logic for parity with TS2; every difference was
put to the user and decided (docs/GERENTES_0_38_2.md):
- Make Toys/Flowers/Robots severity counts finished stock (TS2 priorities 1/430/330);
  an urgent duty moves a crafter after the piece in hand (bench loop stops, no cut).
- "Sell Lemonade" in the manager AI (TS2 280/350/440 by average hunger).
- Orders are the visible Assign Job social (OrderAccept); fallback after 20 sim minutes.
- No special rule for ordinary cashiers; several managers share the duty list;
  one order per manager per 30-minute scan.
- The check-in call is offered only when nobody of the owner household is on the lot.
- BusinessManagers.cs, BusinessModel.cs (ManagerRules), EmployeeOrder.cs (ManagerOrders),
  LemonadeService.cs (ManagerLemonade), WorkbenchInteraction.cs (handoff), BusinessUI.cs
  (CallAvailable), Bootstrap.cs (version 0.38.2).

Replaces the DLL only; every other resource of 0.38.1 stays byte-identical.
One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/manager_parity_0_38_2');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.2')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.1/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='af7882f60db375d0afa7094d56d8ce4d2e7d3a89250837cb4049dcfd9288cbab'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/shared/employees/BusinessManagers.cs','modules/core/business/BusinessModel.cs','modules/shared/employees/EmployeeOrder.cs','modules/services/massage_lemonade/LemonadeService.cs','modules/services/crafting/WorkbenchInteraction.cs','ui/business_hud/scripts/BusinessUI.cs'}
EXPECTED_ADDED=set()
EVIDENCE='OFB Test Bench manager scenario (lab DLL on 0.38.1): manager with "encargarse del negocio" orders the workbench and the lemonade stand through the visible Assign Job social, one order per scan; video reviewed frame by frame; see docs/GERENTES_0_38_2.md'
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
 writer.BASE=BASE;writer.VERSION='0.38.2.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 import verify_text_catalog_03626 as catalog_check
 assert catalog_check.main()==0,'Localizable literal missing from the catalog'
 import verify_workbench_uv_selectors_03631 as uv_check
 import verify_workbench_cutouts_03632 as cut_check
 import verify_massage_lemonade_0370 as ml_check
 assert ml_check.main([])==0,'Massage/lemonade contract failed'
 import verify_massage_fixes_0372 as fix_check
 assert fix_check.main([])==0,'0.37.2 massage/lemonade fix contract failed'
 parity=read(S/'manager_parity_verification.json');assert parity['status']=='PASS'and len(parity['negative_controls'])>=13
 for p,h in parity['inputs'].items():assert sha(p)==h,('parity verification is stale',p)
 kept=dict(original);script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,{},script,replacement,pending)
 count=writer.round_trip(pending,kept,{},script,replacement);assert count==len(original),(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.2',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.2.0',resources=count,replaced_resources=1,replaced=dict(dll=1),removed_resources=0,
  unchanged_previous_resources=len(original)-1,base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,
  targeted_tests=dict(manager_parity='tools/verify_manager_parity_0382.py (tests/ManagerParityTests0382.cs, 13 negative controls)',managers='tools/verify_managers_0290.py',manager_call='tools/verify_manager_call_0290.py',bench='OFB Test Bench manager scenario',text_catalog='tools/verify_text_catalog_03626.py',massage_lemonade='tools/verify_massage_lemonade_0370.py',massage_fixes='tools/verify_massage_fixes_0372.py'),
  intentionally_changed_legacy_expectations=dict(verify_manager_restock_0293='CashierRetainsDuty: the ordinary-cashier rule was removed by the user decision (TS2 has none)',verify_manager_regression_0294='CashierRetainsDuty: same decision'),
  native_game_executed='test bench (lab DLL); user validation pending')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 for doc,name in[(B/'docs/GERENTES_0_38_2.md','LEEME.md'),(B/'docs/gerentes_0_38_2.png','gerentes.png'),(B/'docs/HORARIO_NEGOCIO_0_38_1.md','HORARIO_NEGOCIO.md'),(B/'docs/CATALOGO_CATEGORIAS_0_37_4.md','CATALOGO.md'),(B/'docs/MASAJES_Y_LIMONADA_0_37_0.md','MASAJES_Y_LIMONADA.md')]:
  if doc.exists():shutil.copy2(doc,R/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
