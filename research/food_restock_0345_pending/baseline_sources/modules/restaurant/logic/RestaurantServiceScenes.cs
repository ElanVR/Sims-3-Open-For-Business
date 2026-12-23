using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public sealed class RestaurantScene:IDisposable
 {
  public delegate bool Validator();
  public delegate void Placement();
  private static readonly List<RestaurantScene> Live=new List<RestaurantScene>();
  private readonly Sim Worker;private readonly RestaurantParty Party;private readonly Validator Valid;
  private StateMachineClient Driver;
  private readonly List<GameObject> Helpers=new List<GameObject>();
  private readonly List<uint> Events=new List<uint>();
  private readonly Dictionary<string,GameObject> Props=new Dictionary<string,GameObject>();
  private GameObject CounterTray,CounterDome,CarryTray,LeftDome;private Placement PlaceMeal,DropEffect;
  private Sim Peer;private bool Tipping,Dropping,Reading,Drinking,ShakerLeft;
  public bool PlacementFailed;public string Failure;
  private readonly int Generation;
  public RestaurantScene(Sim worker,RestaurantParty party,Validator valid){Worker=worker;Party=party;Valid=valid;Generation=Bootstrap.Generation;Live.Add(this);}
  private bool Current{get{return Bootstrap.Ready&&Generation==Bootstrap.Generation&&Worker!=null&&!Worker.HasBeenDestroyed&&Valid()&&!Worker.HasExitReason(ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.RouteFailed|ExitReason.InterruptionRequested);}}
  public static bool Available
  {get{foreach(string name in new string[]{"ElanvrOFBRestaurantServeLow","ElanvrOFBRestaurantCook1","ElanvrOFBRestaurantPickup","ElanvrOFBRestaurantTip","ElanvrOFBRestaurantDrop","ElanvrOFBRestaurantSeatedMenu","ElanvrOFBRestaurantSeatedWaterChildBar","ElanvrOFBRestaurantCaughtChild"})if(!World.ResourceExists(new ResourceKey(ResourceUtils.HashString64(name),0x02d5df13,0)))return false;return true;}}
  private GameObject Helper(string label)
  {
   GameObject obj=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBProp"+label,ProductVersion.BaseGame)as GameObject;
   if(obj==null||obj is FailureObject)throw new InvalidOperationException("Falta el accesorio original "+label);
   obj.SetHiddenFlags(HiddenFlags.Everything);obj.SetPosition(Worker.Position);obj.AddToWorld();Helpers.Add(obj);if(Party.SceneHelpers==null)Party.SceneHelpers=new List<GameObject>();Party.SceneHelpers.Add(obj);return obj;
  }
  private void Bind(string actor,GameObject obj){Props[actor]=obj;Driver.SetActor(actor,obj);}
  private void Acquire(string name)
  {
   if(!Current)throw new InvalidOperationException("La escena ya no pertenece a la visita.");
   Driver=StateMachineClient.Acquire(Worker,name);if(Driver==null)throw new InvalidOperationException("Falta la escena "+name);Driver.SetActor("x",Worker);
  }
  private void Watch(params uint[] ids)
  {foreach(uint id in ids){uint watched=id;Driver.AddPersistentSynchronousScriptEventHandler(id,delegate(StateMachineClient sm,IEvent evt){Event(watched);});}}
  private void Event(uint id)
  {
   if(!Current)return;if(!Events.Contains(id))Events.Add(id);
   try{
    if(Reading||Drinking){
     if(id==(Reading?102:101))Hand(Props["accessory"],false);else if(id==(Reading?101:102))Hide(Props["accessory"],true);
    }else if(Tipping){
     if(id==101)Attach(Peer==null?null:Worker,Props["giverCash"],false);
     else if(id==100||id==104)Hide(Props["giverCash"],true);
     else if(id==102)Attach(Peer,Props["receiverCash"],false);
     else if(id==103)Hide(Props["receiverCash"],true);
    }else if(Dropping){
     if(id==101)Show(Props["tray"]);else if(id==111)Show(CounterDome);
     else if(id==102)Hide(Props["tray"],false);else if(id==112)Hide(CounterDome,false);
     else if(id==121){Show(Props["fallingTray"]);DropEffect();}else if(id==131)Show(Props["fallingDome"]);
     else if(id==120||id==122)Hide(Props["fallingTray"],false);else if(id==130||id==132)Hide(Props["fallingDome"],false);
    }else if(Props.ContainsKey("spoon")){
     if(id==110||id==112)Hide(Props["shaker"],true);else if(id==111)Hand(Props["shaker"],ShakerLeft);
     if(id==120||id==122||id==124)Hide(Props["spoon"],true);else if(id==121||id==123)Hand(Props["spoon"],false);
     if(id==140||id==142)Hide(Props["trayHand"],true);else if(id==141)Hand(Props["trayHand"],false);
     if(id==150||id==152)Hide(Props["domeHand"],false);else if(id==151)Show(Props["domeHand"]);
     if(id==160)Hide(CounterTray,false);else if(id==161)Show(CounterTray);
     if(id==170)Hide(CounterDome,false);else if(id==171)Show(CounterDome);
    }else if(CarryTray!=null){
     if(id==102){Hide(CounterTray,false);Hand(CarryTray,false);}
     if(id==112&&CarryTray is RestaurantTray)Show(((RestaurantTray)CarryTray).Dome);
    }else if(PlaceMeal!=null){
     if(id==101)Show(Props["tray"]);else if(id==111)Show(CounterDome);
     else if(id==112){Hide(CounterDome,false);Hand(LeftDome,true);}
     else if(id==113)Hide(LeftDome,true);
     else if(id==102)Hide(Props["tray"],false);
     else if(id==131)PlaceMeal();
    }
    RestaurantDiagnostics.NativeStep(Party,null,Worker,"SCENE_EVENT "+id);
   }catch(ResetException){throw;}catch(Exception ex){PlacementFailed=true;Failure=ex.Message;RestaurantDiagnostics.Fault(Party,"Scene.Event."+id,ex.Message);Bootstrap.Error("RestaurantScene.Event",ex);}
  }
  private static void Show(GameObject obj){if(obj!=null&&!obj.HasBeenDestroyed)obj.SetHiddenFlags(HiddenFlags.Nothing);}
  private static void Hide(GameObject obj,bool detach){if(obj==null||obj.HasBeenDestroyed)return;obj.SetHiddenFlags(HiddenFlags.Everything);if(detach&&obj.Parent!=null)obj.UnParent();}
  private void Hand(GameObject prop,bool left)
  {Attach(Worker,prop,left);}
  private static void Attach(Sim actor,GameObject prop,bool left)
  {
   if(actor==null||prop==null)throw new InvalidOperationException("Falta un actor de la escena.");
   Slot slot=left?Sim.ContainmentSlots.LeftHand:Sim.ContainmentSlots.RightHand;
   GameObject held=left?actor.GetObjectInLeftHand():actor.GetObjectInRightHand();
   if(held!=null&&held!=prop)throw new InvalidOperationException("La mano del trabajador sigue ocupada: "+held.ObjectId);
   if(prop.Parent!=actor){if(prop.Parent!=null)prop.UnParent();if(!prop.ParentToSlot(actor,slot))throw new InvalidOperationException("No se pudo anclar el accesorio "+prop.ObjectId);}
   Show(prop);
  }
  private bool Run(params uint[] required)
  {
   Driver.EnterState("x","Enter");Driver.RequestState(true,"x","Start");
   if(!Current||PlacementFailed){RestaurantDiagnostics.Fault(Party,"Scene.Start",Failure??"InterruptedOrNoLongerOwned");return false;}
   foreach(uint id in required)if(!Events.Contains(id)){Failure="No llegó el evento original "+id;RestaurantDiagnostics.Fault(Party,"Scene.EventMissing",Failure);RestaurantDiagnostics.NativeStep(Party,null,Worker,"SCENE_MISSING "+id);return false;}
   return RestaurantAnimationBridge.Exit(Worker,Driver,Generation)&&Current&&!PlacementFailed;
  }
  public bool Cook(RestaurantStove stove,RestaurantTray tray,int variant)
  {
   if(Worker.IsHoldingAnything()||tray==null||tray.Dome==null){RestaurantDiagnostics.Fault(Party,"Cook.Entry","HandOccupiedOrMissingTrayDome");return false;}
   variant=Math.Max(1,Math.Min(3,variant));ShakerLeft=variant==1;
   CounterTray=tray;CounterDome=tray.Dome;Acquire("ElanvrOFBRestaurantCook"+variant);Bind("stove",stove);
   GameObject spoon=Helper("RestaurantSpoon"),shaker=Helper("RestaurantShaker"),hand=Helper("RestaurantTray"),dome=Helper("RestaurantDome");
   TransformParentingReturnCode code=TransformParentingReturnCode.Unknown;if(!dome.ParentToSlot(hand,RestaurantTray.DomeSlot,ref code)){RestaurantDiagnostics.Fault(Party,"Cook.HelperDome",code.ToString());return false;}
   Bind("spoon",spoon);Bind("shaker",shaker);Bind("trayHand",hand);Bind("domeHand",dome);Bind("trayCounter",tray);Bind("domeCounter",tray.Dome);
   Watch(110,111,112,120,121,122,123,124,140,141,142,150,151,152,160,161,170,171);
   return Run(161,171);
  }
  public bool PickUp(RestaurantTray tray)
  {
   if(tray==null||Worker.IsHoldingAnything())return false;CounterTray=tray;CounterDome=tray.Dome;
   Acquire("ElanvrOFBRestaurantPickup");CarryTray=Helper("RestaurantTray");
   RestaurantTray helper=CarryTray as RestaurantTray;if(helper==null)return false;
   helper.Dome=Helper("RestaurantDome");if(!helper.Dome.ParentToSlot(helper,RestaurantTray.DomeSlot))return false;
   Bind("tray",helper);Watch(101,111,102,112);return Run(102,112);
  }
  public bool Serve(RestaurantTray tray,bool upscale,Placement place)
  {
   if(tray==null||tray.Dome==null||Worker.GetObjectInRightHand()!=tray)return false;
   CounterDome=tray.Dome;PlaceMeal=place;
   Acquire("ElanvrOFBRestaurantServe"+(upscale?"High":"Low"));LeftDome=Helper("RestaurantDome");Bind("tray",tray);Bind("dome",LeftDome);Watch(101,111,112,113,102,131);
   // Creating helpers/acquiring a driver can yield. Keep the native carry
   // pose alive until every serving actor is bound and Start can be requested.
   RestaurantTrayCarry.Release(Worker,tray);return Run(131);
  }
  public bool Welcome(){Acquire("ElanvrOFBRestaurantWelcome");return Run();}
  public bool Lecture(Sim diner){if(diner==null)return false;Acquire("ElanvrOFBRestaurantCaught"+(diner.SimDescription.Child?"Child":""));Bind("y",diner);return Run();}
  public bool Seated(RestaurantDiner diner,bool water)
  {return Seated(diner,water,null);}
  public bool Seated(RestaurantDiner diner,bool water,Validator continueWaiting)
  {
   if(!RestaurantNative.IsSeated(diner)||Worker.IsHoldingAnything())return false;
   Reading=!water;Drinking=water;bool bar=diner.Table is Sims3.Gameplay.Objects.Counters.Counter;
   Acquire("ElanvrOFBRestaurantSeated"+(water?"Water":"Menu")+(Worker.SimDescription.Child?"Child":"")+(bar?"Bar":""));Bind("accessory",Helper(water?"RestaurantWaterGlass":"RestaurantMenu"));Watch(101,102);
   RestaurantDiagnostics.NativeStep(Party,diner,Worker,water?"SEATED_WATER_BEGIN":"SEATED_MENU_BEGIN");
   Driver.EnterState("x","Enter");Driver.RequestState(true,"x","Start");if(!Current)return false;
   // Each requested phase is finite. Food arriving ends further sipping,
   // while the current sip and its original put-away event can finish.
   if(continueWaiting==null||continueWaiting())Driver.RequestState(true,"x","Loop1");if(!Current)return false;
   if(water){if(continueWaiting==null||continueWaiting())Driver.RequestState(true,"x","Loop2");if(!Current)return false;Driver.RequestState(true,"x","End");}
   bool exited=RestaurantAnimationBridge.Exit(Worker,Driver,Generation);RestaurantDiagnostics.NativeStep(Party,diner,Worker,water?"SEATED_WATER_END":"SEATED_MENU_END");return exited&&Current&&!PlacementFailed;
  }
  public bool Tip(Sim server)
  {
   if(server==null||Worker.IsHoldingAnything()||server.IsHoldingAnything())return false;Peer=server;Tipping=true;
   Acquire("ElanvrOFBRestaurantTip"+(Worker.SimDescription.Child?"Child":""));Bind("y",server);Bind("giverCash",Helper("Cash"));Bind("receiverCash",Helper("Cash"));Watch(100,101,102,103,104);
   return Run(101,102,103);
  }
  public bool Drop(Sim victim,RestaurantTray tray,Placement effect)
  {
   if(victim==null||tray==null||Worker.GetObjectInRightHand()!=tray)return false;
   Peer=victim;Dropping=true;DropEffect=effect;CounterDome=tray.Dome;
   bool bar=false;RestaurantDiner diner=RestaurantFlow.Member(Party,victim.SimDescription.SimDescriptionId);if(diner!=null)bar=diner.Table is Sims3.Gameplay.Objects.Counters.Counter;
   Acquire("ElanvrOFBRestaurantDrop"+(victim.SimDescription.Child?"Child":"")+(bar?"Bar":""));Bind("y",victim);Bind("tray",tray);Bind("dome",tray.Dome);
   foreach(string name in new string[]{"fallingTray","fallingDome"}){GameObject helper=Helper(name=="fallingTray"?"RestaurantTray":"RestaurantDome");helper.SetPosition(Worker.Position);helper.SetForward(Worker.ForwardVector);Bind(name,helper);}
   Watch(101,102,111,112,120,121,122,130,131,132);RestaurantTrayCarry.Release(Worker,tray);return Run(121,131,122,132);
  }
  public void ClearHelpers()
  {
   foreach(GameObject obj in Helpers){if(Party.SceneHelpers!=null)Party.SceneHelpers.Remove(obj);if(obj!=null&&!obj.HasBeenDestroyed){if(obj.Parent!=null)obj.UnParent();obj.Destroy();}}Helpers.Clear();
  }
  public void Dispose()
  {
   Live.Remove(this);StateMachineClient driver=Driver;Driver=null;
   try{if(driver!=null){try{driver.RemoveAllEventHandlers();driver.Reset();}finally{driver.Dispose();}}}
   finally{if(Bootstrap.Ready&&Generation==Bootstrap.Generation)ClearHelpers();else Helpers.Clear();}
  }
  public static void Stop(){foreach(RestaurantScene scene in new List<RestaurantScene>(Live))try{scene.Dispose();}catch(Exception ex){Bootstrap.Error("RestaurantScene.Stop",ex);}Live.Clear();}
 }
 public static class RestaurantTrayCarry
 {
  public static bool Hold(Sim sim,RestaurantTray tray)
  {
   if(sim==null||tray==null||tray.HasBeenDestroyed)return false;
   if(tray.Parent!=sim){if(tray.Parent!=null)tray.UnParent();if(!tray.ParentToSlot(sim,Sim.ContainmentSlots.RightHand))return false;}
   tray.SetHiddenFlags(HiddenFlags.Nothing);if(tray.Dome!=null)tray.Dome.SetHiddenFlags(HiddenFlags.Nothing);
   CarrySystem.EnterWhileHolding(sim,tray);tray.CarryDriver=sim.CarryStateMachine;tray.CarryOwner=sim;
   if(tray.CarryDriver==null||tray.CarryDriver.Name!=tray.CustomCarryGraphName)return false;
   RestaurantTrayPosture.Hold(sim,tray);return true;
  }
  public static void Release(Sim sim,RestaurantTray tray)
  {
   if(tray==null)return;if(sim==null)sim=tray.CarryOwner;StateMachineClient driver=tray.CarryDriver;
   // After save/load the native driver can outlive the transient helper.
   if(driver==null&&sim!=null&&sim.CarryStateMachine!=null&&sim.CarryStateMachine.Name==tray.CustomCarryGraphName)driver=sim.CarryStateMachine;
   tray.CarryDriver=null;tray.CarryOwner=null;
   try{if(driver!=null)driver.Reset();}catch(SacsErrorException ex){Bootstrap.Error("RestaurantTray.Reset",ex);}
   finally{try{if(driver!=null)driver.Dispose();}finally{if(sim!=null){if(sim.CarryStateMachine==driver)sim.CarryStateMachine=null;RestaurantTrayPosture.Release(sim,tray);tray.RemoveFromUseList(sim);}}}
  }
 }
 [Persistable]
 public sealed class RestaurantTrayPosture:SimCarryingObjectPosture,IHaveCustomTransitionForNullPosturePreconditions
 {
  private RestaurantTrayPosture(){}
  public RestaurantTrayPosture(Sim sim,IGameObject tray):base(sim,tray){}
  private bool Holding{get{return mActor!=null&&ObjectBeingCarried!=null&&mActor.GetObjectInRightHand()==ObjectBeingCarried;}}
  private static bool Keeps(InteractionInstance action){return action is RestaurantBatchAction||action is RestaurantPeerAction;}
  private InteractionInstance Head{get{return mActor==null?null:mActor.CurrentInteraction??(mActor.InteractionQueue==null?null:mActor.InteractionQueue.GetHeadInteraction());}}
  public override bool Compatible(Posture previous){return mActor!=null&&previous==mActor.Standing;}
  public override bool Satisfies(PreconditionOptions options,IGameObject target,CommodityKind required){return options==null?Holding&&Keeps(Head):base.Satisfies(options,target,required);}
  public override InteractionInstance GetTransition(InteractionInstance action){if(Holding&&Keeps(action))return null;return action==null||action.PosturePreconditions==null?base.GetStandingTransition():base.GetTransition(action);}
  public override InteractionInstance GetStandingTransition(){return Holding&&Keeps(Head)?null:base.GetStandingTransition();}
  public static void Hold(Sim sim,IGameObject tray){if(sim!=null&&sim.GetObjectInRightHand()==tray&&!(sim.Posture is RestaurantTrayPosture))sim.Posture=new RestaurantTrayPosture(sim,tray);}
  public static void Release(Sim sim,IGameObject tray)
  {if(sim==null)return;Posture p=sim.Posture,previous=null;for(int n=0;p!=null&&n<64;n++){RestaurantTrayPosture held=p as RestaurantTrayPosture;if(held!=null&&held.ObjectBeingCarried==tray){if(previous==null)sim.PopPosture();else previous.PreviousPosture=held.PreviousPosture;held.PreviousPosture=null;return;}previous=p;p=p.PreviousPosture;}}
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]
 public sealed class RestaurantTray:GameObject,ICustomCarryable
 {
  public static readonly Slot DomeSlot=Slots.Hash("ElanvrOFBRestaurantDome");
  public GameObject Dome;
  [Persistable(false)]public StateMachineClient CarryDriver;
  [Persistable(false)]public Sim CarryOwner;
  public string CustomCarryGraphName{get{return "ElanvrOFBCarryRestaurantTray";}}
  public string CustomCarryGraphObjectName{get{return "trashpile";}}
  public float CarryRouteToObjectRadius{get{return 1;}}
  public InteractionInstance PutDownHeldObject(Sim sim,Callback failure){return CarrySystem.PutDownHeldObject.Singleton.CreateInstanceWithCallbacks(this,sim,sim.InheritedPriority(),false,true,null,null,failure);}
  public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Bandeja del restaurante");}
  public override void OnStartup(){base.OnStartup();foreach(uint footprint in GetFootprintNameHashes())DisableFootprint(footprint);Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);}
  public override void Dispose(){try{global::Elanvr.OpenForBusiness.RestaurantTrayCarry.Release(Parent as Sim,this);if(Dome!=null&&!Dome.HasBeenDestroyed)Dome.Destroy();Dome=null;}finally{base.Dispose();}}
 }
}

