using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 // Each half is a real queue head. A nested synchronous child cannot take
 // part in StartSync, which inspects the partner's RunningInteraction.
 public sealed class RestaurantPeerCycle
 {
  public RestaurantParty Party;public RestaurantDiner Diner;public RestaurantTask Task;
  public Sim Initiator,Receiver;public InteractionInstance Master,Partner;
  public StaffJob WorkerRole;
  public int Generation=Bootstrap.Generation;public bool Released,Success,PartnerActive;
  public bool Live{get{return !Released&&Bootstrap.Ready&&Generation==Bootstrap.Generation&&RestaurantFlow.IsLive(Party)&&!Diner.Removed&&Initiator!=null&&!Initiator.HasBeenDestroyed&&Receiver!=null&&!Receiver.HasBeenDestroyed&&RestaurantFlow.OwnsAction(Party,Master)&&RestaurantFlow.AssignedTo(Party.Business,(Task==RestaurantTask.TipServer?Receiver:Initiator).SimDescription.SimDescriptionId,WorkerRole);}}
  public bool Allows(Sim a,Sim b){return Live&&(a==Initiator&&b==Receiver||a==Receiver&&b==Initiator);}
 }
 public static class RestaurantPeers
 {
  private static readonly List<RestaurantPeerCycle> Cycles=new List<RestaurantPeerCycle>();
  public static bool HasPending(RestaurantParty p){foreach(RestaurantPeerCycle c in Cycles)if(c.Party==p&&!c.Released)return true;return false;}
  public static bool Reserved(ulong id){foreach(RestaurantPeerCycle c in Cycles)if(!c.Released&&(c.Initiator.SimDescription.SimDescriptionId==id||c.Receiver.SimDescription.SimDescriptionId==id))return true;return false;}
  public static bool Drop(RestaurantParty p,RestaurantDiner d,Sim waiter){return Dispatch(p,d,waiter,d==null?null:d.Sim,RestaurantTask.DropTray,StaffJob.Waiter);}
  public static bool Tip(RestaurantParty p,RestaurantDiner d,Sim waiter){return Dispatch(p,d,d==null?null:d.Sim,waiter,RestaurantTask.TipServer,StaffJob.Waiter);}
  public static bool Greet(RestaurantParty p,RestaurantDiner d,Sim host){return Dispatch(p,d,host,d==null?null:d.Sim,RestaurantTask.Greet,StaffJob.Host);}
  public static bool Catch(RestaurantParty p,RestaurantDiner d,Sim worker,StaffJob role){return Dispatch(p,d,worker,d==null?null:d.Sim,RestaurantTask.CatchDiner,role);}
  private static bool Dispatch(RestaurantParty p,RestaurantDiner d,Sim a,Sim b,RestaurantTask task,StaffJob role)
  {
   if(d==null||a==null||b==null||a==b||a.InteractionQueue==null||b.InteractionQueue==null||!RestaurantFlow.IsLive(p)||HasPending(p)||Reserved(a.SimDescription.SimDescriptionId)||Reserved(b.SimDescription.SimDescriptionId))return false;
   // 0.36.10: standing scenes (handshake, lecture) never take a seated receiver,
   // and their dispatch must not release that diner's table wait.
   if((task==RestaurantTask.Greet||task==RestaurantTask.CatchDiner)&&b.Posture is Sims3.Gameplay.ActorSystems.SittingPosture){RestaurantDiagnostics.Event(p,"PEER_SKIPPED_SEATED_RECEIVER "+task,d);return false;}
   RestaurantPeerCycle c=new RestaurantPeerCycle{Party=p,Diner=d,Initiator=a,Receiver=b,Task=task,WorkerRole=role};
   InteractionDefinition definition=task==RestaurantTask.Greet?(InteractionDefinition)new RestaurantGreeting.Definition(c):new RestaurantPeerAction.Definition(c,true);
   c.Master=definition.CreateInstance(b,a,new InteractionPriority(a.IsSelectable?InteractionPriorityLevel.UserDirected:InteractionPriorityLevel.CriticalNPCBehavior),false,true);
   if(c.Master==null)return false;RestaurantNative.FinishWait(p,d.Sim);Cycles.Add(c);RestaurantFlow.RegisterAction(p,task==RestaurantTask.DropTray?null:d,task,c.Master);
   bool added=false;try{added=a.InteractionQueue.Add(c.Master);return added;}finally{if(!added)Release(c);}
  }
  public static void Release(RestaurantPeerCycle c)
  {
   if(c==null||c.Released)return;c.Released=true;Cycles.Remove(c);
   if(c.Task==RestaurantTask.TipServer&&!c.Success&&c.Generation==Bootstrap.Generation){c.Diner.TipAttempts++;c.Diner.NextTip=Bootstrap.Now+2;if(c.Diner.TipAttempts>=2)c.Diner.TipAnimationDone=true;}
   RestaurantFlow.Completed(c.Party,c.Task==RestaurantTask.DropTray?null:c.Diner,c.Task,c.Success,c.Master);
  }
  public static void Cancel(RestaurantParty p)
  {foreach(RestaurantPeerCycle c in new List<RestaurantPeerCycle>(Cycles))if(c.Party==p){c.Released=true;Cycles.Remove(c);foreach(InteractionInstance action in new InteractionInstance[]{c.Master,c.Partner})if(action!=null&&action.InstanceActor!=null&&action.InstanceActor.InteractionQueue!=null)action.InstanceActor.InteractionQueue.CancelInteraction(action,false);}}
  public static void Stop(){foreach(RestaurantPeerCycle c in new List<RestaurantPeerCycle>(Cycles)){c.Released=true;}Cycles.Clear();}
  public static bool Tips(BusinessSession session,RestaurantParty p)
  {
   if(!RestaurantService.Handles(p))return false;bool pending=HasPending(p);
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&d.TipHandled&&d.TipAmount>0&&!d.TipAnimationDone){
    pending=true;if(Bootstrap.Now<d.NextTip||HasPending(p))continue;
    Sim waiter=RestaurantFlow.WorkerById(session,StaffJob.Waiter,d.TipServerId!=0?d.TipServerId:p.WaiterId);
    if(waiter==null){if(d.NextTip==0)d.NextTip=Bootstrap.Now+15;else if(Bootstrap.Now>=d.NextTip){d.TipAnimationDone=true;RestaurantDiagnostics.Event(p,"TIP_SERVER_UNAVAILABLE: no transfer",d);}continue;}
    Tip(p,d,waiter);
   }return pending;
  }
 }
 // The original Show-To-Table social uses the shared handshake repertoire.
 // Keep native SocialInteractionA routing, both queue heads and facing. The
 // generic restaurant peer route is not a replacement for social placement.
 public sealed class RestaurantGreeting:OriginalBusinessSocial,IPreventSocialization,Sims3.Gameplay.Interfaces.IInteractionPreventsRoutingWithUmbrellaSometimes
 {
  // 0.36.29: restaurant work keeps the umbrella closed on its routes (native Umbrella.ShouldStartUsingUmbrella).
  public bool CanStartUsingUmbrella(){return false;}
  [DoesntRequireTuning]public new sealed class Definition:SocialInteractionA.Definition
  {
   [Persistable(false)]public RestaurantPeerCycle Cycle;
   public Definition():base("Chat",new string[0],null,false){}public Definition(RestaurantPeerCycle c):this(){Cycle=c;}
   protected override string GetInteractionName(Sim a,Sim b,InteractionObjectPair p){return OFBLocalization.Text("Pedir mesa");}
   protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){RestaurantGreeting action=new RestaurantGreeting();action.Init(ref p);return action;}
   protected override bool Test(Sim a,Sim b,bool auto,ref GreyedOutTooltipCallback tip){return Cycle!=null&&Cycle.Allows(a,b);}
  }
  private RestaurantPeerCycle Cycle{get{Definition d=InteractionDefinition as Definition;return d==null?null:d.Cycle;}}
  public RestaurantParty Party{get{return Cycle==null?null:Cycle.Party;}}
  public bool SocializationAllowed(Sim a,Sim b){return Cycle!=null&&Cycle.Allows(a,b);}
  public string GreyedOutTooltipText(Sim a,Sim b){return OFBLocalization.Text("Está atendiendo una interacción del restaurante.");}
  protected override float OriginalSeparation{get{return RestaurantRules.GreetSeparation(Target!=null&&Target.SimDescription.Child);}}
  protected override SocialInteractionB CreateSocialB(InteractionDefinition definition){SocialInteractionB receiver=base.CreateSocialB(definition);RestaurantPeerCycle c=Cycle;if(c!=null){c.Partner=receiver;c.PartnerActive=receiver!=null;}return receiver;}
  private bool Current(){RestaurantPeerCycle c=Cycle;return c!=null&&c.Live&&Actor==c.Initiator&&Target==c.Receiver&&Actor.LotCurrent==Target.LotCurrent;}
  protected override bool Run()
  {
   RestaurantPeerCycle c=Cycle;if(c==null)return false;RestaurantFlow.SetRunning(c.Party,this,true);
   try{
    if(!Current())return false;
    // Like the native social put-away (SocialInteractionA.PutAwayUmbrellaIfNecessary): both Sims.
    RestaurantNative.FoldUmbrella(Actor);RestaurantNative.FoldUmbrella(Target);
    if(Actor.IsHoldingAnything()||Target.IsHoldingAnything())return false;
    RestaurantDiagnostics.Event(c.Party,"HOST_GREETING_NATIVE_BEGIN",c.Diner);
    bool completed=OriginalScene(delegate{return Current()?"Handshake":null;},null);
    c.Success=completed&&Current();RestaurantDiagnostics.Event(c.Party,"HOST_GREETING_NATIVE_END success="+c.Success,c.Diner);return c.Success;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("RestaurantGreeting",ex);return false;}
   finally{RestaurantFlow.SetRunning(c.Party,this,false);RestaurantPeers.Release(c);}
  }
  public override void Cleanup(){try{RestaurantPeers.Release(Cycle);}finally{base.Cleanup();}}
 }
 public sealed class RestaurantPeerAction:Interaction<Sim,Sim>,IPreventSocialization,Sims3.Gameplay.Interfaces.IInteractionPreventsRoutingWithUmbrellaSometimes
 {
  // 0.36.29: restaurant work keeps the umbrella closed on its routes (native Umbrella.ShouldStartUsingUmbrella).
  public bool CanStartUsingUmbrella(){return false;}
  [DoesntRequireTuning]
  public sealed class Definition:InteractionDefinition<Sim,Sim,RestaurantPeerAction>
#if GAME
   // TS2: a zombie customer is greeted, orders and is served like anyone else. TS3 refuses Sim-targeted
   // interactions to zombies unless marked (Special_IsZombieForbidden; user-approved, 0.36.23).
   ,IZombieAllowedDefinition
#endif
  {
   [Persistable(false)]public RestaurantPeerCycle Cycle;public bool Master;
   public Definition(){}public Definition(RestaurantPeerCycle c,bool master){Cycle=c;Master=master;}
   protected override string GetInteractionName(Sim a,Sim b,InteractionObjectPair pair){return Cycle!=null&&Cycle.Task==RestaurantTask.Greet?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pedir mesa"):Cycle!=null&&Cycle.Task==RestaurantTask.DropTray?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Servir la mesa"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Dar y recibir propina");}
   protected override bool Test(Sim a,Sim b,bool auto,ref GreyedOutTooltipCallback tooltip){return Cycle!=null&&Cycle.Allows(a,b);}
  }
  private Definition Data{get{return InteractionDefinition as Definition;}}
  private RestaurantPeerCycle Cycle{get{return Data==null?null:Data.Cycle;}}
  public RestaurantParty Party{get{return Cycle==null?null:Cycle.Party;}}
  private bool Master{get{return Data!=null&&Data.Master;}}
  private bool Entered,Commodities,Linked;
  public override void Init(ref InteractionInstanceParameters p){base.Init(ref p);if(!Master&&Cycle!=null&&Cycle.Task==RestaurantTask.DropTray)PosturePreconditions=RestaurantSeatedPosture.Create(false);}
  public bool SocializationAllowed(Sim a,Sim b){return Cycle!=null&&Cycle.Allows(a,b);}
  public string GreyedOutTooltipText(Sim a,Sim b){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está atendiendo una interacción del restaurante.");}
  protected override bool Run()
  {
   RestaurantPeerCycle c=Cycle;bool done=false;
   if(Master&&c!=null)RestaurantFlow.SetRunning(c.Party,this,true);
   try{
    try{if(c!=null&&c.Live&&Actor.LotCurrent==Target.LotCurrent){RestaurantNative.FoldUmbrella(Actor);done=RunPair();}}
    catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("RestaurantPeer",ex);Actor.AddExitReason(ExitReason.SynchronizationFailed);}
    // Native finish may yield. Keep it out of every CLR finally handler.
    if(Linked&&Bootstrap.Ready&&c!=null&&c.Generation==Bootstrap.Generation){FinishLinkedInteraction(Master);WaitForSyncComplete();}
    return done;
   }finally{
    try{if(Linked){if(Master)Actor.AddExitReason(ExitReason.Finished);CopyExitReasonToLinkedInteraction();}if(Commodities)EndCommodityUpdates(done);if(Entered)StandardExit(false,false);}
    finally{LinkedInteractionInstance=null;if(Master&&c!=null){RestaurantTray tray=c.Party.Tray as RestaurantTray;if(c.Task==RestaurantTask.DropTray&&tray!=null){RestaurantTrayCarry.Release(Actor,tray);if(!c.Party.DropEffectApplied&&Bootstrap.Ready&&c.Generation==Bootstrap.Generation)RestaurantService.ReturnToKitchen(c.Party);}RestaurantFlow.SetRunning(c.Party,this,false);RestaurantPeers.Release(c);}}
   }
  }
  public override void Cleanup(){try{if(Master)RestaurantPeers.Release(Cycle);}finally{base.Cleanup();}}
  private bool Current(){return Cycle!=null&&Cycle.Live&&!Actor.HasExitReason(ExitReason.Default)&&(!Cycle.PartnerActive||!Target.HasExitReason(ExitReason.Default));}
  private bool RunPair()
  {
   RestaurantPeerCycle c=Cycle;
   if(Master){
    if(c.Task==RestaurantTask.DropTray){
     RestaurantTray tray=c.Party.Tray as RestaurantTray;RestaurantStove stove=c.Party.Kitchen as RestaurantStove;
     if(tray==null||stove==null||!RestaurantNative.IsSeated(c.Diner)||Actor.IsHoldingAnything()||!Actor.RouteToSlotAndCheckInUse(stove,RestaurantService.TrayRoute)||!Current())return false;
     Actor.SetForward(stove.GetForwardOfSlot(RestaurantService.TrayRoute));
     using(RestaurantScene pickup=new RestaurantScene(Actor,c.Party,Current)){if(!pickup.PickUp(tray))return false;}
     if(!RestaurantTrayCarry.Hold(Actor,tray))return false;
    }
    c.Partner=new Definition(c,false).CreateInstance(Actor,Target,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,true)as RestaurantPeerAction;
    if(c.Partner==null)return false;c.Partner.LinkedInteractionInstance=this;
    if(!Target.InteractionQueue.AddNext(c.Partner)){c.Partner.LinkedInteractionInstance=null;return false;}Linked=true;
    float gap=c.Task==RestaurantTask.DropTray?.9f:c.Task==RestaurantTask.TipServer?(Actor.SimDescription.Child?.7336f:.66015f):c.Task==RestaurantTask.Greet?RestaurantRules.GreetSeparation(Target.SimDescription.Child):.85f;
    Vector3 facing=-Target.ForwardVector;facing.y=0;if(facing.Length()<.01f)return false;facing.Normalize();Vector3 right=Vector3.CrossProduct(Vector3.UnitY,facing);
    Vector3 point=Target.Position+Target.ForwardVector*gap;if(c.Task==RestaurantTask.TipServer)point-=right*(Actor.SimDescription.Child?.00233f:-.0252f);
    if(c.Task==RestaurantTask.DropTray){if(!RestaurantService.RouteToDiner(Actor,c.Diner)||!Current())return false;}
    else{if(!Actor.RouteToPointRadialRange(point,.005f,.05f)||!Current())return false;Actor.SetForward(facing);}
    Actor.SynchronizationLevel=Sim.SyncLevel.Started;Actor.SynchronizationTarget=Target;Actor.SynchronizationRole=Sim.SyncRole.Initiator;
    if(!StartSync(true,false,null,0,false)||!Actor.WaitForSynchronizationLevelWithSimAndIgnoreSocialTest(Target,Sim.SyncLevel.Routed,30)||!Current())return false;
   }else{
    Linked=LinkedInteractionInstance==c.Master;c.PartnerActive=true;if(!Linked||!StartSync(false,false,null,0,false)||!c.Live)return false;
   }
   StandardEntry(false);Entered=true;BeginCommodityUpdates();Commodities=true;
   if(!Master){if(c.Task==RestaurantTask.DropTray&&!RestaurantNative.IsSeated(c.Diner))return false;Actor.SynchronizationLevel=Sim.SyncLevel.Routed;DoLoop(ExitReason.Default);return c.Success;}
   RestaurantDiagnostics.Event(c.Party,"PAIR_ROUTED "+c.Task,c.Diner);
   using(RestaurantScene scene=new RestaurantScene(Actor,c.Party,Current)){
    if(c.Task==RestaurantTask.Greet)c.Success=scene.Greet(Target)&&Current();
    else if(c.Task==RestaurantTask.DropTray)c.Success=scene.Drop(Target,c.Party.Tray as RestaurantTray,delegate{ApplyDrop(c);});
    else if(c.Task==RestaurantTask.TipServer)c.Success=scene.Tip(Target)&&Current()&&RestaurantAccounting.CompleteTip(c.Party,c.Diner,Target);
    else if(c.Task==RestaurantTask.CatchDiner){c.Success=scene.Lecture(Target)&&Current();if(c.Success){if(!c.Party.DashFineApplied){c.Party.DashFineApplied=true;c.Party.ExtraPenalty+=RestaurantRules.DineAndDashCaughtPenalty;}foreach(RestaurantDiner d in c.Party.Diners)d.TipHandled=d.TipAnimationDone=true;RestaurantAccounting.Manual(c.Party,Target);if(c.Party.Receipt.Completed){c.Party.DashStarted=-1;RestaurantService.SetStage(c.Party,RestaurantStage.Paid,RestaurantRules.FinalState);}}}
   }
   RestaurantDiagnostics.Event(c.Party,"PAIR_SCENE_END "+c.Task+"; success="+c.Success,c.Diner);return c.Success;
  }
  private static void ApplyDrop(RestaurantPeerCycle c)
  {
   if(!c.Live||c.Party.DropEffectApplied)return;c.Party.DropEffectApplied=true;c.Party.TrayDropped=true;
   foreach(RestaurantDiner d in c.Party.Diners){if(d.Plate!=null&&!d.Plate.HasBeenDestroyed&&!d.Served){if(d.Plate.Parent!=null)d.Plate.UnParent();d.Plate.Destroy();d.Plate=null;}d.Eaten=true;}
   Sim victim=c.Diner.Sim;if(victim!=null)victim.Motives.SetValue(CommodityKind.Hygiene,victim.Motives.GetValue(CommodityKind.Hygiene)-5);
   RestaurantCustomers.Change(c.Party,c.Diner,-100);RestaurantDiagnostics.Event(c.Party,"TRAY_DROPPED_AT_121: no meal charge",c.Diner);
  }
 }
}
