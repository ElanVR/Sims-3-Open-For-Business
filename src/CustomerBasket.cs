using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 public static class CustomerBasket
 {
  // 0.40.14 (player request): whoever took food from a store fridge or a produce stand keeps the food basket in the hand
  // until paying; everything bought in that visit goes in it. Grade 3 = the basket, 0-2 = the shopping bags.
  public const int Basket=3;public const ulong BasketHeld=0x2CECBE01B8AFE400UL,BasketDown=0x75E7A462889CE791UL;
  public static bool Food(VisitData visit){if(visit.BasketItems!=null)foreach(BasketItem item in visit.BasketItems)if(item!=null&&!item.Paid&&!item.Returned&&FixtureMotion.Food(item))return true;return false;}
  public static int Grade(VisitData visit){if(Food(visit))return Basket;long total=0;foreach(BasketItem item in visit.BasketItems)if(item!=null&&!item.Paid&&!item.Returned)total+=item.Price;return CustomerRules.BagGrade(total);}
  public static string Factory(bool pile,int grade){return "ElanvrOFBCustomerBag"+(pile?"Pile":"Carry")+(grade==2?"Expensive":grade==1?"Medium":"Cheap");}
  public static void EnsureCarry(VisitData visit)
  {
   Sim sim=visit.Sim;if(sim==null||visit.BasketCount==0||visit.Completed)return;
   CustomerDuty.Acquire(visit);
   CustomerBag bag=visit.ShoppingBag as CustomerBag;
   if(bag!=null&&!bag.HasBeenDestroyed&&sim.GetObjectInRightHand()==bag){bag.ApplyGrade(Grade(visit),false);if(sim.CarryStateMachine==null){ReleaseDriver(sim,bag);CarrySystem.EnterWhileHolding(sim,bag);}RememberDriver(sim,bag);ShoppingBagPosture.Hold(sim,bag);return;}
   if(sim.GetObjectInRightHand()!=null)return;
   if(bag!=null&&!bag.HasBeenDestroyed&&bag.InWorld&&bag.Parent==null){
    int generation=Bootstrap.Generation;bool picked=false;
    ReleaseDriver(sim,bag);try{picked=CarrySystem.PickUp(sim,bag);}catch(SacsErrorException ex){Bootstrap.Error("ShoppingBag.PickUp",ex);}
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!picked)return;
    bag.ApplyGrade(Grade(visit),false);RememberDriver(sim,bag);ShoppingBagPosture.Hold(sim,bag);return;
   }
   if(bag==null||bag.HasBeenDestroyed){bag=GlobalFunctions.CreateObjectOutOfWorld(Factory(false,Grade(visit)),ProductVersion.BaseGame) as CustomerBag;if(bag==null)return;visit.ShoppingBag=bag;}
   bag.ApplyGrade(Grade(visit),false);
   foreach(uint footprint in bag.GetFootprintNameHashes())bag.DisableFootprint(footprint);
   if(!bag.ParentToSlot(sim,Sim.ContainmentSlots.RightHand)){bag.Destroy();visit.ShoppingBag=null;return;}
   bag.AddToWorld();CarrySystem.EnterWhileHolding(sim,bag);RememberDriver(sim,bag);ShoppingBagPosture.Hold(sim,bag);
  }
  private static void RememberDriver(Sim sim,CustomerBag bag)
  {StateMachineClient driver=sim.CarryStateMachine;if(driver==null||driver.Name!=bag.CustomCarryGraphName)return;driver.UseActorBridgeOrigins=false;if(bag.CarryDriver!=null&&bag.CarryDriver!=driver)ReleaseDriver(sim,bag);bag.CarryDriver=driver;bag.CarryDriverOwner=sim;}
  public static void RemoveCarry(VisitData visit)
  {
   Bootstrap.Trace("BAG_REMOVE; customer="+visit.SimId+"; basket="+visit.BasketCount+"; completed="+visit.Completed+"; phase="+visit.Phase);
   GameObject bag=visit.ShoppingBag;visit.ShoppingBag=null;if(bag==null||bag.HasBeenDestroyed)return;
   Sim sim=visit.Sim;try{if(sim!=null)ExitCarry(sim,bag);}
   finally{try{if(bag.Parent!=null)bag.UnParent();ShoppingBagPosture.Release(sim,bag);}finally{bag.Destroy();}}
  }
  public static void ExitCarry(Sim sim,GameObject bag)
  {
   CustomerBag owned=bag as CustomerBag;
   StateMachineClient driver=owned==null?null:owned.CarryDriver;
   StateMachineClient active=sim.CarryStateMachine;
   if(driver==null&&sim.GetObjectInRightHand()==bag&&active!=null&&active.Name=="ElanvrOFBCarryShoppingBag")driver=active;
   // Removal/reparenting needs a non-yielding teardown, as in native carry
   // cleanup. A cached layer may already have lost its actor/bridge; asking
   // it for another Exit caused the real fitting-room SACS failure.
   if(owned!=null&&owned.CarryDriver==null){owned.CarryDriver=driver;owned.CarryDriverOwner=sim;}
   try{ReleaseDriver(sim,owned);}finally{bag.RemoveFromUseList(sim);ShoppingBagPosture.Release(sim,bag);}
  }
  public static void DeferCarryRecovery(VisitData visit)
  {
   int generation=Bootstrap.Generation;
   // CarrySystem can yield into SACS. The TS3 script VM cannot do that from
   // an interaction's finally handler (ExecutionEngineException/endfinally).
   Bootstrap.Defer(delegate{
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||visit==null||visit.Completed||visit.BasketCount==0||visit.Sim==null||visit.Sim.HasBeenDestroyed||ShoppingBagPosture.ClothingAction(visit.Sim.CurrentInteraction))return;
    EnsureCarry(visit);
   });
  }
  // Non-yielding cleanup also works from disposal/reset and before recarrying.
  public static void ReleaseDriver(Sim sim,CustomerBag bag)
  {
   if(bag==null)return;if(sim==null)sim=bag.CarryDriverOwner;StateMachineClient driver=bag.CarryDriver;bag.CarryDriver=null;bag.CarryDriverOwner=null;
   try{if(driver!=null)driver.Reset();}catch(SacsErrorException ex){Bootstrap.Error("ShoppingBag.ResetCarry",ex);}
   finally{try{if(driver!=null)driver.Dispose();}finally{if(sim!=null&&sim.CarryStateMachine==driver)sim.CarryStateMachine=null;ShoppingBagPosture.Release(sim,bag);}}
  }
  // 0.38.41: TS2 «Shops - Bag Pile Shopping Bag» (group 7F4F3C58) Function - Main: Idle 32000 ticks; if thrown down
  // (attr 2), wait while in use (data 62) and Remove Object Instance. 32000 ticks = 1066.67 sim minutes (30 ticks per
  // minute). The pile expires that long after it was abandoned, never while carried or in use; its escrow items go
  // back to stock exactly as when it is picked up (Settle). Piles abandoned before 0.38.41 start their clock on load.
  public const double AbandonedBagLifetime=32000.0/30.0;
  // Every bag registers itself on startup (created or loaded): the native type query does not list these script objects
  // (0.38.41 bench: Queries.GetObjects<CustomerBag> returned none of three placed piles).
  private static readonly List<CustomerBag> Bags=new List<CustomerBag>();
  public static void Track(CustomerBag bag){if(bag!=null&&!Bags.Contains(bag))Bags.Add(bag);}
  public static void ExpireAbandoned(double now)
  {
   Bags.RemoveAll(delegate(CustomerBag b){return b==null||b.HasBeenDestroyed;});
   foreach(CustomerBag bag in new List<CustomerBag>(Bags))
   {
    if(bag==null||bag.HasBeenDestroyed||!bag.Abandoned)continue;
    if(bag.AbandonedAt<=0){bag.AbandonedAt=now;continue;}
    if(now-bag.AbandonedAt<AbandonedBagLifetime||bag.Parent is Sim||bag.UseCount>0)continue;
    try{Bootstrap.Trace("BAG_EXPIRED; items="+(bag.Items==null?0:bag.Items.Count)+"; abandoned="+bag.AbandonedAt+"; now="+now);bag.Settle();}
    catch(Exception ex){Bootstrap.Error("ShoppingBag.Expire",ex);}
   }
  }
  public static void Abandon(VisitData visit)
  {
   if(visit==null||visit.Completed||visit.BasketCount==0)return;if(visit.BasketItems==null||visit.BasketItems.Count==0){RemoveCarry(visit);return;}Sim sim=visit.Sim;
   CustomerBag pile=GlobalFunctions.CreateObjectOutOfWorld(Factory(true,Grade(visit)),ProductVersion.BaseGame) as CustomerBag;
   if(pile==null||sim==null){if(pile!=null)pile.Destroy();RemoveCarry(visit);return;}
   Vector3 position=sim.Position,forward=sim.ForwardVector;
   if(!GlobalFunctions.FindGoodLocationNearby(pile,ref position,ref forward)){pile.Destroy();RemoveCarry(visit);return;}
   pile.Business=visit.Business;pile.Abandoned=true;pile.AbandonedAt=Bootstrap.Now;pile.Items=new List<BasketItem>(visit.BasketItems);pile.ApplyGrade(Grade(visit),true);
   pile.SetPosition(position);pile.SetForward(forward);
   foreach(uint footprint in pile.GetFootprintNameHashes())pile.DisableFootprint(footprint);
   pile.AddToWorld();
   if(pile.LotCurrent!=sim.LotCurrent){pile.Items.Clear();pile.Destroy();RemoveCarry(visit);return;}
   // Move ownership before the visitor is removed. The pile persists its escrow items.
   visit.BasketItems.Clear();visit.Basket.Clear();RemoveCarry(visit);
  }
  public static bool RequestCleanup(Sim worker,BusinessData business)
  {
   if(worker==null||worker.LotCurrent==null||BusinessSession.HasPendingInteraction(worker))return false;
   foreach(CustomerBag bag in worker.LotCurrent.GetObjects<CustomerBag>())if(bag.Abandoned&&bag.Business==business&&!bag.HasBeenDestroyed&&bag.UseCount==0)return worker.InteractionQueue.Add(CleanShoppingBag.Singleton.CreateInstance(bag,worker,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));
   return false;
  }
  public static bool RequestAbandon(VisitData visit)
  {
   Sim sim=visit.Sim;if(sim==null||sim.InteractionQueue==null||visit.BasketItems==null||visit.BasketItems.Count==0)return false;
   foreach(InteractionInstance action in sim.InteractionQueue.InteractionList)if(action is AbandonShopping)return true;
   return sim.InteractionQueue.Add(new AbandonShopping.Definition(visit).CreateInstance(sim,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));
  }
 }
 public sealed class AbandonShopping:Interaction<Sim,Sim>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,Sim,AbandonShopping>
  {
   public VisitData Visit;public Receipt Receipt;public int Generation;public Definition(){}public Definition(VisitData visit){Visit=visit;Receipt=visit.Receipt;Generation=Bootstrap.Generation;}
   protected override string GetInteractionName(Sim actor,Sim target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Abandonar compra");}
   protected override bool Test(Sim actor,Sim target,bool auto,ref GreyedOutTooltipCallback tip){return Bootstrap.Ready&&Generation==Bootstrap.Generation&&Visit!=null&&Visit.Receipt==Receipt&&!Visit.Completed&&Visit.Phase==VisitPhase.WaitingForCheckout&&CustomerBehaviour.Brain(Visit).Abandoning;}
  }
  private static bool Live(Definition d,VisitData v,BusinessSession s){return d!=null&&Bootstrap.Ready&&d.Generation==Bootstrap.Generation&&s!=null&&v!=null&&!v.Completed&&v.Receipt==d.Receipt&&v.Phase==VisitPhase.WaitingForCheckout&&CustomerBehaviour.Brain(v).Abandoning&&v.BasketCount>0;}
  protected override bool Run()
  {
   Definition def=InteractionDefinition as Definition;VisitData visit=def==null?null:def.Visit;BusinessSession session=visit==null?null:Market.Session(visit.Business,false);
   if(!Live(def,visit,session))return false;
   StandardEntry();BeginCommodityUpdates();bool done=false;
   try{
    CustomerBasket.EnsureCarry(visit);if(!Live(def,visit,session)){CustomerBasket.DeferCarryRecovery(visit);return false;}CustomerBag bag=visit.ShoppingBag as CustomerBag;
    bool put=false;
    try{put=bag!=null&&Actor.GetObjectInRightHand()==bag&&CarrySystem.PutDownOnSpot(Actor,Vector3.Invalid,Vector3.Invalid,null,0);}
    catch(SacsErrorException ex){Bootstrap.Error("ShoppingBag.PutDown",ex);}
    if(!Live(def,visit,session)){CustomerBasket.DeferCarryRecovery(visit);return false;}
    if(put&&bag.Parent==null&&bag.LotCurrent==Actor.LotCurrent){
     bag.Business=visit.Business;bag.Items=new List<BasketItem>(visit.BasketItems);bag.Abandoned=true;bag.AbandonedAt=Bootstrap.Now;bag.ApplyGrade(CustomerBasket.Grade(visit),true);
     visit.BasketItems.Clear();visit.Basket.Clear();visit.ShoppingBag=null;
    }else CustomerBasket.Abandon(visit);
    Bootstrap.Trace("BAG_ABANDON; customer="+visit.SimId+"; patience="+CustomerBehaviour.Brain(visit).QueuePatience+"; failures="+visit.CheckoutFailures);
    CustomerReview.EndActivity(visit);
    // 0.40.10 (TS2 register 7FDE81DC:2007): with the bag already down, one in ten complains to the owner about the cashier.
    if(CustomerComplaint.AfterQueue(session,visit)){done=true;return true;}
    session.Remove(visit,!Actor.IsSelectable);done=true;return true;
   }finally{EndCommodityUpdates(done);StandardExit();}
  }
 }
 public sealed class CleanShoppingBag:Interaction<Sim,CustomerBag>
 {
  [DoesntRequireTuning] public sealed class Definition:InteractionDefinition<Sim,CustomerBag,CleanShoppingBag>
  {
   protected override string GetInteractionName(Sim actor,CustomerBag target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Recoger compra abandonada");}
   protected override bool Test(Sim actor,CustomerBag target,bool autonomous,ref GreyedOutTooltipCallback tip){return Bootstrap.Ready&&target!=null&&target.Abandoned&&target.Business!=null&&(Registry.Owns(actor,target.Business)||target.Business.Employee(actor.SimDescription.SimDescriptionId)!=null);}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run(){if(!Actor.RouteToObjectRadius(Target,1)||!Target.Abandoned)return false;StandardEntry(false);BeginCommodityUpdates();Bootstrap.Trace("BAG_CLEANUP_BEGIN; sim="+Actor.SimDescription.SimDescriptionId+"; bag="+Target.ObjectId+"; inUse="+Target.InUse);bool done=false;try{done=CarrySystem.PickUp(Actor,Target);Bootstrap.Trace("BAG_CLEANUP_PICKUP; sim="+Actor.SimDescription.SimDescriptionId+"; result="+done);if(done){CustomerBasket.ExitCarry(Actor,Target);Target.UnParent();ShoppingBagPosture.Release(Actor,Target);if(Bootstrap.Ready)Target.Settle();else{Target.SetPosition(Actor.Position);Target.AddToWorld();}}return done;}finally{EndCommodityUpdates(done);StandardExit();}}
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable] public sealed class CustomerBag:GameObject,ICustomCarryable,IParentedToObjectListener
 {
  public global::Elanvr.OpenForBusiness.BusinessData Business;
  public List<global::Elanvr.OpenForBusiness.BasketItem> Items=new List<global::Elanvr.OpenForBusiness.BasketItem>();
  public bool Abandoned;
  public int BagGrade;
  public double AbandonedAt;
  [Persistable(false)] public StateMachineClient CarryDriver;
  [Persistable(false)] public Sim CarryDriverOwner;
  [Persistable(false)]private bool mModelApplied;
  [Persistable(false)]private int mGrade;
  [Persistable(false)]private bool mPile;
  public void ApplyGrade(int grade,bool pile){grade=Math.Max(0,Math.Min(global::Elanvr.OpenForBusiness.CustomerBasket.Basket,grade));BagGrade=grade;if(mModelApplied&&mGrade==grade&&mPile==pile)return;SetModel(new ResourceKey(grade==global::Elanvr.OpenForBusiness.CustomerBasket.Basket?(pile?global::Elanvr.OpenForBusiness.CustomerBasket.BasketDown:global::Elanvr.OpenForBusiness.CustomerBasket.BasketHeld):(pile?global::Elanvr.OpenForBusiness.CustomerBagModels.Pile:global::Elanvr.OpenForBusiness.CustomerBagModels.Carry)[grade],0x01661233,0x18000001));Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);mGrade=grade;mPile=pile;mModelApplied=true;}
  // Native hanging-bag graph: closed grip with the arm down, not CarryGeneric's palm-up tray pose.
  public string CustomCarryGraphName{get{return "ElanvrOFBCarryShoppingBag";}}
  public string CustomCarryGraphObjectName{get{return "trashpile";}}
  public float CarryRouteToObjectRadius{get{return 1;}}
  public InteractionInstance PutDownHeldObject(Sim parent,Callback onFailureCallback){return CarrySystem.PutDownHeldObject.Singleton.CreateInstanceWithCallbacks(this,parent,parent.InheritedPriority(),false,true,null,null,onFailureCallback);}
  public override string GetLocalizedName(){return Abandoned?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Compra abandonada"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Bolsa de compras");}
  public void RefreshPlacement(){if(HasBeenDestroyed)return;ApplyGrade(BagGrade,!(Parent is Sim));Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);}
  private void PlacementChanged(){global::Elanvr.OpenForBusiness.Bootstrap.Defer(delegate{if(!HasBeenDestroyed)RefreshPlacement();});}
  public override void OnUnParent(IGameObject previous){base.OnUnParent(previous);Sim carrier=previous as Sim;StateMachineClient detachedDriver=CarryDriver;global::Elanvr.OpenForBusiness.Bootstrap.Defer(delegate{if(carrier!=null&&Parent!=carrier){if(CarryDriver==detachedDriver)global::Elanvr.OpenForBusiness.CustomerBasket.ReleaseDriver(carrier,this);global::Elanvr.OpenForBusiness.ShoppingBagPosture.Release(carrier,this);}if(!HasBeenDestroyed)RefreshPlacement();});}
  public void OnParentedToGameObject(IGameObject parent){PlacementChanged();}
  public override void OnStartup(){base.OnStartup();global::Elanvr.OpenForBusiness.CustomerBasket.Track(this);RefreshPlacement();foreach(uint footprint in GetFootprintNameHashes())DisableFootprint(footprint);if(Interactions!=null)foreach(InteractionObjectPair pair in new System.Collections.Generic.List<InteractionObjectPair>(Interactions))if(pair!=null&&pair.InteractionDefinition is global::Elanvr.OpenForBusiness.CleanShoppingBag.Definition)RemoveInteractionByType(global::Elanvr.OpenForBusiness.CleanShoppingBag.Singleton);AddInteraction(global::Elanvr.OpenForBusiness.CleanShoppingBag.Singleton);}
  public void Settle(){if(!Abandoned)return;Abandoned=false;global::Elanvr.OpenForBusiness.VisitData recovery=new global::Elanvr.OpenForBusiness.VisitData();recovery.Business=Business;recovery.BasketItems=Items;global::Elanvr.OpenForBusiness.Market.ReturnBasket(recovery);Items=new List<global::Elanvr.OpenForBusiness.BasketItem>();Destroy();}
  public override void Dispose(){try{global::Elanvr.OpenForBusiness.CustomerBasket.ReleaseDriver(Parent as Sim,this);if(Abandoned&&Items!=null&&Items.Count>0){Abandoned=false;global::Elanvr.OpenForBusiness.VisitData recovery=new global::Elanvr.OpenForBusiness.VisitData();recovery.Business=Business;recovery.BasketItems=Items;global::Elanvr.OpenForBusiness.Market.ReturnBasket(recovery);Items.Clear();}}finally{base.Dispose();}}
 }
}
