using System.Collections.Generic;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Station idle owns the stove route, but yields normally to the chef's cooking
 // task. It never blocks customer admission or counts as a completed order.
 public sealed class RestaurantChefDuty:Interaction<Sim,RestaurantStove>,IPreventSocialization,IBePushedCanCancel
 {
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
  public bool SocializationAllowed(Sim a,Sim b){return false;}
  public string GreyedOutTooltipText(Sim a,Sim b){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está trabajando en la cocina del restaurante.");}
  private bool Active{get{return !Released&&Working;}}
  public BePushedCanCancelResult CanBePushedCancel(Sim pusher){return EmployeeRouting.Permit(this,Actor,pusher,Ready&&Active,delegate{return Working;});}
  private bool Working{get{return Bootstrap.Ready&&mGeneration==Bootstrap.Generation&&Business!=null&&Business.Open&&Target!=null&&!Target.HasBeenDestroyed&&Actor.LotCurrent==Target.LotCurrent&&!EmployeeDuty.UrgentNeed(Actor)&&RestaurantFlow.AssignedTo(Business,Actor.SimDescription.SimDescriptionId,StaffJob.Chef);}}
  protected override bool Run()
  {
   if(!Active||!Actor.RouteToSlotAndCheckInUse(Target,Slot.RoutingSlot_1))return false;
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
   Sim chef=RestaurantFlow.WorkerById(session,StaffJob.Chef,id);if(chef==null||OnlyDutyPending(chef)||chef.IsHoldingAnything())return;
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
}
