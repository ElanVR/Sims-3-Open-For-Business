using System;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 [Persistable]public sealed class WorkbenchOrder
 {
  public int RecipeId,Preset;public string Name,Description;public double Progress,PendingTicks;
  public bool Paid,Finished,Defective,OutcomeRolled;public ulong PayerHouseholdId,CrafterId,OutputOwnerId;public Receipt Receipt=new Receipt();
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]public abstract class OFBWorkbench:GameObject
 {
  public WorkbenchOrder Order;public WorkbenchArtifact Output;
  public ulong AssignedEmployeeId;public int AssignedRecipeId,AssignedPreset;
  public string AssignedName,AssignedDescription;
  [Persistable(false)]internal Sim Worker;
  internal string Graph{get{return "ElanvrOFBWorkbench"+Kind;}}
  public abstract WorkbenchKind Kind{get;}
  public override void OnStartup(){base.OnStartup();Worker=null;ClearUseList();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);Bootstrap.Defer(delegate{if(!HasBeenDestroyed)WorkbenchService.Bind(this);});}
  public override void OnHandToolPlacement(){base.OnHandToolPlacement();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);Bootstrap.Defer(delegate{if(!HasBeenDestroyed)WorkbenchService.Bind(this);});}
  public override bool HandToolAllowUserPickup(){return Worker==null&&base.HandToolAllowUserPickup();}
  public override bool CanBeSold(){return Worker==null&&Order==null&&base.CanBeSold();}
  public override void Dispose(){try{WorkbenchService.Release(this);}finally{base.Dispose();}}
 }
 [Persistable]public sealed class ToyWorkbench:OFBWorkbench{public override WorkbenchKind Kind{get{return WorkbenchKind.Toys;}}}
 [Persistable]public sealed class FlowerWorkbench:OFBWorkbench{public override WorkbenchKind Kind{get{return WorkbenchKind.Flowers;}}}
 [Persistable]public sealed class RobotWorkbench:OFBWorkbench{public override WorkbenchKind Kind{get{return WorkbenchKind.Robotics;}}}
 [Persistable]public abstract class WorkbenchArtifact:GameObject,IHasCustomPrice
 {
  public string CraftedName,CraftedDescription;public ulong CraftedBy;
  public bool Defective,InProgress,HiddenForPlay;public int ColorPreset,PlayPractice;public double NextEffectAt;
  [Persistable(false)]internal Sim User;
  public abstract int RecipeId{get;}
  public int CustomPrice{get{return Cost;}}
  public override int Cost{get{WorkbenchRecipeData data=WorkbenchCatalog.Find(RecipeId);return data==null?base.Cost:data.Value;}}
  public override string GetLocalizedName(){return string.IsNullOrEmpty(CraftedName)?base.GetLocalizedName():CraftedName;}
  public override string CatalogDescription{get{return string.IsNullOrEmpty(CraftedDescription)?base.CatalogDescription:CraftedDescription;}}
  public override void OnStartup(){base.OnStartup();ValueModifier=-1;if(HiddenForPlay&&!InProgress){SetHiddenFlags(HiddenFlags.Nothing);HiddenForPlay=false;}if(ItemComp==null)AddComponent<ItemComponent>(new object[]{ItemComponent.SimAndMailboxInventoryItem});Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);Bootstrap.Defer(delegate{if(!HasBeenDestroyed)WorkbenchProducts.Bind(this);});}
  public override System.Collections.Generic.List<Sims3.Gameplay.Autonomy.InteractionObjectPair> GetAllInteractionsForActor(IActor actor)
  {
   var results=new System.Collections.Generic.List<Sims3.Gameplay.Autonomy.InteractionObjectPair>(base.GetAllInteractionsForActor(actor));
   WorkbenchProductMenu.Append(actor as Sim,this,results);WorkbenchWholesale.Append(actor as Sim,this,results);return results;
  }
  public override bool IsLiveDraggingEnabled(){return !InProgress&&User==null&&base.IsLiveDraggingEnabled();}
  public override bool HandToolAllowUserPickup(){return !InProgress&&User==null&&base.HandToolAllowUserPickup();}
  public override bool CanBeSold(){return !InProgress&&User==null&&base.CanBeSold();}
  public override void OnHandToolPickup(ePickupTypeHandTool type){WorkbenchProducts.ReleasePose(this);base.OnHandToolPickup(type);}
  public override void OnHandToolPlacement(){base.OnHandToolPlacement();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);Bootstrap.Defer(delegate{if(!HasBeenDestroyed)WorkbenchProducts.Bind(this);});}
  public override void Dispose(){try{WorkbenchProducts.Release(this);}finally{base.Dispose();}}
 }
 [Persistable]public sealed class CraftBrick:WorkbenchArtifact{public override int RecipeId{get{return 1;}}}
 [Persistable]public sealed class CraftJackBox:WorkbenchArtifact{public override int RecipeId{get{return 2;}}}
 [Persistable]public sealed class CraftJackBoxEvil:WorkbenchArtifact{public override int RecipeId{get{return 2;}}}
 [Persistable]public sealed class CraftFireTruck:WorkbenchArtifact{public override int RecipeId{get{return 3;}}}
 [Persistable]public sealed class CraftTwirl:WorkbenchArtifact{public override int RecipeId{get{return 4;}}}
 [Persistable]public sealed class CraftKite:WorkbenchArtifact{public override int RecipeId{get{return 5;}}}
 [Persistable]public sealed class CraftKiteEvil:WorkbenchArtifact{public override int RecipeId{get{return 5;}}}
 [Persistable]public sealed class CraftSprinkler:WorkbenchArtifact{public override int RecipeId{get{return 6;}}}
 [Persistable]public sealed class CraftSprinklerEvil:WorkbenchArtifact{public override int RecipeId{get{return 6;}}}
 [Persistable]public sealed class CraftDaisies:WorkbenchArtifact{public override int RecipeId{get{return 7;}}}
 [Persistable]public sealed class CraftWildflowers:WorkbenchArtifact{public override int RecipeId{get{return 8;}}}
 [Persistable]public sealed class CraftTulips:WorkbenchArtifact{public override int RecipeId{get{return 9;}}}
 [Persistable]public sealed class CraftMixed:WorkbenchArtifact{public override int RecipeId{get{return 10;}}}
 [Persistable]public sealed class CraftRoses:WorkbenchArtifact{public override int RecipeId{get{return 11;}}}
 [Persistable]public sealed class CraftSnapdragon:WorkbenchArtifact{public override int RecipeId{get{return 12;}}}
 [Persistable]public sealed class CraftToyRobot:WorkbenchArtifact{public int Wear;public double BreakProtectionUntil;public override int RecipeId{get{return 13;}}}
 [Persistable]public abstract class WorkbenchRobotDock:WorkbenchArtifact
 {
  public bool FoodTripAway;public Vector3 FoodReturnPosition,FoodReturnForward;
  public WorkbenchRobotBody Robot;public bool Powered;public int Wear,RepairRemaining,BreakProtection,BreakProtectionWorld;public double BreakProtectionUntil,BreakProtectionClock;[Persistable(false)]internal bool RobotBusy;
  public double NextBrokenWorkAt;[Persistable(false)]internal int BrokenIdleCycles;[Persistable(false)]internal double BrokenIdleMinute;[Persistable(false)]internal bool BrokenWasPowered;
  public bool Broken{get{return Defective||RepairRemaining>0;}}
  // 0.36.30: TS2 robots are one object; switched off and unused, Buy mode moves them.
  // The port splits base and body, and the old rule also wanted RobotBusy=false and the
  // body in its slot. An off robot whose body was away (interrupted return, blocked route,
  // save mid-trip) got a new return-home run every pulse, so the base said "in use" forever.
  // Off and unused is enough now; picking it up stows the body in its base (Stow).
  public override bool HandToolAllowUserPickup(){bool ok=PickupAllowed&&base.HandToolAllowUserPickup();if(!ok)TracePickupRefused();return ok;}
  public override bool CanBeSold(){return PickupAllowed&&base.CanBeSold();}
  internal bool PickupAllowed{get{return !Powered&&!FoodTripAway;}}
  public override void OnStartup(){base.OnStartup();ClearUseList();}
  public override void OnHandToolPickup(ePickupTypeHandTool type){base.OnHandToolPickup(type);Stow();}
  // Runs after ReleasePose -> WorkbenchRobots.Suspend: the run is cancelled and the route killed.
  internal void Stow()
  {
   try{
    WorkbenchRobotBody body=Robot;
    if(body!=null&&!body.HasBeenDestroyed&&body.Home==this&&body.Parent!=this){
     WorkbenchRobotRouting routing=body.RoutingComponent as WorkbenchRobotRouting;if(routing!=null)routing.Cancel();
     body.Returning=false;if(body.Parent!=null)body.UnParent();
     bool docked=body.ParentToSlot(this,Slot.ContainmentSlot_0);if(docked)body.SetHiddenFlags(HiddenFlags.Nothing);
     Bootstrap.Trace("ROBOT_STOWED_FOR_PICKUP; dock="+ObjectId+"; docked="+docked);
    }
    RobotBusy=false;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Craft.RobotStow",ex);}
  }
  [Persistable(false)]private DateTime mRefusedTrace;
  private void TracePickupRefused()
  {
   DateTime now=DateTime.UtcNow;if((now-mRefusedTrace).TotalSeconds<5)return;mRefusedTrace=now;
   try{Bootstrap.Trace("ROBOT_PICKUP_REFUSED; dock="+ObjectId+"; powered="+Powered+"; foodTrip="+FoodTripAway+"; inProgress="+InProgress+"; user="+(User==null?"none":User.ObjectId.ToString())+"; useCount="+UseCount+"; busy="+RobotBusy+"; bodyDocked="+(Robot==null||Robot.Parent==this));}catch(ResetException){throw;}catch(Exception){}
  }
  public override void Destroy(){try{WorkbenchRobots.Suspend(this);WorkbenchRobotBody robot=Robot;Robot=null;if(robot!=null&&!robot.HasBeenDestroyed&&robot.Home==this)robot.Destroy();}finally{base.Destroy();}}
 }
 [Persistable]public sealed class WorkbenchRobotBody:GameObject,ICanHavePuddlesUnderMe
 {
  public WorkbenchRobotDock Home;[Persistable(false)]internal bool Returning;
  public override ScriptExecuteType GetScriptExecuteType(){return ScriptExecuteType.Threaded;}
  public override void Simulate()
  {
   try{while(!HasBeenDestroyed){
    try{WorkbenchRobotWorker.BodyTick(this);}catch(ResetException){throw;}catch(System.Exception ex){Bootstrap.Error("Craft.RobotBodyTask",ex);Simulator.Sleep(30u);}
    Simulator.Sleep(0u);
   }}
   catch(ResetException){ }
  }
  // 0.36.30: no Sim ever uses the body; a stale use list would mark its base "in use" (ContainsObjectInUse).
  public override void OnStartup(){base.OnStartup();ClearUseList();foreach(uint footprint in GetFootprintNameHashes())DisableFootprint(footprint);Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);if(!(RoutingComponent is WorkbenchRobotRouting)){if(RoutingComponent!=null)RemoveComponent<RoutingComponent>();if(!AddComponent<WorkbenchRobotRouting>(new object[0]))Bootstrap.Trace("ROBOT_ROUTING_CREATION_FAILED; body="+ObjectId);}}
  public override bool HandToolAllowUserPickup(){return false;}public override bool CanBeSold(){return false;}public override bool CanBeRepossessed(bool doInUseCheck){return false;}
  public override string GetLocalizedName(){return Home==null?base.GetLocalizedName():Home.GetLocalizedName();}
  public override System.Collections.Generic.List<Sims3.Gameplay.Autonomy.InteractionObjectPair> GetAllInteractionsForActor(IActor actor){return Home!=null&&!Home.HasBeenDestroyed?Home.GetAllInteractionsForActor(actor):base.GetAllInteractionsForActor(actor);}
  public override void Dispose(){try{WorkbenchRobots.Release(this);}finally{base.Dispose();}}
 }
 [Persistable]public sealed class CraftHydroBot:WorkbenchRobotDock{public override int RecipeId{get{return 14;}}}
 [Persistable]public sealed class CraftCleanBot:WorkbenchRobotDock{public override int RecipeId{get{return 15;}}}
 [Persistable]public sealed class CraftSentryBot:WorkbenchRobotDock{public override int RecipeId{get{return 16;}}}
 [Persistable]public sealed class CraftMunchieBot:WorkbenchRobotDock{public override int RecipeId{get{return 17;}}}
 [Persistable]public sealed class CraftServo:WorkbenchArtifact
 {public ulong ServoCreatedId;[Persistable(false)]internal Sim Activator;public override int RecipeId{get{return 18;}}}
}
