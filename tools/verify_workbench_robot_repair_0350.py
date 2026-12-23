"""Execute the production robot repair interaction against hostile native boundaries.

Graph edges are loaded from the staged original-motion manifest. These tests do
not execute SACS, the routing engine, skill manager or native save serialization.
"""
import hashlib,json,subprocess
from research_workbenches_0350 import B,O,dump

def main():
 out=O/'tests/robot_repair';out.mkdir(parents=True,exist_ok=True)
 source=B/'modules/services/crafting/WorkbenchRobotRepair.cs';rules=B/'modules/services/crafting/WorkbenchRobotRules.cs'
 boundary=B/'tests/WorkbenchRobotRepair0350Boundary.cs';tests=B/'tests/WorkbenchRobotRepair0350Tests.cs'
 rows=json.loads((O/'robot_repair_motion/manifest.json').read_text(encoding='utf8'))['resources'];edges=[]
 for row in rows:
  if 'transitions' in row:
   for start,ends in row['transitions'].items():edges.extend(row['name']+':'+start+':'+end for end in ends)
 contract=out/'graph_edges.txt';contract.write_text('\n'.join(edges),encoding='ascii')
 csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 def run(actual,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),str(actual),str(rules),str(boundary),str(tests)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe),str(contract)],capture_output=True,text=True,timeout=20)
 r=run(source,'Repair');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for label,old,new in [
  ('lost_saved_progress','if(Target.RepairRemaining<=0)Target.RepairRemaining=','Target.RepairRemaining='),
  ('autonomous_repair','return !auto&&Available(actor,target);','return Available(actor,target);'),
  ('no_native_skill_fraction','Handiness.SkillLevel+Handiness.Progress','Handiness.SkillLevel'),
  ('reset_wear_not_done','Target.Wear=0;',''),
  ('same_state_loop','cycle++%2==0?"Loop":"Loop2"','"Loop"'),
  ('foreign_world','Generation==Bootstrap.Generation&&Actor!=null','Actor!=null'),
  ('released_tool_leak','tool.Destroy();',';'),
  ('duplicate_definition','foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions))','foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions).GetRange(0,Math.Min(1,target.Interactions.Count)))'),
  ('missing_timer_cleanup','action.SceneCancelled=true;action.RemoveAlarm();','action.SceneCancelled=true;'),
  ('request_during_reset','}catch(ResetException){SceneCancelled=true;throw;}catch(Exception ex){Bootstrap.Error("Robot.Repair",ex);','}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Robot.Repair",ex);'),
  ('swallowed_event_reset','}catch(ResetException){SceneCancelled=true;throw;}catch(Exception ex){Failed=true;','}catch(Exception ex){Failed=true;'),
 ]:
  text=source.read_text(encoding='utf8');assert text.count(old)==1,(label,text.count(old));path=out/(label+'.cs');path.write_text(text.replace(old,new),encoding='utf8');r=run(path,label);assert r.returncode!=0 and 'FAIL:' in r.stdout+r.stderr,'Survived: '+label;negative.append(label)
 paths=[source,rules,boundary,tests]
 dump(O/'tests/robot_repair_verification.json',dict(status='PASS',result=result,negative_controls=negative,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in paths},native_game_executed=False,boundaries=['Actual production repair interaction and original arithmetic executed','Native object creation/SACS/events/route/skill/alarms simulated','No native animation contact/render/routing/save proof']))
 print('Robot repair negative controls rejected:',len(negative))
if __name__=='__main__':main()
