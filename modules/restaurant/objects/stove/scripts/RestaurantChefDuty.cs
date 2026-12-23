using System.Collections.Generic;
using Sims3.Gameplay.Interfaces;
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
   try{Actor.LoopIdle();done=DoLoop(ExitReason.Default,Idle,null,.5f);return done||Released;}
   finally{Ready=false;EndCommodityUpdates(done);StandardExit(false,false);}
  }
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
    Sim waiter=RestaurantFlow.WorkerById(session,StaffJob.Waiter,staff.SimId);if(waiter==null||waiter.IsSelectable||OnlyDutyPending(waiter)||RestaurantNative.HandsBusy(waiter))continue;
    RestaurantStove stove=Kitchen(session,waiter);if(stove==null)continue;
    waiter.InteractionQueue.Add(new Definition(session.Business).CreateInstance(stove,waiter,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,true));
   }
  }
  public static void Stop(){LastWash.Clear();}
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
