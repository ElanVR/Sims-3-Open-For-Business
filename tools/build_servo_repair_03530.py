"""Correct the original repairer's peer frame: behind Servo, same heading."""
from pathlib import Path
import sys,inspect,json,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
import build_workbench_secondary_motion_0352 as prior
S=Path('D:/TS3_Modding_Build/OFB/servo_repair_0_35_30');OUT=S/'assets'
def main():
 OUT.mkdir(exist_ok=True)
 body=prior.body;body.OUT=OUT;body.A=prior.ANIMS
 scope=dict(body.__dict__)
 pose=inspect.getsource(body.pose_at)
 old="q=np.array([0.,0.,1.,0.]),parent=None)"
 assert pose.count(old)==1;pose=pose.replace(old,"q=IDENTITY.copy(),parent=None)")
 exec(pose,scope)
 code=inspect.getsource(body.convert).replace('elanvrOFB0340_','elanvrOFB0352_')
 code=code.replace("count=math.ceil(anim['duration_ms']*.03)+1","count=max(2,math.ceil(anim['duration_ms']*.03)+1)")
 code=code.replace('tp,feet=retarget(ss,tgt,sp);',"tp,feet=retarget(ss,tgt,sp,feet=any(c['begin'] in [high_hash(s+'_thigh') for s in 'lr'] for c in anim['targets'][0]['ik']));")
 code=code.replace("for s in'lr':\n   p=", "for s in'lr':\n   if not any(c['begin']==high_hash(s+'_upperarm') for c in anim['targets'][0]['ik']):continue\n   p=")
 exec(code,scope);rows=[]
 for kind,phase,role,source,age,peer in prior.specs():
  if kind!='ServoRepair' or role!='x':continue
  row=scope['convert']((dict(source=source,source_age=age,target_age=age,role=role,scaled_original=False),dict(source=peer,source_age='a')),True)
  row.update(kind=kind,phase=phase,role=role);rows.append(row)
 oldrows=json.loads((prior.OUT/'manifest.json').read_text())['resources']
 for row in rows:
  old=next(r for r in oldrows if r.get('name')==row['name']);assert old['instance']==row['instance']
  assert old['sha256']!=row['sha256']
 (S/'assets_manifest.json').write_text(json.dumps(dict(version='0.35.30',resources=rows,native_game_executed=False),indent=2)+'\n',encoding='utf8')
 print('3 repair clips; same TGIs; original source and existing paired graph preserved')
if __name__=='__main__':main()
