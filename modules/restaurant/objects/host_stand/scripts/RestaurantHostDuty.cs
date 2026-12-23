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
 // Station idle owns the podium, but yields normally to the host's service
 // task. It never blocks customer admission or counts as a completed order.
 public sealed class RestaurantHostDuty:Interaction<Sim,RestaurantHostStand>,IPreventSocialization,IBePushedCanCancel,IInteractionPreventsRoutingWithUmbrellaSometimes
 {
  // 0.36.29: restaurant work keeps the umbrella closed on its routes (native Umbrella.ShouldStartUsingUmbrella).
  public bool CanStartUsingUmbrella(){return false;}
  [DoesntRequireTuning]
  public sealed class Definition:InteractionDefinition<Sim,RestaurantHostStand,RestaurantHostDuty>
  {
   public BusinessData Business;public Definition(){}public Definition(BusinessData b){Business=b;}
   protected override string GetInteractionName(Sim a,RestaurantHostStand t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Atender el podio del restaurante");}
   protected override bool Test(Sim a,RestaurantHostStand t,bool autonomous,ref GreyedOutTooltipCallback tooltip){return a!=null&&t!=null&&Business!=null&&Business.Open&&RestaurantFlow.AssignedTo(Business,a.SimDescription.SimDescriptionId,StaffJob.Host);}
  }
  public bool Released,Ready;private int mGeneration;
  private BusinessData Business{get{Definition d=InteractionDefinition as Definition;return d==null?null:d.Business;}}
  public override void Init(ref InteractionInstanceParameters p){base.Init(ref p);mGeneration=Bootstrap.Generation;}
  public bool SocializationAllowed(Sim a,Sim b){return EmployeeOrder.Allows(a,b);}
  public string GreyedOutTooltipText(Sim a,Sim b){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está atendiendo la recepción del restaurante.");}
  private bool Active{get{return !Released&&Working;}}
  public BePushedCanCancelResult CanBePushedCancel(Sim pusher){return EmployeeRouting.Permit(this,Actor,pusher,Ready&&Active,delegate{return Working;});}
  private bool Working{get{return Bootstrap.Ready&&mGeneration==Bootstrap.Generation&&Business!=null&&Business.Open&&Target!=null&&!Target.HasBeenDestroyed&&Actor.LotCurrent==Target.LotCurrent&&!EmployeeDuty.UrgentNeed(Actor)&&RestaurantFlow.AssignedTo(Business,Actor.SimDescription.SimDescriptionId,StaffJob.Host);}}
  protected override bool Run()
  {
   if(!Active)return false;RestaurantNative.FoldUmbrella(Actor);
   if(!Actor.RouteToSlotAndCheckInUse(Target,Slot.RoutingSlot_0))return false;
   Ready=true;StandardEntry();BeginCommodityUpdates();bool done=false;
   try{using(BadgePractice practice=TalentBadges.Begin(Actor,BadgeKind.Sales,100)){Actor.LoopIdle();done=DoLoop(ExitReason.Default,Idle,null,.5f);return done||Released;}}
   finally{Ready=false;EndCommodityUpdates(done);StandardExit();}
  }
  private void Idle(StateMachineClient smc,LoopData data){if(EmployeeRouting.YieldIdle(Actor,this)){Released=true;Ready=false;return;}if(!Active)Actor.AddExitReason(ExitReason.StageComplete);}
  public static bool AtStation(Sim sim,Sims3.Gameplay.Abstracts.GameObject podium)
  {RestaurantHostDuty duty=sim==null?null:sim.CurrentInteraction as RestaurantHostDuty;return duty!=null&&podium!=null&&!podium.HasBeenDestroyed&&duty.Target==podium&&duty.Ready&&!duty.Released&&(sim.Position-podium.GetSlotPosition(Slot.RoutingSlot_0)).Length()<=.7f;}
  public static bool OnlyDutyPending(Sim sim)
  {
   if(sim==null||sim.InteractionQueue==null)return false;bool found=false;
   if(sim.CurrentInteraction!=null&&!(sim.CurrentInteraction is RestaurantHostDuty))return false;
   foreach(InteractionInstance i in sim.InteractionQueue.InteractionList){if(!(i is RestaurantHostDuty))return false;found=true;}return found||sim.CurrentInteraction is RestaurantHostDuty;
  }
  public static void Release(Sim sim)
  {if(sim==null||sim.InteractionQueue==null)return;RestaurantHostDuty active=sim.CurrentInteraction as RestaurantHostDuty;if(active!=null)active.Released=true;foreach(InteractionInstance i in sim.InteractionQueue.InteractionList){RestaurantHostDuty duty=i as RestaurantHostDuty;if(duty!=null)duty.Released=true;}}
  public static void Maintain(BusinessSession session)
  {
   if(session==null||session.SituationExited||!session.Business.Open)return;RestaurantHostStand podium=RestaurantFlow.Podium(session.Business);if(podium==null)return;
   Sim host=RestaurantFlow.Worker(session,StaffJob.Host);if(host==null||StaffOrders.Contains(host.SimDescription.SimDescriptionId)||OnlyDutyPending(host))return;
   InteractionPriority p=new InteractionPriority(host.IsSelectable?InteractionPriorityLevel.UserDirected:InteractionPriorityLevel.CriticalNPCBehavior);
   host.InteractionQueue.Add(new Definition(session.Business).CreateInstance(podium,host,p,false,true));
  }
 }
}
