using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.UI.Hud;
namespace Elanvr.OpenForBusiness
{
 // 0.38.43, approved by the user: «Oculto nativo propio» and «Sumar la del oculto». The Servo's TS2 needs belong to a
 // native occult entry in the Sim's own OccultManager, the same mechanism as the Plumbot (OccultRobot). TS3 calls
 // OccultBaseClass.CreateMotives on every motive rebuild (instantiation, load, travel, age change, another occult being
 // added or removed), so the engine itself restores the Servo motive set; the minute tick only re-applies values.
 // The entry carries no native occult flag (ClassOccultType None): CurrentOccultTypes/HasAnyOccultType, CAS, the
 // one-occult rule and opportunities never see it, so a real occult can still be added. That occult's own need
 // (vampire thirst, fairy aura, mermaid hydration, alien brain power...) then works natively next to the Servo needs.
 // Servo needs (TS2 ServoController 7F79182B): Power, Fun, Social and Environment.
 // - Power: native BatteryPower (the robot battery). No native interaction offers it to a non-EP11 Sim and its robot
 //   reactions (forced shutdown, low battery fails) test IsEP11Bot; decay frozen, value written from the mod state.
 // - Fun/Social: native motives (no occult creates, removes or disables them).
 // - Hunger, Bladder, Hygiene and Energy are not Servo needs. They are kept full and frozen, never removed: native code
 //   expects them on non-robot humans. Energy is no longer the Servo power, so low power never makes it sleep.
 // The entry is placed last in the list: the first entry supplies the HUD occult info, which stays the real occult's.
 [Persistable]
 public sealed class WorkbenchServoOccult:OccultBaseClass
 {
  public WorkbenchServoOccult(){}
  public override OccultTypes ClassOccultType{get{return OccultTypes.None;}}
  public override void OnAddition(SimDescription simDes,bool addOutfit,bool isReward,bool fromRestore){}
  public override void OnRemoval(SimDescription simDes){}
  // Captions, icons and the synthetic Power/Environment bars come from WorkbenchServoHud.
  public override void UpdateSimOccultInfo(ref SimInfo.SimOccultInfo info){}
  public override bool CanAdd(SimDescription simDes,bool fromRestore){return false;}
  public override void CreateMotives(Sim sim,InteractionScorer scorer){WorkbenchServoOccultMotives.Shape(sim,scorer);}
  public override void SetupInstantiatedSim(Sim owningSim){base.SetupInstantiatedSim(owningSim);WorkbenchServoOccultMotives.Shape(owningSim,null);}
 }
 public static class WorkbenchServoOccultMotives
 {
  public const CommodityKind PowerKind=CommodityKind.BatteryPower;
  public static readonly CommodityKind[] Pinned={CommodityKind.Hunger,CommodityKind.Bladder,CommodityKind.Hygiene,CommodityKind.Energy};
  private static FieldInfo listField;
  private static List<OccultBaseClass> List(SimDescription description,bool create)
  {
   if(description==null||description.OccultManager==null)return null;
   if(listField==null)listField=typeof(OccultManager).GetField("mOccultList",BindingFlags.Instance|BindingFlags.NonPublic);
   if(listField==null)return null;
   List<OccultBaseClass> list=listField.GetValue(description.OccultManager)as List<OccultBaseClass>;
   if(list==null&&create){list=new List<OccultBaseClass>();listField.SetValue(description.OccultManager,list);}
   return list;
  }
  public static WorkbenchServoOccult Entry(SimDescription description)
  {
   List<OccultBaseClass> list=List(description,false);if(list==null)return null;
   foreach(OccultBaseClass occult in list)if(occult is WorkbenchServoOccult)return (WorkbenchServoOccult)occult;return null;
  }
  public static bool Attached(SimDescription description){return Entry(description)!=null;}
  // Adds the entry (last) and shapes the motives at once. Never throws into the caller.
  public static bool Attach(Sim sim)
  {
   try{
    if(sim==null||sim.SimDescription==null)return false;SimDescription description=sim.SimDescription;
    List<OccultBaseClass> list=List(description,true);if(list==null)return false;
    int count=0;for(int n=list.Count-1;n>=0;n--)if(list[n] is WorkbenchServoOccult){count++;if(count>1)list.RemoveAt(n);}
    WorkbenchServoOccult entry=Entry(description);
    if(entry==null){entry=new WorkbenchServoOccult();list.Add(entry);Bootstrap.Trace("SERVO_OCCULT_ATTACHED; sim="+description.SimDescriptionId+"; occults="+list.Count);}
    else if(list[list.Count-1]!=entry){list.Remove(entry);list.Add(entry);}
    Shape(sim,null);return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Servo.OccultAttach",ex);return false;}
  }
  // TS3 reads mOccultList[0] for the HUD occult info (captions, vampire frame) and the sleep FX. A real occult added
  // later is appended after the Servo entry (0.38.43 bench: a vampire Servo showed «Hambre», no vampire frame), so the
  // minute tick moves the entry back to the end and refreshes the occult UI. Never called inside CreateMotives (that
  // iterates the list).
  public static void KeepLast(SimDescription description)
  {
   try{
    List<OccultBaseClass> list=List(description,false);if(list==null||list.Count<2)return;WorkbenchServoOccult entry=Entry(description);
    if(entry==null||list[list.Count-1]==entry)return;list.Remove(entry);list.Add(entry);description.OccultManager.UpdateOccultUI();
    Bootstrap.Trace("SERVO_OCCULT_LAST; sim="+description.SimDescriptionId+"; first="+list[0].ClassOccultType);
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Servo.OccultLast",ex);}
  }
  // Retirement / stray entry: removes the entry, the battery need and the frozen state of the base needs.
  public static void Detach(SimDescription description)
  {
   try{
    List<OccultBaseClass> list=List(description,false);if(list==null)return;bool removed=false;
    for(int n=list.Count-1;n>=0;n--)if(list[n] is WorkbenchServoOccult){list.RemoveAt(n);removed=true;}
    if(list.Count==0&&listField!=null)listField.SetValue(description.OccultManager,null);
    Sim sim=description.CreatedSim;
    if(sim!=null&&!sim.HasBeenDestroyed&&sim.Motives!=null){
     if(!description.IsEP11Bot)sim.Motives.RemoveMotive(PowerKind);
     foreach(CommodityKind kind in Pinned){Motive motive=sim.Motives.GetMotive(kind);if(motive!=null&&!motive.HasDecay)motive.RestoreDecay();}
    }
    if(removed)Bootstrap.Trace("SERVO_OCCULT_DETACHED; sim="+description.SimDescriptionId);
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Servo.OccultDetach",ex);}
  }
  // Structural shape: creates the battery need when missing, freezes it and keeps the non-Servo base needs full.
  // Safe at any time (load, rebuild, mod state not ready yet): values come from the mod state only when it exists.
  public static void Shape(Sim sim,InteractionScorer scorer)
  {
   try{
    if(sim==null||sim.HasBeenDestroyed||sim.Motives==null||sim.SimDescription==null)return;Motives motives=sim.Motives;
    if(motives.GetMotive(PowerKind)==null){
     InteractionScorer use=scorer??(sim.Autonomy==null?null:sim.Autonomy.InteractionScorer);
     if(use!=null)motives.CreateMotive(sim,use,PowerKind);
    }
    WorkbenchServoState state=null;try{if(Bootstrap.Ready)state=WorkbenchServoNeeds.Find(sim);}catch(ResetException){throw;}catch(Exception){state=null;}
    Motive power=motives.GetMotive(PowerKind);
    if(power!=null){power.FreezeDecay(false);if(state!=null){power.Value=WorkbenchServoRules.Clamp(state.Power);power.UpdateUIValue();}}
    foreach(CommodityKind kind in Pinned){Motive motive=motives.GetMotive(kind);if(motive==null)continue;motive.FreezeDecay(false);if(motive.Value<100){motive.Value=100;motive.UpdateUIValue();}}
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Servo.OccultShape",ex);}
  }
 }
}
