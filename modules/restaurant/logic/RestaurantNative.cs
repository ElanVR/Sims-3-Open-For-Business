using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.InteractionsShared;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 public sealed class RestaurantSeatInfo
 {public GameObject Chair;public Slot FoodSlot;}
 public sealed class RestaurantTableInfo
 {public GameObject Table;public bool Island;public bool Occupied;public List<RestaurantSeatInfo> Seats=new List<RestaurantSeatInfo>();}

 // Physical adapters deliberately contain no retail checkout, meal charges,
 // receipts or party-state transitions. The dining controller owns these.
 public static class RestaurantNative
 {
  // 0.36.29: with Seasons, TS3 opens an umbrella on outdoor routes in rain
  // (HoldingUmbrella posture, umbrella in a hand), so IsHoldingAnything refused every
  // order, tray and greeting. TS2 has no umbrella and its restaurant steps all need free
  // hands: restaurant interactions keep it closed while routing and fold one already
  // open with the native put-away (Umbrella.PopUmbrellaPostureIfNecessary), as the
  // register does since 0.36.23. Dispatch ignores an umbrella, any other prop still blocks.
  internal static bool HandsBusy(Sim sim)
  {if(sim==null)return false;object l=sim.GetObjectInLeftHand(),r=sim.GetObjectInRightHand();return l!=null&&!(l is Sims3.Gameplay.Objects.Umbrella)&&!(sim.Posture is Sims3.Gameplay.Objects.Cane.HoldingCanePosture)||r!=null&&!(r is Sims3.Gameplay.Objects.Umbrella);}
  internal static void FoldUmbrella(Sim sim)
  {
   if(sim==null||sim.HasBeenDestroyed)return;FoldCane(sim);
   try{if(Sims3.Gameplay.Objects.Umbrella.SearchForHoldingUmbrellaPosture(sim)==null)return;Sims3.Gameplay.Objects.Umbrella.PopUmbrellaPostureIfNecessary(sim,false);Bootstrap.Trace("RESTAURANT_UMBRELLA_FOLDED; sim="+sim.SimDescription.SimDescriptionId);}
   catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Restaurant.FoldUmbrella",ex);}
  }
  // 0.40.9: an elder who stopped with the cane out (HoldingCanePosture, cane in the left hand) could
  // never open the menu and kept the podium busy forever. Same native put-away as the umbrella.
  internal static void FoldCane(Sim sim)
  {
   if(sim==null||sim.HasBeenDestroyed)return;
   try{if(!(sim.Posture is Sims3.Gameplay.Objects.Cane.HoldingCanePosture))return;sim.PopCanePostureIfNecessary();Bootstrap.Trace("RESTAURANT_CANE_FOLDED; sim="+sim.SimDescription.SimDescriptionId+"; free="+!sim.IsHoldingAnything());}
   catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Restaurant.FoldCane",ex);}
  }
  public static List<RestaurantTableInfo> FindTables(Lot lot)
  {return FindTables(lot,false,null);}
  public static List<RestaurantTableInfo> FindTables(Lot lot,bool includeUnavailable)
  {return FindTables(lot,includeUnavailable,null);}
  public static List<RestaurantTableInfo> FindTables(Lot lot,bool includeUnavailable,List<string> diagnostic)
  {
   List<RestaurantTableInfo> result=new List<RestaurantTableInfo>();if(lot==null)return result;
   if(diagnostic==null&&OFBDebug.Enabled)diagnostic=new List<string>(); // 0.39.5: no per-seat text when nobody reads it
   int surfaces=0,attachedSeats=0,freeSeats=0;
   foreach(GameObject table in lot.GetObjects<GameObject>()){
    IEatingSurface surface=table as IEatingSurface;
    if(surface==null)continue;surfaces++;
    if(diagnostic!=null)diagnostic.Add("TABLE; id="+table.ObjectId+"; type="+table.GetType().FullName+"; inWorld="+table.InWorld+"; destroyed="+table.HasBeenDestroyed+"; pairs="+(surface.FoodSlotPairs==null?0:surface.FoodSlotPairs.Length));
    if(table.HasBeenDestroyed||!table.InWorld||surface.FoodSlotPairs==null)continue;
    RestaurantTableInfo info=new RestaurantTableInfo();info.Table=table;info.Island=table is Sims3.Gameplay.Objects.Counters.Counter;
    foreach(SlotPair pair in surface.FoodSlotPairs){
     if(pair==null)continue;
     GameObject chair=table.GetContainedObject(pair.ChairSlot) as GameObject;
     IGameObject food=table.GetContainedObject(pair.FoodSlot);
     // Native ChairDining/Barstool implement ISittable directly and have a
     // PartComponent<SitData>, not GameObject.Sittable. Match SittingHelpers.
     ISittable sittable=chair==null?null:SittingHelpers.CastToSittable(chair);
     string rejected=chair==null?"no_attached_chair":chair.HasBeenDestroyed||!chair.InWorld?"chair_not_in_world":sittable==null?"not_sittable":sittable.PartComponent==null||sittable.PartComponent.PartDataList==null?"seat_parts_missing":null;
     bool occupied=false,hasSeat=false;
     if(rejected==null)foreach(PartData part in sittable.PartComponent.PartDataList.Values){SitData seat=part as SitData;if(seat!=null){hasSeat=true;if(seat.ContainedSim!=null)occupied=true;}}
     if(rejected==null&&!hasSeat)rejected="no_sit_data";
     if(food!=null||occupied)info.Occupied=true;
     if(diagnostic!=null)diagnostic.Add("TABLE_SEAT; table="+table.ObjectId+"; chairSlot="+pair.ChairSlot+"; foodSlot="+pair.FoodSlot+"; chair="+(chair==null?"none":chair.ObjectId.ToString())+"; chairType="+(chair==null?"none":chair.GetType().FullName)+"; sittable="+(sittable!=null)+"; food="+(food==null?"none":food.GetType().FullName+" "+food.ObjectId)+"; occupied="+occupied+"; rejection="+(rejected??(food!=null?"food_slot_blocked":occupied?"chair_occupied":"none")));
     if(rejected!=null)continue;attachedSeats++;
     if(food==null&&!occupied)freeSeats++;
     if(includeUnavailable||food==null&&!occupied)info.Seats.Add(new RestaurantSeatInfo{Chair=chair,FoodSlot=pair.FoodSlot});
    }
    if(info.Seats.Count>0)result.Add(info);
   }if(diagnostic!=null)diagnostic.Add("TABLE_SCAN; eatingSurfaces="+surfaces+"; attachedSeats="+attachedSeats+"; freeSeats="+freeSeats+"; tables="+result.Count);RestaurantTableDiagnostics.Record(lot,diagnostic);return result;
  }
  public static bool IsSeated(RestaurantDiner diner)
  {Sim sim=diner==null?null:diner.Sim;return sim!=null&&diner.Chair!=null&&sim.Posture is SittingPosture&&sim.Posture.Container==diner.Chair;}
  public static bool QueueSeat(RestaurantParty party,RestaurantDiner diner)
  {return Queue(diner==null?null:diner.Sim,diner==null?null:diner.Chair,party,diner,RestaurantTask.Seat);}
  public static bool QueueHost(Sim host,RestaurantParty party)
  {return Queue(host,party==null?null:party.Table,party,null,RestaurantTask.Host);}
  public static bool QueueOrder(Sim waiter,RestaurantParty party)
  {RestaurantDiner leader=party!=null&&RestaurantService.Handles(party)?RestaurantService.Leader(party):null;return Queue(waiter,leader==null?(party==null?null:party.Table):leader.Table,party,null,RestaurantTask.TakeOrder);}
  public static bool QueueCook(Sim chef,RestaurantParty party,RestaurantDiner diner)
  {
   if(chef==null||chef.LotCurrent==null||HandsBusy(chef)||diner==null||diner.Prepared||!RestaurantFlow.AssignedTo(party.Business,chef.SimDescription.SimDescriptionId,StaffJob.Chef))return false;
   foreach(RestaurantStove stove in chef.LotCurrent.GetObjects<RestaurantStove>())if((!stove.InUse||stove.IsActorUsingMe(chef))&&!stove.IsCookingSomething()&&stove.GetContainedObject(RestaurantStove.PassSlot)==null&&stove.GetContainedObject(Slot.ContainmentSlot_3)==null){if(!diner.CookingOutcomeChosen){diner.Burnt=RestaurantRules.IsCookBurnt(chef.SkillManager.GetSkillLevel(SkillNames.Cooking),diner.RequiredSkill,RandomUtil.GetInt(0,99));diner.CookingOutcomeChosen=true;}diner.Kitchen=stove;diner.ChefId=chef.SimDescription.SimDescriptionId;RestaurantChefDuty.Release(chef);return Queue(chef,stove,party,diner,RestaurantTask.Cook);}
   return false;
  }
  public static bool QueueReception(Sim actor,GameObject target,RestaurantParty party,RestaurantDiner diner,RestaurantTask task)
  {if(task==RestaurantTask.FollowHost){Sims3.Gameplay.CAS.SimDescription host=Sims3.Gameplay.CAS.SimDescription.Find(party.HostId);target=host==null?null:host.CreatedSim;}return Queue(actor,target,party,diner,task);}
  public static bool QueuePass(Sim chef,RestaurantParty party,RestaurantDiner diner)
  {
   if(diner==null||!diner.Prepared||diner.Plate==null||diner.Kitchen==null||chef==null||chef.SimDescription.SimDescriptionId!=diner.ChefId||!RestaurantFlow.AssignedTo(party.Business,diner.ChefId,StaffJob.Chef)||ReadyForService(diner)||diner.Plate.Parent is Sim&&diner.Plate.Parent!=chef)return false;
   RestaurantChefDuty.Release(chef);return Queue(chef,diner.Plate,party,diner,RestaurantTask.Pass);
  }
  public static bool ReadyForService(RestaurantDiner diner)
  {
   if(diner==null||diner.Plate==null||diner.Plate.HasBeenDestroyed)return false;
   if(diner.Kitchen!=null&&diner.Plate.Parent==diner.Kitchen&&(diner.Kitchen.GetContainedObject(RestaurantStove.PassSlot)==diner.Plate||diner.Kitchen.GetContainedObject(Slot.ContainmentSlot_3)==diner.Plate))return true;
   Sim carrier=diner.Plate.Parent as Sim;
   if(carrier!=null){RestaurantParty p=RestaurantFlow.Find(diner.Sim);return p!=null&&RestaurantFlow.AssignedTo(p.Business,carrier.SimDescription.SimDescriptionId,StaffJob.Waiter);}
   return diner.Table!=null&&diner.Plate.Parent==diner.Table&&diner.Table.GetContainedObject(diner.FoodSlot)==diner.Plate;
  }
  public static bool QueueServe(Sim waiter,RestaurantParty party,RestaurantDiner diner)
  {return waiter!=null&&RestaurantFlow.AssignedTo(party.Business,waiter.SimDescription.SimDescriptionId,StaffJob.Waiter)&&ReadyForService(diner)&&Queue(waiter,diner.Plate,party,diner,RestaurantTask.Serve);}
  public static bool QueueEat(RestaurantParty party,RestaurantDiner diner)
  {
   if(!RestaurantBatchRules.CanBeginEating(party,diner)||!IsSeated(diner)||RestaurantFlow.HasTask(party,diner,RestaurantTask.Seat)||RestaurantFlow.HasTask(party,diner,RestaurantTask.Eat)||RestaurantDiningSocials.IsParticipant(party,diner.Sim))return false;
   FinishWait(party,diner.Sim);return Queue(diner.Sim,diner.Plate,party,diner,RestaurantTask.Eat);
  }
  // collector is the customer paying the table bill, never a retail cashier.
  public static bool QueueBill(Sim collector,RestaurantParty party)
  {FinishWait(party,collector);return Queue(collector,party==null?null:party.Podium,party,null,RestaurantTask.Bill);}
  public static bool QueueWater(RestaurantParty p,RestaurantDiner d)
  {if(d==null||!d.WaterRequested||!RestaurantBatchRules.CanBeginEating(p,d)||!IsSeated(d)||RestaurantFlow.HasTask(p,d,RestaurantTask.DrinkWater)||RestaurantDiningSocials.IsParticipant(p,d.Sim))return false;FinishWait(p,d.Sim);return Queue(d.Sim,d.Chair,p,d,RestaurantTask.DrinkWater);}
  public static bool QueueDash(Sim actor,RestaurantParty p){return Queue(actor,p.Podium,p,null,RestaurantTask.LeaveWithoutPaying);}
  // 0.40.9: with no sink or dishwasher within reach the native clean-up walked the plate to another
  // table and started again. The plate now stays where it is and the waiter asks again later.
  internal const double WasherRetryMinutes=5;
  private static readonly Dictionary<RestaurantDiner,double> WasherRetry=new Dictionary<RestaurantDiner,double>();
  internal static void PostponeClean(RestaurantDiner diner){if(diner==null)return;if(WasherRetry.Count>64)WasherRetry.Clear();WasherRetry[diner]=Bootstrap.Now+WasherRetryMinutes;}
  private static bool CleanPostponed(RestaurantDiner diner)
  {double until;if(!WasherRetry.TryGetValue(diner,out until))return false;if(Bootstrap.Now<until&&until-Bootstrap.Now<=WasherRetryMinutes)return true;WasherRetry.Remove(diner);return false;}
  public static bool QueueClean(Sim worker,RestaurantParty party,RestaurantDiner diner)
  {return diner!=null&&!CleanPostponed(diner)&&worker!=null&&party!=null&&diner!=null&&(diner.Eaten||party.VisitorFlow&&(party.Stage==RestaurantStage.ClearingCourse||party.Stage==RestaurantStage.Paid||party.Stage==RestaurantStage.Leaving))&&RestaurantFlow.AssignedTo(party.Business,worker.SimDescription.SimDescriptionId,StaffJob.Waiter)&&Queue(worker,diner.Plate,party,diner,RestaurantTask.Clean);}
  public static bool QueueWait(RestaurantParty party,RestaurantDiner diner)
  {
   Sim sim=diner==null?null:diner.Sim;if(sim==null||!IsSeated(diner)||!RestaurantFlow.IsLive(party))return false;
   // 2017 Dining persists in state 5 until BillAmount=-1 or ExitDining 99.
   // Never compete with real seating/eating work or a dish ready to be eaten.
   if(party.Stage==RestaurantStage.Paid||party.Stage==RestaurantStage.Leaving||party.OriginalDiningState==RestaurantRules.CancelledState||diner.Removed)return false;
   if(RestaurantFlow.HasTask(party,diner,RestaurantTask.Seat)||RestaurantFlow.HasTask(party,diner,RestaurantTask.Eat)||RestaurantFlow.HasTask(party,diner,RestaurantTask.DrinkWater))return false;
   if(RestaurantBatchRules.CanBeginEating(party,diner)&&!RestaurantDiningSocials.IsParticipant(party,sim))return false;
   if(RestaurantDiningWait.PlayerOrder(sim,party))return false;
   foreach(InteractionInstance item in sim.InteractionQueue.InteractionList){RestaurantDiningWait wait=item as RestaurantDiningWait;if(wait!=null&&wait.Party==party&&wait.Diner==diner)return true;}
   InteractionPriority priority=new InteractionPriority(sim.IsSelectable?InteractionPriorityLevel.UserDirected:InteractionPriorityLevel.CriticalNPCBehavior);
   return sim.InteractionQueue.Add(new RestaurantDiningWait.Definition(party,diner).CreateInstance(diner.Chair,sim,priority,false,true));
  }
  // Restore the persistent wait after Eat/Water or a social, and while a
  // visitor's open account keeps Dining alive (state 5 waiting for payment).
  public static void MaintainWait(RestaurantParty party)
  {
   if(!RestaurantFlow.IsLive(party)||!RestaurantService.Handles(party)||party.DashStarted>=0||party.Receipt.Completed)return;
   if(party.Stage!=RestaurantStage.WaitingFood&&party.Stage!=RestaurantStage.ReadyToServe&&party.Stage!=RestaurantStage.Eating&&party.Stage!=RestaurantStage.WaitingBill)return;
   if(party.Stage==RestaurantStage.WaitingBill&&(!party.PlayerParty||!party.SeatingReserved))return;
   foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&Bootstrap.Now>=d.NextAction)QueueWait(party,d);
  }
  public static void FinishWait(RestaurantParty party,Sim sim)
  {
   if(sim==null||sim.InteractionQueue==null)return;
   foreach(InteractionInstance item in new List<InteractionInstance>(sim.InteractionQueue.InteractionList)){
    RestaurantDiningWait wait=item as RestaurantDiningWait;if(wait==null||wait.Party!=party)continue;
    wait.Released=true; // Finish through the idle loop, without adding CanceledByScript to the diner.
   }
  }
  private static bool Queue(Sim actor,GameObject target,RestaurantParty party,RestaurantDiner diner,RestaurantTask task)
  {
   if(actor==null||actor.HasBeenDestroyed||target==null||target.HasBeenDestroyed||!RestaurantFlow.IsLive(party))return false;
   RestaurantNativeAction.Definition definition=new RestaurantNativeAction.Definition(party,diner,task);
   InteractionPriority priority=new InteractionPriority(actor.IsSelectable?InteractionPriorityLevel.UserDirected:InteractionPriorityLevel.CriticalNPCBehavior);
   InteractionInstance action=definition.CreateInstance(target,actor,priority,false,true);
   RestaurantFlow.RegisterAction(party,diner,task,action);
   try{
    if(actor.InteractionQueue.Add(action))return true;
    #if GAME
    InteractionInstanceParameters refused=action.GetInteractionParameters();GreyedOutTooltipCallback tip=null;Bootstrap.Trace("RESTAURANT_ACTION_REFUSED; task="+task+"; sim="+actor.SimDescription.SimDescriptionId+"; test="+definition.Test(ref refused,ref tip));
    #endif
   }
   catch(ResetException){RestaurantFlow.Completed(party,diner,task,false,action);throw;}
   catch(Exception ex){Bootstrap.Error("Restaurant.Queue."+task,ex);}
   RestaurantFlow.Completed(party,diner,task,false,action);return false;
  }
 }

 public sealed class RestaurantNativeAction:Interaction<Sim,GameObject>,IPreventSocialization,IBePushedCanCancel,Sims3.Gameplay.Interfaces.IInteractionPreventsRoutingWithUmbrellaSometimes
 {
  // 0.36.29: restaurant work keeps the umbrella closed on its routes (native Umbrella.ShouldStartUsingUmbrella).
  public bool CanStartUsingUmbrella(){return false;}
  public bool SocializationAllowed(Sim a,Sim b){return Data!=null&&(Data.Task==RestaurantTask.BrowseMenu&&RestaurantCustomers.AllowsSales(Data.Party,a,b)||RestaurantDiningWait.Allows(Data.Party,a,b));}
  public string GreyedOutTooltipText(Sim a,Sim b){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está atendiendo un pedido del restaurante.");}
  [DoesntRequireTuning]
  public sealed class Definition:InteractionDefinition<Sim,GameObject,RestaurantNativeAction>
   // FollowHost targets the host Sim: native tests refuse it to zombies unless marked (0.40.10, as in Checkout).
   #if GAME
   ,IZombieAllowedDefinition
   #endif
  {
   public RestaurantParty Party;public RestaurantDiner Diner;public RestaurantTask Task;
   public Definition(){}
   public Definition(RestaurantParty party,RestaurantDiner diner,RestaurantTask task){Party=party;Diner=diner;Task=task;}
   protected override string GetInteractionName(Sim actor,GameObject target,InteractionObjectPair pair)
   {switch(Task){case RestaurantTask.ArrivePodium:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Presentarse en la recepción");case RestaurantTask.WaitHost:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Esperando a ser atendido");case RestaurantTask.BrowseMenu:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Revisar la carta del restaurante");case RestaurantTask.FollowHost:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Seguir al recepcionista");case RestaurantTask.ReturnToPodium:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Volver al podio");case RestaurantTask.Host:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Acompañar a la mesa");case RestaurantTask.Seat:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sentarse en la mesa reservada");case RestaurantTask.TakeOrder:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Tomar pedidos");case RestaurantTask.Cook:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Preparar pedido del restaurante");case RestaurantTask.Pass:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Dejar pedido para el camarero");case RestaurantTask.Serve:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Servir pedido en la mesa");case RestaurantTask.Eat:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comer pedido del restaurante");case RestaurantTask.Bill:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pagar cuenta del restaurante");default:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Limpiar la mesa");}}
   protected override bool Test(Sim actor,GameObject target,bool autonomous,ref GreyedOutTooltipCallback tooltip)
   {return actor!=null&&target!=null&&!target.HasBeenDestroyed&&RestaurantFlow.IsLive(Party);}
  }
  private int mGeneration;private bool mNotified;
  private Definition Data{get{return InteractionDefinition as Definition;}}
  public RestaurantParty Party{get{return Data==null?null:Data.Party;}}
  public override void Init(ref InteractionInstanceParameters p){base.Init(ref p);mGeneration=Bootstrap.Generation;if(Data!=null&&(Data.Task==RestaurantTask.Eat||Data.Task==RestaurantTask.DrinkWater))PosturePreconditions=RestaurantSeatedPosture.Create(false);}
  private bool Current
  {get{return Bootstrap.Ready&&mGeneration==Bootstrap.Generation&&Data!=null&&RestaurantFlow.IsLive(Data.Party)&&RestaurantFlow.OwnsAction(Data.Party,this)&&Actor!=null&&!Actor.HasBeenDestroyed&&!Actor.HasExitReason(ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.RouteFailed|ExitReason.InterruptionRequested);}}
  public BePushedCanCancelResult CanBePushedCancel(Sim pusher)
  {return EmployeeRouting.Permit(this,Actor,pusher,Current&&Data.Task==RestaurantTask.Host&&Data.Party.ReceptionFlow&&Data.Party.EscortArrived&&!Data.Party.EscortFailed,null);}
  private void Notify(bool success)
  {if(mNotified||Data==null)return;mNotified=true;RestaurantFlow.Completed(Data.Party,Data.Diner,Data.Task,success,this);}
  protected override bool Run()
  {
   bool success=false;if(Data!=null)RestaurantFlow.SetRunning(Data.Party,this,true);
   try{
    if(!Current)return false;
    RestaurantNative.FoldUmbrella(Actor);
    switch(Data.Task){
     case RestaurantTask.ArrivePodium:success=RestaurantReception.Arrive(Actor,Data.Party,Data.Diner);break;
     case RestaurantTask.WaitHost:success=WaitHost();break;
     case RestaurantTask.BrowseMenu:success=RestaurantReception.Browse(Actor,Data.Party,Data.Diner,delegate{return Current;});break;
     case RestaurantTask.FollowHost:success=RestaurantReception.Follow(Actor,Data.Party,Data.Diner,delegate{return Current;});break;
     case RestaurantTask.ReturnToPodium:success=Actor.RouteToSlotAndCheckInUse(Target,Slot.RoutingSlot_0);break;
     case RestaurantTask.Host:success=Data.Party.ReceptionFlow?RestaurantReception.Escort(Actor,Data.Party,delegate{return Current;}):Actor.RouteToObjectRadius(Target,1.5f);break;
     case RestaurantTask.Seat:success=Seat();break;
     case RestaurantTask.TakeOrder:success=TakeOrder();break;
     case RestaurantTask.Cook:success=Cook();break;
     case RestaurantTask.Pass:success=Pass();break;
     case RestaurantTask.Serve:success=Serve();break;
     case RestaurantTask.Eat:success=Eat();break;
     case RestaurantTask.Bill:success=RestaurantFlow.IsLive(Data.Party)&&(Data.Party.AllServed||RestaurantService.Handles(Data.Party)&&Data.Party.AllEaten)&&!Data.Party.Receipt.Completed;break;
     case RestaurantTask.DrinkWater:using(RestaurantScene water=new RestaurantScene(Actor,Data.Party,delegate{return Current;})){success=water.Seated(Data.Diner,true);}break;
     case RestaurantTask.LeaveWithoutPaying:
      // TS2 first frees the diner from the table. A selectable Sim remains
      // under player control; an NPC can flee to the physical lot entrance.
      if(Actor.IsSelectable){success=Current;break;}
      RequestWalkStyle(Sim.WalkStyle.Run);try{success=Actor.RouteToPointRadialRange(Actor.LotCurrent.EntryPoint(),.5f,1.5f)&&Current;}finally{UnrequestWalkStyle(Sim.WalkStyle.Run);}break;
     case RestaurantTask.Clean:success=Clean();break;
    }
    success=success&&Current;return success;
   }catch(ResetException){throw;}
   catch(Exception ex){Bootstrap.Error("Restaurant.Native."+(Data==null?"missing":Data.Task.ToString()),ex);return false;}
   finally{if(Data!=null){RestaurantFlow.SetRunning(Data.Party,this,false);bool reception=Data.Task==RestaurantTask.ArrivePodium||Data.Task==RestaurantTask.WaitHost;if(reception&&Data.Diner!=null&&Actor==Data.Diner.Sim&&Actor.HasExitReason(ExitReason.UserCanceled))RestaurantFlow.CancelReception(Data.Party,Actor);else if(Data.Diner!=null&&Data.Party.VisitorFlow&&Actor==Data.Diner.Sim&&Actor.HasExitReason(ExitReason.UserCanceled))RestaurantFlow.CancelVisitorDining(Data.Party,Actor);}Notify(success);}
  }
  // 0.40.5: an entry cancelled by the player while still queued never runs (no Run finally):
  // the queue marks it Cancelled/UserCanceled and only calls Cleanup.
  public override void Cleanup(){try{if(Data!=null&&Cancelled&&(CancelledReason&ExitReason.UserCanceled)!=0&&(Data.Task==RestaurantTask.WaitHost||Data.Task==RestaurantTask.ArrivePodium)&&Data.Diner!=null&&Actor==Data.Diner.Sim)RestaurantFlow.CancelReception(Data.Party,Actor);Notify(false);}finally{base.Cleanup();}}
  private bool RunNative(InteractionInstance native)
  {
   if(native==null)return false;RestaurantFlow.SetNativeChild(Data.Party,this,native);
   try{return native.RunInteraction();}finally{RestaurantFlow.SetNativeChild(Data.Party,this,null);}
  }
  private bool Seat()
  {
   if(Data.Diner==null||Actor!=Data.Diner.Sim||Target!=Data.Diner.Chair||Data.Diner.Chair.Parent!=Data.Diner.Table)return false;
   if(RestaurantNative.IsSeated(Data.Diner))return true;
   InteractionInstance native=Sit.Singleton.CreateInstance(Target,Actor,GetPriority(),false,true);
   return RunNative(native)&&RestaurantNative.IsSeated(Data.Diner);
  }
  // 0.40.5: the active Sim stands in the podium queue with a visible queue entry. It ends by
  // itself when the host takes the party (Reception); cancelling it (Run's finally) leaves the
  // queue and releases the whole party through RestaurantFlow.CancelReception.
  private bool WaitHost()
  {
   RestaurantParty p=Data.Party;if(p.Stage!=RestaurantStage.WaitingHost)return Current;
   StandardEntry(false);
   try{
    if(Target!=null&&!Target.HasBeenDestroyed)Actor.RouteTurnToFace(Target.Position);
    Actor.LoopIdle();
    while(Current&&p.Stage==RestaurantStage.WaitingHost)if(Actor.WaitForExitReason(1f,ExitReason.Default))break;
    return Current;
   }finally{StandardExit(false,false);}
  }
  public bool TakesOrderFor(RestaurantParty party){return Data!=null&&Data.Party==party&&Data.Task==RestaurantTask.TakeOrder;}
  private bool TakeOrder()
  {
   bool any=false;foreach(RestaurantDiner d in Data.Party.Diners)if(!d.Removed&&!d.SkipCurrentCourse&&!d.Ordered){if(!RestaurantNative.IsSeated(d))return false;any=true;}
   if(!any||Actor.IsHoldingAnything())return false;
   StandardEntry(false);BeginCommodityUpdates();bool done=false;
   try{
    if(Data.Party.VisitorFlow){
     if(Data.Party.Stage!=RestaurantStage.WaitingOrder||Data.Party.OrderTaking&&Data.Party.WaiterId!=Actor.SimDescription.SimDescriptionId)return false;
     Data.Party.WaiterId=Actor.SimDescription.SimDescriptionId;Data.Party.OrderTaking=true;
    }
    if(!Actor.RouteToObjectRadius(Target,1.5f))return false;
    if(Data.Party.VisitorFlow){
     RestaurantDiagnostics.Event(Data.Party,"VISITOR_WAITER_READY",null);Actor.LoopIdle();int cycles=0;TalkToTable(true);
     while(Current&&Data.Party.Stage==RestaurantStage.WaitingOrder&&Actor.LotCurrent==Target.LotCurrent&&RestaurantFlow.AssignedTo(Data.Party.Business,Actor.SimDescription.SimDescriptionId,StaffJob.Waiter)&&!Data.Party.OrderSubmitted){
      bool selected=true;foreach(RestaurantDiner d in Data.Party.Diners)if(!d.Removed&&!d.SkipCurrentCourse&&d.FoodGuid==0)selected=false;
      if(selected){Data.Party.OrderSubmitted=true;break;}
      if(cycles++>=10){RestaurantFlow.ExpireVisitorOrderWindow(Data.Party,Actor);return false;}
      TalkToTable(cycles%2==1);
      if(Actor.WaitForExitReason(1f,ExitReason.Default))break;
     }
     if(!Current||Data.Party.Stage!=RestaurantStage.WaitingOrder||Actor.LotCurrent!=Target.LotCurrent||!RestaurantFlow.AssignedTo(Data.Party.Business,Actor.SimDescription.SimDescriptionId,StaffJob.Waiter)||!Data.Party.OrderSubmitted)return false;
     foreach(RestaurantDiner d in Data.Party.Diners)if(!d.Removed&&!d.SkipCurrentCourse&&(!RestaurantNative.IsSeated(d)||d.FoodGuid==0))return false;
    }
    else{TalkToTable(true);if(!Current)return false;}
    Actor.UnregisterGroupTalk();
    using(RestaurantOrderScene scene=new RestaurantOrderScene(Actor,RandomUtil.RandomChance(50))){scene.Initialize();done=scene.Play()&&Current;}return done;
   }finally{Actor.UnregisterGroupTalk();if(Data.Party.VisitorFlow&&Data.Party.WaiterId==Actor.SimDescription.SimDescriptionId)Data.Party.OrderTaking=false;EndCommodityUpdates(done);StandardExit(false,false);}
  }
  // 0.40.4: 7FE2EAAA:1017/1018. At the table the TS2 server enters a conversation with the
  // diner, then per cycle runs Conversation - Do and a short idle until everyone has ordered
  // (at most 10 cycles); NPC tables get one cycle before the notepad. TS3's native group talk
  // pieces are used directly (a group talk only forms with Sims already in one, so a diner
  // still reading the menu was never joined): the speaker's topic balloon and GroupTalk overlay,
  // and on listening cycles the diner's balloon, the relationship update and the waiter's
  // response overlay. Only the waiter animates; the seated diner is never interrupted.
  private void TalkToTable(bool speak)
  {
   if(!Current||Actor.IsHoldingAnything())return;
   Sim listener=null;RestaurantDiner leader=RestaurantService.Handles(Data.Party)?RestaurantService.Leader(Data.Party):null;
   if(leader!=null&&!leader.Removed)listener=leader.Sim;
   if(listener==null)foreach(RestaurantDiner d in Data.Party.Diners)if(!d.Removed&&d.Sim!=null&&RestaurantNative.IsSeated(d)){listener=d.Sim;break;}
   if(listener==null||listener.HasBeenDestroyed)return;
   if(listener.LotCurrent!=Actor.LotCurrent||!Sims3.Gameplay.ActorSystems.Children.ChildUtils.SimCanTalk(Actor)||!Sims3.Gameplay.ActorSystems.Children.ChildUtils.SimCanTalk(listener))return;
   Sim talker=speak?Actor:listener,hearer=speak?listener:Actor;Sims3.Gameplay.ThoughtBalloons.ThoughtBalloonManager.BalloonData balloon=null;bool reacted=false;
   try{
    Actor.LookAtManager.SetInteractionLookAt(listener,Sim.LookAtPriorityForSocializingSim,LookAtJointFilter.TorsoBones|LookAtJointFilter.HeadBones);
    ActiveTopic topic;string icon=talker.GetGroupTalkSpeechBalloonIcon(hearer.SimDescription,out topic);
    if(!string.IsNullOrEmpty(icon))balloon=talker.CreateSpeechBalloon(icon,hearer,topic);
    ReactionTypes reaction=speak?ReactionTypes.GroupTalk:Relationship.UpdateRelationshipForGroupTalk(listener.SimDescription,Actor.SimDescription);
    reacted=Actor.OverlayComponent!=null&&Actor.OverlayComponent.PlayReaction(reaction,listener,true);
    if(!reacted)Actor.WaitForExitReason(RandomUtil.GetFloat(2f,4f),ExitReason.Default);
   }
   finally{if(balloon!=null&&!talker.HasBeenDestroyed)talker.ThoughtBalloonManager.KillBalloon(balloon);if(!Actor.HasBeenDestroyed)Actor.LookAtManager.ClearInteractionLookAt();}
   RestaurantDiagnostics.Event(Data.Party,"WAITER_TABLE_TALK speak="+speak+"; balloon="+(balloon!=null)+"; overlay="+reacted,null);
  }
  private bool Cook()
  {
   RestaurantDiner diner=Data.Diner;RestaurantStove stove=Target as RestaurantStove;Recipe recipe;
   if(diner==null||stove==null||diner.Prepared||diner.Plate!=null||String.IsNullOrEmpty(diner.RecipeKey)||!Recipe.NameToRecipeHash.TryGetValue(diner.RecipeKey,out recipe)||stove.IsCookingSomething()||stove.GetContainedObject(Slot.ContainmentSlot_3)!=null||Actor.IsHoldingAnything())return false;
   if(!Actor.RouteToSlotAndCheckInUse(stove,Slot.RoutingSlot_1))return false;
   Pot pot=null;ServingContainer plate=null;bool began=false,success=false,foodAssigned=false;
   StandardEntry(false);BeginCommodityUpdates();
   try{
    Actor.SkillManager.AddElement(SkillNames.Cooking);
    pot=GlobalFunctions.CreateObjectOutOfWorld("Pot",ProductVersion.BaseGame,"Sims3.Gameplay.Objects.ElanvrBusiness.RestaurantKitchenPot",null) as Pot;if(pot==null)return false;
    pot.AddToWorld();pot.CookingProcess=new CookingProcess(recipe,new List<Ingredient>(),stove,Actor.LotCurrent,Recipe.MealDestination.SurfaceOnly,Recipe.MealQuantity.Single,Recipe.MealRepetition.MakeOne,recipe.GenericName,new string[0],pot,Actor);
    // Commercial recipes bypass the domestic refrigerator/prep chain.
    // Completion still comes from the real Stove alarm and CookingProcess.
    pot.CookingProcess.CurrentStep=CookingStep.Done;pot.CookingProcess.RemainingCookingProcess=null;
    string material=RestaurantKitchenPot.Material(recipe,FoodCookState.Uncooked);
    FoodProp food=FoodProp.Create(material);if(food==null||!food.ParentToSlot(pot,Pot.kContainmentSlot))return false;
    if(!pot.ParentToSlot(stove,Slot.ContainmentSlot_3))return false;
    pot.SpoonHandle=GlobalFunctions.CreateProp("WoodenSpoon",Vector3.OutOfWorld,0,Vector3.UnitZ);
    AcquireStateMachine("Stove");UseAutoParameter(TraitNames.Clumsy);SetActor("x",Actor);SetActor("Pot",pot);SetActor("Stove",stove);
    mCurrentStateMachine.SetPropActor("spoon",pot.SpoonHandle);
    mCurrentStateMachine.SetParameter("Skill Level",Actor.SkillManager.GetSkillLevelParameterForJazzGraph(SkillNames.Cooking));
    SetParameter("interrupted",true);stove.SetBurnerVFX(mCurrentStateMachine);
    EnterState("x","Enter - Pot");EnterState("Pot","Enter - Pot");
    stove.SimStartedCooking(Actor,pot);began=true;AnimateSim("Pot - Loop");
    while(Current&&!pot.CookingProcess.IsDoneCooking){if(Actor.WaitForExitReason(.5f,ExitReason.Default))break;}
    if(!Current||!pot.CookingProcess.IsDoneCooking)return false;
    if(diner.Burnt)pot.CookingProcess.FoodState=FoodCookState.Burnt;
    pot.CookingProcess.CompletedMakingARecipe(Actor,stove);
    plate=pot.CookingProcess.CreateFinishedFood(pot,true);if(plate==null||!(plate is ServingContainerSingle)||!plate.IsEdible())return false;
    diner.Plate=plate;diner.Prepared=true;diner.Kitchen=stove;diner.ChefId=Actor.SimDescription.SimDescriptionId;foodAssigned=true;
    RestaurantDiagnostics.NativeStep(Data.Party,diner,Actor,"COOK_PREPARED");
    stove.StopCooking();SetParameter("burned",diner.Burnt);SetParameter("isNaturalCook",false);
    string plateActor=plate.ActorName=="BowlLarge"?"BowlLarge":"Plate";
    SetActor(plateActor,plate);AnimateSim("Pot - Transfer To "+plateActor);
    CarrySystem.EnterWhileHolding(Actor,plate);AnimateSim("Exit - Pot");
    if(!Current||Actor.GetObjectInRightHand()!=plate)return false;
    ReleaseKitchenDriver();pot.DestroySpoon();pot.UnParent();pot.Destroy();
    // Pass food stays physically on the same commercial stove; waiter must
    // collect this precise plate and cannot substitute ambient leftovers.
    stove.SimStoppedCooking(Actor);began=false;
    ISurface pass=stove as ISurface;
    if(pass==null)return false;
    bool placed=CarrySystem.PutDownInSlot(Actor,pass,RestaurantStove.PassSlot,true);
    bool exact=plate.Parent==stove&&stove.GetContainedObject(RestaurantStove.PassSlot)==plate;
    RestaurantDiagnostics.NativeStep(Data.Party,diner,Actor,"COOK_PASS_CHECK returned="+placed+"; exact="+exact+"; hand="+(Actor.GetObjectInRightHand()==plate));
    if(!exact||Actor.GetObjectInRightHand()==plate)return false;
    RestaurantDiagnostics.NativeStep(Data.Party,diner,Actor,"COOK_PASS_READY");success=true;return true;
   }finally{
    try{ReleaseKitchenDriver();}finally{
     try{if(began)stove.SimStoppedCooking(Actor);}finally{
      try{if(pot!=null&&!pot.HasBeenDestroyed){pot.DestroySpoon();if(pot.Parent!=null)pot.UnParent();pot.Destroy();}
       if(!foodAssigned&&plate!=null&&!plate.HasBeenDestroyed){if(Actor.GetObjectInRightHand()==plate)CarrySystem.ExitCarry(Actor);if(plate.Parent!=null)plate.UnParent();plate.Destroy();}
      }finally{try{EndCommodityUpdates(success);}finally{StandardExit(false,false);}}
     }
    }
   }
  }
  private void ReleaseKitchenDriver()
  {
   StateMachineClient driver=mCurrentStateMachine;mCurrentStateMachine=null;
   if(driver!=null){try{driver.Reset();}finally{driver.Dispose();}}
  }
  private bool Pass()
  {
   RestaurantDiner diner=Data.Diner;ServingContainerSingle plate=Target as ServingContainerSingle;RestaurantStove stove=diner==null?null:diner.Kitchen as RestaurantStove;
   if(diner==null||plate==null||diner.Plate!=plate||stove==null||plate.HasBeenDestroyed||Actor.SimDescription.SimDescriptionId!=diner.ChefId||!RestaurantFlow.AssignedTo(Data.Party.Business,diner.ChefId,StaffJob.Chef))return false;
   if(RestaurantNative.ReadyForService(diner))return true;
   if(stove.GetContainedObject(RestaurantStove.PassSlot)!=null)return false;
   if(plate.Parent is Sim&&plate.Parent!=Actor)return false;
   StandardEntry(false);bool done=false;
   try{
    if(Actor.GetObjectInRightHand()!=plate&&(Actor.IsHoldingAnything()||!CarrySystem.PickUp(Actor,plate)))return false;
    bool placed=CarrySystem.PutDownInSlot(Actor,(ISurface)stove,RestaurantStove.PassSlot,true);
    done=plate.Parent==stove&&stove.GetContainedObject(RestaurantStove.PassSlot)==plate&&Actor.GetObjectInRightHand()!=plate;
    RestaurantDiagnostics.NativeStep(Data.Party,diner,Actor,"PASS_CHECK returned="+placed+"; exact="+done+"; hand="+(Actor.GetObjectInRightHand()==plate));
    RestaurantDiagnostics.NativeStep(Data.Party,diner,Actor,done?"PASS_READY":"PASS_REFUSED");return done;
   }finally{StandardExit(false,false);}
  }
  private bool Serve()
  {
   RestaurantDiner diner=Data.Diner;ServingContainerSingle plate=Target as ServingContainerSingle;
   if(diner==null||plate==null||diner.Plate!=plate||!RestaurantFlow.AssignedTo(Data.Party.Business,Actor.SimDescription.SimDescriptionId,StaffJob.Waiter)||plate.HasBeenDestroyed||!plate.IsEdible()||!RestaurantNative.IsSeated(diner)||diner.Table==null)return false;
   ISurface table=diner.Table as ISurface;if(table==null)return false;
   if(plate.Parent==diner.Table&&diner.Table.GetContainedObject(diner.FoodSlot)==plate)return true;
   if(diner.Table.GetContainedObject(diner.FoodSlot)!=null)return false;
   StandardEntry(false);BeginCommodityUpdates();bool done=false;
   try{
    if(Actor.GetObjectInRightHand()!=plate){if(Actor.IsHoldingAnything()||!CarrySystem.PickUp(Actor,plate))return false;}
    if(!Current||Actor.GetObjectInRightHand()!=plate||!RestaurantNative.IsSeated(diner))return false;
    if(diner.DropRequested){
     if(!Actor.RouteToObjectRadius(diner.Chair,1.5f))return false;
     // Native TS3 plate placement preserves the carry driver's ownership.
     // The controller handles the original group-wide drop consequences.
     CarrySystem.PutDownOnFloor(Actor);done=Current&&Actor.GetObjectInRightHand()!=plate&&plate.Parent==null;return done;
    }
    done=CarrySystem.PutDownInSlot(Actor,table,diner.FoodSlot,true)&&plate.Parent==diner.Table&&diner.Table.GetContainedObject(diner.FoodSlot)==plate;
    RestaurantDiagnostics.NativeStep(Data.Party,diner,Actor,done?"SERVED_IN_RESERVED_SLOT":"SERVE_REFUSED");return done;
   }finally{EndCommodityUpdates(done);StandardExit(false,false);}
  }
  private bool Eat()
  {
   RestaurantDiner diner=Data.Diner;IEdible food=Target as IEdible;
   if(diner==null||food==null||Target!=diner.Plate)return false;
   bool seated=RestaurantNative.IsSeated(diner),parent=Target.Parent==diner.Table,slot=diner.Table!=null&&diner.Table.GetContainedObject(diner.FoodSlot)==Target;
   RestaurantDiagnostics.NativeStep(Data.Party,diner,Actor,"EAT_GATE seated="+seated+"; parent="+parent+"; slot="+slot+"; empty="+food.IsEmpty);
   // A cancelled final cleanup may leave a physically consumed original plate.
   // Only that exact served dish can acknowledge completion on the next attempt.
   // 0.40.9: also when somebody already moved it off the table; it was checked after the
   // slot, so an eaten plate standing elsewhere refused the meal forever.
   if(food.IsEmpty&&diner.Served)return Current;
   if(!seated||!parent||!slot)return false;
   InteractionInstance native=EatHeldFood.Singleton.CreateInstance(food,Actor,GetPriority(),false,true);
   if(native==null)return false;
   // This adapter is exclusively dining-in at the assigned chair. Native Run
   // still validates IsSimInFrontOfFood and performs its real bites/utensils.
   native.PosturePreconditions=RestaurantSeatedPosture.Create(false);
   RestaurantDiagnostics.NativeStep(Data.Party,diner,Actor,"EAT_NATIVE_BEGIN");
   List<InteractionInstance> before=new List<InteractionInstance>(Actor.InteractionQueue.InteractionList);
   InteractionDefinition cleanup=food.CleanUpInteraction;bool done;
   try{done=RunNative(native);}
   finally{int removed=RestaurantMealCleanup.Remove(this,native,before,cleanup);RestaurantDiagnostics.NativeStep(Data.Party,diner,Actor,"MEAL_CLEANUP_HANDOFF removed="+removed);}
   RestaurantDiagnostics.NativeStep(Data.Party,diner,Actor,"EAT_NATIVE_END returned="+done+"; empty="+food.IsEmpty+"; seated="+RestaurantNative.IsSeated(diner));
   return Current&&(done||food.IsEmpty);
  }
  private bool Clean()
  {
   RestaurantDiner diner=Data.Diner;ServingContainerSingle plate=Target as ServingContainerSingle;
   if(diner==null||plate==null||diner.Plate!=plate||!diner.Eaten&&!(Data.Party.VisitorFlow&&(Data.Party.Stage==RestaurantStage.ClearingCourse||Data.Party.Stage==RestaurantStage.Paid||Data.Party.Stage==RestaurantStage.Leaving))||!RestaurantFlow.AssignedTo(Data.Party.Business,Actor.SimDescription.SimDescriptionId,StaffJob.Waiter))return false;
   // 0.40.5: TS2 servers clear a plate while the diner is still seated. TS3's dish clean-up routes
   // to the plate through the chair (SurfaceSlotWithChairRouting -> RouteToForSitting), which the
   // seated diner blocks (route failure balloon), and then chains every other empty dish of the
   // room, seated tables included. With anyone seated at this table the waiter stands beside
   // the plate, lifts it without the chair route and takes it straight to the native washer.
   GameObject washer=Washer();
   if(washer==null){RestaurantNative.PostponeClean(diner);RestaurantDiagnostics.NativeStep(Data.Party,diner,Actor,"CLEAR_POSTPONED no reachable washer");return false;}
   if(plate.Parent==diner.Table&&SeatedAt(diner.Table)){
    {
     StandardEntry(false);bool done=false;
     try{
      if(Actor.IsHoldingAnything()||!Actor.RouteToPointRadialRange(plate.Position,.45f,1f)||!Current||plate.Parent!=diner.Table)return false;
      Actor.RouteTurnToFace(plate.Position);
      if(!CarrySystem.PickUpWithoutRouting(Actor,plate)||Actor.GetObjectInRightHand()!=plate)return false;
      InteractionInstance wash=washer is Dishwasher?Actor.InteractionQueue.PushAsContinuation(Dishwasher.UseDishwasher.Singleton,washer,true):Actor.InteractionQueue.PushAsContinuation(Sims3.Gameplay.Objects.Plumbing.Sink.WashDishes.Singleton,washer,true);
      RestaurantDiagnostics.NativeStep(Data.Party,diner,Actor,"CLEAR_SEATED_PLATE washer="+washer.GetType().Name+"; queued="+(wash!=null&&Actor.InteractionQueue.HasInteraction(wash)));
      done=Current;return done;
     }finally{StandardExit(false,false);}
    }
   }
   foreach(InteractionObjectPair pair in plate.Interactions)if(pair.InteractionDefinition.GetType().FullName.IndexOf("CleanUp",StringComparison.Ordinal)>=0){
    InteractionInstance native=pair.InteractionDefinition.CreateInstance(plate,Actor,GetPriority(),false,true);
    return RunNative(native)&&(plate.HasBeenDestroyed||plate.Parent!=diner.Table);
   }return false;
  }
  private static bool SeatedAt(GameObject table)
  {
   IEatingSurface surface=table as IEatingSurface;if(surface==null||surface.FoodSlotPairs==null)return false;
   foreach(SlotPair pair in surface.FoodSlotPairs){if(pair==null)continue;GameObject seatObject=table.GetContainedObject(pair.ChairSlot) as GameObject;
    if(seatObject==null)continue; // 0.40.8: a place without a chair; the native cast fails on null and the waiter could never clear the table.
    ISittable chair=SittingHelpers.CastToSittable(seatObject);
    if(chair!=null&&chair.PartComponent!=null&&chair.PartComponent.PartDataList!=null)foreach(PartData part in chair.PartComponent.PartDataList.Values){SitData seat=part as SitData;if(seat!=null&&seat.ContainedSim!=null)return true;}}
   return false;
  }
  // The native clean-up's own choice (GetBestObjectToWashDishes): a working dishwasher or sink, closest first.
  // 0.40.9: and reachable now (CheckInUseAndRoutable); one in use is only a second choice.
  private GameObject Washer(){return FindWasher(Actor);}
  internal static GameObject FindWasher(Sim actor)
  {
   if(actor==null||actor.LotCurrent==null)return null;
   List<GameObject> all=new List<GameObject>();
   foreach(Dishwasher d in actor.LotCurrent.GetObjects<Dishwasher>())if(d.InWorld&&!d.HasBeenDestroyed&&!d.Repairable.Broken&&!d.Charred)all.Add(d);
   foreach(Sims3.Gameplay.Objects.Plumbing.Sink s in actor.LotCurrent.GetObjects<Sims3.Gameplay.Objects.Plumbing.Sink>())if(s.InWorld&&!s.HasBeenDestroyed&&!s.Repairable.Broken&&!s.Charred)all.Add(s);
   Vector3 from=actor.Position;
   all.Sort(delegate(GameObject a,GameObject b){int c=WasherOrder(a,actor).CompareTo(WasherOrder(b,actor));return c!=0?c:(a.Position-from).LengthSqr().CompareTo((b.Position-from).LengthSqr());});
   foreach(GameObject candidate in all){Dishwasher d=candidate as Dishwasher;if(d!=null?d.CanRouteToDishwasher(actor):((Sims3.Gameplay.Objects.Plumbing.Sink)candidate).CanRouteToSink(actor))return candidate;}
   return null;
  }
  private static int WasherOrder(GameObject washer,Sim actor){return (washer.InUse&&!washer.IsActorUsingMe(actor)?2:0)+(washer is Dishwasher?0:1);}
 }

 public sealed class RestaurantDiningWait:Interaction<Sim,GameObject>,IPreventSocialization,Sims3.Gameplay.Interfaces.IInteractionPreventsRoutingWithUmbrellaSometimes
 {
  // 0.36.29: restaurant work keeps the umbrella closed on its routes (native Umbrella.ShouldStartUsingUmbrella).
  public bool CanStartUsingUmbrella(){return false;}
  [DoesntRequireTuning]
  public sealed class Definition:InteractionDefinition<Sim,GameObject,RestaurantDiningWait>
  {
   public RestaurantParty Party;public RestaurantDiner Diner;
   public Definition(){}public Definition(RestaurantParty p,RestaurantDiner d){Party=p;Diner=d;}
   protected override string GetInteractionName(Sim actor,GameObject target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Esperar en la mesa del restaurante");}
   protected override bool Test(Sim actor,GameObject target,bool autonomous,ref GreyedOutTooltipCallback tooltip){return RestaurantFlow.IsLive(Party)&&RestaurantNative.IsSeated(Diner);}
  }
  public bool Released;private int mGeneration;
  private Definition Data{get{return InteractionDefinition as Definition;}}
  public RestaurantParty Party{get{return Data==null?null:Data.Party;}}
  public RestaurantDiner Diner{get{return Data==null?null:Data.Diner;}}
  public override void Init(ref InteractionInstanceParameters p){base.Init(ref p);mGeneration=Bootstrap.Generation;PosturePreconditions=RestaurantSeatedPosture.Create(true);}
  public static bool Allows(RestaurantParty party,Sim a,Sim b)
  {
   if(party==null||a==null||b==null||!RestaurantFlow.IsLive(party))return false;
   ulong aid=a.SimDescription.SimDescriptionId,bid=b.SimDescription.SimDescriptionId;
   bool am=false,bm=false;foreach(RestaurantDiner d in party.Diners)if(!d.Removed){am|=d.SimId==aid;bm|=d.SimId==bid;}
   return (am&&bm)||(am&&(bid==party.WaiterId||bid==party.HostId))||(bm&&(aid==party.WaiterId||aid==party.HostId));
  }
  public bool SocializationAllowed(Sim a,Sim b){return Allows(Party,a,b);}
  public string GreyedOutTooltipText(Sim a,Sim b){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está esperando el servicio en su mesa.");}
  protected override bool Run()
  {
   if(!RestaurantNative.IsSeated(Diner)||!RestaurantFlow.IsLive(Party))return false;
   RestaurantNative.FoldUmbrella(Actor);
   BeginCommodityUpdates();bool done=false;
   if(RestaurantService.Handles(Party)&&RestaurantScene.ParityAvailable){
    try{done=SmallLoop();return done;}
    finally{if(!Released&&Party!=null&&Party.VisitorFlow&&Actor.HasExitReason(ExitReason.UserCanceled))RestaurantFlow.CancelVisitorDining(Party,Actor);Actor.UnregisterGroupTalk();EndCommodityUpdates(done);StandardExit(false,false);}
   }
   try{
    if(RestaurantService.Handles(Party)&&Diner.SeatedMenuReads==0&&!Diner.Ordered&&!Released){using(RestaurantScene menu=new RestaurantScene(Actor,Party,WaitSceneCurrent)){if(menu.Seated(Diner,false,SeatedCurrent)){Diner.SeatedMenuReads++;
#if GAME
 RestaurantMenu.ShowPreference(Party,Diner);
#endif
 }}}
    Actor.RegisterGroupTalk();Actor.LoopIdle();double nextWater=Bootstrap.Now+1;
    if(!RestaurantService.Handles(Party)){done=DoLoop(ExitReason.Default,WaitLoop,null,.5f);return done||Released;}
    while(SeatedCurrent()){
     WaitLoop(null,default(LoopData));if(!SeatedCurrent())break;
     if(Party.Stage==RestaurantStage.WaitingFood&&Bootstrap.Now>=nextWater&&!Actor.IsHoldingAnything()){
      Actor.UnregisterGroupTalk();using(RestaurantScene water=new RestaurantScene(Actor,Party,WaitSceneCurrent)){water.Seated(Diner,true,SeatedCurrent);}if(SeatedCurrent()){Actor.RegisterGroupTalk();Actor.LoopIdle();}nextWater=Bootstrap.Now+3;
     }
     if(Actor.WaitForExitReason(.5f,ExitReason.Default))break;
    }done=Released;return done;
   }
   finally{if(!Released&&Party!=null&&Party.VisitorFlow&&Actor.HasExitReason(ExitReason.UserCanceled))RestaurantFlow.CancelVisitorDining(Party,Actor);Actor.UnregisterGroupTalk();EndCommodityUpdates(done);StandardExit(false,false);}
  }
  // 7FDFFE55:206C Dining - Small Loop, repeated while Dining is active.
  // Each pass: subqueue check (D1 socials), then the original roll. The glass
  // is put away by its own finite clip before talking, reading or leaving.
  private bool SmallLoop()
  {
   RestaurantScene glass=null;
   try{
    while(SeatedCurrent()){
     if(RestaurantDiningSocials.HasPendingFor(Party,Actor)){if(!PutDown(ref glass))break;RestaurantDiningSocials.TryRunPending(Party,Diner,Actor,delegate{return SeatedCurrent();});if(!SeatedCurrent())break;continue;}
     int reads=Diner.SeatedMenuReads;RestaurantRules.SmallLoopAction action=RestaurantRules.SmallLoop(ref reads,RandomUtil.GetInt(0,99));Diner.SeatedMenuReads=reads;
     if(action==RestaurantRules.SmallLoopAction.Water){
      if(glass==null)glass=new RestaurantScene(Actor,Party,WaitSceneCurrent);
      if(!glass.Sip(Diner,RestaurantRules.GlassVariant(RandomUtil.CoinFlip(),RandomUtil.CoinFlip()))){glass.Dispose();glass=null;if(!SeatedCurrent())break;Actor.WaitForExitReason(.5f,ExitReason.Default);}
     }else{
      if(!PutDown(ref glass))break;
      if(action==RestaurantRules.SmallLoopAction.Menu){
       using(RestaurantScene menu=new RestaurantScene(Actor,Party,WaitSceneCurrent)){
        RestaurantDiner diner=Diner;RestaurantParty party=Party;
        menu.ReadMenu(Diner,RestaurantRules.MenuReadLoops(RandomUtil.GetInt(0,32767)),delegate{
#if GAME
         RestaurantMenu.ShowPreference(party,diner);
#endif
        });
       }
      }else{
       // Conversation - Do: native TS3 group talk among the table, then Idle.
       Actor.RegisterGroupTalk();Actor.LoopIdle();if(Actor.ShouldDoGroupTalk())Actor.DoGroupTalk(null,null,false);
       Actor.WaitForExitReason(.5f,ExitReason.Default);Actor.UnregisterGroupTalk();
      }
     }
     if(Actor.HasExitReason(ExitReason.Default))break;
     // C1: exactly one AUTO wait cycle per completed small loop.
     if(!RestaurantFlow.AutomaticWaitCycle(Party,Diner))break;
    }
    PutDown(ref glass);return Released||!SeatedCurrent();
   }finally{if(glass!=null)glass.Dispose();}
  }
  private bool PutDown(ref RestaurantScene glass)
  {
   if(glass==null)return true;bool ok;try{ok=glass.PutGlassDown();}finally{glass.Dispose();glass=null;}return ok||!WaitSceneCurrent();
  }
  private bool WaitSceneCurrent(){return Bootstrap.Ready&&mGeneration==Bootstrap.Generation&&RestaurantFlow.IsLive(Party)&&!Diner.Removed&&RestaurantNative.IsSeated(Diner)&&!Actor.HasExitReason(ExitReason.Default);}
  // 0.36.28: a paired restaurant scene (DropTray receiver, tip) queued behind
  // this wait must run next. FinishWait only releases waits present at dispatch;
  // MaintainWait can queue a fresh wait while the waiter is still at the stove,
  // and that wait then held the partner in queue[1] until DropTray timed out.
  // TS2 206C yields through Subqueue - Check (2032); its drop needs no diner action.
  internal static bool PeerQueued(Sim actor,RestaurantParty party)
  {if(actor==null||actor.InteractionQueue==null||party==null)return false;foreach(InteractionInstance item in actor.InteractionQueue.InteractionList){RestaurantPeerAction peer=item as RestaurantPeerAction;if(peer!=null&&peer.Party==party)return true;}return false;}
  // 0.40.9: with nothing left to serve (WaitingBill: the meal is over or the order window expired) the
  // seat is only held for company, so an order the player queued for this Sim goes first. The
  // account stays open: this is not "leave the table" (CancelVisitorDining).
  internal static bool PlayerOrder(Sim actor,RestaurantParty party)
  {
   if(actor==null||party==null||party.Stage!=RestaurantStage.WaitingBill||!actor.IsSelectable||actor.InteractionQueue==null)return false;
   foreach(InteractionInstance item in actor.InteractionQueue.InteractionList)if(item!=null&&!(item is RestaurantDiningWait)&&!(item is RestaurantPeerAction)&&!item.Autonomous&&!item.Cancelled&&item.GetPriority().Level>=InteractionPriorityLevel.UserDirected)return true;
   return false;
  }
  private bool SeatedCurrent(){return !Released&&!PlayerOrder(Actor,Party)&&!PeerQueued(Actor,Party)&&WaitSceneCurrent()&&!Party.Receipt.Completed&&Party.DashStarted<0&&Party.OriginalDiningState!=RestaurantRules.CancelledState&&Party.Stage!=RestaurantStage.Paid&&Party.Stage!=RestaurantStage.Leaving&&!(RestaurantBatchRules.CanBeginEating(Party,Diner)&&!RestaurantDiningSocials.IsParticipant(Party,Actor));}
  private void WaitLoop(StateMachineClient smc,LoopData data)
  {
   if(Released||PeerQueued(Actor,Party)||mGeneration!=Bootstrap.Generation||!RestaurantFlow.IsLive(Party)||!RestaurantNative.IsSeated(Diner)||Diner.Removed||(Diner.Served&&(Party.ServiceVersion==0||Party.BatchDelivered))||Party.Stage==RestaurantStage.WaitingBill||Party.Stage==RestaurantStage.Paid||Party.Stage==RestaurantStage.Leaving){Actor.AddExitReason(ExitReason.StageComplete);return;}
   if(Actor.ShouldDoGroupTalk())Actor.DoGroupTalk(null,null,false);
  }
 }

 // Original TS2 low/upscale waiter take-order ANIMs, in their own private
 // unilateral graph. Props are attached before binding, exactly as checkout.
 internal sealed class RestaurantOrderScene:IDisposable
 {
  private StateMachineClient mDriver;private Sim mWorker;private int mGeneration;
  private bool mUpscale,mInitialized;
  private BusinessAnimationProp mClipboard,mPen;
  public RestaurantOrderScene(Sim worker,bool upscale)
  {
   mWorker=worker;mGeneration=Bootstrap.Generation;mUpscale=upscale;
  }
  public void Initialize()
  {
   if(mInitialized||!Current)throw new InvalidOperationException("El pedido ya no está activo o ya se inicializó.");mInitialized=true;
   Sim worker=mWorker;
   try{
    mClipboard=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBPropRestaurantNotepad",ProductVersion.BaseGame) as BusinessAnimationProp;
    mPen=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBPropRestaurantPen",ProductVersion.BaseGame) as BusinessAnimationProp;
    if(mClipboard==null||mPen==null||worker.GetObjectInLeftHand()!=null||worker.GetObjectInRightHand()!=null)throw new InvalidOperationException("No se pudieron crear los accesorios o liberar las manos del camarero.");
    mClipboard.SetHiddenFlags(HiddenFlags.Everything);mPen.SetHiddenFlags(HiddenFlags.Everything);mClipboard.AddToWorld();mPen.AddToWorld();
    if(!mClipboard.ParentToSlot(worker,Sim.ContainmentSlots.LeftHand)||!mPen.ParentToSlot(worker,Sim.ContainmentSlots.RightHand))throw new InvalidOperationException("No se pudieron anclar los accesorios del camarero.");
    string graph="ElanvrOFBRestaurantOrder"+(mUpscale?"High":"Low");if(!World.ResourceExists(new ResourceKey(ResourceUtils.HashString64(graph),0x02D5DF13,0)))throw new InvalidOperationException("No existe el JAZZ de tomar pedidos.");
    mDriver=StateMachineClient.Acquire(worker,graph);
    if(mDriver==null)throw new InvalidOperationException("Falta la animación de tomar pedidos del restaurante.");
    mDriver.SetActor("x",worker);mDriver.SetActor("clipboard",mClipboard);mDriver.SetActor("pen",mPen);
    mDriver.AddPersistentSynchronousScriptEventHandler(101,ShowPen);mDriver.AddPersistentSynchronousScriptEventHandler(102,HidePen);
    mDriver.AddPersistentSynchronousScriptEventHandler(111,ShowPad);mDriver.AddPersistentSynchronousScriptEventHandler(112,HidePad);
    mDriver.EnterState("x","Enter");
   }catch{Dispose();throw;}
  }
  private bool Current{get{return Bootstrap.Ready&&mGeneration==Bootstrap.Generation&&mWorker!=null&&!mWorker.HasBeenDestroyed&&!mWorker.HasExitReason(ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.RouteFailed|ExitReason.InterruptionRequested);}}
  private void ShowPen(StateMachineClient sm,IEvent evt){if(Current&&!mPen.HasBeenDestroyed)mPen.SetHiddenFlags(HiddenFlags.Nothing);}
  private void HidePen(StateMachineClient sm,IEvent evt){if(mPen!=null&&!mPen.HasBeenDestroyed)mPen.SetHiddenFlags(HiddenFlags.Everything);}
  private void ShowPad(StateMachineClient sm,IEvent evt){if(Current&&!mClipboard.HasBeenDestroyed)mClipboard.SetHiddenFlags(HiddenFlags.Nothing);}
  private void HidePad(StateMachineClient sm,IEvent evt){if(mClipboard!=null&&!mClipboard.HasBeenDestroyed)mClipboard.SetHiddenFlags(HiddenFlags.Everything);}
  public bool Play(){if(!Current)return false;mDriver.RequestState(true,"x","Start");if(!Current)return false;return RestaurantAnimationBridge.Exit(mWorker,mDriver,mGeneration)&&Current;}
  public void Dispose()
  {
   StateMachineClient driver=mDriver;mDriver=null;
   try{if(driver!=null){try{driver.Reset();}finally{driver.Dispose();}}}
   finally{foreach(BusinessAnimationProp prop in new BusinessAnimationProp[]{mPen,mClipboard})if(prop!=null&&!prop.HasBeenDestroyed){if(prop.Parent!=null)prop.UnParent();prop.Destroy();}}
  }
 }
}

namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 // Some native TS3 recipes have no pot preparation model. The commercial
 // kitchen still cooks their real single plate; only its generic prep prop
 // falls back to the native macaroni pot instead of dereferencing missing art.
 [Persistable]
 public sealed class RestaurantKitchenPot:Pot,IPartOfCookingProcess
 {
  public static string Material(Recipe recipe,FoodCookState state)
  {
   string material=null;
   if(recipe!=null&&recipe.ModelsAndMaterials!=null&&recipe.ModelsAndMaterials.PotMaterials!=null&&recipe.ModelsAndMaterials.PotMaterials.Count>(int)state)material=recipe.ModelsAndMaterials.PotMaterials[(int)state];
   if(String.IsNullOrEmpty(material)){
    Recipe fallback;if(Recipe.NameToRecipeHash.TryGetValue("MacAndCheese",out fallback)&&fallback.ModelsAndMaterials!=null&&fallback.ModelsAndMaterials.PotMaterials!=null&&fallback.ModelsAndMaterials.PotMaterials.Count>(int)state)material=fallback.ModelsAndMaterials.PotMaterials[(int)state];
   }
   if(String.IsNullOrEmpty(material))throw new InvalidOperationException("No existe modelo nativo para la preparación de cocina.");return material;
  }
  void IPartOfCookingProcess.FoodCookStateChanged(FoodCookState state)
  {
   FoodProp food=GetContainedObject(kContainmentSlot) as FoodProp;if(food!=null)food.InitToModelAndMaterial(Material(CookingProcess.Recipe,state));
   if(state==FoodCookState.Burnt){StopVFX();StartVFX(kSmokeEffect);}
  }
 }
}
