using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // TS2 "Assign Barista...", "Assign DJ..." and the bartender's equivalent, given at the object.
 public sealed class VenueAssign:ImmediateInteraction<Sim,GameObject>
 {
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,VenueAssign>
  {
   protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){StaffJob job;return VenuePosts.Job(t,out job)?VenuePosts.AssignLabel(job)+Localization.Ellipsis:string.Empty;}
   protected override bool Test(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip)
   {using(BusinessTravel.Assume(a,t,auto)){StaffJob job;BusinessData b;return !auto&&VenuePosts.Usable(t)&&VenuePosts.Job(t,out job)&&(b=Registry.At(t.LotCurrent))!=null&&!b.PublicCommunity&&BusinessUI.Valid(a,b);}}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run()
  {
   if(BusinessTravel.Defer(Actor,Target,InteractionDefinition,Autonomous))return true;
   try{
    StaffJob job;BusinessData b=Registry.At(Target.LotCurrent);if(!VenuePosts.Job(Target,out job)||!BusinessUI.Valid(Actor,b))return false;
    int generation=Bootstrap.Generation;GameObject post=Target;StaffData before=VenuePosts.Assignee(b,post);ulong was=before==null?0:before.SimId;
    object picked=BusinessUI.AssignStaff(Actor,VenuePosts.AssignLabel(job),b,delegate(SimDescription s){return VenuePosts.Allowed(s,job);},delegate(ulong id){return id==was;},was!=0?OFBLocalization.Text("Quitar asignación"):null,null,false);
    if(picked==null||generation!=Bootstrap.Generation||!VenuePosts.Usable(post)||Registry.At(post.LotCurrent)!=b||!BusinessUI.Valid(Actor,b))return false;
    if(picked==BusinessUI.ClearAssignment){Clear(b,VenuePosts.Assignee(b,post));return true;}
    StaffData chosen=picked is ulong?b.Employee((ulong)picked):null;if(chosen==null||chosen.Quit)return false;
    Sim sim=VenuePosts.SimOf(chosen.SimId);BarAdvanced bar=post as BarAdvanced;
    if(bar!=null&&sim!=null&&!VenuePosts.Train(sim,bar)){VenuePosts.SayUnskilled(Actor,sim);return false;}
    StaffData other=VenuePosts.Assignee(b,post);if(other!=null&&other!=chosen)Clear(b,other);
    BusinessUI.ReleasePosts(b,chosen.SimId,post);chosen.VenuePostId=post.ObjectId.Value;
    Bootstrap.Trace("VENUE_ASSIGN; post="+post.ObjectId+"; job="+job+"; employee="+chosen.SimId+"; was="+was);
    // Whoever is already working leaves the previous task; the next worker tick sends the employee here.
    if(chosen.SimId!=was&&sim!=null&&!sim.IsSelectable&&sim.LotCurrent==post.LotCurrent&&(b.Open||b.StaffOnDuty)&&!chosen.OnBreak&&!chosen.SentHome){BusinessSession session=Market.Session(b,false);if(session!=null&&!session.CheckoutReserved(chosen.SimId))session.ReleaseEmployee(chosen.SimId);}
    return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("VenueAssign",ex);return false;}
  }
  private static void Clear(BusinessData b,StaffData e)
  {if(e==null)return;StaffJob job=e.Job;e.VenuePostId=0;VenuePosts.Leave(VenuePosts.SimOf(e.SimId));BusinessUI.PostCleared(b,e.SimId,job);}
 }

 // Be Barista: waits behind the native barista bar. It ends as soon as something else is queued (a coffee, an order).
 public sealed class VenueAttend:Interaction<Sim,BaristaBar>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,BaristaBar,VenueAttend>
  {
   protected override string GetInteractionName(Sim a,BaristaBar t,InteractionObjectPair p){return OFBLocalization.Text("Trabajar como barista");}
   protected override bool Test(Sim a,BaristaBar t,bool auto,ref GreyedOutTooltipCallback tip){if(auto||!VenuePosts.MayAttend(t,a))return false;Sim there=VenuePosts.Attendant(t);return there==null||there==a;}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run()
  {
   int generation=Bootstrap.Generation;bool entered=false;
   try{
    if(!Actor.RouteToSlot(Target,Slot.RoutingSlot_0)||generation!=Bootstrap.Generation||!VenuePosts.MayAttend(Target,Actor))return false;
    Sim there=VenuePosts.Attendant(Target);if(there!=null&&there!=Actor)return false;
    StandardEntry();entered=true;VenuePosts.Enter(Target,Actor);Actor.LoopIdle();
    while(generation==Bootstrap.Generation&&Bootstrap.Ready&&VenuePosts.MayAttend(Target,Actor)&&!Actor.HasExitReason(ExitReason.Default)&&Actor.InteractionQueue.GetNextInteraction()==null)Simulator.Sleep(15u);
    return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("VenueAttend",ex);return false;}
   finally{VenuePosts.Exit(Target,Actor);if(entered)StandardExit();}
  }
 }

 // Order Coffee: the customer leads and the barista follows, with the native "baristabarbuy" scene.
 public sealed class VenueCoffee:Interaction<Sim,BaristaBar>
 {
  internal sealed class Choice{public BaristaBar.DrinkInfo Drink;public string Name{get{return Drink.mDrinkRecipe!=null?Drink.mDrinkRecipe.Name:Drink.mDrinkName;}}}
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,BaristaBar,VenueCoffee>
  {
   [Persistable(false)]internal Choice Pick;[Persistable(false)]internal VenueCoffee Lead;
   public Definition(){}internal Definition(Choice pick,VenueCoffee lead){Pick=pick;Lead=lead;}
   public override string[] GetPath(bool female){return Pick==null||Lead!=null?new string[0]:new string[]{OFBLocalization.Text("Pedir café")+Localization.Ellipsis};}
   protected override string GetInteractionName(Sim a,BaristaBar t,InteractionObjectPair p){return Lead!=null?OFBLocalization.Text("Trabajar como barista"):Pick==null?OFBLocalization.Text("Pedir café"):Pick.Name+" ("+UIUtils.FormatMoney(VenueRules.CoffeePrice)+")";}
   protected override void AddInteractions(InteractionObjectPair pair,Sim a,BaristaBar t,List<InteractionObjectPair> results)
   {
    if(Pick!=null){results.Add(pair);return;}Sim barista=VenuePosts.Attendant(t);if(a==null||barista==null||barista==a||a.LotCurrent!=t.LotCurrent)return;
    foreach(BaristaBar.DrinkInfo drink in t.CreateDrinkInfoList(a,true))results.Add(new InteractionObjectPair(new Definition(new Choice{Drink=drink},null),t));
   }
   protected override bool Test(Sim a,BaristaBar t,bool auto,ref GreyedOutTooltipCallback tip)
   {
    if(Lead!=null)return true;if(!VenuePosts.Usable(t)||a==null||!a.SimDescription.IsHuman||!a.SimDescription.TeenOrAbove)return false;BusinessData b=Registry.At(t.LotCurrent);if(b==null||b.PublicCommunity||!b.Open)return false;
    if(!VenuePosts.Affords(a,b)){tip=CreateTooltipCallback(Localization.LocalizeString(a.IsFemale,"Gameplay/Objects/Appliances/BaristaBar:NotEnoughMoney"));return false;}
    return Pick!=null;
   }
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  internal static VenueCoffee Order(BaristaBar bar,Sim customer,Choice pick,InteractionPriority priority,bool autonomous)
  {
   if(pick==null){List<BaristaBar.DrinkInfo> list=bar.CreateDrinkInfoList(customer,true);if(list.Count==0)return null;pick=new Choice{Drink=list[RandomUtil.GetInt(list.Count-1)]};}
   return new Definition(pick,null).CreateInstance(bar,customer,priority,autonomous,true)as VenueCoffee;
  }
  private bool mEntered,mResume;private BaristaBarGlass mGlass;
  protected override bool Run()
  {
   Definition d=InteractionDefinition as Definition;if(d==null)return false;
   try{return d.Lead==null?Buy(d.Pick):Serve(d.Lead);}
   catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("VenueCoffee",ex);Actor.AddExitReason(ExitReason.SynchronizationFailed);return false;}
   finally{
    if(mEntered){mEntered=false;StandardExit(false,false);}
    if(d.Lead==null){Target.SimLine.RemoveFromQueue(Actor);if(mGlass!=null&&!mGlass.HasBeenDestroyed)mGlass.Destroy();mGlass=null;}
   }
  }
  private bool Buy(Choice pick)
  {
   int generation=Bootstrap.Generation;if(pick==null)return false;
   // Once served, a whim must not cut the sale of an NPC customer (as with the massage).
   if(!Actor.IsSelectable&&GetPriority().Level<InteractionPriorityLevel.High)SetPriority(new InteractionPriority(InteractionPriorityLevel.High));
   if(!Target.SimLine.WaitForTurn(this,SimQueue.WaitBehavior.DefaultEvict,ExitReason.Default,30f)||!Actor.RouteToSlot(Target,Slot.RoutingSlot_1))return false;
   Sim barista=null;DateAndTime since=SimClock.CurrentTime();
   while((barista=VenuePosts.Attendant(Target))==null||barista==Actor){if(generation!=Bootstrap.Generation||Actor.HasExitReason(ExitReason.Default)||SimClock.ElapsedTime(TimeUnit.Minutes,since)>30f)return false;Simulator.Sleep(15u);}
   if(!VenuePosts.Affords(Actor,Registry.At(Target.LotCurrent)))return false;
   VenueCoffee serve=new Definition(pick,this).CreateInstance(Target,barista,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,true)as VenueCoffee;
   if(serve==null)return false;serve.LinkedInteractionInstance=this;serve.mResume=barista.IsSelectable;
   if(!barista.InteractionQueue.AddNext(serve)){serve.LinkedInteractionInstance=null;return false;}
   Actor.SynchronizationLevel=Sim.SyncLevel.Started;Actor.SynchronizationTarget=barista;Actor.SynchronizationRole=Sim.SyncRole.Initiator;
   if(!StartSync(true,false,null,0f,false))return false;
   bool ready=Actor.WaitForSynchronizationLevelWithSim(barista,Sim.SyncLevel.Routed,30f),sold=false;
   if(ready){
    StandardEntry(false);mEntered=true;mGlass=VenuePosts.Glass(Target,pick.Drink);
    if(mGlass!=null){
     AcquireStateMachine("baristabarbuy");SetActor("x",Actor);SetActor("y",barista);EnterState("x","EnterBaristaBar");EnterState("y","EnterBaristaBar");
     SetActor("barista",Target);SetActor("GlassCup",mGlass);SetParameter("drinkType",pick.Drink.mDrinkType);
     AnimateJoinSims("BuyDrink");mGlass.SetGeometryState("full");mGlass.SetGeometryState("lidOn");AnimateJoinSims("ExitBaristaBar");
     sold=generation==Bootstrap.Generation&&VenuePosts.Pay(Actor,Target);
    }
   }
   FinishLinkedInteraction(true);WaitForSyncComplete();
   Bootstrap.Trace("VENUE_COFFEE; bar="+Target.ObjectId+"; customer="+Actor.SimDescription.SimDescriptionId+"; ready="+ready+"; sold="+sold);
   if(!sold)return false;
   ICarryable cup=Target.GetContainedObject(Slot.ContainmentSlot_0)as ICarryable;BaristaBarGlass glass=cup as BaristaBarGlass;
   if(glass==null||!CarrySystem.PickUpWithoutRouting(Actor,cup,true))return false;
   mGlass=null;glass.PushDrinkAsContinuation(Actor);return true;
  }
  private bool Serve(VenueCoffee lead)
  {
   if(lead==null||LinkedInteractionInstance!=lead||!StartSync(false,false,null,0f,false))return false;
   StandardEntry(false);mEntered=true;bool routed=Actor.RouteToSlot(Target,Slot.RoutingSlot_0);
   if(routed){Actor.SynchronizationLevel=Sim.SyncLevel.Routed;Actor.LoopIdle();DoLoop(ExitReason.Default);}else Actor.AddExitReason(ExitReason.RouteFailed);
   FinishLinkedInteraction(false);WaitForSyncComplete();
   if(mResume&&Actor.IsSelectable&&!Actor.HasExitReason(ExitReason.UserCanceled)&&Actor.InteractionQueue.GetNextInteraction()==null&&VenuePosts.MayAttend(Target,Actor))
   {InteractionInstance attend=VenueAttend.Singleton.CreateInstance(Target,Actor,GetPriority(),false,true);if(attend!=null)Actor.InteractionQueue.AddNext(attend);}
   return routed;
  }
 }
}
