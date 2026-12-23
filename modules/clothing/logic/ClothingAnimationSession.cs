using System;using System.Collections.Generic;
using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;
using Sims3.SimIFace.SACS;
namespace Elanvr.OpenForBusiness
{
 [Persistable(false)]public sealed class ClothingAnimationSession:IDisposable
 {
  private static readonly List<ClothingAnimationSession> Active=new List<ClothingAnimationSession>();
  private StateMachineClient mDriver;private InteractionInstance mOwner;private readonly Sim mActor,mPartner;private readonly GameObject mTarget;private readonly int mGeneration=Bootstrap.Generation;private readonly string mGraph;
  private string mPhase="Enter",mLastNative="none";private int mMarkers;private bool mFailed,mChangeDue,mInitializationStarted;private ClothingParcel mParcel;private bool mAttached;private Sim mRevealActor;private bool mRevealed,mParcelReturned;private Function mRevealPrepared,mOnParcelReturned;
  private ClothingAnimationSession(Sim actor,GameObject target,string graph,Sim partner,ClothingParcel parcel)
  {
   // AcquireDriver may suspend (allowYield=true in the native source). Never
   // suspend a constructor before the simulator has a completed object to
   // retain. Like the approved checkout, publish first and initialize later.
   mActor=actor;mTarget=target;mPartner=partner;mGraph=graph;mParcel=parcel;
  }
  private void Record(string text){ClothingDiagnostics.Record("scene",mGraph+"; phase="+mPhase+"; "+text,mActor,mTarget);}
  private static ClothingAnimationSession Prepare(Sim actor,GameObject target,string graph,Sim partner,ClothingParcel parcel)
  {ClothingAnimationSession scene=new ClothingAnimationSession(actor,target,graph,partner,parcel);Active.Add(scene);return scene;}
  private static ClothingAnimationSession Create(Sim actor,GameObject target,string graph,Sim partner,ClothingParcel parcel)
  {ClothingAnimationSession scene=Prepare(actor,target,graph,partner,parcel);try{scene.Initialize(actor.CurrentInteraction);return scene;}catch{scene.Dispose();throw;}}
  public void Initialize(InteractionInstance owner)
  {
   if(mInitializationStarted)throw new InvalidOperationException("La escena de ropa ya se inicializó.");mInitializationStarted=true;mOwner=owner;
   if(!Bootstrap.Ready||mGeneration!=Bootstrap.Generation)throw new InvalidOperationException("La escena pertenece a otro mundo.");
   if(mPartner==null&&!ClothingAnimationHandoff.Idle(mActor,mGeneration))throw new InvalidOperationException("La postura inicial de ropa ya no está disponible.");
   Record("acquire begin; nativeOwner="+(owner!=null));
   try{
    if(owner!=null){owner.AcquireStateMachine(mGraph);mDriver=owner.mCurrentStateMachine;}else mDriver=StateMachineClient.Acquire(mActor,mGraph);
    if(mDriver==null)throw new InvalidOperationException("No se pudo crear la animación de ropa.");if(!Bootstrap.Ready||mGeneration!=Bootstrap.Generation||!Valid(mActor))throw new InvalidOperationException("La escena cambió de mundo o se canceló durante la adquisición.");Record("acquire complete");
    mDriver.EventFired+=OnNativeEvent;
    // A live object actor must not change its parent while its CLIP plays.
    // Prepare the hidden garment prop before binding, as with checkout bills.
    if(mParcel!=null){mAttached=mParcel.Parent==mActor&&mActor.GetObjectInRightHand()==mParcel;if(!mAttached)mAttached=mParcel.ParentToSlot(mActor,Sim.ContainmentSlots.RightHand);if(!mAttached)throw new InvalidOperationException("No se pudo preparar el paquete de ropa en la mano.");mParcel.SetHiddenFlags(HiddenFlags.Everything);Record("hidden garments prepared");}
    Record("bind x");mDriver.SetActor("x",mActor);if(mPartner!=null){Record("bind y");mDriver.SetActor("y",mPartner);}
    if(mTarget is ClothingRack){mDriver.SetActor("rack",mTarget);if(mParcel!=null)mDriver.SetActor("parcel",mParcel);}else if(mGraph=="ElanvrOFBClothingStepStoolChild")mDriver.SetActor("stool",mTarget);else if(mGraph!="ElanvrOFBClothingMirror")mDriver.SetActor("booth",mTarget);
    // Return garments stay hidden until their own prepared object pose.
    mDriver.AddPersistentSynchronousScriptEventHandler(49000,PhaseEnded);
    mDriver.AddPersistentSynchronousScriptEventHandler(49001,RevealActor);
    mDriver.AddPersistentSynchronousScriptEventHandler(49002,GarmentReady);
    mDriver.AddPersistentSynchronousScriptEventHandler(101,ChangeMarker);
    if(mParcel!=null){mDriver.AddPersistentSynchronousScriptEventHandler(100,HideParcel);mDriver.AddPersistentSynchronousScriptEventHandler(101,ShowParcel);}
    Record("enter x");mDriver.EnterState("x","Enter");if(mPartner!=null){Record("enter y");mDriver.EnterState("y","Enter");}Record("initialized; "+Readiness);
   }catch{mFailed=true;throw;}
  }
  public static ClothingAnimationSession PrepareBooth(Sim actor,FittingBooth booth,Sim partner)
  {return Prepare(actor,booth,(partner!=null?"ElanvrOFBFittingBoothPair":"ElanvrOFBClothingBooth"+(actor.SimDescription.Child?"Child":""))+booth.AnimationSuffix,partner,null);}
  public static ClothingAnimationSession Rack(Sim actor,ClothingRack rack,ClothingParcel parcel)
  {return Create(actor,rack,"ElanvrOFBClothingRack"+(actor.SimDescription.Child?"Child":"")+rack.AnimationSuffix,null,parcel);}
  public static ClothingAnimationSession Return(Sim actor,ClothingRack rack,ClothingParcel parcel,Function onReturned)
  {ClothingAnimationSession scene=Create(actor,rack,"ElanvrOFBClothingReturn"+(actor.SimDescription.Child?"Child":""),null,parcel);scene.mOnParcelReturned=onReturned;return scene;}
  public bool ParcelReturned{get{return mParcelReturned;}}
  public static ClothingAnimationSession Mirror(Sim actor,GameObject mirror)
  {return Create(actor,mirror,"ElanvrOFBClothingMirror",null,null);}
  public static ClothingAnimationSession Booth(Sim actor,FittingBooth booth,Sim partner)
  {ClothingAnimationSession scene=PrepareBooth(actor,booth,partner);try{scene.Initialize(actor.CurrentInteraction);return scene;}catch{scene.Dispose();throw;}}
  public static ClothingAnimationSession Extras(Sim actor,FittingBooth booth)
  {return Create(actor,booth,"ElanvrOFBFittingBoothExtras"+(actor.SimDescription.Child?"Child":"")+booth.AnimationSuffix,null,null);}
  public static ClothingAnimationSession Stool(Sim actor,GameObject stool)
  {return Create(actor,stool,"ElanvrOFBClothingStepStoolChild",null,null);}
  private static bool Valid(Sim actor)
  {return actor!=null&&!actor.HasBeenDestroyed&&!actor.HasExitReason(ExitReason.Canceled|ExitReason.RouteFailed|ExitReason.SynchronizationFailed|ExitReason.InterruptionRequested);}
  public bool Ready{get{return !mFailed&&mDriver!=null&&Bootstrap.Ready&&Bootstrap.Generation==mGeneration&&Valid(mActor)&&(mPartner==null||Valid(mPartner))&&mTarget!=null&&!mTarget.HasBeenDestroyed;}}
  public string Readiness{get{return "ready="+Ready+"; failed="+mFailed+"; driver="+(mDriver!=null)+"; generation="+mGeneration+"/"+Bootstrap.Generation+"; bootstrap="+Bootstrap.Ready+"; actorValid="+Valid(mActor)+"; partnerValid="+(mPartner==null||Valid(mPartner))+"; targetValid="+(mTarget!=null&&!mTarget.HasBeenDestroyed)+"; native="+mLastNative;}}
  private void OnNativeEvent(StateMachineClient driver,IEvent ev){if(driver==mDriver&&ev!=null&&(ev.EventSubType==3||ev.EventSubType==5||ev.EventSubType==8||ev.EventSubType==9||ev.EventSubType==11))mLastNative=ev.EventSubType+":"+ev.EventId+":"+ev.EventMessage;}
  private void PhaseEnded(StateMachineClient driver,IEvent ev){if(driver==mDriver)mMarkers++;}
  private void ChangeMarker(StateMachineClient driver,IEvent ev){if(driver==mDriver&&mPhase=="Change")mChangeDue=true;}
  private void HideParcel(StateMachineClient driver,IEvent ev){if(mParcel!=null&&!mParcel.HasBeenDestroyed)mParcel.SetHiddenFlags(HiddenFlags.Everything);}
  private void ShowParcel(StateMachineClient driver,IEvent ev)
  {if(mPhase=="PutBack"){if(driver!=mDriver||!Ready||mParcelReturned)return;HideParcel(driver,ev);mParcelReturned=true;Function returned=mOnParcelReturned;mOnParcelReturned=null;if(returned!=null)returned();return;}if(mPhase!="GetClothes"||!Ready||mParcel==null||mParcel.HasBeenDestroyed)return;if(!mAttached||mParcel.Parent!=mActor){mFailed=true;return;}mParcel.SetHiddenFlags(HiddenFlags.Nothing);}
  private void RevealActor(StateMachineClient driver,IEvent ev)
  {FittingBooth booth=mTarget as FittingBooth;if(driver!=mDriver||!Ready||booth==null||mRevealActor==null)return;if(mRevealPrepared!=null)mRevealPrepared();booth.ShowActor(mRevealActor);mRevealed=true;Record("exit pose prepared; actor revealed from clip");}
  private void GarmentReady(StateMachineClient driver,IEvent ev)
  {if(driver==mDriver&&Ready&&mPhase=="PutBack"&&!mParcelReturned&&mParcel!=null&&!mParcel.HasBeenDestroyed&&mParcel.Parent==mActor)mParcel.SetHiddenFlags(HiddenFlags.Nothing);}
  // Rebase the exit while hidden. Its body CLIP is authored in this outward
  // frame, so the final standing bridge needs no visible 180-degree snap.
  public bool LeaveBooth(string phase,Sim actor){return LeaveBooth(phase,actor,null);}
  public bool LeaveBooth(string phase,Sim actor,Function revealPrepared)
  {
   FittingBooth booth=mTarget as FittingBooth;if(!Ready||booth==null||actor==null||(actor!=mActor&&actor!=mPartner)||!booth.HiddenActors.Contains(actor.SimDescription.SimDescriptionId))return false;
   Vector3 previous=actor.ForwardVector;mRevealActor=actor;mRevealed=false;mRevealPrepared=revealPrepared;actor.SetForward(-previous);
   try{bool done=Phase(phase,true);if(done&&!mRevealed){mFailed=true;Record("exit missing prepared-pose reveal marker");}return done&&mRevealed;}
   finally{if(!mRevealed&&!actor.HasBeenDestroyed)actor.SetForward(previous);mRevealActor=null;mRevealPrepared=null;}
  }
  public bool ParcelAttached{get{return mAttached&&mParcel!=null&&!mParcel.HasBeenDestroyed&&mParcel.Parent==mActor&&mParcel.GetHiddenFlags()==HiddenFlags.Nothing;}}
  public bool Phase(string phase,bool wait)
  {return Phase(phase,wait,null);}
  public bool Change(Function apply){if(apply==null)return false;return Phase("Change",true,apply);}
  private bool Phase(string phase,bool wait,Function apply)
  {
   if(!Ready){Record("request rejected; state="+phase+"; "+Readiness);return false;}int expected;double duration;if(!ClothingExtensionInfo.TryPhase(mGraph,phase,out expected,out duration)){expected=ClothingAnimationInfo.EndMarkers(mGraph,phase);duration=ClothingAnimationInfo.Duration(mGraph,phase);}
   if(expected<0){Bootstrap.Trace("CLOTHING_UNKNOWN_PHASE; graph="+mGraph+"; phase="+phase);return false;}
   mPhase=phase;mMarkers=0;mChangeDue=false;bool changed=apply==null;Bootstrap.Trace("CLOTHING_ANIM_BEGIN; graph="+mGraph+"; phase="+phase+"; actor="+mActor.ObjectId);
   // Native completion acknowledges the whole command, including its prop
   // actors. Script events are choreography, not one guaranteed callback per
   // Play node. Use the bounded native wait for normal phases and exits.
   if(apply==null){try{mDriver.RequestState(wait,"x",phase);mDriver.FlushEventQueue();}catch(SacsErrorException ex){mFailed=true;ClothingDiagnostics.Record("animation",phase+" native failure: "+ex.Message,mActor,mTarget);throw;}bool nativeComplete=Ready;
    // A pair phase without an x clip (second Sim / curtain only) completes for x at
    // once while y and the booth still play: wait for their own end markers.
    if(nativeComplete&&wait&&expected>0&&mMarkers<expected&&OtherActorsOnly(mGraph,phase)){long until=Simulator.TicksElapsed()+(long)(60*Math.Max(20,duration*5+5)/1.6);while(Ready&&mMarkers<expected&&Simulator.TicksElapsed()<until)Simulator.Sleep(0u);nativeComplete=Ready&&mMarkers>=expected;if(!nativeComplete)mFailed=true;}
    ClothingDiagnostics.Record("animation",phase+" nativeComplete="+nativeComplete+"; scriptMarkers="+mMarkers+"/"+expected+"; "+Readiness,mActor,mTarget);return nativeComplete;}
   mDriver.RequestState(false,"x",phase);if(!wait||expected==0)return Ready;
   // Change has one body root and its own end marker. Its outfit event can
   // yield; pump the application here, outside the synchronous SACS callback.
   // Same native tick conversion as StateMachineClient's own SACS timeout.
   long deadline=Simulator.TicksElapsed()+(long)(60*Math.Max(20,duration*5+5)/1.6);
   while(Ready&&Simulator.TicksElapsed()<deadline){if(!changed&&mChangeDue){apply();changed=true;}if(mMarkers>=expected)break;Simulator.Sleep(0u);}
   bool complete=Ready&&mMarkers>=expected&&changed;if(!complete)mFailed=true;
   ClothingDiagnostics.Record("animation",phase+" received="+mMarkers+"; expected="+expected+"; complete="+complete,mActor,mTarget);return complete;
  }
  // ElanvrOFBFittingBoothPair states with no x clip (tools/build_clothing_animations.py).
  internal static bool OtherActorsOnly(string graph,string phase)
  {return graph!=null&&graph.StartsWith("ElanvrOFBFittingBoothPair")&&(phase=="SecondIn"||phase=="SecondOut"||phase=="RejectedOut"||phase.StartsWith("Billow"));}
  // The three-argument native overload already has a 60 Sim-minute timeout.
  // It is the same request contract used by the approved checkout/restock.
  // Native HoldAllPoses retains the finished body/object pose during pauses.
  // Starting StandingPosture here drops the scene without an outgoing bridge.
  public bool IdleBetweenPhases(){return Ready;}
  public void Stop(){if(mDriver!=null&&Bootstrap.Ready&&mGeneration==Bootstrap.Generation){if(mPartner==null)ClothingAnimationHandoff.Exit(mActor,mDriver,mGeneration);else mDriver.RequestState(true,"x","Exit");}}
  public void RebindPartner(){if(!Ready||mPartner==null)throw new InvalidOperationException("La pareja ya no pertenece a la escena del probador.");mDriver.SetActor("y",mPartner);}
  public void Dispose()
  {
   Active.Remove(this);mOnParcelReturned=null;mRevealPrepared=null;StateMachineClient driver=mDriver;mDriver=null;
   ClothingAnimationHandoff.Forget(mActor,driver);ClothingAnimationHandoff.Forget(mPartner,driver);
   if(mOwner!=null&&mOwner.mCurrentStateMachine==driver)mOwner.mCurrentStateMachine=null;mOwner=null;
   try{if(driver!=null){driver.EventFired-=OnNativeEvent;driver.RemoveAllEventHandlers();driver.Reset();}}catch(SacsErrorException ex){Bootstrap.Error("Clothing animation reset",ex);}finally{if(driver!=null)driver.Dispose();}
  }
  public static void Shutdown(){foreach(ClothingAnimationSession session in new List<ClothingAnimationSession>(Active))session.Dispose();Active.Clear();}
 }
}
