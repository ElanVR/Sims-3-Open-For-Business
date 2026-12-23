"""0.38.3 on the EXACT 0.38.2 package: TS2 Set Price dialog for the massage table and the
lemonade stand, and the Massage Business Mod (simler90, MTS, UPDATE9) ported.

User request (6/12/2026):
1. Changing the massage / lemonade price must use the ported TS2 Set Price UI, as in TS2
   (massage 'Interaction - Set Price' -> 'Shops - Sell Price'; lemonade 'Stand - Change Price'
   -> Dialog type 0x28). ServicePriceDialog reuses the ticket price layout; the band is kept.
2. The Massage Business Mod completes the massage business TS2 left disabled: owner, family
   or employee works as the masseuse, customers decide by needs / price, either partner stops
   at -90, business lots charge Ask/Give/Learn, the manager never moves the masseuse.
   User decisions: the mod's hidden motive -> 24 sim-hour pause; always back to everyday clothes.
- TicketPriceDialog.cs (ServicePriceDialog), MassageLemonadeObjects.cs (PriceMode),
  LemonadeInteractions.cs, LemonadeService.cs (the stand never takes the masseuse), MassageInteractions.cs, MassageService.cs (rules, ManagerMassage),
  BusinessManagers.cs (Available), BusinessModel.cs (TalentData.LastMassage), Bootstrap.cs (0.38.3).
See docs/MASAJES_NEGOCIO_0_38_3.md.

Replaces the DLL only; every other resource of 0.38.2 stays byte-identical.
One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/massage_business_0_38_3');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.3')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.2/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='002690318b2868be9240d30e0fdf228f2d3d97dad68db2cc8f1c7286c0b654c9'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/shared/employees/BusinessManagers.cs','modules/core/business/BusinessModel.cs','modules/services/massage_lemonade/MassageService.cs','modules/services/massage_lemonade/MassageInteractions.cs','modules/services/massage_lemonade/LemonadeInteractions.cs','modules/services/massage_lemonade/LemonadeService.cs','modules/services/massage_lemonade/MassageLemonadeObjects.cs','ui/pricing/ticket/scripts/TicketPriceDialog.cs'}
EXPECTED_ADDED=set()
EVIDENCE='OFB Test Bench massage_business scenario (lab DLL on 0.38.2): TS2 Set Price dialog clicked on the table (accept) and the stand (cancel), owner assigns the employee masseuse, a visiting neighbour buys a massage (owner paid, ledger), the manager never moves the masseuse; video reviewed frame by frame; see docs/MASAJES_NEGOCIO_0_38_3.md'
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
 writer.BASE=BASE;writer.VERSION='0.38.3.0';dll,dllhash,stamp=writer.check_build()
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
 import verify_massage_business_0383 as mb_check
 assert mb_check.main()==0,'0.38.3 massage business verification failed'
 mb=read(S/'massage_business_verification.json');assert mb['status']=='PASS'and len(mb['negative_controls'])>=6 and len(mb['contracts'])>=20
 for p,h in mb['inputs'].items():assert sha(p)==h,('massage business verification is stale',p)
 kept=dict(original);script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,{},script,replacement,pending)
 count=writer.round_trip(pending,kept,{},script,replacement);assert count==len(original),(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.3',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.3.0',resources=count,replaced_resources=1,replaced=dict(dll=1),removed_resources=0,
  unchanged_previous_resources=len(original)-1,base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,
  targeted_tests=dict(massage_business='tools/verify_massage_business_0383.py (tests/ServicePriceTests0383.cs, tests/MassageManagerTests0383.cs, 6 negative controls, 20 source contracts)',bench='OFB Test Bench massage_business scenario',text_catalog='tools/verify_text_catalog_03626.py',massage_lemonade='tools/verify_massage_lemonade_0370.py',massage_fixes='tools/verify_massage_fixes_0372.py'),
  environment_notes=dict(legacy_manager_verifiers='verify_manager_parity_0382, verify_managers_0290 and verify_manager_call_0290 do not compile their harness here (OFBLocalization not in their file list) even on the exact 0.38.2 checkpoint sources; the 0.38.3 manager change is covered by verify_massage_business_0383 and the bench'),
  native_game_executed='test bench (lab DLL); user validation pending')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 for doc,name in[(B/'docs/MASAJES_NEGOCIO_0_38_3.md','LEEME.md'),(B/'docs/masajes_negocio_0_38_3.png','masajes_negocio.png'),(B/'docs/GERENTES_0_38_2.md','GERENTES.md'),(B/'docs/HORARIO_NEGOCIO_0_38_1.md','HORARIO_NEGOCIO.md'),(B/'docs/CATALOGO_CATEGORIAS_0_37_4.md','CATALOGO.md'),(B/'docs/MASAJES_Y_LIMONADA_0_37_0.md','MASAJES_Y_LIMONADA.md')]:
  if doc.exists():shutil.copy2(doc,R/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
