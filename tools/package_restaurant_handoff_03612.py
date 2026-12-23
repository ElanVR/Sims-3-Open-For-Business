"""0.36.12 on the EXACT 0.36.11 package: the waiter goes from picking up the
tray straight into the carry pose.

Video 2026-12-02 00-16-29, 235.6-237.6 s: after the pickup scene the waiter's
hand dropped to the hip with tray and dome for ~1.7 s. The scene bridged to
standing_idle first and the carry overlay was entered only after disposal.
The original pickup clip already ends in the carry pose (hand 2.2 cm / 2.3 deg
from the packed carry overlay), so the scene now enters the native carry overlay
with the real tray on its last frame, before the standing bridge.

Replaces only the DLL (compile.py + 59-suite gate). Every other resource stays
byte-identical, including the 0.36.11 tray OBJK. One complete .package; no DLL
in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/restaurant_handoff_0_36_12');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.12')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.11/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='ff5a2bf08f0aa47d4adf04ccc1045e5cf356f3f1ba935ada1b1cc19921c05813'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/restaurant/logic/RestaurantServiceScenes.cs'}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.12.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 extra={};base=dict(original)
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.12',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.12.0',resources=count,replaced_resources=1,added_resources=0,
  unchanged_previous_resources=count-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  change='Pickup scene enters the native tray carry overlay on its last frame (RestaurantTrayCarry.Enter), before the standing bridge; RestaurantTrayCarry.Hold only adds the posture.',
  limits=['Verified with the 59-suite gate (new pickup handoff assertions) and TS3-mesh renders of the installed clips; in-game validation pending.','Carry overlay and standing idle blend natively; the body may still settle into standing_idle while the arm stays in the carry pose.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/RESTAURANTE_RECOGER_BANDEJA_0_36_12.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 pv=R/'previews';pv.mkdir(exist_ok=True)
 for f in [B/'previews/recoger_llevar_03612.png']:
  if f.exists():shutil.copy2(f,pv/f.name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; every other resource byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
