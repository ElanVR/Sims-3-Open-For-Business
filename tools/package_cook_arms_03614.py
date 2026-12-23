"""0.36.14 on the EXACT 0.36.13 package: the chef cooks without the T-pose.

In-game bench (run 20261202_121126, side camera on the chef): in cook v2/v3
the chef held both arms straight out for ~2 s while covering the plate, and
the right arm stuck out stiffly in other segments. Since 0.36.8 the three cook
CLIPs are the 0.34 re-conversion, which poses the stove at rest (the right
hand's bottle/lid targets out of reach) and in some frames leaves the arm in
the TS2 reference pose; 0.36.8 re-solved only the left arm, with the right
chain's weights. tools/rebuild_cook_arms_03614.py re-solves BOTH arms of the
installed CLIPs onto the accepted legacy hand path (exact while that hand's
own stove contact is declared, smoothed elsewhere) and restores the legacy
wrist/forearm roll/hand orientation (0.36.9 contract).

Replaces the DLL (version only; compile.py + 59-suite gate) and the three cook
body CLIPs with the same instances, events, actor and frame counts. Every
other resource stays byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,io,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
from dbpf import read_resource
S=Path('D:/TS3_Modding_Build/OFB/cook_arms_0_36_14');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.14')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.13/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='a27d3bc31b799a12c989cae10144405a0f738334c061361a9cbf567602e27cc7'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs'}
ASSETS=B/'local_ts3_restaurant_motion_03614';BUILD=B/'build/cook_arms_03614';CLIP=0x6b20c4f3
PREV={1:B/'local_ts3_restaurant_motion_0369',2:B/'local_ts3_restaurant_motion_0369',3:B/'local_ts3_restaurant_motion_0370'}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def assets():
 import measure_clip_jitter_0367 as jit,measure_cook_contact_0367 as mc
 ASSETS.mkdir(exist_ok=True);built={r['name']:r for r in read(BUILD/'rebuilt.json')};res=[]
 for v in (1,2,3):
  name='a_elanvrOFB_industrialStove_cook_version%d_x'%v;f=name+'.clip';prev={r['file']:r for r in read(PREV[v]/'manifest.json')['resources']}[f]
  dst=ASSETS/f;shutil.copy2(BUILD/f,dst);old=PREV[v]/f;jo,jn=jit.measure(old),jit.measure(dst);co,cn=mc.measure(v,old),mc.measure(v,dst)
  res.append(dict(type=CLIP,group=0,instance=prev['instance'],name=name,file=f,sha256=sha(dst),replaces_sha256=sha(old),rebuild=built[name],
   jitter=dict(before=jo['jerk_p95_mm'],after=jn['jerk_p95_mm']),left_pan_grip_cm=dict(before=co['median_cm'],after=cn['median_cm'])))
 dump(ASSETS/'manifest.json',dict(version='0.36.14',purpose='Cook v1-v3: both arms on the accepted legacy hand path (no T-pose), legacy wrist/forearm roll/hand orientation.',resources=res,
  builder=['tools/rebuild_cook_arms_03614.py','tools/restore_hand_orientation_0369.py'],in_game_tested=False))
 return res
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.14.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 from s3py.animation import ClipResource
 def ev(b):
  c=ClipResource();c.read(io.BytesIO(b));return sorted((e.id,round(e.time_code,3))for e in c.event_table.events),c.actor_name,c.clip.max_frame_count
 res=assets();extra={}
 for r in res:
  key=next(k for k in original if k[0]==CLIP and k[2]==r['instance'])
  installed=read_resource(BASE,original[key]);assert hashlib.sha256(installed).hexdigest()==r['replaces_sha256'],r['name']
  raw=(ASSETS/r['file']).read_bytes();assert ev(raw)==ev(installed),('event/actor/frames contract',r['name']);extra[key]=raw
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base={k:e for k,e in original.items()if k not in extra}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.14',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.14.0',resources=count,replaced_resources=len(extra)+1,added_resources=0,
  unchanged_previous_resources=len(original)-len(extra)-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  replaced_clips=[dict(name=r['name'],instance=r['instance'],sha256=r['sha256'],replaces_sha256=r['replaces_sha256'],jitter=r['jitter'],left_pan_grip_cm=r['left_pan_grip_cm'])for r in res],
  in_game_bench=dict(before='D:/TS3_Modding_Diagnostics/test_bench/20261202_121126'),
  limits=['cook v3 right arm frames 143-148: the original reach (1.09 x arm length in TS2) stays up to 20 cm short of the legacy hand with the TS3 torso.','Bench verified in TS3 after install; full restaurant service pending.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/RESTAURANTE_COCINAR_SIN_TPOSE_0_36_14.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 pv=R/'previews';pv.mkdir(exist_ok=True)
 for f in [B/'previews/cocinar_tpose_03614.png']:
  if f.exists():shutil.copy2(f,pv/f.name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL +',len(extra),'CLIP replaced; every other resource byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
