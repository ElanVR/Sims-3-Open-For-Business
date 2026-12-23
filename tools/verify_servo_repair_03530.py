"""Regression of the actual repair controller and serialized rear-contact clips."""
from pathlib import Path
import sys,json,subprocess,hashlib,shutil,inspect
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
S=Path('D:/TS3_Modding_Build/OFB/servo_repair_0_35_30')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 paths=[ROOT/p for p in ['modules/services/crafting/WorkbenchServoWater.cs','modules/services/crafting/WorkbenchServoFault.cs','modules/services/crafting/WorkbenchServoDischarge.cs','modules/services/crafting/WorkbenchServoRules.cs','tests/ServoRepair03530Boundary.cs','tests/ServoRepair03530Tests.cs','modules/services/crafting/WorkbenchServoRescue.cs','tests/ServoRescue03528Tests.cs']]
 def run(files,name):
  exe=S/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/define:GAME','/out:'+str(exe),*map(str,files)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True,timeout=25)
 r=run(paths,'Repair');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result)
 source=paths[1];original=source.read_text(encoding='utf8');negative=[]
 for name,old,new in [('front_route','Target.Position-Target.ForwardVector','Target.Position+Target.ForwardVector'),('no_fun','Target.Motives.ChangeValue(CommodityKind.Fun,gain);',';'),('no_social','Target.Motives.ChangeValue(CommodityKind.Social,gain);',';'),('no_power','state.Power=WorkbenchServoRules.Clamp(state.Power+5);',';'),('not_repaired','state.Broken = false;','state.Broken = true;'),('stale_motives','!Live(state,lot,generation)||!state.Broken||Target.Motives==null','Target.Motives==null')]:
  assert original.count(old)==1,name;p=S/(name+'.cs');p.write_text(original.replace(old,new),encoding='utf8');bad=run([p if f==source else f for f in paths],name);assert bad.returncode!=0 and 'FAIL:'in bad.stdout+bad.stderr,(name,bad.stdout,bad.stderr);negative.append(name)
 old=Path('D:/TS3_Modding_Build/OFB/servo_fix_0_35_29/checkpoint/sources/modules/services/crafting/WorkbenchServoFault.cs');bad=run([old if f==source else f for f in paths],'Exact029');assert bad.returncode!=0 and 'FAIL:'in bad.stdout+bad.stderr;print('Exact 029 source reproduces rear-placement failure')
 import build_workbench_secondary_motion_0352 as prior
 from animation_retarget import COORDINATES,rotate,IDENTITY
 from clip_verify import read_clip
 from s3py.helpers import FNV32
 import numpy as np
 scope=dict(prior.body.__dict__);code=inspect.getsource(prior.body.pose_at);code=code.replace('q=np.array([0.,0.,1.,0.]),parent=None)','q=IDENTITY.copy(),parent=None)');exec(code,scope)
 tgt=prior.body.target_skeleton('auRig.rig');manifest=json.loads((S/'assets_manifest.json').read_text());frames=0;maxerror=0.;oldbad=0
 for row in manifest['resources']:
  assert sha(S/'assets'/row['file'])==row['sha256'];anim=prior.body.read_anim(prior.ANIMS/(row['source']+'_anim.bin'));assert sha(prior.ANIMS/(row['source']+'_anim.bin'))==row['source_sha256']
  peername='o2a-servo-repair-repairee-'+row['phase'].lower();pa=prior.body.read_anim(prior.ANIMS/(peername+'_anim.bin'));ps=prior.body.dynamic(pa,'a');src=prior.body.dynamic(anim,'a');memory={}
  after=read_clip((S/'assets'/row['file']).read_bytes());before=read_clip((prior.OUT/row['file']).read_bytes());assert after['actor']==before['actor']=='x'and after['frames']==before['frames']
  def decoded(clip,f):
   p=tgt.bind()
   for n in tgt.names:
    h=FNV32.hash(n);position,rotation=p[n]
    for kind in [1,2]:
     if(h,kind)in clip['curves']:
      values=clip['curves'][h,kind];v=next((v for i,v in values if i==f),values[0][1])
      if kind==1:position=np.array(v)
      else:rotation=np.array(v)
    p[n]=(position,rotation)
   return tgt.world(p,['b__L_Hand__'])
  for f in range(after['frames']):
   time=min(anim['duration_ms'],int(f*1000/30+1/6));pose,_=scope['pose_at'](src,anim,time,(ps,pa),memory);world=src.world(pose)
   expected=rotate(COORDINATES,world['l_hand'][0]);got=decoded(after,f)['b__L_Hand__'][0];oldpoint=decoded(before,f)['b__L_Hand__'][0]
   err=float(np.linalg.norm(expected-got));maxerror=max(maxerror,err);assert err<.015,(row['phase'],f,err)
   if np.linalg.norm(expected-oldpoint)>.1:oldbad+=1
   frames+=1
 assert frames==580 and oldbad>100,(frames,oldbad);print('Serialized rear contact:',frames,'frames;',oldbad,'old frames rejected; max error',maxerror)
 # Existing cleanup/pose/water/receiver/rescue gates, isolated from historical reports.
 import verify_secondary_scene_0352 as secondary
 secondary.OUT=S/'secondary';secondary.main()
 import verify_servo_water_03530 as water
 water.S=S/'water';water.S.mkdir(exist_ok=True)
 oldstage=Path('D:/TS3_Modding_Build/OFB/servo_fix_0_35_29')
 for n in ['assets_manifest.json','original_electrocution.json']:shutil.copy2(oldstage/n,water.S/n)
 shutil.copytree(oldstage/'assets',water.S/'assets',dirs_exist_ok=True);water.main()
 waterproof=json.loads((water.S/'verification.json').read_text());sources=waterproof['sources']
 for p in [*paths,Path(__file__),ROOT/'tools/build_servo_repair_03530.py']:sources[str(p.relative_to(ROOT))]=sha(p)
 report=dict(status='PASS',result=result,negative_controls=negative,old_029_rejected=True,contact_frames=frames,old_contact_frames_rejected=oldbad,max_contact_error_m=maxerror,secondary=json.loads((secondary.OUT/'report.json').read_text()),water=waterproof,assembly_sha256=sha(ROOT/'build/Elanvr_OpenForBusiness.dll'),sources=sources,native_game_executed=False)
 (S/'verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('Servo repair 030 gate PASS')
if __name__=='__main__':main()
