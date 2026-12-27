using System.Collections.Generic;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Station idle owns the stove route, but yields normally to the chef's cooking
 // task. It never blocks customer admission or counts as a completed order.
 public sealed class RestaurantChefDuty:Interaction<Sim,RestaurantStove>,IPreventSocialization,IBePushedCanCancel,IInteractionPreventsRoutingWithUmbrellaSometimes
 {
  // 0.36.29: restaurant work keeps the umbrella closed on its routes (native Umbrella.ShouldStartUsingUmbrella).
  public bool CanStartUsingUmbrella(){return false;}
  [DoesntRequireTuning]
  public sealed class Definition:InteractionDefinition<Sim,RestaurantStove,RestaurantChefDuty>
  {
   public BusinessData Business;public Definition(){}public Definition(BusinessData b){Business=b;}
   protected override string GetInteractionName(Sim a,RestaurantStove t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Atender la cocina del restaurante");}
   protected override bool Test(Sim a,RestaurantStove t,bool autonomous,ref GreyedOutTooltipCallback tooltip){return a!=null&&t!=null&&Business!=null&&Business.Open&&RestaurantFlow.AssignedTo(Business,a.SimDescription.SimDescriptionId,StaffJob.Chef);}
  }
  public bool Released,Ready;private int mGeneration;
  private BusinessData Business{get{Definition d=InteractionDefinition as Definition;return d==null?null:d.Business;}}
  public override void Init(ref InteractionInstanceParameters p){base.Init(ref p);mGeneration=Bootstrap.Generation;}
  public bool SocializationAllowed(Sim a,Sim b){return EmployeeOrder.Allows(a,b);}
  public string GreyedOutTooltipText(Sim a,Sim b){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está trabajando en la cocina del restaurante.");}
  private bool Active{get{return !Released&&Working;}}
  public BePushedCanCancelResult CanBePushedCancel(Sim pusher){return EmployeeRouting.Permit(this,Actor,pusher,Ready&&Active,delegate{return Working;});}
  private bool Working{get{return Bootstrap.Ready&&mGeneration==Bootstrap.Generation&&Business!=null&&Business.Open&&Target!=null&&!Target.HasBeenDestroyed&&Actor.LotCurrent==Target.LotCurrent&&!EmployeeDuty.UrgentNeed(Actor)&&RestaurantFlow.AssignedTo(Business,Actor.SimDescription.SimDescriptionId,StaffJob.Chef);}}
  protected override bool Run()
  {
   if(!Active)return false;RestaurantNative.FoldUmbrella(Actor);
   if(!Actor.RouteToSlotAndCheckInUse(Target,Slot.RoutingSlot_1))return false;
   Ready=true;StandardEntry(false);BeginCommodityUpdates();bool done=false;
   try{Actor.LoopIdle();done=DoLoop(ExitReason.Default,Idle,null,.5f);return done||Released;}
   finally{Ready=false;EndCommodityUpdates(done);StandardExit(false,false);}
  }
  private void Idle(StateMachineClient smc,LoopData data){if(EmployeeRouting.YieldIdle(Actor,this)){Released=true;Ready=false;return;}if(!Active)Actor.AddExitReason(ExitReason.StageComplete);}
  public static bool AtStation(Sim sim,Sims3.Gameplay.Abstracts.GameObject podium)
  {RestaurantChefDuty duty=sim==null?null:sim.CurrentInteraction as RestaurantChefDuty;return duty!=null&&podium!=null&&!podium.HasBeenDestroyed&&duty.Target==podium&&duty.Ready&&!duty.Released&&(sim.Position-podium.GetSlotPosition(Slot.RoutingSlot_1)).Length()<=.7f;}
  public static bool OnlyDutyPending(Sim sim)
  {
   if(sim==null||sim.InteractionQueue==null)return false;bool found=false;
   if(sim.CurrentInteraction!=null&&!(sim.CurrentInteraction is RestaurantChefDuty))return false;
   foreach(InteractionInstance i in sim.InteractionQueue.InteractionList){if(!(i is RestaurantChefDuty))return false;found=true;}return found||sim.CurrentInteraction is RestaurantChefDuty;
  }
  public static void Release(Sim sim)
  {if(sim==null||sim.InteractionQueue==null)return;RestaurantChefDuty active=sim.CurrentInteraction as RestaurantChefDuty;if(active!=null)active.Released=true;foreach(InteractionInstance i in sim.InteractionQueue.InteractionList){RestaurantChefDuty duty=i as RestaurantChefDuty;if(duty!=null)duty.Released=true;}}
  public static RestaurantStove Station(BusinessSession session,Sim chef)
  {
   RestaurantChefDuty active=chef==null?null:chef.CurrentInteraction as RestaurantChefDuty;
   if(active!=null&&active.Target!=null&&!active.Target.HasBeenDestroyed)return active.Target;
   foreach(RestaurantOwnerDuty duty in session.DiningDuties)if(duty.Active&&duty.SimId==chef.SimDescription.SimDescriptionId){RestaurantStove chosen=duty.Station as RestaurantStove;if(chosen!=null&&!chosen.HasBeenDestroyed&&chosen.LotCurrent==session.Lot&&(!chosen.InUse||chosen.IsActorUsingMe(chef)))return chosen;}
   foreach(RestaurantStove stove in session.Lot.GetObjects<RestaurantStove>())if(!stove.HasBeenDestroyed&&(!stove.InUse||stove.IsActorUsingMe(chef)))return stove;
   return null;
  }
  private static void MaintainOne(BusinessSession session,ulong id)
  {
   Sim chef=RestaurantFlow.WorkerById(session,StaffJob.Chef,id);if(chef==null||StaffOrders.Contains(id)||OnlyDutyPending(chef)||RestaurantNative.HandsBusy(chef))return;
   RestaurantStove stove=Station(session,chef);if(stove==null)return;
   InteractionPriority p=new InteractionPriority(chef.IsSelectable?InteractionPriorityLevel.UserDirected:InteractionPriorityLevel.CriticalNPCBehavior);
   chef.InteractionQueue.Add(new Definition(session.Business).CreateInstance(stove,chef,p,false,true));
  }
  public static void Maintain(BusinessSession session)
  {
   if(session==null||session.SituationExited||!session.Business.Open)return;
   foreach(StaffData staff in session.Business.Employees)if(staff.Job==StaffJob.Chef)MaintainOne(session,staff.SimId);
   foreach(RestaurantOwnerDuty duty in session.DiningDuties)if(duty.Active&&duty.Job==StaffJob.Chef&&session.Business.Employee(duty.SimId)==null)MaintainOne(session,duty.SimId);
  }
 }
 #if GAME
 // 0.39.2 (user request, TS2 7FE2EAAA:1016 'NPC - Server - Idle'): a waiter with nothing to do
 // waits in the kitchen by the restaurant stove; on a coin flip it washes its hands at a sink
 // within 5 m (100A 'Idle - Wash Hands'). Any queued restaurant task ends the wait.
 public sealed class RestaurantWaiterDuty:Interaction<Sim,RestaurantStove>,IPreventSocialization,IBePushedCanCancel,IInteractionPreventsRoutingWithUmbrellaSometimes
 {
  public bool CanStartUsingUmbrella(){return false;}
  [DoesntRequireTuning]
  public sealed class Definition:InteractionDefinition<Sim,RestaurantStove,RestaurantWaiterDuty>
  {
   public BusinessData Business;public Definition(){}public Definition(BusinessData b){Business=b;}
   protected override string GetInteractionName(Sim a,RestaurantStove t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Trabajar en la cocina");}
   protected override bool Test(Sim a,RestaurantStove t,bool autonomous,ref GreyedOutTooltipCallback tooltip){return a!=null&&t!=null&&Business!=null&&Business.Open&&RestaurantFlow.AssignedTo(Business,a.SimDescription.SimDescriptionId,StaffJob.Waiter);}
  }
  private const float WashRange=5f;private const double WashPauseMinutes=60;
  private static readonly Dictionary<ulong,double> LastWash=new Dictionary<ulong,double>();
  public bool Released,Ready;private int mGeneration;
  private BusinessData Business{get{Definition d=InteractionDefinition as Definition;return d==null?null:d.Business;}}
  public override void Init(ref InteractionInstanceParameters p){base.Init(ref p);mGeneration=Bootstrap.Generation;}
  public bool SocializationAllowed(Sim a,Sim b){return EmployeeOrder.Allows(a,b);}
  public string GreyedOutTooltipText(Sim a,Sim b){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está trabajando en la cocina del restaurante.");}
  private bool Active{get{return !Released&&Working&&!OtherWork(Actor);}}
  public BePushedCanCancelResult CanBePushedCancel(Sim pusher){return EmployeeRouting.Permit(this,Actor,pusher,Ready&&Active,delegate{return Working;});}
  private bool Working{get{return Bootstrap.Ready&&mGeneration==Bootstrap.Generation&&Business!=null&&Business.Open&&Target!=null&&!Target.HasBeenDestroyed&&Actor.LotCurrent==Target.LotCurrent&&!EmployeeDuty.UrgentNeed(Actor)&&RestaurantFlow.AssignedTo(Business,Actor.SimDescription.SimDescriptionId,StaffJob.Waiter);}}
  private static bool OtherWork(Sim sim)
  {if(sim==null||sim.InteractionQueue==null)return true;foreach(InteractionInstance i in sim.InteractionQueue.InteractionList)if(!(i is RestaurantWaiterDuty))return true;return false;}
  protected override bool Run()
  {
   if(!Active)return false;RestaurantNative.FoldUmbrella(Actor);
   if(!Actor.RouteToObjectRadialRange(Target,1.5f,3f))return false;
   if(!Active)return true;
   if(WashHands())return true;
   Ready=true;StandardEntry(false);BeginCommodityUpdates();bool done=false;
   try{IdleScene();if(!Active)return true;Actor.LoopIdle();done=DoLoop(ExitReason.Default,Idle,null,.5f);return done||Released;}
   finally{Ready=false;EndCommodityUpdates(done);StandardExit(false,false);}
  }
  // 0.40.4 (approved 23/12/2026, «Portar las de TS2»): the original server idles
  // a-idle-server-cleanGlass (7FDFFE55:2058 CT - Server - Clean Glass) and a-idle-server-cleanTable,
  // chosen on a coin flip as in 1016, at most once every IdlePauseMinutes per waiter. Clean table
  // only at a free table within TableRange; otherwise the glass, at the waiter's place.
  private const double IdlePauseMinutes=20;private const float TableRange=8f;
  private static readonly Dictionary<ulong,double> LastIdle=new Dictionary<ulong,double>();
  private void IdleScene()
  {
   ulong id=Actor.SimDescription.SimDescriptionId;double last;if(LastIdle.TryGetValue(id,out last)&&Bootstrap.Now>=last&&Bootstrap.Now-last<IdlePauseMinutes)return;
   LastIdle[id]=Bootstrap.Now;if(Actor.IsHoldingAnything())return;
   GameObject table=RandomUtil.CoinFlip()?FreeTable():null;
   if(table!=null){
    if(!Actor.RouteToObjectRadius(table,.9f)||!Active)return;Actor.RouteTurnToFace(table.Position);if(!Active)return;
    Bootstrap.Trace("RESTAURANT_WAITER_IDLE; waiter="+id+"; scene=cleanTable; table="+table.ObjectId);RestaurantWaiterIdleScene.Play(Actor,"ElanvrOFBRestaurantCleanTable",false);
    if(Active)Actor.RouteToObjectRadialRange(Target,1.5f,3f);return;
   }
   Bootstrap.Trace("RESTAURANT_WAITER_IDLE; waiter="+id+"; scene=cleanGlass");RestaurantWaiterIdleScene.Play(Actor,"ElanvrOFBRestaurantCleanGlass",true);
  }
  private GameObject FreeTable()
  {
   BusinessSession session=Market.Session(Business,false);GameObject best=null;float distance=TableRange;
   foreach(RestaurantTableInfo t in RestaurantNative.FindTables(Actor.LotCurrent)){
    if(t.Table==null||t.Table.HasBeenDestroyed||t.Island||t.Occupied||t.Table.RoomId!=Actor.RoomId&&t.Table.RoomId!=Target.RoomId)continue;
    bool reserved=false;if(session!=null)foreach(RestaurantParty p in session.DiningParties)if(!p.ReservationReleased&&(p.Table==t.Table||ReservedBy(p,t.Table)))reserved=true;if(reserved)continue;
    float d=(t.Table.Position-Actor.Position).Length();if(d<=distance){distance=d;best=t.Table;}
   }
   return best;
  }
  private static bool ReservedBy(RestaurantParty p,GameObject table){foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&d.Table==table)return true;return false;}
  private bool WashHands()
  {
   ulong id=Actor.SimDescription.SimDescriptionId;double last;if(LastWash.TryGetValue(id,out last)&&Bootstrap.Now>=last&&Bootstrap.Now-last<WashPauseMinutes)return false;
   LastWash[id]=Bootstrap.Now;if(!RandomUtil.CoinFlip())return false;
   Sims3.Gameplay.Objects.Plumbing.Sink best=null;float distance=WashRange;
   foreach(Sims3.Gameplay.Objects.Plumbing.Sink sink in Actor.LotCurrent.GetObjects<Sims3.Gameplay.Objects.Plumbing.Sink>()){
    if(sink==null||sink.HasBeenDestroyed||!sink.InWorld||sink.InUse||sink.Repairable!=null&&sink.Repairable.Broken)continue;
    float d=(sink.Position-Actor.Position).Length();if(d<=distance){distance=d;best=sink;}
   }
   if(best==null)return false;
   InteractionInstance wash=Sims3.Gameplay.Objects.Plumbing.Sink.WashHands.Singleton.CreateInstance(best,Actor,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,true);
   if(wash==null||!Actor.InteractionQueue.Add(wash))return false;
   Bootstrap.Trace("RESTAURANT_WAITER_WASH_HANDS; waiter="+id+"; sink="+best.ObjectId);Released=true;return true;
  }
  private void Idle(StateMachineClient smc,LoopData data){if(EmployeeRouting.YieldIdle(Actor,this)){Released=true;Ready=false;return;}if(!Active)Actor.AddExitReason(ExitReason.StageComplete);}
  public static bool OnlyDutyPending(Sim sim)
  {
   if(sim==null||sim.InteractionQueue==null)return false;bool found=false;
   if(sim.CurrentInteraction!=null&&!(sim.CurrentInteraction is RestaurantWaiterDuty))return false;
   foreach(InteractionInstance i in sim.InteractionQueue.InteractionList){if(!(i is RestaurantWaiterDuty))return false;found=true;}return found||sim.CurrentInteraction is RestaurantWaiterDuty;
  }
  private static RestaurantStove Kitchen(BusinessSession session,Sim waiter)
  {
   RestaurantWaiterDuty active=waiter.CurrentInteraction as RestaurantWaiterDuty;if(active!=null&&active.Target!=null&&!active.Target.HasBeenDestroyed)return active.Target;
   RestaurantStove best=null;float distance=float.MaxValue;
   foreach(RestaurantStove stove in session.Lot.GetObjects<RestaurantStove>())if(!stove.HasBeenDestroyed&&stove.InWorld){float d=(stove.Position-waiter.Position).Length();if(d<distance){distance=d;best=stove;}}
   return best;
  }
  public static void Maintain(BusinessSession session)
  {
   if(session==null||session.SituationExited||!session.Business.Open)return;
   foreach(StaffData staff in session.Business.Employees){
    if(staff.Job!=StaffJob.Waiter||StaffOrders.Contains(staff.SimId))continue;
    Sim waiter=RestaurantFlow.WorkerById(session,StaffJob.Waiter,staff.SimId);if(waiter==null||waiter.IsSelectable||RestaurantNative.HandsBusy(waiter)||Upkeep.ClearTable(waiter,session.Business)||OnlyDutyPending(waiter))continue;
    RestaurantStove stove=Kitchen(session,waiter);if(stove==null)continue;
    waiter.InteractionQueue.Add(new Definition(session.Business).CreateInstance(stove,waiter,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,true));
   }
  }
  public static void Stop(){LastWash.Clear();}
 }
 // 0.40.4: one finite original server idle (Enter/Start/Exit graph of build_waiter_idle_0404.py),
 // played by the waiter on its own interaction thread. The glass helper follows the original events
 // 100 (snap to R_Hand_grip) and 101 (to oblivion) and is always destroyed afterwards.
 internal static class RestaurantWaiterIdleScene
 {
  internal static Sim Playing;
  public static bool Play(Sim actor,string graph,bool glass)
  {
   if(actor==null||actor.IsHoldingAnything()||!World.ResourceExists(new ResourceKey(ResourceUtils.HashString64(graph),0x02d5df13,0)))return false;
   int generation=Bootstrap.Generation;StateMachineClient driver=null;GameObject prop=null;bool ended=false;
   try{Playing=actor;
    if(glass){
     prop=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBPropRestaurantWaterGlass",ProductVersion.BaseGame)as GameObject;
     if(prop==null||prop is FailureObject)return false;prop.SetHiddenFlags(HiddenFlags.Everything);prop.AddToWorld();
     if(!prop.ParentToSlot(actor,Sim.ContainmentSlots.RightHand))return false;
    }
    driver=StateMachineClient.Acquire(actor,graph);if(driver==null)return false;driver.SetActor("x",actor);
    if(prop!=null){
     GameObject held=prop;driver.SetActor("glass",held);
     driver.AddPersistentSynchronousScriptEventHandler(100,delegate(StateMachineClient sm,IEvent e){if(!held.HasBeenDestroyed)held.SetHiddenFlags(HiddenFlags.Nothing);});
     driver.AddPersistentSynchronousScriptEventHandler(101,delegate(StateMachineClient sm,IEvent e){if(!held.HasBeenDestroyed)held.SetHiddenFlags(HiddenFlags.Everything);});
    }
    driver.EnterState("x","Enter");driver.RequestState(true,"x","Start");
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||actor.HasBeenDestroyed||actor.HasExitReason(ExitReason.Canceled|ExitReason.RouteFailed))return false;
    ended=RestaurantAnimationBridge.Exit(actor,driver,generation);return ended;
   }catch(ResetException){throw;}catch(System.Exception ex){Bootstrap.Error("RestaurantWaiterIdleScene."+graph,ex);return false;}
   finally{
    if(Playing==actor)Playing=null;
    if(driver!=null){try{driver.RemoveAllEventHandlers();if(!ended)driver.Reset();}finally{driver.Dispose();}}
    if(prop!=null&&!prop.HasBeenDestroyed){if(prop.Parent!=null)prop.UnParent();prop.Destroy();}
   }
  }
 }
 #else
 // Test builds (no GAME): the kitchen wait needs native routing and sinks; keep only the type.
 public sealed class RestaurantWaiterDuty:Interaction<Sim,RestaurantStove>
 {
  protected override bool Run(){return false;}
  public static bool OnlyDutyPending(Sim sim){return false;}
  public static void Maintain(BusinessSession session){}
 }
 #endif
}
