using System;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public static class FixtureMotion
 {
  public static string Kind(ShopDisplay display)
  {string name=display==null||display.Product==null?"":display.Product.ObjectInstanceName;return name=="ElanvrOFBFoodShrine"||name=="ElanvrOFBFoodTemple"?"Case":name=="ElanvrOFBGazeEase"||name=="ElanvrOFBVeggiStuf"||name=="ElanvrOFBPoleAir"?"Low":null;}
  // The article came out of a fridge or a produce stand: it travels in the food basket (CustomerBasket.Grade).
  public static bool Food(BasketItem item){return item.Stock!=null&&(Kind(item.Stock.Parent as ShopDisplay)!=null||item.Stock.Parent is RefrigeratedDisplay);}
  public static bool Pick(InteractionInstance owner,VisitData visit,GameObject merchandise)
  {

#if GAME
   if(SmallPetRetail.Habitat(merchandise))return true;
#endif
   // The bulk produce is bought on the bin itself, a placed article on the article.
   ShopDisplay display=merchandise as ShopDisplay;if(display==null&&merchandise!=null)display=merchandise.Parent as ShopDisplay;string kind=Kind(display);if(kind==null)return visit.BasketCount>0||BusinessSoloScene.Play(owner,visit.Sim,"Buy"+BusinessSoloScene.Height(visit.Sim,merchandise));
   Sim actor=visit.Sim;int generation=Bootstrap.Generation;StateMachineClient driver=null;ClothingStepStool stool=null;GameObject basket=null;CustomerBag hanging=null;bool claimed=false;
   try{
    if(display.AnimationUser!=0||display.InUse)return false;display.AnimationUser=visit.SimId;claimed=true;if(!actor.RouteToSlotAndCheckInUse(display,Slot.RoutingSlot_0))return false;
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||display.HasBeenDestroyed||merchandise!=display&&merchandise.Parent!=display)return false;
    if(kind=="Low"&&actor.SimDescription.Child){stool=Sims3.Gameplay.GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBClothingStepStool",ProductVersion.BaseGame)as ClothingStepStool;if(stool==null)return false;stool.ActorId=visit.SimId;stool.Origin=actor.Position;stool.Forward=actor.ForwardVector;stool.SetPosition(actor.Position);stool.SetForward(actor.ForwardVector);stool.AddToWorld();}
    // 0.40.11 (TS2 7FE10572:2043/2056): the food comes out in a basket of its own, in the hand of the shopping bag;
    // the basket of the scene goes away with it and Browse gives back the carried one (0.40.14: the same basket).
    basket=Sims3.Gameplay.GlobalFunctions.CreateObjectOutOfWorld("OFB_FoodBasket",ProductVersion.BaseGame)as GameObject;if(basket==null)return false;
    basket.SetHiddenFlags(HiddenFlags.Everything);basket.SetPosition(actor.Position);basket.AddToWorld();
    bool carried=visit.BasketCount>0&&CustomerBasket.Food(visit);if(visit.BasketCount>0)CustomerBasket.RemoveCarry(visit);
    // Whoever already carries the basket keeps it hanging until the food comes out: the one of the scene lies tilted
    // before its cue. The scene occupies the hand, this one only follows it.
    if(carried){hanging=Sims3.Gameplay.GlobalFunctions.CreateObjectOutOfWorld(CustomerBasket.Factory(false,CustomerBasket.Basket),ProductVersion.BaseGame)as CustomerBag;if(hanging!=null){hanging.SetHiddenFlags(HiddenFlags.Everything);hanging.SetPosition(actor.Position);hanging.AddToWorld();TransformParentingReturnCode hung=Slots.AttachToSlot(hanging.ObjectId,actor.ObjectId,(uint)Sim.ContainmentSlots.RightHand,false);if(hung==TransformParentingReturnCode.Success){hanging.ApplyGrade(CustomerBasket.Basket,false);hanging.SetHiddenFlags(HiddenFlags.Nothing);}else hanging.Destroy();Bootstrap.Trace("FOOD_BASKET_HANGING; hung="+hung+"; onSim="+(!hanging.HasBeenDestroyed&&hanging.Parent==actor));}}
    if(!ClothingAnimationHandoff.Idle(actor,generation))return false;
    // In the hand before the scene starts: an object parented in the middle of its clip loses it and stays at rest.
    object held=actor.GetContainedObject(Sim.ContainmentSlots.RightHand);if(held!=null&&held!=hanging)return false;
    if(!basket.ParentToSlot(actor,Sim.ContainmentSlots.RightHand)){if(hanging==null||hanging.HasBeenDestroyed)return false;hanging.Destroy();hanging=null;Bootstrap.Trace("FOOD_BASKET_HANGING; gave way");if(!basket.ParentToSlot(actor,Sim.ContainmentSlots.RightHand))return false;}
    basket.SetHiddenFlags(HiddenFlags.Everything);
    owner.AcquireStateMachine("ElanvrOFBFoodDisplay"+kind+(actor.SimDescription.Child?"Child":""));driver=owner.mCurrentStateMachine;driver.SetActor("x",actor);driver.SetActor("basket",basket);if(kind=="Case")driver.SetActor("display",display);if(stool!=null)driver.SetActor("stool",stool);
    driver.AddPersistentSynchronousScriptEventHandler(101,delegate(StateMachineClient sm,IEvent ev){
     if(basket!=null&&!basket.HasBeenDestroyed&&basket.Parent==actor){basket.SetHiddenFlags(HiddenFlags.Nothing);if(hanging!=null&&!hanging.HasBeenDestroyed)hanging.SetHiddenFlags(HiddenFlags.Everything);Bootstrap.Trace("FOOD_BASKET; customer="+visit.SimId+"; display="+kind+"; basket="+visit.BasketCount);}});
    driver.EnterState("x","Enter");driver.RequestState(true,"x","Start");return Bootstrap.Ready&&generation==Bootstrap.Generation&&RestaurantAnimationBridge.Exit(actor,driver,generation)&&(merchandise==display||merchandise.Parent==display);
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Grocery display animation",ex);return false;}
   finally{
    if(claimed&&display!=null&&display.AnimationUser==visit.SimId)display.AnimationUser=0;
    if(driver!=null){ClothingAnimationHandoff.Forget(actor,driver);if(Bootstrap.Ready&&generation==Bootstrap.Generation){driver.RemoveAllEventHandlers();driver.Dispose();}owner.mCurrentStateMachine=null;}
    if(hanging!=null&&!hanging.HasBeenDestroyed&&Bootstrap.Ready&&generation==Bootstrap.Generation){hanging.SetHiddenFlags(HiddenFlags.Everything);if(hanging.Parent!=null)hanging.UnParent();hanging.Destroy();}
    if(basket!=null&&!basket.HasBeenDestroyed&&Bootstrap.Ready&&generation==Bootstrap.Generation){basket.SetHiddenFlags(HiddenFlags.Everything);if(basket.Parent!=null)basket.UnParent();basket.Destroy();}
    if(stool!=null&&!stool.HasBeenDestroyed&&Bootstrap.Ready&&generation==Bootstrap.Generation)stool.Destroy();
   }
  }
 }
}
