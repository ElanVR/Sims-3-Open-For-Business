using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;
namespace Elanvr.OpenForBusiness
{
 // One original TS2 choreography graph (tools/build_massage_lemonade_animations_0370.py).
 // Unilateral: one request on x schedules every Sim/object Play root. Each
 // body clip ends with marker 50000+(h%997)*2+role; a phase is complete when
 // the expected bodies have reached it. Every state has a '<state>_b' twin so
 // a phase can repeat back-to-back without a self-transition.
 internal delegate bool SceneValid();
 internal sealed class MassageLemonadeScene:IDisposable
 {
  private readonly InteractionInstance Owner;private readonly Sim Lead;private readonly string Graph;private readonly int Generation=Bootstrap.Generation;
  private StateMachineClient Driver;private bool Disposed,Stopped;private string LastRequest;
  private readonly Dictionary<string,IGameObject> Bound=new Dictionary<string,IGameObject>();
  private readonly List<GameObject> Props=new List<GameObject>();
  private readonly Dictionary<uint,bool> Handlers=new Dictionary<uint,bool>();
#if GAME
  private readonly SceneEffects Effects=new SceneEffects();
#endif
  private uint WantX,WantY;private bool GotX,GotY;
  internal MassageLemonadeScene(InteractionInstance owner,Sim lead,string graph){Owner=owner;Lead=lead;Graph=graph;}
  internal bool Live{get{return !Disposed&&Driver!=null&&Bootstrap.Ready&&Generation==Bootstrap.Generation&&Lead!=null&&!Lead.HasBeenDestroyed;}}
  internal static uint Marker(string phase,int role)
  {
   if(phase.EndsWith("2"))phase=phase.Substring(0,phase.Length-1);
   uint hash=17;foreach(char c in phase)hash=unchecked(hash*31+(uint)c);
   return 50000+(hash%997)*2+(uint)role;
  }
  // Props are created hidden and attached before any actor is bound (0.28.0 rule:
  // reparenting a live animated accessory moves it across the room).
  internal GameObject Prop(string instance,Sim holder,Slot slot)
  {
   GameObject prop=Sims3.Gameplay.GlobalFunctions.CreateObjectOutOfWorld(instance,ProductVersion.BaseGame)as GameObject;
   if(prop==null)throw new InvalidOperationException("Missing original accessory "+instance);
   Props.Add(prop);prop.SetHiddenFlags(HiddenFlags.Everything);prop.AddToWorld();
   if(holder!=null&&Slots.AttachToSlot(prop.ObjectId,holder.ObjectId,(uint)slot,false)!=TransformParentingReturnCode.Success)throw new InvalidOperationException("Accessory hand slot unavailable: "+instance);
   return prop;
  }
  internal static void Show(GameObject obj,bool visible){if(obj!=null&&!obj.HasBeenDestroyed)obj.SetHiddenFlags(visible?HiddenFlags.Nothing:HiddenFlags.Everything);}
  internal void Start(IDictionary<string,IGameObject> objects)
  {
   if(Disposed||Driver!=null||!Bootstrap.Ready||Generation!=Bootstrap.Generation)throw new InvalidOperationException("Original scene unavailable: "+Graph);
   if(!BusinessAnimationHandoff.Idle(Lead,Generation))throw new InvalidOperationException("Original scene idle unavailable: "+Graph);
   Owner.AcquireStateMachine(Graph,AnimationPriority.kAPNormalPlus);Driver=Owner.mCurrentStateMachine;
   if(Driver==null)throw new InvalidOperationException("Original graph unavailable: "+Graph);
   Driver.UseActorBridgeOrigins=false;Driver.SetActor("x",Lead);
   if(objects!=null)foreach(KeyValuePair<string,IGameObject> pair in objects){Driver.SetActor(pair.Key,pair.Value);Bound[pair.Key]=pair.Value;}
#if GAME
   if(Bound.ContainsKey("stand"))Effects.Bind(Driver,"x,stand",delegate(string actor){IGameObject bound;return !Live?null:actor=="x"?(GameObject)Lead:Bound.TryGetValue(actor,out bound)?bound as GameObject:null;});
#endif
   Driver.EnterState("x","Enter");
   Bootstrap.Trace("ORIGINAL_SCENE_START; graph="+Graph+"; lead="+Lead.ObjectId);
  }
  internal void On(uint id,Function action)
  {if(Driver==null)return;Driver.AddPersistentSynchronousScriptEventHandler(id,delegate(StateMachineClient sm,IEvent e){if(!Disposed&&Bootstrap.Ready&&Generation==Bootstrap.Generation)action();});}
  internal void BindSim(string role,Sim sim){if(!Live)return;Driver.SetActor(role,sim);Driver.EnterState(role,"Enter");Bound[role]=sim;}
  internal void BindObject(string role,IGameObject obj){if(!Live||obj==null)return;Driver.SetActor(role,obj);Bound[role]=obj;}
  internal void Unbind(string role){if(Driver!=null&&Bound.ContainsKey(role)){try{Driver.RemoveActor(role);}finally{Bound.Remove(role);}}}
  private void Expect(uint id,bool second)
  {
   if(Handlers.ContainsKey(id))return;Handlers.Add(id,second);
   Driver.AddPersistentSynchronousScriptEventHandler(id,delegate(StateMachineClient sm,IEvent e){if(id==WantX)GotX=true;if(id==WantY)GotY=true;});
  }
  // Runs one original phase; waits for x (and y when bound for it). valid() is polled while waiting.
  internal bool Phase(string state,bool waitY,SceneValid valid)
  {
   if(!Live||Stopped)return false;
   string request=LastRequest==state?state+"_b":state;LastRequest=request;
   WantX=Marker(state,0);WantY=waitY?Marker(state,1):0;GotX=false;GotY=!waitY;Expect(WantX,false);if(waitY)Expect(WantY,true);
   Driver.FlushEventQueue();Bootstrap.Trace("ORIGINAL_SCENE_PHASE; graph="+Graph+"; state="+request);
   long deadline=Simulator.TicksElapsed()+45000;
   Driver.RequestState(false,"x",request,DriverRequestFlags.kRequestEmulateEdith,60);
   while(Live&&(valid==null||valid())&&!(GotX&&GotY)&&Simulator.TicksElapsed()<deadline){Driver.FlushEventQueue();if(!(GotX&&GotY))Simulator.Sleep(0u);}
   if(!Live)return false;Driver.FlushEventQueue();
   bool ok=GotX&&GotY;if(!ok)Bootstrap.Trace("ORIGINAL_SCENE_PHASE_INCOMPLETE; graph="+Graph+"; state="+request+"; x="+GotX+"; y="+GotY);
   return ok&&(valid==null||valid());
  }
  // Holds the last pose without requesting anything (held Play nodes) for a few sim minutes.
  internal bool Hold(float minutes,SceneValid valid)
  {
   double end=Bootstrap.Now+minutes;
   while(Live&&(valid==null||valid())&&Bootstrap.Now<end){Driver.FlushEventQueue();Simulator.Sleep(10u);}
   return Live&&(valid==null||valid());
  }
  // Hand props leave the scene and the world before the holder's interaction ends: TS3 rejects an
  // object left in a Sim's hand without a carry state machine (seen with the hot stones, 0.37.2).
  internal void ReleaseProps()
  {
   foreach(KeyValuePair<string,IGameObject> pair in new List<KeyValuePair<string,IGameObject>>(Bound))if(pair.Value is GameObject&&Props.Contains((GameObject)pair.Value))Unbind(pair.Key);
   foreach(GameObject prop in Props)if(prop!=null&&!prop.HasBeenDestroyed){try{if(prop.Parent!=null)prop.UnParent();}finally{prop.Destroy();}}Props.Clear();
  }
  // Must run in the interaction body (SACS requests yield), never in finally.
  internal bool SkipExit;
  internal void Stop()
  {
   if(Stopped||!Live)return;Stopped=true;
   foreach(string role in new List<string>(Bound.Keys))if(role=="y")Unbind(role);
   // 0.38.31: a graph left mid-clip (the stand's GetOut never ended) also blocks the synchronous Exit request;
   // Dispose resets the driver without waiting.
   if(SkipExit){Bootstrap.Trace("ORIGINAL_SCENE_EXIT_SKIPPED; graph="+Graph);return;}
   BusinessAnimationHandoff.Exit(Lead,Driver,Generation);
  }
  public void Dispose()
  {
   if(Disposed)return;Disposed=true;StateMachineClient driver=Driver;Driver=null;
#if GAME
   Effects.Dispose();
#endif
   if(Owner!=null&&Owner.mCurrentStateMachine==driver)Owner.mCurrentStateMachine=null;
   if(Lead!=null&&!Lead.HasBeenDestroyed&&driver!=null&&Lead.BridgeOrigin!=null&&Lead.BridgeOrigin.IsOnStateMachine(driver))Lead.BridgeOrigin=null;
   try{if(driver!=null){try{driver.RemoveAllEventHandlers();driver.Reset();}finally{driver.Dispose();}}}
   finally{foreach(GameObject prop in Props)if(prop!=null&&!prop.HasBeenDestroyed){try{if(prop.Parent!=null)prop.UnParent();}finally{prop.Destroy();}}Props.Clear();Bound.Clear();}
  }
 }
}
