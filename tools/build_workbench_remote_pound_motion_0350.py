"""Original broken-robot remote pounding, adult and child, private staging.

Global 0529 uses three body clips and a LEFT-hand prop. Event 200 is emitted
once per loop and retries RobotGlobals 200D; the original cap is twenty loops.
No accepted normal remote, hire, rally or clothing resource is regenerated.
"""
import inspect
from research_workbenches_0350 import B,O,dump
import build_business_scenes_0340 as body
import build_workbench_animations_0350 as motion
import build_workbench_servo_motion_0350 as graphs
OUT=O/'remote_pound_motion'

def main():
 OUT.mkdir(exist_ok=True);body.OUT=OUT;body.A=O/'research/animations';motion.OUT=OUT;graphs.OUT=OUT
 scope=dict(body.__dict__);code=inspect.getsource(body.convert).replace('elanvrOFB0340_','elanvrOFB0350_RemotePound_').replace("count=math.ceil(anim['duration_ms']*.03)+1","count=max(2,math.ceil(anim['duration_ms']*.03)+1)");exec(code,scope);convert=scope['convert'];rows=[]
 for age,label,bond in [('a','Adult',None),('c','Child',O/'research/child_remote/cuBottomShortsPEnormal.bond')]:
  prop=motion.prop_clip('RemotePound',label,'remote','TVAccessoryRemote','o2'+age+'-remote-pound-remotePose','l_hand_grip',age=age,native_bond=bond);rows.append(prop);states={}
  for phase in['Start','Loop','Stop']:
   source=age+'2o-remote-pound-'+phase.lower();r=convert((dict(source=source,source_age=age,target_age=age,role='x',scaled_original=False),None));rows.append(r);states[phase]=dict(x=r,remote=prop)
  states['Loop2']=dict(states['Loop']);rows.append(graphs.graph('ElanvrOFB0350RemotePound'+label,states,['x','remote']))
 dump(OUT/'manifest.json',dict(version='0.35.0',resources=rows,original_globals=['7FD46CD0:0529','7FD46CD0:052D','7F9BFA55:200D','7F9BFA55:2031'],grip='l_hand_grip',original_maximum_loops=20,events=dict(show=101,attempt_off=200,hide=102),native_game_tested=False,exporter_sha256=motion.sha(__file__),limitations=['Native SACS/render/contact verification pending.','Original sound/facial morphs not converted.']))
 print('Remote pound motion:',len(rows),'resources')
if __name__=='__main__':main()
