using System;using System.Collections;using System.Collections.Generic;
using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.SimIFace.CAS;
namespace Elanvr.OpenForBusiness
{
 public static class ClothingBoothInteractions
 {
  public static void Bind(FittingBooth booth){if(booth.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(booth.Interactions))if(pair!=null&&pair.InteractionDefinition is ClothingTryOn.Definition)booth.RemoveInteractionByType(ClothingTryOn.Singleton);if(booth.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(booth.Interactions))if(pair!=null&&pair.InteractionDefinition is EndFitting.Definition)booth.RemoveInteractionByType(EndFitting.Singleton);booth.AddInteraction(ClothingTryOn.Singleton);booth.AddInteraction(EndFitting.Singleton);ClothingBoothSocials.Bind(booth);ClothingWardrobe.Bind(booth);}
  public static ClothingRack Rack(Sim actor)
  {return ClothingRackUse.Find(actor,null,true);}
 }
 public sealed class ClothingTryOn:Interaction<Sim,GameObject>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,GameObject,ClothingTryOn>
  {
   public VisitData ResumeVisit;public StockData ResumeStock;public ClothingCategory? Category;
   public Definition(){}public Definition(ClothingCategory category){Category=category;}
   public override string[] GetPath(bool female){return Category.HasValue?new[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Probarse ropa...")}:new string[0];}
   protected override void AddInteractions(InteractionObjectPair pair,Sim actor,GameObject target,List<InteractionObjectPair> results){if(Category.HasValue){results.Add(pair);return;}foreach(ClothingCategory category in ClothingCategoryMenu.Categories(actor.SimDescription))results.Add(new InteractionObjectPair(new Definition(category),target));}
   protected override string GetInteractionName(Sim actor,GameObject target,InteractionObjectPair pair){return Category.HasValue?ClothingCategoryMenu.Label(Category.Value):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Probarse ropa");}
   protected override bool Test(Sim actor,GameObject target,bool auto,ref GreyedOutTooltipCallback tip)
   {using(BusinessTravel.Assume(actor,target,auto)){
    if(!Bootstrap.Ready||actor==null||!actor.SimDescription.ChildOrAbove||!actor.SimDescription.IsHuman||actor.BuffManager.DisallowClothesChange()||actor.OccultManager.DisallowClothesChange()||actor.GetObjectInLeftHand()!=null||(actor.GetObjectInRightHand()!=null&&!(actor.GetObjectInRightHand()is CustomerBag)))return false;
    if(Category.HasValue&&!ClothingCategoryMenu.Allowed(actor.SimDescription,Category.Value))return false;
    ClothingRack rack=ClothingRackUse.Find(actor,target as ClothingRack,true);FittingBooth booth=target as FittingBooth??ClothingRetail.Booth(actor);
    if(rack==null||booth==null||booth.HasBeenDestroyed||!BusinessTravel.SameLot(actor,booth)||booth.Busy||booth.UseCount>0){tip=CreateTooltipCallback(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Necesitas un perchero con prendas y un probador libre en el mismo solar."));return false;}return true;}
   }
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run()
  {
   if(!BusinessTravel.Arrive(Actor,Target,Autonomous))return false;
   Definition definition=InteractionDefinition as Definition;VisitData visit=Market.Visit(Actor);ClothingRack rack=ClothingRackUse.Find(Actor,Target as ClothingRack,true);
   ClothingFittingJourney journey=null;bool done=false,entered=false;int generation=Bootstrap.Generation;
   ClothingDiagnostics.Begin("try-on",Actor,Target);
   try{
    if(!Bootstrap.Ready||rack==null||rack.Quantity<=0)return false;
    StandardEntry(false);BeginCommodityUpdates();entered=true;
    journey=new ClothingFittingJourney(this,Actor,rack,delegate(float minutes){return DoTimedLoop(minutes,ExitReason.Default);},definition==null?null:definition.Category);done=journey.Execute();
    if(done){journey.Dispose();journey=null;if(visit!=null&&Bootstrap.Ready&&generation==Bootstrap.Generation&&visit.BasketCount>0)CustomerBasket.EnsureCarry(visit);}return done;
   }catch(ResetException){throw;}catch(Exception ex){ClothingDiagnostics.Record("try-on","exception; detail="+ex,Actor,Target);Bootstrap.Error("Clothing fitting journey",ex);return false;}
   finally{
    if(journey!=null)journey.Dispose();if(entered){EndCommodityUpdates(done);StandardExit(false,true);}
    if(visit!=null&&generation==Bootstrap.Generation&&visit.BasketCount>0)CustomerBasket.DeferCarryRecovery(visit);
    if(definition!=null&&definition.ResumeVisit!=null&&Bootstrap.Ready&&generation==Bootstrap.Generation&&!Actor.HasExitReason(ExitReason.Canceled|ExitReason.InterruptionRequested)&&definition.ResumeStock!=null&&definition.ResumeStock.Available&&definition.ResumeVisit.Phase==VisitPhase.Browsing&&!definition.ResumeVisit.Pending)
     RetailConsideration.Continue(definition.ResumeVisit,definition.ResumeStock,null,0);
   }
  }
 }
 public sealed class EndFitting:ImmediateInteraction<Sim,FittingBooth>
 {
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,FittingBooth,EndFitting>
  {protected override string GetInteractionName(Sim actor,FittingBooth target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Terminar de probarse ropa");}protected override bool Test(Sim actor,FittingBooth target,bool auto,ref GreyedOutTooltipCallback tip){return !auto&&Bootstrap.Ready&&target.Owns(actor)&&actor.CurrentInteraction is ClothingTryOn;}}
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run(){if(Actor.CurrentInteraction is ClothingTryOn){ClothingDiagnostics.Record("end fitting","cancel owned preview",Actor,Target);Actor.InteractionQueue.CancelInteraction(Actor.CurrentInteraction,false);return true;}return false;}
 }

}
