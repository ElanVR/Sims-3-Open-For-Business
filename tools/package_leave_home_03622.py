"""0.36.22 on the EXACT 0.36.21 package: released guests leave the lot (TS2).

Bench run 20261203_120035 (0.36.21): every NPC party ate and paid (6/6), but
every released guest traced VISIT_SEND_HOME test=Pass queued=False: TS3's own
GoHome test allows the departure, yet InteractionQueue.Add rejects the
instance, so no tuning fallback ran and the guests lingered.

When the native GoHome is allowed but the queue rejects it, the same GoHome now
runs from the tuning-free LeaveForHome definition (common tests such as fire
and birth still apply). The trace records the instance test before and after
Add, the fallback's own test and whether it was queued.

Replaces only the DLL (compile.py + 59-suite gate). Every other resource stays
byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/leave_home_0_36_22');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.22')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.21/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='90c57723bb3a432f1cf42032f2acbdd03878200e59bf0f53fd7373c93daf2b2d'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/core/business/BusinessSession.cs'}
BEFORE='D:/TS3_Modding_Diagnostics/test_bench/20261203_120035'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.22.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base=dict(original);extra={}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.22',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.22.0',resources=count,replaced_resources=1,added_resources=0,
  unchanged_previous_resources=len(original)-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  ts2_reference=['TS2 guests leave the lot after paying or leaving the podium queue'],
  in_game_bench=dict(before=BEFORE),
  limits=['Fallback only when the native GoHome is refused by motive/mood/stress tuning or allowed but rejected by the queue; any other refusal is traced only.','No recovery if a reserved dish is lost by other means (cannot happen in TS2).'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; every other resource byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
