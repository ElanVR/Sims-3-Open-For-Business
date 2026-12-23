"""0.36.15 on the EXACT 0.36.14 package: restaurant customers without T-pose or twisted arms.

1) Seated T-pose (after reading the menu, after the water glass). The seated
   scenes ended in their empty Exit state and Dispose reset the driver; nothing
   handed the diner back to the chair, and the production small loop rolls the
   next action without a LoopIdle (user log 0.36.14: 5-6 s gaps). The DLL now
   bridges a seated diner into the chair's own sitting idle with the native
   SittingPosture.Idle (what Sim.LoopIdle does), exactly like the standing path.
2) Deformed wrists/forearms (podium menu, seated menu, water glass). The
   converted TS2 clips keep the TS3 twist helpers b__X_Wrist__ and
   b__X_ShoulderTwist__ at bind pose while the hand is rolled up to 65-122 deg.
   tools/twist_helpers_03615.py rebuilds both helpers per frame with the native
   share (wrist +0.5 x hand twist, shoulder twist -0.5 x upper-arm twist,
   measured on native a2o/c2o_trashPile_carry). Every other track, event, actor
   and frame count stays identical.

Replaces the DLL (compile.py + 59-suite gate) and the 38 customer body CLIPs
(same instances). Every other resource stays byte-identical. One complete
.package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,io,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
from dbpf import read_resource
import animation_retarget  # noqa: F401  (puts the vendored s3py on sys.path)
S=Path('D:/TS3_Modding_Build/OFB/customer_arms_0_36_15');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.15')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.14/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='6df9ec11e7f70bd78a2e783b9ca452ac097c73f6bb918c4925fd8beb95b0c786'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/restaurant/logic/RestaurantAnimationBridge.cs'}
ASSETS=B/'local_ts3_restaurant_motion_03615';BUILD=S/'clips';CLIP=0x6b20c4f3
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def by_sha(original):
 """sha256 -> CLIP instances of the base (child clip instances are not FNV64 of their names)."""
 out={}
 for k,e in original.items():
  if k[0]==CLIP:out.setdefault(hashlib.sha256(read_resource(BASE,e)).hexdigest(),[]).append(k[2])
 return out
def assets(original):
 ASSETS.mkdir(exist_ok=True);built={r['name']:r for r in read(BUILD/'twist_helpers.json')}
 shas=by_sha(original)
 res=[]
 for name,row in sorted(built.items()):
  inst,=shas[row['source_sha256']];f=name+'.clip';dst=ASSETS/f;shutil.copy2(BUILD/f,dst)
  key=next(k for k in original if k[0]==CLIP and k[2]==inst);installed=read_resource(BASE,original[key])
  assert hashlib.sha256(installed).hexdigest()==row['source_sha256'],('built from a different clip',name)
  res.append(dict(type=CLIP,group=0,instance=inst,name=name,file=f,sha256=sha(dst),replaces_sha256=row['source_sha256'],frames=row['frames'],added_tracks=row['added_tracks'],twist=row['twist']))
 dump(ASSETS/'manifest.json',dict(version='0.36.15',purpose='Restaurant customer body clips (podium menu, seated menu, water glass; adult/child, table/bar): TS3 twist helpers Wrist (+0.5 hand twist) and ShoulderTwist (-0.5 upper-arm twist) animated as in native clips.',
  resources=res,builder=['tools/twist_helpers_03615.py'],in_game_tested=False))
 return res
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.15.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 from s3py.animation import ClipResource
 def ev(b):
  c=ClipResource();c.read(io.BytesIO(b));return sorted((e.id,round(e.time_code,3))for e in c.event_table.events),c.actor_name,c.clip.max_frame_count
 res=assets(original);extra={}
 for r in res:
  key=next(k for k in original if k[0]==CLIP and k[2]==r['instance'])
  installed=read_resource(BASE,original[key]);assert hashlib.sha256(installed).hexdigest()==r['replaces_sha256'],r['name']
  raw=(ASSETS/r['file']).read_bytes();assert ev(raw)==ev(installed),('event/actor/frames contract',r['name']);extra[key]=raw
 assert len(extra)==38,len(extra)
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base={k:e for k,e in original.items()if k not in extra}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.15',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.15.0',resources=count,replaced_resources=len(extra)+1,added_resources=0,
  unchanged_previous_resources=len(original)-len(extra)-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  replaced_clips=[dict(name=r['name'],instance=r['instance'],sha256=r['sha256'],replaces_sha256=r['replaces_sha256'],twist=r['twist'])for r in res],
  in_game_bench=dict(before_arms='D:/TS3_Modding_Diagnostics/test_bench/20261202_142757'),
  limits=['Seated T-pose cause taken from the 0.36.14 user log (no animation for 5-6 s between seated scenes); the bench itself showed a frozen pose, not a bind pose, in that gap.',
          'Bench verified in TS3 after install; full restaurant service with real NPC customers pending.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL +',len(extra),'CLIP replaced; every other resource byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
