"""0.38.17 on the EXACT 0.38.16 package: business options from another lot travel there first (TS3 native behaviour).
User: "si, que viaje y lo mismo quiero que pase con las opciones de negocio cuando el negocio sea propiedad de la unidad domestica activa."
- Interactions.cs: BusinessTravel (pie-menu Assume/LotOf, Arrive for regular options, Defer + BusinessTravelTo for immediate ones).
  Only player-directed choices of selectable Sims; autonomy and NPCs keep their previous behaviour exactly.
- Customer options (clothing browse/buy/try-on, lemonade, massage, salon, pet shop, restaurant, venue controls) and owner
  options (price, stock, sign, restock, register, displays, production, lemonade/massage/salon/pet management) use it.
- Bootstrap.cs: version 0.38.17.
Resources: replaces ONLY the DLL; every other resource of 0.38.16 stays byte-identical. One complete .package; no DLL in Overrides.
Dry run: OFB_PACKAGE_OUT=<scratch dir> packs and checks there, without docs, checkpoint or delivery files.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/business_travel_0_38_17');R=Path(os.environ.get('OFB_PACKAGE_OUT')or'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.17');DRY=bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.16/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='425b7dda8a0c322d7823482906229a8c35501ffbf6ca310eef74fa0bcc0614cf'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/core/interactions/Interactions.cs','modules/clothing/objects/clothing_racks/scripts/ClothingRackUse.cs',
 'modules/clothing/logic/ClothingRetail.cs','modules/clothing/logic/ClothingInteractions.cs','modules/clothing/objects/fitting_booth/scripts/ClothingTryOn.cs',
 'modules/core/interactions/BusinessPriceAction.cs','modules/retail/objects/cash_register/scripts/RegisterInteractions.cs','modules/retail/logic/displays/ShopFixtures.cs',
 'modules/retail/logic/CommercialBusiness.cs','modules/services/logic/Crafting.cs','modules/restaurant/logic/RestaurantInteractions.cs',
 'modules/services/massage_lemonade/LemonadeInteractions.cs','modules/services/massage_lemonade/LemonadeService.cs','modules/services/massage_lemonade/MassageInteractions.cs',
 'modules/services/logic/SalonService.cs','modules/services/logic/SalonRequest.cs','modules/services/logic/SalonWork.cs','modules/pets/logic/PetShopInteraction.cs'}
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
 assert set(changed)==EXPECTED_CHANGED and not added and set(prior)<=set(sources),(changed,added)
 writer.BASE=BASE;writer.VERSION='0.38.17.0';dll,dllhash,stamp=writer.check_build()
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
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,extra,script,replacement,pending)
 count=writer.round_trip(pending,kept,extra,script,replacement);assert count==len(original),(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.17',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.17.0',resources=count,
  replaced_resources=1,replaced=dict(dll=1),added_resources=0,removed_resources=0,unchanged_previous_resources=len(original)-1,
  base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],booth_flow_tests=booth_line,
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,strings=dict(added=[],tables_changed=0),
  ts2_reference=dict(booth_ttab='7FA739E2/7FA267EF: WooHoo 2004/2005, Try For Baby 200B/200C, Join 200F/2010 and 2011/2012 (Hide Menu)',
   rack_ttab='7FE10572 menu 3: Ask To Join.../WooHoo|Try For Baby 2018/201B',decision='7F48AF7A:2007 (param0 decides)',playin_test='7F48AF7A:2005'),
  ts2_differences=['family test uses the native TS3 blood/step relation rule (TS2 family relationship types 1..8)',
   'Try For Baby uses the TS3 fertility checks without the TS3 liking gate (TS2 Can We Get Pregnant)',
   'a refused Ask To Join records the refusal memory; the TS2 relationship adjustment on refusal is not applied',
   'no NPC autonomy for booth WooHoo / Ask To Join (TS2 has none for Join either)'],
  native_game_executed='test bench (lab DLL)' if os.environ.get('OFB_BENCH_EVIDENCE') else 'not yet (bench pending)')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 if DRY:print('DRY RUN PASS:',count,'resources;',report['package_sha256']);return
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 prev=BASE.parent
 for f in prev.iterdir():
  if f.is_file()and f.suffix=='.md'and f.name!='LEEME.md':shutil.copy2(f,R/f.name)
 doc=B/'docs/VIAJE_A_NEGOCIOS_0_38_17.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
