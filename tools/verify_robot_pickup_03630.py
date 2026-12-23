"""0.36.30: a switched-off workbench robot can be moved in Buy mode.

User report: robots built at the robotics workbench say "No se puede mover objeto
en uso" even when switched off and unused; only "moveobjects on" moves them.

Native path (Sims3GameplaySystems IL): LotManager.HandToolAllowUserPickup returns
true with sAlwaysAllowUserToMoveObjects (moveobjects on); otherwise
GameObject.HandToolAllowUserPickupBase -> IsSafeToDelete (UseCount, InUse,
ContainsObjectInUse) -> the object's HandToolAllowUserPickup in Build/Buy.
The engine does not ask slotted children: FirePit+FirePitChair always returns
false and the fire pit still moves, so the robot body does not block its base.

Old dock rule: !Powered && !RobotBusy && body in its slot. While off with the
body away, WorkbenchRobotWorker.Pulse schedules a return-home run every pulse
(RobotBusy=true); a failed or interrupted return left the base refusing forever.
"""
from pathlib import Path
import re
B=Path(__file__).resolve().parents[1]
def main():
 s=(B/'src/WorkbenchObjects.cs').read_text(encoding='utf8');w=(B/'src/WorkbenchRobotWorker.cs').read_text(encoding='utf8');ok=True
 dock=s[s.index('public abstract class WorkbenchRobotDock'):s.index('public sealed class WorkbenchRobotBody')]
 body=s[s.index('public sealed class WorkbenchRobotBody'):s.index('public sealed class CraftHydroBot')]
 checks=[
  ('pickup needs only off and no food trip','internal bool PickupAllowed{get{return !Powered&&!FoodTripAway;}}'in dock and'bool ok=PickupAllowed&&base.HandToolAllowUserPickup();'in dock and'Robot.Parent==this)&&base.HandToolAllowUserPickup'not in dock),
  ('sale follows the same rule','public override bool CanBeSold(){return PickupAllowed&&base.CanBeSold();}'in dock),
  ('artifact rule still applies (no Sim user, not in progress)','public override bool HandToolAllowUserPickup(){return !InProgress&&User==null&&base.HandToolAllowUserPickup();}'in s),
  ('pickup suspends first, then stows the body','public override void OnHandToolPickup(ePickupTypeHandTool type){base.OnHandToolPickup(type);Stow();}'in dock and'body.ParentToSlot(this,Slot.ContainmentSlot_0)'in dock and'RobotBusy=false;'in dock),
  ('stale use lists cleared on load','public override void OnStartup(){base.OnStartup();ClearUseList();}'in dock and'base.OnStartup();ClearUseList();foreach(uint footprint'in body),
  ('body itself still refuses (native FirePitChair precedent)','public override bool HandToolAllowUserPickup(){return false;}'in body),
  ('scheduler still sends an off robot home when its body is away','if(!dock.Powered&&(dock.Robot==null||dock.Robot.Parent==dock))continue;'in w),
 ]
 for t,v in checks:print(('PASS 'if v else'FAIL ')+t);ok&=v
 # Logged state shape: off, body away, a return-home run pending.
 st=dict(powered=False,busy=True,docked=False,foodTrip=False,user=None,inProgress=False)
 old=not st['powered']and not st['busy']and st['docked']
 new=not st['powered']and not st['foodTrip']and st['user']is None and not st['inProgress']
 on=dict(st,powered=True);new_on=not on['powered']
 print('control: old rule lets the off robot move:',old);print('new rule lets the off robot move:',new);print('new rule lets a powered robot move:',new_on)
 ok&=(not old)and new and not new_on
 print('PASS'if ok else'FAIL');return 0 if ok else 1
if __name__=='__main__':raise SystemExit(main())
