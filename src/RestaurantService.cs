using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.TuningValues;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;
using Sims3.UI.CAS;
namespace Elanvr.OpenForBusiness
{
 public static class RestaurantService
 {
  public static readonly Slot ChefRoute=Slots.Hash("ElanvrOFBRestaurantChefRoute"),TrayRoute=Slots.Hash("ElanvrOFBRestaurantTrayRoute"),TrayPass=Slots.Hash("ElanvrOFBRestaurantTrayPass");
  public static bool Handles(RestaurantParty p){return p!=null&&p.ServiceVersion>0;}
  // TS2 dish 7F3C9675:2003 Eat - TEST and 2005 Clean Up - TEST fail on 2066
  // 'Dish - In Use?': a dish kept for a diner is used only by that diner and the
  // restaurant staff. Another Sim on the lot (for example a guest who gave up at
  // the podium) cannot pick it up, eat it or clear it.
  static RestaurantService(){BusinessUseRules.ForeignDish=ForeignDish;}
  public static bool ForeignDish(Sim actor,Sims3.Gameplay.Interfaces.IGameObject target)
  {
   if(target==null||!(target is IEdible))return false;
   foreach(BusinessSession session in Market.Sessions)if(session!=null&&session.DiningParties!=null)foreach(RestaurantParty party in session.DiningParties){
    if(party==null||party.ReservationReleased)continue;
    foreach(RestaurantDiner d in party.Diners)if(d.Plate!=null&&object.ReferenceEquals(d.Plate,target)){
     if(actor==null||actor.SimDescription==null)return true;ulong id=actor.SimDescription.SimDescriptionId;
     if(!d.Removed&&d.SimId==id)return false;
     return !RestaurantFlow.AssignedTo(party.Business,id,StaffJob.Waiter)&&!RestaurantFlow.AssignedTo(party.Business,id,StaffJob.Chef);
    }
   }
   return false;
  }
  private static void GuardDishes(RestaurantParty p)
  {BusinessUseRules.ForeignDish=ForeignDish;foreach(RestaurantDiner d in p.Diners)if(d.Plate!=null&&!d.Plate.HasBeenDestroyed)BusinessUseRules.Bind(d.Plate);}
  public static RestaurantDiner Leader(RestaurantParty p){foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&!d.SkipCurrentCourse)return d;return null;}
  private static bool UsesKitchen(BusinessSession s,RestaurantParty p,RestaurantStove stove)
  {foreach(RestaurantParty other in s.DiningParties)if(other!=p&&!other.ReservationReleased&&other.Kitchen==stove&&!other.BatchDelivered)return true;return false;}
  public static bool Tick(BusinessSession session,RestaurantParty p)
  {
   if(p!=null)GuardDishes(p);
   if(!Handles(p)||(p.Stage!=RestaurantStage.WaitingFood&&p.Stage!=RestaurantStage.ReadyToServe&&p.Stage!=RestaurantStage.Eating))return false;
   foreach(RestaurantDiner d in p.Diners)if(!p.VisitorFlow&&!d.Removed&&!d.Eaten&&!RestaurantNative.IsSeated(d)&&!RestaurantFlow.HasTask(p,d,RestaurantTask.Eat)&&!RestaurantFlow.HasTask(p,d,RestaurantTask.Seat)&&Bootstrap.Now>=d.NextAction)RestaurantNative.QueueSeat(p,d);
   if(p.BatchDelivered){
    foreach(RestaurantDiner d in p.Diners)if(RestaurantBatchRules.CanBeginEating(p,d)&&RestaurantNative.IsSeated(d)&&!RestaurantFlow.HasTask(p,d,RestaurantTask.Eat)&&!RestaurantFlow.HasTask(p,d,RestaurantTask.DrinkWater)&&Bootstrap.Now>=d.NextAction){if(d.WaterRequested)RestaurantNative.QueueWater(p,d);else RestaurantNative.QueueEat(p,d);}
    if(p.AllEaten){SetStage(p,RestaurantStage.WaitingBill,RestaurantRules.FinalState);if(!p.PlayerParty)RestaurantAccounting.Automatic(p);if(p.Receipt.Completed)SetStage(p,RestaurantStage.Paid,RestaurantRules.FinalState);}
    return true;
   }
   bool seated=true;foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&!RestaurantNative.IsSeated(d))seated=false;
   if(!seated||Bootstrap.Now<p.NextAction)return true;
   bool food=false;foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&!d.SkipCurrentCourse){if(d.WaterRequested&&d.Ordered)d.Served=true;else food=true;}
   if(!food&&p.AllOrdered){p.BatchDelivered=true;SetStage(p,RestaurantStage.Eating,RestaurantRules.EatingState);return true;}
   if(RestaurantFlow.HasTask(p,null,RestaurantTask.PrepareBatch)||RestaurantFlow.HasTask(p,null,RestaurantTask.ServeBatch)||RestaurantPeers.HasPending(p))return true;
   if(!p.BatchReady){
    Sim chef=RestaurantFlow.Worker(session,StaffJob.Chef);if(chef==null||RestaurantNative.HandsBusy(chef)||!RestaurantBatchRules.CanStart(p.Diners))return true;
    RestaurantStove kitchen=p.Kitchen as RestaurantStove;if(kitchen==null||kitchen.HasBeenDestroyed||UsesKitchen(session,p,kitchen))kitchen=null;
    if(kitchen==null)foreach(RestaurantStove stove in session.Lot.GetObjects<RestaurantStove>())if(!stove.HasBeenDestroyed&&(!stove.InUse||stove.IsActorUsingMe(chef))&&!stove.IsCookingSomething()&&stove.GetContainedObject(TrayPass)==null&&!UsesKitchen(session,p,stove)){kitchen=stove;break;}
    if(kitchen==null)return true;p.Kitchen=kitchen;p.ChefId=chef.SimDescription.SimDescriptionId;p.ChefSkill=RestaurantBatchRules.GroupChefSkill(chef.SkillManager.GetSkillLevel(SkillNames.Cooking));if(p.CookVariant==0)p.CookVariant=RandomUtil.GetInt(1,3);
    RestaurantChefDuty.Release(chef);Queue(chef,kitchen,p,RestaurantTask.PrepareBatch);return true;
   }
   RestaurantTray tray=p.Tray as RestaurantTray;
   if(tray==null||tray.HasBeenDestroyed){p.BatchReady=false;RestaurantDiagnostics.Event(p,"BATCH_TRAY_MISSING: retain dish references",null);return true;}
   Sim waiter=RestaurantFlow.Worker(session,StaffJob.Waiter);if(waiter==null||RestaurantNative.HandsBusy(waiter))return true;
   p.WaiterId=waiter.SimDescription.SimDescriptionId;
   if(!p.ServeUpscaleChosen){p.ServeUpscale=RandomUtil.RandomChance(50);p.ServeUpscaleChosen=true;}
   if(!p.TrayOutcomeChosen){
    p.TrayOutcomeChosen=true;RestaurantDiner leader=Leader(p);
    p.TrayWillDrop=RestaurantRules.DropsTray(waiter.SkillManager.GetSkillLevel(SkillNames.Athletic),RestaurantAccounting.Relationship(waiter,leader==null?null:leader.Sim),RandomUtil.GetInt(0,99),true);
   }
   if(p.TrayWillDrop){RestaurantDiner victim=Leader(p);if(victim!=null)RestaurantPeers.Drop(p,victim,waiter);}else Queue(waiter,tray,p,RestaurantTask.ServeBatch);return true;
  }
  public static bool Queue(Sim actor,GameObject target,RestaurantParty p,RestaurantTask task)
  {
   if(actor==null||target==null||!RestaurantFlow.IsLive(p)||RestaurantFlow.HasTask(p,null,task))return false;
   InteractionPriority priority=new InteractionPriority(actor.IsSelectable?InteractionPriorityLevel.UserDirected:InteractionPriorityLevel.CriticalNPCBehavior);
   InteractionInstance action=new RestaurantBatchAction.Definition(p,task).CreateInstance(target,actor,priority,false,true);
   RestaurantFlow.RegisterAction(p,null,task,action);
   try{if(actor.InteractionQueue.Add(action))return true;}catch{RestaurantFlow.Completed(p,null,task,false,action);throw;}
   RestaurantFlow.Completed(p,null,task,false,action);return false;
  }
  public static bool Complete(RestaurantParty p,RestaurantTask task,bool success)
  {
   if(task==RestaurantTask.DropTray){if(p.DropEffectApplied){p.ServiceFailures=p.DropFailures=0;p.TrayDropped=true;foreach(RestaurantDiner d in p.Diners)if(!d.Removed){d.Eaten=true;RestaurantNative.FinishWait(p,d.Sim);}RestaurantServerPractice.Award(p);DiscardTray(p);SetStage(p,RestaurantStage.WaitingBill,RestaurantRules.FinalState);}else if(!success){p.DropFailures++;if(p.DropFailures>=2){p.TrayWillDrop=false;RestaurantDiagnostics.Event(p,"DROP_ROUTE_FALLBACK: retain food and attempt normal service",null);}FailedService(p);}return true;}
   if(task==RestaurantTask.TipServer||task==RestaurantTask.CatchDiner||task==RestaurantTask.LeaveWithoutPaying)return true;
   if(task==RestaurantTask.DrinkWater)return false;
   if(task!=RestaurantTask.PrepareBatch&&task!=RestaurantTask.ServeBatch)return false;
   if(task==RestaurantTask.PrepareBatch){
    p.BatchReady=success&&p.Tray!=null&&!p.Tray.HasBeenDestroyed&&p.Kitchen!=null&&p.Tray.Parent==p.Kitchen;
    if(p.BatchReady){SetStage(p,RestaurantStage.ReadyToServe,RestaurantRules.WaitingFoodState);RestaurantDiagnostics.Event(p,"BATCH_READY chefSkill="+p.ChefSkill+"; variant="+p.CookVariant,null);}
   }else{
    p.BatchServing=false;
    if(CoursePlaced(p)){
     p.BatchDelivered=true;SetStage(p,RestaurantStage.Eating,RestaurantRules.EatingState);RestaurantServerPractice.Award(p);DiscardTray(p);RestaurantDiagnostics.Event(p,success?"COURSE_DELIVERED":"COURSE_PLACED_BEFORE_INTERRUPTION",null);
     p.ServiceFailures=p.DropFailures=0;
    }
   }
   if(!success){if(task==RestaurantTask.ServeBatch&&!p.BatchDelivered)FailedService(p);else{p.ActionFailures++;p.NextAction=Bootstrap.Now+2;}}
   return true;
  }
  private static void FailedService(RestaurantParty p)
  {
   p.ActionFailures++;p.ServiceFailures++;p.NextAction=Bootstrap.Now+Math.Min(10,2*p.ServiceFailures);
   if(p.ServiceFailures>=4){p.RecoveryInvalid=true;RestaurantDiagnostics.Fault(p,"Service","RepeatedNativeRefusal; free worker and settle only served food");}
  }
  public static bool RouteToDiner(Sim server,RestaurantDiner diner)
  {
   Sim customer=diner==null?null:diner.Sim;if(server==null||customer==null||diner.Chair==null||!RestaurantNative.IsSeated(diner))return false;
   // A seated Sim faces INTO the table. The old forward + .9m target was
   // inside its footprint. Use either side of the chair, outside the table.
   Vector3 forward=customer.ForwardVector;forward.y=0;if(forward.Length()<.01f)return false;forward.Normalize();Vector3 right=Vector3.CrossProduct(Vector3.UnitY,forward);
   Vector3 first=customer.Position+right*.9f,second=customer.Position-right*.9f;
   if((second-server.Position).LengthSqr()<(first-server.Position).LengthSqr()){Vector3 swap=first;first=second;second=swap;}
   foreach(Vector3 point in new[]{first,second}){
    Route route=server.CreateRoute();route.PlanToPointRadialRange(point,.05f,.3f);
    if(!route.PlanResult.Succeeded()||!server.DoRoute(route))continue;
    Vector3 facing=customer.Position-server.Position;facing.y=0;if(facing.Length()>.01f){facing.Normalize();server.SetForward(facing);}return true;
   }
   RestaurantDiagnostics.Fault(RestaurantFlow.Find(customer),"ServiceRoute","BothChairSidesBlocked; chair="+diner.Chair.ObjectId);return false;
  }
  public static bool CoursePlaced(RestaurantParty p)
  {
   if(!RestaurantBatchRules.CourseServed(p.Diners))return false;
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&!d.SkipCurrentCourse&&!d.WaterRequested&&(d.Plate==null||d.Plate.HasBeenDestroyed||d.Table==null||d.Table.HasBeenDestroyed||d.Plate.Parent!=d.Table||d.Table.GetContainedObject(d.FoodSlot)!=d.Plate))return false;
   return true;
  }
  public static void SetStage(RestaurantParty p,RestaurantStage stage,int original)
  {if(p.Stage==stage)return;p.Stage=stage;p.OriginalDiningState=original;p.StageStarted=Bootstrap.Now;p.NextAction=Bootstrap.Now;RestaurantDiagnostics.Event(p,"STAGE "+stage,null);}
  public static RestaurantTray CreateTray(RestaurantParty p)
  {
   RestaurantTray tray=p.Tray as RestaurantTray;if(tray==null||tray.HasBeenDestroyed){tray=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBPropRestaurantTray",ProductVersion.BaseGame)as RestaurantTray;if(tray==null)throw new InvalidOperationException("No se pudo crear la bandeja original.");p.Tray=tray;Household.GetPersistGroup().AttachObject(tray);}
   if(tray.Dome==null||tray.Dome.HasBeenDestroyed){tray.Dome=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBPropRestaurantDome",ProductVersion.BaseGame)as GameObject;if(tray.Dome==null)throw new InvalidOperationException("No se pudo crear la campana de la bandeja.");}
   // A previous failed attach may have left a valid, unparented dome in the
   // persisted order. Revalidate the actual relationship on every retry.
   if(tray.Dome.Parent!=tray){if(tray.Dome.Parent!=null)tray.Dome.UnParent();TransformParentingReturnCode code=TransformParentingReturnCode.Unknown;if(!tray.Dome.ParentToSlot(tray,RestaurantTray.DomeSlot,ref code)){RestaurantDiagnostics.Fault(p,"CreateTray.Dome",code.ToString());throw new InvalidOperationException("No se pudo colocar la campana de la bandeja: "+code);}}
   if(tray.GetContainedObject(RestaurantTray.DomeSlot)!=tray.Dome)throw new InvalidOperationException("La bandeja no conserva su campana en la ranura reservada.");
   tray.Dome.SetHiddenFlags(HiddenFlags.Everything);tray.Dome.AddToWorld();
   return tray;
  }
  public static void ReturnToKitchen(RestaurantParty p)
  {
   RestaurantTray tray=p.Tray as RestaurantTray;if(tray==null||tray.HasBeenDestroyed)return;
   RestaurantTrayCarry.Release(tray.Parent as Sim,tray);bool attached=p.Kitchen!=null&&!p.Kitchen.HasBeenDestroyed&&tray.Parent==p.Kitchen&&p.Kitchen.GetContainedObject(TrayPass)==tray;
   if(!attached){if(tray.Parent!=null)tray.UnParent();TransformParentingReturnCode code=TransformParentingReturnCode.Unknown;
    if(p.Kitchen==null||p.Kitchen.HasBeenDestroyed){RestaurantDiagnostics.Fault(p,"TrayPass","KitchenUnavailable");}
    else if(p.Kitchen.GetContainedObject(TrayPass)!=null){RestaurantDiagnostics.Fault(p,"TrayPass","SlotOccupied");}
    else{attached=tray.ParentToSlot(p.Kitchen,TrayPass,ref code);if(!attached)RestaurantDiagnostics.Fault(p,"TrayPass",code.ToString());}
    if(!attached){tray.SetHiddenFlags(HiddenFlags.Everything);tray.RemoveFromWorld();Household.GetPersistGroup().AttachObject(tray);p.BatchReady=false;return;}
   }
   tray.AddToWorld();tray.SetHiddenFlags(p.BatchReady?HiddenFlags.Nothing:HiddenFlags.Everything);
   if(tray.Dome!=null&&!tray.Dome.HasBeenDestroyed)tray.Dome.SetHiddenFlags(p.BatchReady?HiddenFlags.Nothing:HiddenFlags.Everything);
  }
  public static void DiscardTray(RestaurantParty p)
  {RestaurantTray tray=p.Tray as RestaurantTray;p.Tray=null;p.TrayReturned=true;if(tray==null||tray.HasBeenDestroyed)return;RestaurantTrayCarry.Release(tray.Parent as Sim,tray);if(tray.Parent!=null)tray.UnParent();tray.Destroy();}
  public static void Recover(RestaurantParty p)
  {
   if(!Handles(p))return;p.BatchServing=false;foreach(RestaurantDiner d in p.Diners){if(d.TipReceipt==null)d.TipReceipt=new Receipt();d.TipReceipt.InFlight=false;}
   if(p.SceneHelpers!=null){foreach(GameObject helper in p.SceneHelpers)if(helper!=null&&!helper.HasBeenDestroyed&&helper!=p.Tray){bool dish=false;foreach(RestaurantDiner d in p.Diners)if(helper==d.Plate||helper==d.Table||helper==d.Chair)dish=true;if(!dish){if(helper.Parent!=null)helper.UnParent();helper.Destroy();}}p.SceneHelpers.Clear();}else p.SceneHelpers=new List<GameObject>();
   if(p.DropEffectApplied){p.TrayDropped=true;RestaurantServerPractice.Award(p);DiscardTray(p);foreach(RestaurantDiner d in p.Diners)if(!d.Removed)d.Eaten=true;SetStage(p,RestaurantStage.WaitingBill,RestaurantRules.FinalState);return;}
   if(p.BatchDelivered&&p.AllServed||CoursePlaced(p)){p.BatchDelivered=true;RestaurantServerPractice.Award(p);DiscardTray(p);return;}
   p.BatchDelivered=false;RestaurantTray tray=p.Tray as RestaurantTray;
   if(tray==null||tray.HasBeenDestroyed){p.Tray=null;p.BatchReady=false;}else ReturnToKitchen(p);
  }
 }
 public sealed class RestaurantBatchAction:Interaction<Sim,GameObject>,IPreventSocialization,Sims3.Gameplay.Interfaces.IInteractionPreventsRoutingWithUmbrellaSometimes
 {
  // 0.36.29: restaurant work keeps the umbrella closed on its routes (native Umbrella.ShouldStartUsingUmbrella).
  public bool CanStartUsingUmbrella(){return false;}
  [DoesntRequireTuning]
  public sealed class Definition:InteractionDefinition<Sim,GameObject,RestaurantBatchAction>
  {
   public RestaurantParty Party;public RestaurantTask Task;
   public Definition(){}public Definition(RestaurantParty p,RestaurantTask task){Party=p;Task=task;}
   protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair pair){return Task==RestaurantTask.PrepareBatch?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Preparar la bandeja de la mesa"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Servir la comida de la mesa");}
   protected override bool Test(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip){return RestaurantFlow.IsLive(Party)&&RestaurantFlow.AssignedTo(Party.Business,a.SimDescription.SimDescriptionId,Task==RestaurantTask.PrepareBatch?StaffJob.Chef:StaffJob.Waiter);}
  }
  private Definition Data{get{return InteractionDefinition as Definition;}}
  public RestaurantParty Party{get{return Data==null?null:Data.Party;}}
  private int Generation;private bool Notified;
  private bool Current{get{return Data!=null&&Bootstrap.Ready&&Generation==Bootstrap.Generation&&RestaurantFlow.IsLive(Data.Party)&&RestaurantFlow.OwnsAction(Data.Party,this)&&RestaurantFlow.AssignedTo(Data.Party.Business,Actor.SimDescription.SimDescriptionId,Data.Task==RestaurantTask.PrepareBatch?StaffJob.Chef:StaffJob.Waiter);}}
  public override void Init(ref InteractionInstanceParameters p){base.Init(ref p);Generation=Bootstrap.Generation;}
  public bool SocializationAllowed(Sim a,Sim b){return false;}
  public string GreyedOutTooltipText(Sim a,Sim b){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está preparando o sirviendo una mesa del restaurante.");}
  private void Notify(bool success){if(Notified||Data==null)return;Notified=true;RestaurantFlow.Completed(Data.Party,null,Data.Task,success,this);}
  protected override bool Run()
  {
   bool success=false;if(Data!=null)RestaurantFlow.SetRunning(Data.Party,this,true);
   try{
    if(!Current)return false;RestaurantNative.FoldUmbrella(Actor);StandardEntry(false);BeginCommodityUpdates();
    try{success=Data.Task==RestaurantTask.PrepareBatch?Prepare():Serve();return success;}
    finally{EndCommodityUpdates(success);StandardExit(false,false);}
   }catch(ResetException){throw;}catch(Exception ex){if(Data!=null)RestaurantDiagnostics.Fault(Data.Party,"Batch."+Data.Task,ex.ToString());Bootstrap.Error("RestaurantBatch",ex);return false;}
   finally{if(Data!=null){RestaurantFlow.SetRunning(Data.Party,this,false);Notify(success);}}
  }
  public override void Cleanup(){try{Notify(false);}finally{base.Cleanup();}}
  private bool Prepare()
  {
   RestaurantParty p=Data.Party;RestaurantStove stove=Target as RestaurantStove;
   if(stove==null||p.Kitchen!=stove)return Refused("Prepare.Kitchen","WrongReservedKitchen");
   if(!RestaurantBatchRules.CanStart(p.Diners))return Refused("Prepare.Order","CourseNotReady");
   if(Actor.IsHoldingAnything())return Refused("Prepare.Hand","HandOccupied");
   if(!Actor.RouteToSlotAndCheckInUse(stove,RestaurantService.ChefRoute))return Refused("Prepare.Route","ChefRouteFailed");
   if(!Current)return Refused("Prepare.Current","InterruptedAfterRoute");
   Actor.SetForward(stove.GetForwardOfSlot(RestaurantService.ChefRoute));Actor.SkillManager.AddElement(SkillNames.Cooking);
   RestaurantTray tray=RestaurantService.CreateTray(p);RestaurantService.ReturnToKitchen(p);if(tray.Parent!=stove)return Refused("Prepare.Tray","TrayNotOnReservedKitchen");
   RestaurantDiagnostics.NativeStep(p,null,Actor,"PREPARE_PROPS_READY");
   bool done;
   // B6: 1007 cooks first (simmer x BCON[10,7,3,1] by the chef's real skill),
   // then 100B makes the platter (accepted cook-version 1..3 scene).
   if(RestaurantScene.ParityAvailable){
    int loops=RestaurantRules.ChefLoopCount(Actor.SkillManager.GetSkillLevel(SkillNames.Cooking));
    using(RestaurantScene simmer=new RestaurantScene(Actor,p,delegate{return Current;})){done=simmer.Simmer(stove,loops);}
    if(!done){tray.SetHiddenFlags(HiddenFlags.Everything);return Refused("Prepare.Simmer","SimmerSceneIncomplete");}
    RestaurantDiagnostics.NativeStep(p,null,Actor,"SIMMER_DONE loops="+loops);
   }
   using(RestaurantScene scene=new RestaurantScene(Actor,p,delegate{return Current;})){done=scene.Cook(stove,tray,p.CookVariant);}
   if(!done){tray.SetHiddenFlags(HiddenFlags.Everything);return Refused("Prepare.Scene","CookSceneIncomplete");}return Current;
  }
  private bool Refused(string step,string reason){RestaurantDiagnostics.Fault(Data.Party,step,reason);return false;}
  private void PrepareDishes(RestaurantParty p)
  {
   SimDescription description=SimDescription.Find(p.ChefId);Sim chef=description==null?null:description.CreatedSim;
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&!d.SkipCurrentCourse&&!d.WaterRequested&&!d.Served){
    if(d.Plate!=null&&!d.Plate.HasBeenDestroyed)continue;Recipe recipe;if(!Recipe.NameToRecipeHash.TryGetValue(d.RecipeKey,out recipe))throw new InvalidOperationException("Ya no existe el plato "+d.RecipeKey);
    if(!d.CookingOutcomeChosen){d.CookingOutcomeChosen=true;d.Burnt=RestaurantRules.IsCookBurnt(p.ChefSkill,d.RequiredSkill,RandomUtil.GetInt(0,99));}
    ServingContainerSingle plate=recipe.CreateFinishedFood(Recipe.MealQuantity.Single,Quality.Neutral,chef)as ServingContainerSingle;
    if(plate==null||!plate.IsEdible()){if(plate!=null)plate.Destroy();throw new InvalidOperationException("La receta no produjo una porción comestible.");}
    if(d.Burnt){plate.CookingProcess.FoodState=FoodCookState.Burnt;plate.CreateFoodOrSetMaterial(true);}
    plate.SetHiddenFlags(HiddenFlags.Everything);plate.RemoveFromWorld();Household.GetPersistGroup().AttachObject(plate);d.Plate=plate;d.Prepared=true;d.Kitchen=p.Kitchen;d.ChefId=p.ChefId;
   }
  }
  private void PlaceCourse()
  {
   if(!Current)throw new InvalidOperationException("La mesa cambió antes de colocar la comida.");RestaurantParty p=Data.Party;
   // Validate the entire destination set before the first physical transfer.
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&!d.SkipCurrentCourse&&!d.WaterRequested&&!d.Served){if(!RestaurantNative.IsSeated(d)||d.Table==null||d.Table.HasBeenDestroyed||d.Plate==null||d.Plate.HasBeenDestroyed)throw new InvalidOperationException("El comensal o plato ya no está disponible.");GameObject existing=d.Table.GetContainedObject(d.FoodSlot)as GameObject;if(existing!=null&&existing!=d.Plate)throw new InvalidOperationException("La ranura de plato está ocupada: "+existing.ObjectId);}
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&!d.SkipCurrentCourse&&!d.WaterRequested&&!d.Served){
    GameObject plate=d.Plate;if(plate.Parent!=d.Table){if(plate.Parent!=null)plate.UnParent();if(!plate.ParentToSlot(d.Table,d.FoodSlot))throw new InvalidOperationException("No se pudo colocar el plato reservado.");}
    plate.AddToWorld();plate.SetHiddenFlags(HiddenFlags.Nothing);if(d.Table.GetContainedObject(d.FoodSlot)!=plate)throw new InvalidOperationException("La mesa no conserva el plato.");
    d.Served=true;RestaurantFlow.ServeConsequences(p,d,Actor);RestaurantDiagnostics.Event(p,"PLATE_PLACED_AT_131",d);
   }
  }
  private bool Serve()
  {
   RestaurantParty p=Data.Party;RestaurantTray tray=Target as RestaurantTray;RestaurantStove stove=p.Kitchen as RestaurantStove;
   if(tray==null||tray!=p.Tray||stove==null||stove.HasBeenDestroyed||!p.BatchReady||Actor.IsHoldingAnything())return false;
   p.BatchServing=true;bool delivered=false;
   try{
    if(!Actor.RouteToSlotAndCheckInUse(stove,RestaurantService.TrayRoute)||!Current)return false;Actor.SetForward(stove.GetForwardOfSlot(RestaurantService.TrayRoute));
    using(RestaurantScene pickup=new RestaurantScene(Actor,p,delegate{return Current;})){if(!pickup.PickUp(tray))return false;}
    if(!RestaurantTrayCarry.Hold(Actor,tray))return false;
    RestaurantDiner leader=RestaurantService.Leader(p);if(!RestaurantService.RouteToDiner(Actor,leader)||!Current)return false;
    Vector3 facing=leader.Sim.Position-Actor.Position;facing.y=0;if(facing.Length()>0.01f){facing.Normalize();Actor.SetForward(facing);}PrepareDishes(p);
    using(RestaurantScene serving=new RestaurantScene(Actor,p,delegate{return Current;})){bool played=serving.Serve(tray,p.ServeUpscale,PlaceCourse);delivered=RestaurantService.CoursePlaced(p);RestaurantDiagnostics.NativeStep(p,null,Actor,"COURSE_SCENE_END played="+played+"; exact="+delivered);}
    return delivered&&Current;
   }finally{
    RestaurantTrayCarry.Release(Actor,tray);if(!delivered&&Bootstrap.Ready&&Generation==Bootstrap.Generation)RestaurantService.ReturnToKitchen(p);
   }
  }
 }
}

