"""0.38.27 on the EXACT 0.38.26 package: one staff picker for every assignment (user, 10/12/2026).
"Necesito que estandarices la forma de asignar tareas a los empleados": a single entry per object opens the same
ObjectPicker (photo + name, current assignment, badges) over the staff of the object's business, present or not.
"Puesto fijo como en la caja": the lemonade stand and the workbench keep the chosen employee as a fixed post.
- BusinessUI.cs: AssignStaff (3 columns, optional clear row), Title, HeaderAssignment/HeaderBadges.
- RestaurantInteractions.cs / RegisterInteractions.cs / SalonService.cs: their pickers use AssignStaff.
- MassageInteractions.cs: one 'Asignar masajista...' entry (was one pie row per present employee); clear row.
- LemonadeInteractions.cs / LemonadeService.cs / MassageLemonadeObjects.cs: one 'Asignar a vender limonada...'
  entry; LemonadeStand.AssignedOperatorId (persisted) + LemonadeService.Assigned on the stand tick.
- WorkbenchInteraction.cs: one 'Asignar tarea a...' entry -> staff -> product -> design; present employee with a
  free bench keeps the original order social, otherwise the post is written directly; clear row.
- OFBLocalization.cs: key tree + 4 texts (tools/localize_staff_picker_03827.py, _release_03827.py).
- Bootstrap.cs: version 0.38.27.
Resources: replaces the DLL and the 23 main STBL (+4 rows each); every other resource of 0.38.26 stays byte-identical.
One complete .package; no DLL in Overrides.
Dry run: OFB_PACKAGE_OUT=<scratch dir> packs and checks there, without docs, checkpoint or delivery files.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/staff_picker_0_38_27');R=Path(os.environ.get('OFB_PACKAGE_OUT')or'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.27');DRY=bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.26/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='f3b1e230d686318bf16736cdc817ca86789f524a1a2e08af7a93152fbc6cb272'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/restaurant/logic/RestaurantInteractions.cs','modules/retail/objects/cash_register/scripts/RegisterInteractions.cs','modules/services/crafting/WorkbenchInteraction.cs','modules/services/logic/SalonService.cs','modules/services/massage_lemonade/LemonadeInteractions.cs','modules/services/massage_lemonade/LemonadeService.cs','modules/services/massage_lemonade/MassageInteractions.cs','modules/services/massage_lemonade/MassageLemonadeObjects.cs','modules/shared/localization/OFBLocalization.cs','ui/business_hud/scripts/BusinessUI.cs'}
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
 writer.BASE=BASE;writer.VERSION='0.38.27.0';dll,dllhash,stamp=writer.check_build()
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
 assert sorted(st['added_keys'])==sorted(['Asignación actual','Insignias','Asignado aquí','Quitar asignación']),st['added_keys']
 for r in st['resources']:
  key=(r['type'],r['group'],r['instance']);raw=(S/r['file']).read_bytes();assert hashlib.sha256(raw).hexdigest()==r['sha256'],r['file']
  assert r['type']==0x220557da and key in original and hashlib.sha256(raw_of(key)).hexdigest()==r['replaces_sha256'],('STBL differs from 0.38.26',key)
  del kept[key];extra[key]=raw
 assert st['runtime_sha256']==sha(B/'modules/shared/localization/OFBLocalization.cs'),'key tree changed after the strings step'
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,extra,script,replacement,pending)
 count=writer.round_trip(pending,kept,extra,script,replacement);assert count==len(original),(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.27',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.27.0',resources=count,
  replaced_resources=24,replaced=dict(dll=1,stbl=23),added_resources=0,removed_resources=0,unchanged_previous_resources=len(original)-24,
  base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],booth_flow_tests=booth_line,
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,strings=dict(added=st['added_keys'],tables_changed=23),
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
 doc=B/'docs/SELECTOR_DE_PERSONAL_0_38_27.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL + 23 STBL replaced; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
