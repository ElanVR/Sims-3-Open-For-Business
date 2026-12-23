"""0.38.13 on the EXACT 0.38.12 package: dressing-booth WooHoo / Try For Baby made 1:1 with TS2 Open for Business.

User request (8/12/2026): "Las interacciones de ñiqui ñiqui e ir por el bebé creo que son del probador creo que no
están bien implementadas para que sean 1-1 a como funcionan en los sims 2. Revisalas por favor."
User decisions: "Igual que TS2" (only with an adult, non-family Sim inside trying clothes on; the actor sneaks in and
the occupant decides; no partner picker on an empty booth), "Los de TS2" (adults, not family; no TS3 liking gate),
and for Join "Sí, igual que TS2": the rack's "Ask To Join..." (the joiner walks over and decides; yes = plays in
without asking the occupant, no = refusal gesture outside); no Join entries on the booth; no NPC autonomy.
- ClothingBoothSocials.cs: booth WooHoo/TFB only via the TS2 PlayIn TEST; the occupant decides (7F48AF7A:2007
  param0); rack Ask To Join (BoothAskToJoin, 7FE10572:2018/201B -> 7F48AF7A:200F/2011); TS2 eligibility.
- ClothingObjects.cs: booth join window (AcceptingJoin / TrialRack / RequestedAccepted).
- ClothingFittingJourney.cs: opens the window only while the trial outfit is on inside the booth.
- ClothingRetail.cs: binds Ask To Join on racks.
- Bootstrap.cs: version 0.38.13.

Resources: replaces ONLY the DLL. No STBL change (every label already in the catalog). Every other resource of
0.38.12 stays byte-identical. One complete .package; no DLL in Overrides.
Dry run: OFB_PACKAGE_OUT=<scratch dir> packs and checks there, without docs, checkpoint or delivery files.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/booth_romance_0_38_13');R=Path(os.environ.get('OFB_PACKAGE_OUT')or'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.13');DRY=bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.12/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='c33f259a061b831cb55ecaf850a13c49b2e4e0ffaf31f705295333552722d9c4'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/clothing/objects/fitting_booth/scripts/ClothingBoothSocials.cs',
 'modules/clothing/logic/ClothingFittingJourney.cs','modules/clothing/object_adapters/ClothingObjects.cs','modules/clothing/logic/ClothingRetail.cs'}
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
 writer.BASE=BASE;writer.VERSION='0.38.13.0';dll,dllhash,stamp=writer.check_build()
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
 report=dict(status='PASS',version='0.38.13',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.13.0',resources=count,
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
 if (prev/'LEEME.md').exists():shutil.copy2(prev/'LEEME.md',R/'ROPA_ANIMACIONES.md')
 doc=B/'docs/PROBADOR_NIQUI_NIQUI_0_38_13.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
