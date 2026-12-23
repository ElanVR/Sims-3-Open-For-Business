using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Objects.ElanvrBusiness;
namespace Elanvr.OpenForBusiness
{
 // Observers only: no routes, factories, state requests, random draws or writes
 // to a robot. All records use the existing persistent OFBDEBUG writer.
 internal static class WorkbenchRobotDiagnostics
 {
  private sealed class Memory{public string Detail;public double At;}
  private static readonly Dictionary<string,Memory> Previous=new Dictionary<string,Memory>();
  private static long Serial;
  internal static long NextId(){return ++Serial;}
  internal static void Reset(){Previous.Clear();}
  internal static string Object(GameObject obj)
  {
   if(obj==null)return "none";if(obj.HasBeenDestroyed)return "destroyed:"+obj.ObjectId;
   return obj.ObjectId+":"+obj.GetType().Name+"; position="+obj.Position+"; forward="+obj.ForwardVector
    +"; lot="+(obj.LotCurrent==null?"none":obj.LotCurrent.LotId.ToString(CultureInfo.InvariantCulture))+"; level="+obj.Level
    +"; room="+obj.RoomId+"; parent="+(obj.Parent==null?"none":obj.Parent.ObjectId.ToString())
    +"; inWorld="+obj.InWorld+"; inventory="+obj.InInventory+"; handTool="+obj.IsOnHandTool+"; useCount="+obj.UseCount;
  }
  internal static void Event(WorkbenchRobotDock dock,string name,string detail)
  {Event(dock,name,detail,null);}
  internal static void Event(WorkbenchRobotDock dock,string name,string detail,GameObject target)
  {
   if(!OFBDebug.Enabled)return;
   try{
    string state="dock={"+Object(dock)+"}";
    if(dock!=null&&!dock.HasBeenDestroyed){WorkbenchRobotBody body=dock.Robot;state+="; recipe="+dock.RecipeId+"; powered="+dock.Powered+"; broken="+dock.Broken+"; busy="+dock.RobotBusy+"; user="+(dock.User==null?"none":dock.User.ObjectId.ToString())+"; inProgress="+dock.InProgress+"; wear="+dock.Wear+"; repair="+dock.RepairRemaining+"; protectionUntil="+dock.BreakProtectionUntil.ToString("R",CultureInfo.InvariantCulture)+"; body={"+Object(body)+"}";
     if(body!=null&&!body.HasBeenDestroyed)state+="; bodyHome="+(body.Home==null?"none":body.Home.ObjectId.ToString())+"; returning="+body.Returning+"; routing="+(body.RoutingComponent==null?"none":body.RoutingComponent.GetType().FullName);
    }
    OFBDebug.Write("ROBOT","ROBOT_DIAG; event="+name+"; "+state+"; "+detail+(target==null?"":"; target={"+Object(target)+"}"));
   }catch(Exception ex){OFBDebug.Write("ROBOT","ROBOT_DIAGNOSTIC_ERROR; event="+name+"; error="+ex.GetType().FullName+": "+ex.Message);}
  }
  internal static void State(WorkbenchRobotDock dock,string name,string detail)
  {
   if(!OFBDebug.Enabled||dock==null)return;
   try{
    string key=Bootstrap.Generation+":"+dock.ObjectId+":"+name;Memory old;double now=Bootstrap.Now;
    if(Previous.TryGetValue(key,out old)&&old.Detail==detail&&now>=old.At&&now-old.At<10)return;
    // This cache is transient and bounded even if objects are continually created.
    if(Previous.Count>=2048)Previous.Clear();Previous[key]=new Memory{Detail=detail,At=now};Event(dock,name,detail);
   }catch(Exception ex){OFBDebug.Write("ROBOT","ROBOT_DIAGNOSTIC_ERROR; state="+name+"; error="+ex.GetType().FullName);}
  }
#if GAME
  private static string ServoClips(Sims3.Gameplay.Actors.Sim sim)
  {
   if(!OFBDebug.Enabled||sim==null||sim.HasBeenDestroyed)return "none";
   try{
    StringBuilder text=new StringBuilder("[");
    using(Sims3.SimIFace.AnimationUtil.ActiveClips clips=Sims3.SimIFace.AnimationUtil.GetActiveClips(sim.ObjectId)){
     int count=Math.Min(clips.Count,16);for(uint i=0;i<count;i++){if(i!=0)text.Append(",");var clip=clips[i];text.Append(clip.mName);text.Append("@");text.Append((int)clip.mPriority);}
    }
    text.Append("]");return text.ToString();
   }catch(Exception ex){return "unavailable:"+ex.GetType().Name;}
  }
  internal static void Servo(Sims3.Gameplay.Actors.Sim sim,string name,string detail)
  {
   if(!OFBDebug.Enabled)return;
   try{WorkbenchServoState state=null;if(sim!=null&&sim.SimDescription!=null&&Registry.Data.Servos!=null)foreach(WorkbenchServoState candidate in Registry.Data.Servos)if(candidate.SimId==sim.SimDescription.SimDescriptionId){state=candidate;break;}
    OFBDebug.Write("ROBOT","SERVO_DIAG; event="+name+"; sim={"+Object(sim)+"}; "+detail+"; state="+(state==null?"missing":"power="+state.Power+"; down="+state.PoweredDown+"; broken="+state.Broken+"; repair="+state.RepairRemaining+"; boot="+state.BootPending+"; recharging="+state.Recharging+"; pending="+state.MalfunctionPending+"; malfunctioning="+state.Malfunctioning+"; chores="+state.DoChores+"; nextChores="+state.NextChoresAt)+"; mood="+(sim==null||sim.MoodManager==null?"none":sim.MoodManager.MoodValue.ToString())+"; action="+(sim==null||sim.CurrentInteraction==null?"none":sim.CurrentInteraction.GetType().FullName)+"; clips="+ServoClips(sim));
   }catch(Exception ex){OFBDebug.Write("ROBOT","SERVO_DIAGNOSTIC_ERROR; "+ex.GetType().FullName);}
  }
  internal static void Snapshot(bool full)
  {
   if(!OFBDebug.Enabled)return;
   try{foreach(WorkbenchRobotDock dock in Sims3.Gameplay.Queries.GetObjects<WorkbenchRobotDock>()){
    if(full)Event(dock,"SNAPSHOT",WorkbenchRobotWorker.DiagnosticStatus(dock));
    else State(dock,"SNAPSHOT",WorkbenchRobotWorker.DiagnosticStatus(dock));
   }
   if(full&&Registry.Data.Servos!=null)foreach(WorkbenchServoState state in Registry.Data.Servos){var description=Sims3.Gameplay.CAS.SimDescription.Find(state.SimId);Servo(description==null?null:description.CreatedSim,"SNAPSHOT","stateId="+state.SimId+"; world="+state.World+"; committed="+state.Committed);}
   }catch(Exception ex){OFBDebug.Write("ROBOT","ROBOT_SNAPSHOT_ERROR; "+ex);}
  }
#endif
 }
}
