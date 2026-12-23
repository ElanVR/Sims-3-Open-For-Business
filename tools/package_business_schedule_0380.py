"""0.38.0 on the EXACT 0.37.4 package: weekly business hours ("Horario del negocio").

User request (6/12/2026): a new interaction in the "Negocio..." pie menu to set which
weekdays and from what hour to what hour the business opens, so it opens on its own
and the employees arrive at those hours; a nice UI; days off allowed.
- BusinessModel.cs: BusinessDayHours (persisted), BusinessData.WeekSchedule and the
  edge state, BusinessScheduleRules (weekly windows, 30-minute staff lead).
- Market.cs: automatic hours follow the weekly windows (open once at the start,
  staff summoned 30 minutes early, close at the end, dismiss when drained).
- Interactions.cs/Bootstrap.cs: BusinessPhone command 5 "Horario del negocio".
- BusinessUI.cs: the old "Hora de apertura/cierre" menu updates every working day.
- New: ui/business_schedule (dialog + generated private STBL key table).

Replaces the DLL (version 0.38.0) and ADDS 28 resources (layout, 4 pictures, 23 STBL)
from tools/build_business_schedule_ui_0380.py; every other resource of 0.37.4 stays
byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/business_schedule_0_38_0');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.0')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.37.4/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='33299650fb49'
EXPECTED_CHANGED={'modules/core/business/BusinessModel.cs','modules/core/business/Market.cs','modules/core/interactions/Interactions.cs','modules/core/lifecycle/Bootstrap.cs','ui/business_hud/scripts/BusinessUI.cs'}
EXPECTED_ADDED={'ui/business_schedule/scripts/BusinessScheduleDialog.cs','ui/business_schedule/scripts/BusinessScheduleText.cs'}
EVIDENCE='OFB Test Bench schedule scenario (real pie-menu definition, dialog clicks through UIManager.ProcessEvent, accept, staff summoned early, automatic open/close, dismissal), 0.37.4 + lab DLL/resources; see docs/HORARIO_NEGOCIO_0_38_0.md'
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
 writer.BASE=BASE;writer.VERSION='0.38.0.0';dll,dllhash,stamp=writer.check_build()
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
 man=read(S/'manifest.json');assert man['version']=='0.38.0'and len(man['resources'])==28
 added_res={}
 for r in man['resources']:
  key=(r['type'],r['group'],r['instance']);raw=(S/r['file']).read_bytes()
  assert hashlib.sha256(raw).hexdigest()==r['sha256'],r['file'];assert r['replaces_sha256']is None
  assert key not in original and key not in added_res,('resource key already used',key);added_res[key]=raw
 kinds={};[kinds.__setitem__(k[0],kinds.get(k[0],0)+1)for k in added_res]
 assert kinds=={0x025c95b6:1,0x2f7d0004:4,0x220557da:23},kinds
 kept=dict(original)
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,added_res,script,replacement,pending)
 count=writer.round_trip(pending,kept,added_res,script,replacement);assert count==len(original)+len(added_res),(count,len(original),len(added_res))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.0',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.0.0',resources=count,replaced_resources=1,added_resources=len(added_res),
  added_by_kind=dict(layout=1,png=4,stbl=23),unchanged_previous_resources=len(original)-1,base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,
  targeted_tests=dict(schedule_rules_and_tick='tests/ManagerRuntimeTests.cs WeeklyHours (19 assertions; Market.Tick extracted)',interaction_binding='tests/BootstrapTests.cs (six phone commands)',persistence='tests/MetadataChecks.cs (BusinessDayHours persistable)',
   bench='OFB Test Bench schedule scenario',text_catalog='tools/verify_text_catalog_03626.py',massage_fixes='tools/verify_massage_fixes_0372.py',massage_lemonade='tools/verify_massage_lemonade_0370.py',uv_selectors='tools/verify_workbench_uv_selectors_03631.py',cutouts='tools/verify_workbench_cutouts_03632.py'))
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 for doc,name in[(B/'docs/HORARIO_NEGOCIO_0_38_0.md','LEEME.md'),(B/'docs/CATALOGO_CATEGORIAS_0_37_4.md','CATALOGO.md'),(B/'docs/MASAJES_Y_LIMONADA_0_37_0.md','MASAJES_Y_LIMONADA.md')]:
  if doc.exists():shutil.copy2(doc,R/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced +',len(added_res),'new UI/text resources; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
