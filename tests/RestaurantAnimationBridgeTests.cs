using System;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;

class RestaurantAnimationBridgeTests
{
 static int checks;
 static void Check(bool value,string why){if(!value)throw new Exception(why);checks++;}
 static void Main(string[] args)
 {
  StateMachineClient.Load(args[0]);
  Sim sim=new Sim();StateMachineClient driver=new StateMachineClient{Name="OwnedScene"};
  Check(RestaurantAnimationBridge.Exit(sim,driver,Bootstrap.Generation),"normal handoff completes");
  Check(sim.Standing.OriginAlive&&sim.Standing.Calls==1,"posture sees a live outgoing driver");
  Check(driver.Phases.Count==1&&driver.Phases[0]=="Exit","native bridge requests real scene Exit exactly once");
  Check(sim.BridgeOrigin.Driver==sim.Standing.CurrentStateMachine,"next animation starts from native posture");
  Check(!driver.Disposed&&!driver.ResetCalled,"handoff does not reset or dispose a live bridge");
  sim=new Sim();driver=new StateMachineClient();Bootstrap.Ready=false;
  Check(!RestaurantAnimationBridge.Exit(sim,driver,Bootstrap.Generation)&&driver.Phases.Count==0,"shutdown cannot issue a transition");Bootstrap.Ready=true;
  Check(!RestaurantAnimationBridge.Exit(sim,driver,Bootstrap.Generation-1)&&driver.Phases.Count==0,"stale world cannot issue a transition");
  sim.Posture=new TestPosture(sim);var sitting=sim.Posture;
  Check(RestaurantAnimationBridge.Exit(sim,driver,Bootstrap.Generation)&&sitting.Calls==0&&sim.Posture==sitting,"non-sitting posture (carry) exits scene without forced standing or Idle");
  // 0.36.15: a seated diner returns to the chair's own sitting idle through the native bridge (as Sim.LoopIdle), never left without animation.
  sim=new Sim();driver=new StateMachineClient{Name="SeatedScene"};var chair=new Sims3.Gameplay.ActorSystems.SittingPosture(sim){Container=new GameObject()};sim.Posture=chair;
  Check(RestaurantAnimationBridge.Exit(sim,driver,Bootstrap.Generation)&&chair.Calls==1&&chair.OriginAlive&&sim.Posture==chair,"seated diner bridges into the chair's sitting idle while the scene driver is alive");
  Check(driver.Phases.Count==1&&driver.Phases[0]=="Exit"&&sim.IdleReturns==1&&sim.BridgeOrigin.Driver==chair.CurrentStateMachine,"seated Exit requested once; next animation starts from the sitting posture");
  sim=new Sim();driver=new StateMachineClient();chair=new Sims3.Gameplay.ActorSystems.SittingPosture(sim){Container=new GameObject()};sim.Posture=chair;sim.Exits=ExitReason.UserCanceled;
  Check(RestaurantAnimationBridge.Exit(sim,driver,Bootstrap.Generation)&&chair.Calls==0,"cancelled seated diner never waits on the sitting idle");
  sim=new Sim();driver=new StateMachineClient();chair=new Sims3.Gameplay.ActorSystems.SittingPosture(sim);sim.Posture=chair;
  Check(RestaurantAnimationBridge.Exit(sim,driver,Bootstrap.Generation)&&chair.Calls==0,"seat without a chair object keeps the posture");
  sim=new Sim();driver=new StateMachineClient();sim.Standing.CurrentStateMachine=null;
  Check(RestaurantAnimationBridge.Exit(sim,driver,Bootstrap.Generation)&&sim.Standing.Calls==0,"missing posture controller never calls StopAllAnimation");
  sim=new Sim();driver=new StateMachineClient();sim.Exits=ExitReason.UserCanceled;
  Check(RestaurantAnimationBridge.Exit(sim,driver,Bootstrap.Generation)&&sim.Standing.Calls==0,"cancellation releases scene without forcing idle");
  sim=new Sim();driver=new StateMachineClient();sim.Standing.ThrowBeforeConsume=true;bool threw=false;
  try{RestaurantAnimationBridge.Exit(sim,driver,Bootstrap.Generation);}catch(WouldBlock){threw=true;}
  Check(threw&&sim.BridgeOrigin==null&&!driver.Disposed,"failed yielding request leaves no disposed-driver origin");
  sim=new Sim();driver=new StateMachineClient();sim.Standing.DuringIdle=delegate{Bootstrap.Generation++;};int gen=Bootstrap.Generation;
  Check(!RestaurantAnimationBridge.Exit(sim,driver,gen)&&sim.IdleReturns==0,"world change during idle cannot publish stale bridge");Bootstrap.Generation=gen;
  sim=new Sim();driver=new StateMachineClient();Sim changed=sim;sim.Standing.DuringIdle=delegate{changed.Posture=new TestPosture(changed);};
  Check(!RestaurantAnimationBridge.Exit(sim,driver,Bootstrap.Generation)&&sim.IdleReturns==0,"posture changed during yield is preserved");

  for(int i=0;i<12;i++){
   sim=new Sim();
   using(var order=new RestaurantOrderScene(sim,i%2==1)){
    order.Initialize();driver=StateMachineClient.Last;Check(order.Play(),"real take-order wrapper completes repeated use "+i);
    Check(sim.Standing.OriginAlive&&sim.IdleReturns==1&&!driver.Disposed,"waiter returns to native pose before scene disposal "+i);
    Check(driver.Phases.Count==2&&driver.Phases[0]=="Start"&&driver.Phases[1]=="Exit","take-order phases remain finite "+i);
   }
   Check(driver.Disposed&&!sim.IsHoldingAnything(),"take-order own props released "+i);
   Check(sim.BridgeOrigin.Driver!=driver,"no outgoing scene reference survives order cleanup "+i);
  }
  for(int child=0;child<2;child++){
   sim=new Sim();sim.SimDescription.Child=child==1;
   using(var menu=new RestaurantMenuScene(sim)){
    menu.Initialize();driver=StateMachineClient.Last;Check(menu.Play("Begin")&&menu.Play("Read")&&menu.Play("End"),"real standing menu closes "+child);
    Check(driver.Phases[driver.Phases.Count-1]=="Exit"&&sim.IdleReturns==1,"menu now requests Exit before Dispose "+child);
   }Check(driver.Disposed&&!sim.IsHoldingAnything(),"menu cleanup frees hand "+child);
  }
  sim=new Sim();using(var order=new RestaurantOrderScene(sim,false)){
   order.Initialize();Sim canceled=sim;StateMachineClient.AfterPhase=delegate(string p){if(p=="Start")canceled.Exits=ExitReason.UserCanceled;};
   Check(!order.Play()&&sim.IdleReturns==0,"mid-order cancel does not force successful posture transition");
  }StateMachineClient.AfterPhase=null;Check(!sim.IsHoldingAnything(),"cancel still releases own props");

  for(int high=0;high<2;high++){
   sim=new Sim();var party=new RestaurantParty();var tray=new RestaurantTray{Dome=new GameObject()};tray.Dome.ParentToSlot(tray,RestaurantTray.DomeSlot);tray.ParentToSlot(sim,Sim.ContainmentSlots.RightHand);int placed=0;
   RestaurantTrayCarry.Releases=0;
   StateMachineClient.OnAcquire=delegate(string n){Check(RestaurantTrayCarry.Releases==0,"carry remains alive during yielding Acquire");};
   GlobalFunctions.OnCreate=delegate(string n){Check(RestaurantTrayCarry.Releases==0,"carry remains alive while helpers load");};
   StateMachineClient.OnBind=delegate(string n){Check(RestaurantTrayCarry.Releases==0,"carry remains alive until every actor is bound");};
   StateMachineClient.AfterPhase=delegate(string p){if(p=="Start")Check(RestaurantTrayCarry.Releases==1,"carry released immediately before Start");};
   using(var scene=new RestaurantScene(sim,party,delegate{return true;})){
    Check(scene.Serve(tray,high==1,delegate{placed++;}),"real serving wrapper completes "+high);
    Check(placed==1&&sim.Standing.OriginAlive,"placement event stays exactly once, idle before disposal "+high);
   }
   Check(!tray.HasBeenDestroyed&&party.SceneHelpers.Count==0,"serving preserves persistent tray and clears own helpers "+high);
   StateMachineClient.OnAcquire=null;StateMachineClient.OnBind=null;GlobalFunctions.OnCreate=null;StateMachineClient.AfterPhase=null;
  }
  sim=new Sim();var retained=new RestaurantTray{Dome=new GameObject()};retained.Dome.ParentToSlot(retained,RestaurantTray.DomeSlot);retained.ParentToSlot(sim,Sim.ContainmentSlots.RightHand);RestaurantTrayCarry.Releases=0;
  GlobalFunctions.OnCreate=delegate(string n){throw new WouldBlock();};bool helperFailed=false;
  try{using(var scene=new RestaurantScene(sim,new RestaurantParty(),delegate{return true;})){scene.Serve(retained,false,delegate{});}}catch(WouldBlock){helperFailed=true;}finally{GlobalFunctions.OnCreate=null;}
  Check(helperFailed&&RestaurantTrayCarry.Releases==0&&sim.GetObjectInRightHand()==retained&&!retained.HasBeenDestroyed,"failed helper preparation never drops carry or persistent tray");
  // 0.36.12: pickup hands over to the carry overlay on its last frame, before the standing bridge.
  // 0.36.13: the pickup scene driver is disposed without Reset (a reset cancels the carry overlay).
  sim=new Sim();var counter=new RestaurantTray{Dome=new GameObject()};counter.Dome.ParentToSlot(counter,RestaurantTray.DomeSlot);RestaurantTrayCarry.Enters=0;StateMachineClient pickupDriver=null;Sim picker=sim;
  RestaurantTrayCarry.OnEnter=delegate{pickupDriver=StateMachineClient.Last;Check(pickupDriver.Phases.Count==1&&pickupDriver.Phases[0]=="Start","carry overlay enters on the last pickup frame, before Exit");Check(picker.GetObjectInRightHand()==null,"helper tray leaves the hand before the real tray");};
  using(var scene=new RestaurantScene(sim,new RestaurantParty(),delegate{return true;})){Check(scene.PickUp(counter),"real pickup wrapper completes");Check(pickupDriver!=null&&pickupDriver.Phases[pickupDriver.Phases.Count-1]=="Exit"&&sim.IdleReturns==1,"standing bridge still runs after the carry overlay");}
  RestaurantTrayCarry.OnEnter=null;Check(RestaurantTrayCarry.Enters==1&&sim.GetObjectInRightHand()==counter&&!counter.HasBeenDestroyed,"real tray stays in hand after the helpers are cleared");
  Check(pickupDriver.Disposed&&!pickupDriver.ResetCalled,"pickup scene driver disposed without Reset, so the carry overlay survives");
  sim=new Sim();counter=new RestaurantTray{Dome=new GameObject()};counter.Dome.ParentToSlot(counter,RestaurantTray.DomeSlot);RestaurantTrayCarry.EnterResult=false;
  StateMachineClient failedDriver=null;RestaurantTrayCarry.OnEnter=delegate{failedDriver=StateMachineClient.Last;};
  using(var scene=new RestaurantScene(sim,new RestaurantParty(),delegate{return true;})){Check(!scene.PickUp(counter),"failed carry entry fails the pickup");}
  RestaurantTrayCarry.OnEnter=null;Check(failedDriver!=null&&failedDriver.Disposed&&failedDriver.ResetCalled,"without a carry overlay the scene driver is still reset");
  RestaurantTrayCarry.EnterResult=true;Check(sim.GetObjectInRightHand()==null&&!counter.HasBeenDestroyed,"failed handoff leaves no helper in hand and keeps the real tray");
  Console.WriteLine("Restaurant animation bridge PASS; checks="+checks+"; native_game_executed=false");
 }
}
