"""0.38.28 on the EXACT 0.38.27 package: the staff assignment window rebuilt as list + card with native TS3 art.
User (10/12/2026): "Creo que podrías mejorar mucho el diseño del selector" -> design A (list + card): "en la ficha en vez
de poner las insignias en texto, pon los iconos y coloca un resumen de las habilidades del empleado también".
- StaffPickerDialog.cs (new): Elanvr.OpenForBusiness.StaffPicker (base 0xD0FDB000, 712x536): six staff rows with photo,
  name and assignment; card with photo, assignment, presence on the lot, badge icons (skills panel badge art) and the
  seven business skills as the skills panel's icon + BubbleMeter; "Quitar asignación" glass button; accept / cancel.
- BusinessUI.cs: AssignStaff opens it (same entries, same results); the 0.38.27 ObjectPicker is the fallback.
- OFBLocalization.cs: key tree + 3 texts (tools/localize_staff_window_03828.py, _release_03828.py).
- Post names (user 10/12/2026): BusinessUI.StaffPost / LemonadePost / WorkbenchPost; LemonadeInteractions.cs and
  WorkbenchInteraction.cs entries 'Asignar vendedor de limonada' / 'Asignar fabricante de robótica|juguetes' / 'Asignar florista';
  BusinessHud.cs shows the post as the current task.
- Bootstrap.cs: version 0.38.28.
Resources: replaces the DLL and the 23 main STBL (+11 rows each); ADDS the layout (tools/build_staff_picker_ui_03828.py);
every other resource of 0.38.27 stays byte-identical. One complete .package; no DLL in Overrides.
Dry run: OFB_PACKAGE_OUT=<scratch dir> packs and checks there, without docs, checkpoint or delivery files.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/staff_picker_0_38_28');R=Path(os.environ.get('OFB_PACKAGE_OUT')or'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.28')
UI=Path('D:/TS3_Modding_Build/OFB/staff_picker_ui_0_38_28');DRY=bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.27/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='cafcff2317188fe985bf2002802947ffbb7cdf103ffa305ae6c547d729a8ed7a'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/shared/localization/OFBLocalization.cs','ui/business_hud/scripts/BusinessUI.cs','ui/business_hud/scripts/BusinessHud.cs','modules/services/crafting/WorkbenchInteraction.cs','modules/services/massage_lemonade/LemonadeInteractions.cs'}
EXPECTED_ADDED={'ui/business_hud/scripts/StaffPickerDialog.cs'}
NAME='Elanvr.OpenForBusiness.StaffPicker';LAYOUT=0x025c95b6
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
 writer.BASE=BASE;writer.VERSION='0.38.28.0';dll,dllhash,stamp=writer.check_build()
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
 assert st['version']=='0.38.28' and sorted(st['added_keys'])==sorted(['En el solar','Fuera del solar','{0} · nivel {1}','Vendedor de limonada','Asignar vendedor de limonada','Fabricante de robots','Asignar fabricante de robótica','Fabricante de juguetes','Asignar fabricante de juguetes','Florista','Asignar florista']),st['added_keys']
 for r in st['resources']:
  key=(r['type'],r['group'],r['instance']);raw=(S/r['file']).read_bytes();assert hashlib.sha256(raw).hexdigest()==r['sha256'],r['file']
  assert r['type']==0x220557da and key in original and hashlib.sha256(raw_of(key)).hexdigest()==r['replaces_sha256'],('STBL differs from 0.38.27',key)
  del kept[key];extra[key]=raw
 assert st['runtime_sha256']==sha(B/'modules/shared/localization/OFBLocalization.cs'),'key tree changed after the strings step'
 # The native window layout (new key).
 from package_mod import fnv
 import re as _re
 ui=read(UI/'manifest.json');assert ui['version']=='0.38.28'and ui['layout']==NAME and len(ui['resources'])==1
 lr=ui['resources'][0];lkey=(lr['type'],lr['group'],lr['instance']);lraw=(UI/lr['file']).read_bytes();assert hashlib.sha256(lraw).hexdigest()==lr['sha256']
 assert lkey==(LAYOUT,0,fnv(NAME))and lkey not in original,('layout collides',lkey)
 extra[lkey]=lraw
 import native_image_index as nii
 idx=nii.index();used=set(_re.findall(r'2f7d0004:[0-9a-f]{8}:([0-9a-f]{16})',lraw.decode('utf8')));assert all(u in idx for u in used),sorted(u for u in used if u not in idx)
 # The badge art the card loads at runtime ships in the package (BadgeArt.Key(kind,level,false,false)).
 groups=[0x7f00facb,0x7fad17e1,0x7fbf272f,0x7faa8142,0x7f1ca6f1,0x7f2eba31,0x7f75ee7f]
 art=[(0x2f7d0004,0,fnv('Elanvr.OpenForBusiness.TS2.%08x.%08x'%(g,l)))for g in groups for l in(1,2,3)]
 assert all(k in original for k in art),'badge art missing'
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,extra,script,replacement,pending)
 count=writer.round_trip(pending,kept,extra,script,replacement);assert count==len(original)+1,(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.28',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.28.0',resources=count,
  replaced_resources=24,replaced=dict(dll=1,stbl=23),added_resources=1,added=dict(layout=NAME,sha256=lr['sha256'],controls=ui['controls']),removed_resources=0,unchanged_previous_resources=len(original)-24,
  base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],booth_flow_tests=booth_line,
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,strings=dict(added=st['added_keys'],tables_changed=23),
  design=dict(chosen='A: lista + ficha',card='photo, assignment, presence, badge icons, seven business skills (icon + BubbleMeter)',fallback='0.38.27 ObjectPicker if the window cannot open'),
  native_game_executed='test bench (lab DLL)' if os.environ.get('OFB_BENCH_EVIDENCE') else 'not yet (bench pending)')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 if DRY:print('DRY RUN PASS:',count,'resources;',report['package_sha256']);return
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 prev=BASE.parent
 for f in prev.iterdir():
  if f.is_file()and f.suffix=='.md'and f.name!='LEEME.md':shutil.copy2(f,R/f.name)
 doc=B/'docs/VENTANA_DE_PERSONAL_0_38_28.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL + 23 STBL replaced, StaffPicker layout added; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
