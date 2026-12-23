"""0.38.1 on the EXACT 0.38.0 package: the "Horario del negocio" panel in the native TS3 look.

User request (6/12/2026): the 0.38.0 panel looked ugly; study the native menus, learn
their design language and make the UI look native.
- BusinessScheduleDialog.cs: native check-box pairs, day-name click areas, round -/+,
  round accept/cancel with tooltips, day name muted on days off.
- Bootstrap.cs: version 0.38.1.
- Layout rebuilt by tools/build_business_schedule_ui_0381.py from native controls
  (SetHoursDialog, CASCompositor, CheckWeatherDialog) referencing installed artwork only.

Replaces the DLL and the layout, REMOVES the four home-made pictures of 0.38.0 (no
longer referenced); the 23 STBL and every other resource stay byte-identical.
One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/business_schedule_0_38_1');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.1')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.0/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='e3ca110fb348'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','ui/business_schedule/scripts/BusinessScheduleDialog.cs'}
EXPECTED_ADDED=set()
EVIDENCE='OFB Test Bench schedule scenario on 0.38.0 + lab DLL + 0.38.1 layout (native check boxes, day-name click area, round -/+ and accept clicked through UIManager.ProcessEvent; automatic open/close), video reviewed frame by frame; see docs/HORARIO_NEGOCIO_0_38_1.md'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 basehash=sha(BASE);assert basehash.startswith(BASEHASH);original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if n in prior and prior[n]!=h);added=sorted(set(sources)-set(prior))
 assert set(changed)==EXPECTED_CHANGED and set(added)==EXPECTED_ADDED and set(prior)<=set(sources),(changed,added)
 writer.BASE=BASE;writer.VERSION='0.38.1.0';dll,dllhash,stamp=writer.check_build()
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
 man=read(S/'manifest.json');assert man['version']=='0.38.1'and len(man['resources'])==1 and len(man['retired_pictures'])==4
 added_res={};kept=dict(original);base=open(BASE,'rb')
 def raw_of(key):e=original[key];base.seek(e[3]);return base.read(e[4])
 for r in man['resources']:
  key=(r['type'],r['group'],r['instance']);raw=(S/r['file']).read_bytes()
  assert hashlib.sha256(raw).hexdigest()==r['sha256'],r['file'];assert key in original and hashlib.sha256(raw_of(key)).hexdigest()==r['replaces_sha256'],('replaced layout differs from 0.38.0',key)
  del kept[key];added_res[key]=raw
 for r in man['retired_pictures']:
  key=(r['type'],r['group'],r['instance']);assert key in original and hashlib.sha256(raw_of(key)).hexdigest()==r['sha256'],('retired picture differs',key);del kept[key]
 base.close()
 # Nothing in the new layout may still point at a retired picture.
 layout=next(iter(added_res.values())).decode('utf8')
 assert not any('%016x'%r['instance']in layout for r in man['retired_pictures'])
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,added_res,script,replacement,pending)
 count=writer.round_trip(pending,kept,added_res,script,replacement);assert count==len(original)-4,(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.1',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.1.0',resources=count,replaced_resources=2,replaced=dict(dll=1,layout=1),removed_resources=4,removed=dict(png=4),
  unchanged_previous_resources=len(original)-6,base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,
  targeted_tests=dict(schedule_rules_and_tick='tests/ManagerRuntimeTests.cs WeeklyHours (unchanged)',bench='OFB Test Bench schedule scenario (native controls)',native_ui_study='D:/TS3_Modding_Build/OFB/native_ui_study',text_catalog='tools/verify_text_catalog_03626.py',massage_fixes='tools/verify_massage_fixes_0372.py',massage_lemonade='tools/verify_massage_lemonade_0370.py',uv_selectors='tools/verify_workbench_uv_selectors_03631.py',cutouts='tools/verify_workbench_cutouts_03632.py'))
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 for doc,name in[(B/'docs/HORARIO_NEGOCIO_0_38_1.md','LEEME.md'),(B/'docs/horario_negocio_0_38_1.png','horario_negocio.png'),(B/'docs/CATALOGO_CATEGORIAS_0_37_4.md','CATALOGO.md'),(B/'docs/MASAJES_Y_LIMONADA_0_37_0.md','MASAJES_Y_LIMONADA.md')]:
  if doc.exists():shutil.copy2(doc,R/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL and layout replaced, 4 retired pictures removed; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
