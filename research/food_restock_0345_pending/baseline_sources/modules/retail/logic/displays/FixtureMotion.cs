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
  public static bool Pick(InteractionInstance owner,VisitData visit,GameObject merchandise)
  {

#if GAME
   if(SmallPetRetail.Habitat(merchandise))return true;
#endif
   ShopDisplay display=merchandise==null?null:merchandise.Parent as ShopDisplay;string kind=Kind(display);if(visit.BasketCount>0)return true;if(kind==null)return BusinessSoloScene.Play(owner,visit.Sim,"Buy"+BusinessSoloScene.Height(visit.Sim,merchandise));
   Sim actor=visit.Sim;int generation=Bootstrap.Generation;StateMachineClient driver=null;ClothingStepStool stool=null;bool claimed=false;
   try{
    if(display.AnimationUser!=0||display.InUse)return false;display.AnimationUser=visit.SimId;claimed=true;if(!actor.RouteToSlotAndCheckInUse(display,Slot.RoutingSlot_0))return false;
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||display.HasBeenDestroyed||merchandise.Parent!=display)return false;
    if(kind=="Low"&&actor.SimDescription.Child){stool=Sims3.Gameplay.GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBClothingStepStool",ProductVersion.BaseGame)as ClothingStepStool;if(stool==null)return false;stool.ActorId=visit.SimId;stool.Origin=actor.Position;stool.Forward=actor.ForwardVector;stool.SetPosition(actor.Position);stool.SetForward(actor.ForwardVector);stool.AddToWorld();}
    if(!ClothingAnimationHandoff.Idle(actor,generation))return false;owner.AcquireStateMachine("ElanvrOFBFoodDisplay"+kind+(actor.SimDescription.Child?"Child":""));driver=owner.mCurrentStateMachine;driver.SetActor("x",actor);if(kind=="Case")driver.SetActor("display",display);if(stool!=null)driver.SetActor("stool",stool);
    driver.EnterState("x","Enter");driver.RequestState(true,"x","Start");return Bootstrap.Ready&&generation==Bootstrap.Generation&&RestaurantAnimationBridge.Exit(actor,driver,generation)&&merchandise.Parent==display;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Grocery display animation",ex);return false;}
   finally{
    if(claimed&&display!=null&&display.AnimationUser==visit.SimId)display.AnimationUser=0;
    if(driver!=null){ClothingAnimationHandoff.Forget(actor,driver);if(Bootstrap.Ready&&generation==Bootstrap.Generation){driver.RemoveAllEventHandlers();driver.Dispose();}owner.mCurrentStateMachine=null;}
    if(stool!=null&&!stool.HasBeenDestroyed&&Bootstrap.Ready&&generation==Bootstrap.Generation)stool.Destroy();
   }
  }
 }
}
