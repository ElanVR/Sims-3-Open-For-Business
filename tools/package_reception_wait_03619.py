"""0.36.19 on the EXACT 0.36.18 package: TS2 podium wait counted only while queued.

Bench run 20261203_093143 (0.36.18): the podium queue order was right
(1, 2, 3, 5) but Bruno left while the host was already receiving him and Ana's
walk from the street had consumed part of her patience. TS2 7FDFFE55:2004 adds
the guest to the queue and routes to the podium slot before its first poll, and
counts Local1 (45 public / 150 owned) only in the loop where the guest still
waits; once the host takes the party it follows the escort and 2007 removes it
from the queue. RestaurantReception.AdvanceWait now pauses (does not reset) the
count while the host receives the party and does not start it before the
leader reaches the podium (a failed podium route does start it).

Replaces only the DLL (compile.py + 59-suite gate). Every other resource stays
byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/reception_wait_0_36_19');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.19')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.18/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='c552ec32651c336a1aa89441c5a444a1d60807cacc7fab90a4a6e5581fea7f6f'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/restaurant/objects/host_stand/scripts/RestaurantReception.cs'}
BEFORE='D:/TS3_Modding_Diagnostics/test_bench/20261203_093143'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.19.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base=dict(original);extra={}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.19',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.19.0',resources=count,replaced_resources=1,added_resources=0,
  unchanged_previous_resources=len(original)-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  ts2_reference=['7FDFFE55:2004 Local1 counted only in the queued wait loop, after Route to Slot','7FDFFE55:2007 Remove From Seating Queue once taken','7FDFFE55:2006/2008 queue (0.36.18)'],
  in_game_bench=dict(before=BEFORE),
  limits=['One host still needs about 30 sim minutes per reception (original choreography); a burst of arrivals can still exceed the original finite wait, as in TS2.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; every other resource byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
