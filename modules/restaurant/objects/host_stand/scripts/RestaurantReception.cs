using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Routing;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public static class RestaurantReception
 {
  public delegate bool Validator();
  public static bool Tick(BusinessSession session,RestaurantParty party)
  {
   if(!party.ReceptionFlow)return false;
   if((party.Stage==RestaurantStage.WaitingHost||party.Stage==RestaurantStage.Reception)&&!AdvanceWait(session,party))return true;
   foreach(RestaurantDiner member in party.Diners)if(!member.Removed&&member.MenuDecision==3&&!RestaurantFlow.HasTask(party,member,RestaurantTask.BrowseMenu))RestaurantCustomers.Reject(session,party,member);
   if(party.ReservationReleased)return true;
   if(party.Stage==RestaurantStage.WaitingHost){
    bool present=true;foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&(!party.VisitorFlow||d.SimId==party.LeaderId)&&!d.AtPodium){present=false;if(!RestaurantFlow.HasTask(party,d,RestaurantTask.ArrivePodium)&&Bootstrap.Now>=d.NextAction)RestaurantNative.QueueReception(d.Sim,party.Podium,party,d,RestaurantTask.ArrivePodium);}
    // 0.40.5: a selectable Sim at the podium shows "Esperando a ser atendido" in its queue.
    foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&d.AtPodium&&d.Sim!=null&&d.Sim.IsSelectable&&!RestaurantFlow.HasTask(party,d,RestaurantTask.WaitHost)&&!RestaurantFlow.HasTask(party,d,RestaurantTask.ArrivePodium)&&Bootstrap.Now>=d.NextAction)RestaurantNative.QueueReception(d.Sim,party.Podium,party,d,RestaurantTask.WaitHost);
    if(!present)return true;
    if(party.PodiumQueued<=0){party.PodiumQueued=Bootstrap.Now;RestaurantDiagnostics.Event(party,"PODIUM_QUEUED",null);}
    if(!QueueHead(session,party))return true;
    Sim host=RestaurantFlow.Worker(session,StaffJob.Host);if(host==null||!RestaurantHostDuty.AtStation(host,party.Podium))return true;
    party.HostId=host.SimDescription.SimDescriptionId;party.HostReserved=true;party.Stage=RestaurantStage.Reception;
    RestaurantDiagnostics.Event(party,"RECEPTION_BEGIN",null);return true;
   }
   if(party.Stage==RestaurantStage.Reception){
    SimDescription desc=SimDescription.Find(party.HostId);Sim host=desc==null?null:desc.CreatedSim;
    if(host==null||host.LotCurrent!=session.Lot||!RestaurantFlow.AssignedTo(session.Business,party.HostId,StaffJob.Host)||EmployeeDuty.UrgentNeed(host)){party.HostReserved=false;party.Stage=RestaurantStage.WaitingHost;return true;}
    bool decided=true;
    foreach(RestaurantDiner d in party.Diners)if(!d.Removed){
     if(party.VisitorFlow&&d.SimId!=party.LeaderId)continue;
     if(!d.AtPodium){decided=false;if(!RestaurantFlow.HasTask(party,d,RestaurantTask.ArrivePodium)&&Bootstrap.Now>=d.NextAction)RestaurantNative.QueueReception(d.Sim,party.Podium,party,d,RestaurantTask.ArrivePodium);continue;}
     if(d.MenuDecision==3&&!RestaurantFlow.HasTask(party,d,RestaurantTask.BrowseMenu)){RestaurantCustomers.Reject(session,party,d);continue;}
     if(party.VisitorFlow)continue;
     if(!d.MenuReviewed){decided=false;if(RestaurantCustomers.WaitForHelp(session,party,d))continue;if(!RestaurantCustomers.SalesPending(d.Sim)&&!RestaurantFlow.HasTask(party,d,RestaurantTask.BrowseMenu)&&Bootstrap.Now>=d.NextAction)RestaurantNative.QueueReception(d.Sim,party.Podium,party,d,RestaurantTask.BrowseMenu);}
     if(d.FoodGuid==0)decided=false;
     // A confirmed modal choice may precede End/Cleanup. Let that exact
     // queue head release the menu before the host starts escorting anyone.
     if(RestaurantFlow.HasTask(party,d,RestaurantTask.BrowseMenu))decided=false;
    }
    if(party.ReservationReleased)return true;
    if(!decided)return true;
    if(party.VisitorFlow&&!party.SeatingReserved&&!RestaurantFlow.ReserveReception(session,party)){
     RestaurantDiner leader=RestaurantFlow.Member(party,party.LeaderId);if(leader!=null&&leader.Sim!=null)Bootstrap.Notify(leader.Sim,OFBLocalization.Text("No hay mesas disponibles para este grupo."),false);
     RestaurantDiagnostics.Event(party,"VISITOR_NO_SEATS",leader);RestaurantFlow.Release(session,party,false);return true;
    }
    if(party.VisitorFlow&&!party.HostWelcomed){
     RestaurantDiner leader=RestaurantFlow.Member(party,party.LeaderId);
     if(leader==null){foreach(RestaurantDiner member in party.Diners)if(!member.Removed){leader=member;break;}}
     if(leader!=null&&!RestaurantPeers.HasPending(party)&&Bootstrap.Now>=party.NextAction){RestaurantHostDuty.Release(host);RestaurantPeers.Greet(party,leader,host);}return true;
    }
    if(party.VisitorFlow)RestaurantFlow.StartEscort(party);else if(!RestaurantFlow.Reserve(session,party))return true;
    party.ReceptionComplete=true;party.EscortStarted=false;party.EscortArrived=false;party.EscortFailed=false;
    RestaurantHostDuty.Release(host);RestaurantNative.QueueHost(host,party);return true;
   }
   if(party.Stage==RestaurantStage.Seating&&party.ReceptionComplete){
    if(!party.HostCompleted&&!RestaurantFlow.HasTask(party,null,RestaurantTask.Host)){
     SimDescription desc=SimDescription.Find(party.HostId);Sim host=desc==null?null:desc.CreatedSim;
     if(host!=null&&!RestaurantFlow.ReservedWorker(party.HostId,true)&&RestaurantFlow.AssignedTo(session.Business,party.HostId,StaffJob.Host)){RestaurantHostDuty.Release(host);RestaurantNative.QueueHost(host,party);}
    }
    foreach(RestaurantDiner d in party.Diners)if(!d.Removed){
     if(!d.Followed&&!RestaurantFlow.HasTask(party,d,RestaurantTask.FollowHost)&&Bootstrap.Now>=d.NextAction)RestaurantNative.QueueReception(d.Sim,null,party,d,RestaurantTask.FollowHost);
     if(d.Followed&&party.EscortArrived&&!d.Seated&&!RestaurantFlow.HasTask(party,d,RestaurantTask.Seat)&&Bootstrap.Now>=d.NextAction)RestaurantNative.QueueSeat(party,d);
    }
    if(!party.AllSeated||!party.HostCompleted)return true;
   }
   return false;
  }
  // 7FDFFE55:2008 Queue - Get Next Person: the first selectable Sim in the
  // podium array, otherwise array[0]; the array is appended on arrival (2006).
  public static bool QueueHead(BusinessSession session,RestaurantParty party)
  {
   foreach(RestaurantParty other in session.DiningParties){
    if(other==party||other.ReservationReleased||!other.ReceptionFlow||other.Podium!=party.Podium)continue;
    // One person at a time: the host already taken this tick is not at station for anyone else.
    if(other.Stage==RestaurantStage.Reception&&other.HostReserved)return false;
    if(other.Stage==RestaurantStage.WaitingHost&&other.PodiumQueued>0&&QueuedBefore(other,party))return false;
   }
   return true;
  }
  static bool PodiumRouteFailed(RestaurantParty party)
  {foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&!d.AtPodium&&d.NativeFailures>0)return true;return false;}
  public static bool QueuedBefore(RestaurantParty a,RestaurantParty b)
  {
   if(a.PlayerParty!=b.PlayerParty)return a.PlayerParty;
   if(a.PodiumQueued!=b.PodiumQueued)return a.PodiumQueued<b.PodiumQueued;
   return a.Id<b.Id;
  }
  // 2004 polls in native 30-tick waits. Count completed waits, do not
  // consume a backlog when loading or when the simulator was suspended.
  public static bool AdvanceWait(BusinessSession session,RestaurantParty party)
  {
   if(!party.ReceptionWaitStarted){party.ReceptionWaitStarted=true;party.ReceptionNextWait=Bootstrap.Now+1;return true;}
   if(Bootstrap.Now<party.ReceptionNextWait)return true;party.ReceptionNextWait=Bootstrap.Now+1;
   bool social=RestaurantFlow.HasTask(party,RestaurantFlow.Member(party,party.LeaderId),RestaurantTask.Greet);
   if(social){if(RestaurantFlow.HasRunningTask(party,RestaurantTask.Greet))return true;if(++party.ReceptionSocialWaitCycles<10)return true;}
   // 2004 counts Local1 (45/150) only while the guest still waits in the podium
   // queue; once the host takes the party it follows the escort and 2007 removes
   // it from the queue. Pause (do not reset) while the host is receiving.
   else if(party.Stage==RestaurantStage.Reception&&party.HostReserved){party.ReceptionSocialWaitCycles=0;return true;}
   // 2004 adds to the queue and routes to the podium slot before its first poll:
   // walking in does not consume patience (a failed route attempt does start it).
   else if(party.Stage==RestaurantStage.WaitingHost&&party.PodiumQueued<=0&&!PodiumRouteFailed(party)){party.ReceptionSocialWaitCycles=0;return true;}
   else{party.ReceptionSocialWaitCycles=0;int limit=party.Business.PublicCommunity?45:150;if(++party.ReceptionWaitCycles<limit)return true;}
   RestaurantDiagnostics.Event(party,"RECEPTION_WAIT_EXPIRED",null);RestaurantFlow.Release(session,party,!party.PlayerParty);return false;
  }
  public static bool Arrive(Sim actor,RestaurantParty party,RestaurantDiner diner)
  {
   if(actor==null||party.Podium==null||party.Podium.HasBeenDestroyed)return false;
   int index=party.Diners.IndexOf(diner);Vector3 front=party.Podium.Position+party.Podium.ForwardVector*(1.2f+Math.Min(index,2)*.8f);
   return actor.RouteToPointRadialRange(front,.1f,.6f)&&actor.LotCurrent==party.Podium.LotCurrent&&(actor.Position-party.Podium.Position).Length()<=4;
  }
  public static bool Browse(Sim actor,RestaurantParty party,RestaurantDiner diner,Validator valid)
  {
   if(!diner.AtPodium||party.Stage!=RestaurantStage.Reception||!valid())return false;
   if((actor.IsSelectable||party.PlayerParty)&&(diner.MenuReviewed||diner.FoodGuid!=0)){
    diner.MenuReviewed=true;RestaurantDiagnostics.Event(party,"MENU_SELECTION_RESUMED",diner);return true;
   }
   using(RestaurantMenuScene scene=new RestaurantMenuScene(actor)){
    scene.Initialize();if(!scene.Play("Begin")||!valid())return false;
    if(!actor.IsSelectable&&!party.PlayerParty){
     if(!RestaurantCustomers.Begin(party,diner))return false;
     while(valid()&&diner.MenuDecision==1&&!RestaurantCustomers.Ready(party,diner)&&!RestaurantCustomers.Failed(party,diner)){
      if(RestaurantCustomers.NeedsHelp(party,diner))return false;
      if(!scene.Play("Read")||!valid())return false;RestaurantCustomers.Advance(party,diner);
     }
     if(!valid())return false;RestaurantCustomers.ChooseAndFinish(party,diner);
    }else{
     if(!scene.Play("Read")||!valid())return false;
     if(actor.IsSelectable)RestaurantMenuDialog.Choose(actor,party,diner,false);else if(RestaurantMenu.ChooseAutomatic(party,diner,0))diner.MenuReviewed=true;
    }
    bool current=valid();RestaurantDiagnostics.Event(party,"MENU_CLOSE_BEGIN current="+current+"; reviewed="+diner.MenuReviewed+"; guid="+diner.FoodGuid,diner);
    bool ended=current&&scene.Play("End");RestaurantDiagnostics.Event(party,"MENU_CLOSE_END played="+ended+"; reviewed="+diner.MenuReviewed+"; guid="+diner.FoodGuid,diner);return ended;
   }
  }
  public static bool Escort(Sim host,RestaurantParty party,Validator valid)
  {
   if(!party.ReceptionComplete||!RestaurantFlow.AssignedTo(party.Business,host.SimDescription.SimDescriptionId,StaffJob.Host))return false;
   if(RestaurantService.Handles(party))using(RestaurantScene welcome=new RestaurantScene(host,party,delegate{return valid();})){if(!welcome.Welcome())return false;}
   party.EscortStarted=true;party.EscortArrived=false;party.EscortFailed=false;
   bool arrived=host.RouteToObjectRadius(party.Table,1.5f);party.EscortArrived=arrived;party.EscortFailed=!arrived;
   if(!arrived)return false;double began=Bootstrap.Now;
   while(valid()&&!party.AllSeated){
    // Let the chair's native footprint push move the host before waiting for
    // the diner. Return-to-podium is deferred until BePushed has left the queue.
    if(EmployeeRouting.Pending(host)){RestaurantDiagnostics.NativeStep(party,null,host,"HOST_YIELD_FOR_SEATING");return true;}
    if(Bootstrap.Now-began>45)return false;
    if(host.WaitForExitReason(.5f,ExitReason.Default))return valid()&&EmployeeRouting.Pending(host);
   }
   return valid()&&party.AllSeated;
  }
  public static bool Follow(Sim actor,RestaurantParty party,RestaurantDiner diner,Validator valid)
  {
   if(diner==null||actor!=diner.Sim||diner.Chair==null||diner.Table==null||diner.Chair.HasBeenDestroyed||diner.Table.HasBeenDestroyed)return false;
   SimDescription desc=SimDescription.Find(party.HostId);Sim host=desc==null?null:desc.CreatedSim;if(host==null)return false;
   double began=Bootstrap.Now;
   while(valid()&&!party.EscortFailed&&(!party.EscortStarted||!host.IsRouting&&!party.EscortArrived))if(Bootstrap.Now-began>45||actor.WaitForExitReason(.5f,ExitReason.Default))return false;
   if(!valid()||party.EscortFailed)return false;
   // Native GroupingSituation.FollowLeader uses the leader's actual route
   // destination and unsubscribes its failure callback in finally. It creates
   // no social outing and does not teleport followers on a failed route.
   SimRoutingComponent routing=host.SimRoutingComponent;Vector3 destination=host.Position;
   if(host.IsRouting&&(routing==null||!routing.GetDestination(out destination)||destination==Vector3.Invalid))return false;
   // The engine event uses its own delegate type; a local method holder avoids
   // leaking that subscription when route execution is cancelled or reset.
   RestaurantLeaderRouteObserver observer=new RestaurantLeaderRouteObserver();
   bool following=host.IsRouting&&!party.EscortArrived,reached=true;
   try{
    if(following){if(routing!=null)routing.OnRouteActionsFinished+=observer.Finished;reached=actor.RouteToPointRadialRange(destination,.5f,2.5f);}
   }finally{if(following&&routing!=null)routing.OnRouteActionsFinished-=observer.Finished;}
   if(!reached||!valid()||observer.Failed||party.EscortFailed){RestaurantDiagnostics.NativeStep(party,diner,actor,"FOLLOW_LEADER_REFUSED reached="+reached+"; leaderFailed="+observer.Failed+"; escortFailed="+party.EscortFailed);return false;}
   while(valid()&&!party.EscortFailed&&!party.EscortArrived)if(Bootstrap.Now-began>45||actor.WaitForExitReason(.5f,ExitReason.Default))return false;
   if(!valid()||party.EscortFailed||!party.EscortArrived)return false;
   // The host waits on whichever side of the table his route found. A diner
   // must approach their own reserved chair, not repeatedly the host's point
   // (which can be across a table or in the adjoining room).
   bool approach=actor.RouteToObjectRadius(diner.Chair,1.25f);
   bool lot=actor.LotCurrent==diner.Chair.LotCurrent,room=actor.RoomId==diner.Chair.RoomId;
   float distance=(actor.Position-diner.Chair.Position).Length();
   RestaurantDiagnostics.NativeStep(party,diner,actor,"FOLLOW_SEAT_APPROACH reached="+approach+"; sameLot="+lot+"; sameRoom="+room+"; distance="+distance+"; current="+valid());
   return approach&&valid()&&!party.EscortFailed&&lot&&room&&distance<=3;
  }
 }
 internal sealed class RestaurantLeaderRouteObserver
 {public bool Failed;public void Finished(GameObject obj,bool success){Failed|=!success;}}
 internal sealed class RestaurantMenuScene:IDisposable
 {
  private Sim mActor;private StateMachineClient mDriver;private BusinessAnimationProp mMenu;private int mGeneration;
  public RestaurantMenuScene(Sim actor){mActor=actor;mGeneration=Bootstrap.Generation;}
  public void Initialize()
  {
   try{
    if(mActor.IsHoldingAnything())throw new InvalidOperationException("El comensal necesita una mano libre para la carta.");
    mMenu=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBPropRestaurantMenu",ProductVersion.BaseGame)as BusinessAnimationProp;
    if(mMenu==null)throw new InvalidOperationException("No se pudo crear la carta original.");
    mMenu.SetHiddenFlags(HiddenFlags.Everything);mMenu.AddToWorld();
    if(!mMenu.ParentToSlot(mActor,Sim.ContainmentSlots.RightHand))throw new InvalidOperationException("No se pudo anclar la carta.");
    string graph="ElanvrOFBRestaurantBrowse"+(mActor.SimDescription.Child?"Child":"");mDriver=StateMachineClient.Acquire(mActor,graph);mDriver.SetActor("x",mActor);mDriver.SetActor("menu",mMenu);
    mDriver.AddPersistentSynchronousScriptEventHandler(101,delegate(StateMachineClient sm,IEvent e){mMenu.SetHiddenFlags(HiddenFlags.Nothing);});
    mDriver.AddPersistentSynchronousScriptEventHandler(102,delegate(StateMachineClient sm,IEvent e){mMenu.SetHiddenFlags(HiddenFlags.Everything);});
    mDriver.EnterState("x","Enter");
   }catch{Dispose();throw;}
  }
  public bool Play(string phase){if(!Bootstrap.Ready||mGeneration!=Bootstrap.Generation||mActor.HasBeenDestroyed)return false;mDriver.RequestState(true,"x",phase);if(!Bootstrap.Ready||mGeneration!=Bootstrap.Generation||mActor.HasExitReason(ExitReason.Canceled|ExitReason.RouteFailed))return false;return phase!="End"||RestaurantAnimationBridge.Exit(mActor,mDriver,mGeneration);}
  public void Dispose()
  {
   StateMachineClient driver=mDriver;mDriver=null;
   try{if(driver!=null){try{driver.Reset();}finally{driver.Dispose();}}}
   finally{if(mMenu!=null&&!mMenu.HasBeenDestroyed){if(mMenu.Parent!=null)mMenu.UnParent();mMenu.Destroy();}mMenu=null;}
  }
 }
}
