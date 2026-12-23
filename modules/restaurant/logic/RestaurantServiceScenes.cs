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
  private GameObject CounterTray,CounterDome,CarryTray,LeftDome;private RestaurantTray HandOff;private bool KeepCarry;private Placement PlaceMeal,DropEffect;
  private Sim Peer;private bool Tipping,Dropping,Reading,Drinking,ShakerLeft,Simmering;
  private string GlassPhase;private RestaurantStove SimmerStove;
  public delegate void SocialEvent(RestaurantScene scene,uint id);private SocialEvent SocialHandler;
  public bool PlacementFailed;public string Failure;
  private readonly int Generation;private bool ExitRequested;
  public RestaurantScene(Sim worker,RestaurantParty party,Validator valid){Worker=worker;Party=party;Valid=valid;Generation=Bootstrap.Generation;Live.Add(this);}
  private bool Current{get{return Bootstrap.Ready&&Generation==Bootstrap.Generation&&Worker!=null&&!Worker.HasBeenDestroyed&&Valid()&&!Worker.HasExitReason(ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.RouteFailed|ExitReason.InterruptionRequested);}}
  // 0.36.10: a seated Sim whose scene stops being current (food arrives, a
  // peer action releases the wait) still finishes the finite put-away clip
  // and the graph Exit; Dispose then never resets the driver mid-clip (in game:
  // instant pop, then bind pose on the seated diner).
  private bool SeatedLive{get{return Driver!=null&&Bootstrap.Ready&&Generation==Bootstrap.Generation&&Worker!=null&&!Worker.HasBeenDestroyed&&Worker.Posture is Sims3.Gameplay.ActorSystems.SittingPosture;}}
  private bool ExitScene(){ExitRequested=true;return RestaurantAnimationBridge.Exit(Worker,Driver,Generation);}
  private bool CloseSeated(string phase,bool end)
  {
   if(!SeatedLive||ExitRequested)return false;Bootstrap.Trace("SEATED_GRACEFUL_END; graph="+Driver.Name+"; phase="+phase+"; end="+end+"; actor="+Worker.ObjectId);
   if(end)Driver.RequestState(true,"x","End");if(SeatedLive)ExitScene();return false;
  }
  private static bool Sitting(Sim sim){return sim!=null&&sim.Posture is Sims3.Gameplay.ActorSystems.SittingPosture;}
  public static bool Available
  {get{foreach(string name in new string[]{"ElanvrOFBRestaurantServeLow","ElanvrOFBRestaurantCook1","ElanvrOFBRestaurantPickup","ElanvrOFBRestaurantTip","ElanvrOFBRestaurantDrop","ElanvrOFBRestaurantSeatedMenu","ElanvrOFBRestaurantSeatedWaterChildBar","ElanvrOFBRestaurantCaughtChild"})if(!World.ResourceExists(new ResourceKey(ResourceUtils.HashString64(name),0x02d5df13,0)))return false;return true;}}
  // 0.36.3 additive graphs (original 2037/2057/201D). Separate from Available
  // so an incomplete install keeps the accepted 0.36.2 seated scenes.
  public static bool ParityAvailable
  {get{foreach(string name in new string[]{"ElanvrOFBRestaurantMenuRead","ElanvrOFBRestaurantMenuReadChildBar","ElanvrOFBRestaurantGlass","ElanvrOFBRestaurantGlassChildBar","ElanvrOFBRestaurantSimmer"})if(!World.ResourceExists(new ResourceKey(ResourceUtils.HashString64(name),0x02d5df13,0)))return false;return true;}}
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
    if(SocialHandler!=null){SocialHandler(this,id);}
    else if(Simmering){
     // Original simmer events: 101/102 carried pot, 111/112 pot on stove
     // (TS2 slot_stove_1 == native ContainmentSlot_3), 131/132 spoon, 141/142 shaker.
     if(id==101)Hand(Props["potHand"],false);else if(id==102)Hide(Props["potHand"],true);
     else if(id==111)PlacePot();else if(id==112)Hide(Props["potStove"],true);
     else if(id==131)Hide(Props["spoon"],true);else if(id==132)Hand(Props["spoon"],false);
     else if(id==141)Hide(Props["shaker"],true);else if(id==142)Hand(Props["shaker"],true);
    }else if(Reading||Drinking){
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
  private void PlacePot()
  {
   GameObject pot=Props["potStove"];if(SimmerStove==null||SimmerStove.HasBeenDestroyed)throw new InvalidOperationException("La cocina reservada ya no existe.");
   if(pot.Parent!=SimmerStove){if(pot.Parent!=null)pot.UnParent();if(!pot.ParentToSlot(SimmerStove,Slot.ContainmentSlot_3))throw new InvalidOperationException("No se pudo colocar la olla original en el fogón.");}
   Show(pot);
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
   if(HandOff!=null&&!HandOverToCarry())return false;
   return ExitScene()&&Current&&!PlacementFailed;
  }
  // The original pickup clip ends in the carry pose (hand 2 cm / 2 deg from the
  // carry overlay). On its last frame the real tray replaces the helper and the
  // native carry overlay is entered BEFORE the standing bridge (without it the
  // bridge plays the arm down to standing_idle: bench run 20261202_112232, tray
  // at the hip ~2.3 s). The scene driver is then disposed WITHOUT Reset, which
  // also cancelled the carry overlay (bench runs 20261202_103238 and 111150).
  private bool HandOverToCarry()
  {
   RestaurantTray helper=CarryTray as RestaurantTray;
   // Unparent the helper first: its Dispose must never find the worker's carry driver.
   if(helper!=null){Hide(helper.Dome,false);Hide(helper,true);}
   if(RestaurantTrayCarry.Enter(Worker,HandOff)){KeepCarry=true;RestaurantDiagnostics.NativeStep(Party,null,Worker,"PICKUP_CARRY_HANDOFF");return true;}
   Failure="NativeCarryNotEntered";RestaurantDiagnostics.Fault(Party,"PickUp.CarryEnter",Failure);return false;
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
   Bind("tray",helper);Watch(101,111,102,112);HandOff=tray;return Run(102,112);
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
  public bool Greet(Sim diner)
  {
   if(diner==null||Worker.IsHoldingAnything()||diner.IsHoldingAnything())return false;
   if(Sitting(Worker)||Sitting(diner)){Bootstrap.Trace("STANDING_SCENE_SKIPPED_SEATED; scene=Greet; actor="+Worker.ObjectId+"; target="+diner.ObjectId);return false;}
   if(!BusinessAnimationHandoff.Idle(Worker,Generation)||!BusinessAnimationHandoff.Idle(diner,Generation)||!Current)return false;
   Driver=StateMachineClient.Acquire(Worker,"ElanvrOFB0340Handshake"+(diner.SimDescription.Child?"Child":"Adult"));if(Driver==null)return false;Driver.UseActorBridgeOrigins=false;Driver.SetActor("x",Worker);Bind("y",diner);
   Driver.EnterState("x","Enter");Driver.EnterState("y","Enter");Driver.RequestState(true,"x","Start");Driver.FlushEventQueue();
   if(!Current)return false;
   if(!BusinessAnimationHandoff.Idle(Worker,Generation)||!BusinessAnimationHandoff.Idle(diner,Generation)||!Current)return false;
   ExitRequested=true;Driver.RequestState(true,null,"Exit");return Current;
  }
  public bool Welcome(){Acquire("ElanvrOFBRestaurantWelcome");return Run();}
  public bool Lecture(Sim diner){if(diner==null)return false;if(Sitting(Worker)||Sitting(diner)){Bootstrap.Trace("STANDING_SCENE_SKIPPED_SEATED; scene=Lecture; actor="+Worker.ObjectId+"; target="+diner.ObjectId);return false;}Acquire("ElanvrOFBRestaurantCaught"+(diner.SimDescription.Child?"Child":""));Bind("y",diner);return Run();}
  public bool Seated(RestaurantDiner diner,bool water)
  {return Seated(diner,water,null);}
  public bool Seated(RestaurantDiner diner,bool water,Validator continueWaiting)
  {
   if(!RestaurantNative.IsSeated(diner)||Worker.IsHoldingAnything())return false;
   Reading=!water;Drinking=water;bool bar=diner.Table is Sims3.Gameplay.Objects.Counters.Counter;
   Acquire("ElanvrOFBRestaurantSeated"+(water?"Water":"Menu")+(Worker.SimDescription.Child?"Child":"")+(bar?"Bar":""));Bind("accessory",Helper(water?"RestaurantWaterGlass":"RestaurantMenu"));Watch(101,102);
   RestaurantDiagnostics.NativeStep(Party,diner,Worker,water?"SEATED_WATER_BEGIN":"SEATED_MENU_BEGIN");
   Driver.EnterState("x","Enter");Driver.RequestState(true,"x","Start");if(!Current)return CloseSeated("Seated.Start",water);
   // Each requested phase is finite. Food arriving ends further sipping,
   // while the current sip and its original put-away event can finish.
   if(continueWaiting==null||continueWaiting())Driver.RequestState(true,"x","Loop1");if(!Current)return CloseSeated("Seated.Loop1",water);
   if(water){if(continueWaiting==null||continueWaiting())Driver.RequestState(true,"x","Loop2");if(!Current)return CloseSeated("Seated.Loop2",true);Driver.RequestState(true,"x","End");}
   bool exited=ExitScene();RestaurantDiagnostics.NativeStep(Party,diner,Worker,water?"SEATED_WATER_END":"SEATED_MENU_END");return exited&&Current&&!PlacementFailed;
  }
  private static string AgeBar(Sim sim,RestaurantDiner diner)
  {return (sim.SimDescription.Child?"Child":"")+(diner.Table is Sims3.Gameplay.Objects.Counters.Counter?"Bar":"");}
  // 7FDFFE55:2037: pullout, favorite-food thought, 1..3 loops (always one),
  // fade the accessory, then the same pullout played backward.
  public bool ReadMenu(RestaurantDiner diner,int loops,Placement thought)
  {
   if(!RestaurantNative.IsSeated(diner)||Worker.IsHoldingAnything())return false;
   Reading=true;Acquire("ElanvrOFBRestaurantMenuRead"+AgeBar(Worker,diner));Bind("accessory",Helper("RestaurantMenu"));Watch(101,102);
   RestaurantDiagnostics.NativeStep(Party,diner,Worker,"MENU_READ_BEGIN loops="+loops);
   Driver.EnterState("x","Enter");Driver.RequestState(true,"x","Start");if(!Current){Hide(Props["accessory"],true);return CloseSeated("MenuRead.Start",true);}
   if(thought!=null)thought();
   loops=Math.Max(1,Math.Min(3,loops));
   for(int i=1;i<=loops;i++){Driver.RequestState(true,"x","Loop"+i);if(!Current){Hide(Props["accessory"],true);return CloseSeated("MenuRead.Loop"+i,true);}}
   Hide(Props["accessory"],true);Driver.RequestState(true,"x","End");
   bool exited=ExitScene();RestaurantDiagnostics.NativeStep(Party,diner,Worker,"MENU_READ_END");return exited&&Current&&!PlacementFailed;
  }
  public bool HoldingGlass{get{return Drinking&&Driver!=null&&GlassPhase!=null;}}
  // 7FDFFE55:207B toggle 1 (start only if absent) + 2057 variant. The glass
  // stays in hand between consecutive water rolls, as in the original.
  public bool Sip(RestaurantDiner diner,int variant)
  {
   if(!RestaurantNative.IsSeated(diner))return false;
   if(!HoldingGlass){
    if(Driver!=null||Worker.IsHoldingAnything())return false;
    Drinking=true;Acquire("ElanvrOFBRestaurantGlass"+AgeBar(Worker,diner));Bind("accessory",Helper("RestaurantWaterGlass"));Watch(101,102);
    Driver.EnterState("x","Enter");Driver.RequestState(true,"x","Start");GlassPhase="Start";if(!Current){PutGlassDown();return false;}
   }
   variant=Math.Max(1,Math.Min(3,variant));string next="Loop"+variant+(GlassPhase=="Loop"+variant+"A"?"B":"A");
   RestaurantDiagnostics.NativeStep(Party,diner,Worker,"GLASS_SIP "+next);
   Driver.RequestState(true,"x",next);GlassPhase=next;if(!Current||PlacementFailed){PutGlassDown();return false;}return true;
  }
  // 207B toggle 0: original stop clip hides the glass at its event 102.
  public bool PutGlassDown()
  {
   if(!HoldingGlass)return true;GlassPhase=null;
   bool exited;if(Current){Driver.RequestState(true,"x","End");exited=ExitScene();}else{CloseSeated("Glass.PutDown",true);exited=false;}
   StateMachineClient driver=Driver;Driver=null;Drinking=false;
   try{driver.RemoveAllEventHandlers();driver.Reset();}finally{driver.Dispose();ClearHelpers();Props.Clear();Events.Clear();}
   return exited&&Current&&!PlacementFailed;
  }
  // 7F2B8FB4:1007/1015: simmer-start, Stove_Globals 201D random season/stir/
  // taste repeated BCON 1000 [10,7,3,1] times by Cooking/333, simmer-stop.
  public bool Simmer(RestaurantStove stove,int loops)
  {
   if(stove==null||Worker.IsHoldingAnything()){RestaurantDiagnostics.Fault(Party,"Simmer.Entry","HandOccupiedOrMissingStove");return false;}
   if(stove.GetContainedObject(Slot.ContainmentSlot_3)!=null){RestaurantDiagnostics.Fault(Party,"Simmer.Entry","BurnerOccupied");return false;}
   Simmering=true;SimmerStove=stove;Acquire("ElanvrOFBRestaurantSimmer");
   Bind("potHand",Helper("RestaurantPot"));Bind("potStove",Helper("RestaurantPot"));Bind("spoon",Helper("RestaurantSpoon"));Bind("shaker",Helper("RestaurantShaker"));
   Watch(101,102,111,112,121,131,132,141,142,151);
   RestaurantDiagnostics.NativeStep(Party,null,Worker,"SIMMER_BEGIN loops="+loops);
   Driver.EnterState("x","Enter");Driver.RequestState(true,"x","Start");if(!Current||PlacementFailed)return false;
   string last=null;
   for(int i=0;i<Math.Max(1,loops);i++){
    int pick=RandomUtil.GetInt(1,3);string next="Loop"+pick+(last=="Loop"+pick+"A"?"B":"A");
    Driver.RequestState(true,"x",next);last=next;if(!Current||PlacementFailed)return false;
   }
   Driver.RequestState(true,"x","End");if(!Current||PlacementFailed)return false;
   bool exited=ExitScene();
   RestaurantDiagnostics.NativeStep(Party,null,Worker,"SIMMER_END");
   // 1007 removes its pot object after the loop; the platter scene follows.
   foreach(string actor in new string[]{"potStove","potHand","spoon","shaker"})Hide(Props[actor],true);
   return exited&&Current&&!PlacementFailed;
  }
  // D1: one finite original bilateral scene (x = initiator, y = receiver) with
  // its own props. Props start hidden; the social's handler shows/attaches/hides
  // them at the original 1005 events. Nothing animates from Dispose.
  public bool DiningSocial(string graph,Sim target,string[] actors,string[] labels,uint[] watch,SocialEvent handler)
  {
   if(target==null||target.HasBeenDestroyed||Worker.IsHoldingAnything()||target.IsHoldingAnything())return false;
   if(!World.ResourceExists(new ResourceKey(ResourceUtils.HashString64(graph),0x02d5df13,0))){RestaurantDiagnostics.Fault(Party,"DiningSocial.Graph","Missing "+graph);return false;}
   Peer=target;SocialHandler=handler;Acquire(graph);Bind("y",target);
   for(int i=0;i<actors.Length;i++)Bind(actors[i],Helper(labels[i]));
   if(watch!=null)Watch(watch);
   RestaurantDiagnostics.NativeStep(Party,null,Worker,"DINING_SOCIAL_BEGIN "+graph);
   Driver.EnterState("x","Enter");Driver.EnterState("y","Enter");Driver.RequestState(true,"x","Start");
   if(!Current||PlacementFailed)return false;
   bool exited=ExitScene();
   foreach(string actor in actors)Hide(Props[actor],true);
   RestaurantDiagnostics.NativeStep(Party,null,Worker,"DINING_SOCIAL_END "+graph);return exited&&Current&&!PlacementFailed;
  }
  public GameObject Prop(string actor){GameObject value;return Props.TryGetValue(actor,out value)?value:null;}
  public void ShowInHand(string actor,bool left){Hand(Props[actor],left);}
  public void HideProp(string actor){GameObject value;if(Props.TryGetValue(actor,out value))Hide(value,true);}
  public void ShowInHandOf(Sim sim,string actor,bool left){Attach(sim,Props[actor],left);}
  // Object-only original clips authored in the initiator's scene frame.
  public void ShowAtOrigin(string actor)
  {GameObject prop=Props[actor];if(prop.Parent!=null)prop.UnParent();prop.SetPosition(Worker.Position);prop.SetForward(Worker.ForwardVector);Show(prop);}
  // Multi-actor original scene (toast): extra Sims bound to their own roles.
  public bool DiningSocialGroup(string graph,Sim[] others,string[] roles,string[] actors,string[] labels,uint[] watch,SocialEvent handler,string[] phases)
  {
   if(others==null||others.Length==0||others.Length!=roles.Length||Worker.IsHoldingAnything())return false;
   foreach(Sim s in others)if(s==null||s.HasBeenDestroyed||s.IsHoldingAnything())return false;
   if(!World.ResourceExists(new ResourceKey(ResourceUtils.HashString64(graph),0x02d5df13,0))){RestaurantDiagnostics.Fault(Party,"DiningSocial.Graph","Missing "+graph);return false;}
   Peer=others[0];SocialHandler=handler;Acquire(graph);
   for(int i=0;i<others.Length;i++)Bind(roles[i],others[i]);
   for(int i=0;i<actors.Length;i++)Bind(actors[i],Helper(labels[i]));
   if(watch!=null)Watch(watch);
   RestaurantDiagnostics.NativeStep(Party,null,Worker,"DINING_SOCIAL_BEGIN "+graph);
   Driver.EnterState("x","Enter");foreach(string r in roles)Driver.EnterState(r,"Enter");
   foreach(string phase in phases){Driver.RequestState(true,"x",phase);if(!Current||PlacementFailed)return false;}
   bool exited=ExitScene();
   foreach(string actor in actors)Hide(Props[actor],true);
   RestaurantDiagnostics.NativeStep(Party,null,Worker,"DINING_SOCIAL_END "+graph);return exited&&Current&&!PlacementFailed;
  }
  public bool Tip(Sim server)
  {
   if(server==null||Worker.IsHoldingAnything()||server.IsHoldingAnything())return false;
   if(Sitting(Worker)||Sitting(server)){Bootstrap.Trace("STANDING_SCENE_SKIPPED_SEATED; scene=Tip; actor="+Worker.ObjectId+"; target="+server.ObjectId);return false;}
   Peer=server;Tipping=true;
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
   Live.Remove(this);StateMachineClient driver=Driver;
   if(driver!=null&&!ExitRequested&&Bootstrap.Ready&&Generation==Bootstrap.Generation&&Worker!=null&&!Worker.HasBeenDestroyed)Bootstrap.Trace("SCENE_RESET_BEFORE_EXIT; graph="+driver.Name+"; actor="+Worker.ObjectId+"; posture="+(Worker.Posture==null?"null":Worker.Posture.GetType().Name)+"; glass="+(GlassPhase??"-"));
   Driver=null;
   try{if(driver!=null){try{driver.RemoveAllEventHandlers();if(!KeepCarry)driver.Reset();}finally{driver.Dispose();}}}
   finally{if(Bootstrap.Ready&&Generation==Bootstrap.Generation)ClearHelpers();else Helpers.Clear();}
  }
  public static void Stop(){foreach(RestaurantScene scene in new List<RestaurantScene>(Live))try{scene.Dispose();}catch(Exception ex){Bootstrap.Error("RestaurantScene.Stop",ex);}Live.Clear();}
 }
 public static class RestaurantTrayCarry
 {
  public static bool Hold(Sim sim,RestaurantTray tray){if(!Enter(sim,tray))return false;RestaurantTrayPosture.Hold(sim,tray);return true;}
  // Real tray in the right hand, visible, without entering the carry overlay.
  public static bool Place(Sim sim,RestaurantTray tray)
  {
   if(sim==null||tray==null||tray.HasBeenDestroyed)return false;
   if(tray.Parent!=sim){if(tray.Parent!=null)tray.UnParent();if(!tray.ParentToSlot(sim,Sim.ContainmentSlots.RightHand))return false;}
   tray.SetHiddenFlags(HiddenFlags.Nothing);if(tray.Dome!=null)tray.Dome.SetHiddenFlags(HiddenFlags.Nothing);return true;
  }
  // Carry overlay without the posture; idempotent, so the pickup scene can enter it
  // on its last frame and Hold only adds the posture afterwards.
  public static bool Enter(Sim sim,RestaurantTray tray)
  {
   if(!Place(sim,tray))return false;
   if(tray.CarryOwner==sim&&tray.CarryDriver!=null&&sim.CarryStateMachine==tray.CarryDriver)return true;
   CarrySystem.EnterWhileHolding(sim,tray);tray.CarryDriver=sim.CarryStateMachine;tray.CarryOwner=sim;
   return tray.CarryDriver!=null&&tray.CarryDriver.Name==tray.CustomCarryGraphName;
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

