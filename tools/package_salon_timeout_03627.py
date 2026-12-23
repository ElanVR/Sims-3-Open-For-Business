"""0.36.27 on the EXACT 0.36.26 package: the salon bad result no longer aborts the service.

Real logs show SacsTimeoutException on state 'Bad': SalonAnimation requested every
phase with a 10-sim-minute limit, while the TS2 stop-bad clip lasts 12.6 s (about
10 sim minutes). The request timed out, the makeover was cancelled without the
TS2 bad result (no charge, no loyalty/relationship change, look not applied).
Phases now use the native StateMachineClient.DefaultTimeout (60 sim minutes).
tools/verify_salon_timeout_03627.py checks the limit against the clip lengths.

Replaces only the DLL. Every other resource stays byte-identical.
One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/salon_timeout_0_36_27');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.27')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.26/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='8116a300aa79f7ea2fd72358ff7f4a122710bbf8942c4a123c5a97e020c3ee65'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/services/logic/SalonAnimation.cs'}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.27.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 import verify_text_catalog_03626 as catalog_check
 assert catalog_check.main()==0,'Localizable literal missing from the catalog'
 import verify_salon_timeout_03627 as timeout_check
 assert timeout_check.main()==0,'Salon phase limit shorter than its clips'
 extra={}
 added=0
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base={k:e for k,e in original.items()if k not in extra}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.27',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.27.0',resources=count,replaced_resources=1,added_resources=added,
  unchanged_previous_resources=len(original)-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  targeted_tests=dict(text_catalog='tools/verify_text_catalog_03626.py',salon_timeout='tools/verify_salon_timeout_03627.py: PhaseTimeout 60 = native DefaultTimeout; Bad 12.6 s ~ 10.1 sim min; old 10 fails'),
  locale_tables_changed=0,
  evidence=['OFBDebug_Export_43326C5D.xml and OFBDebug_Export_B0129388.xml: 6 SacsTimeoutException (actor x, state Bad) after ~10.1 sim minutes','SimIFace StateMachineClient: timeoutInSimMinutes -> ticks=60*min/1.6; .cctor DefaultTimeout=60'],
  limits=['Not run in game: a failed makeover must play the whole bad reaction, charge and apply the TS2 bad result.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/PELUQUERIA_0_36_27.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; previous resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
