using System;using System.Collections.Generic;
using Sims3.Gameplay;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 [Persistable(false)]public sealed class BusinessPerkRallyScene:IDisposable
 {
  private static readonly List<BusinessPerkRallyScene> Active=new List<BusinessPerkRallyScene>();
  private readonly string mGraph;private readonly bool mNeedsProp;private readonly Sim mActor;private readonly InteractionInstance mOwner;private readonly int mGeneration;
  private StateMachineClient mDriver;private BusinessAnimationProp mProp;private bool mDisposed,mFailed;
  private BusinessPerkRallyScene(Sim actor,string graph,bool prop){mGraph=graph;mNeedsProp=prop;mActor=actor;mOwner=actor.CurrentInteraction;mGeneration=Bootstrap.Generation;}
  public bool Ready{get{return !mDisposed&&!mFailed&&Bootstrap.Ready&&mGeneration==Bootstrap.Generation&&mActor!=null&&!mActor.HasBeenDestroyed&&mActor.CurrentInteraction==mOwner&&!mActor.HasExitReason(ExitReason.Default);}}
  public static BusinessPerkRallyScene Create(Sim actor){return Create(actor,"ElanvrOFBRallyOriginal",true);}
  public static BusinessPerkRallyScene Solo(Sim actor,string graph){return Create(actor,graph,false);}
  private static BusinessPerkRallyScene Create(Sim actor,string graph,bool prop)
  {
   if(actor==null||actor.GetObjectInRightHand()!=null||actor.GetObjectInLeftHand()!=null)return null;
   BusinessPerkRallyScene scene=new BusinessPerkRallyScene(actor,graph,prop);Active.Add(scene);
   try{scene.Initialize();return scene;}catch(ResetException){scene.Dispose();throw;}catch(Exception ex){scene.Dispose();Bootstrap.Error("PerkRally.Create",ex);return null;}
  }
  private void Initialize()
  {
   if(!Ready)throw new InvalidOperationException("Rally owner invalid");
   if(mNeedsProp){mProp=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBPropMegaphone",ProductVersion.BaseGame)as BusinessAnimationProp;if(mProp==null)throw new InvalidOperationException("Megaphone factory failed");mProp.SetHiddenFlags(HiddenFlags.Everything);mProp.AddToWorld();}
   StateMachineClient acquired=StateMachineClient.Acquire(mActor,mGraph);
   if(mDisposed){if(acquired!=null){try{acquired.Reset();}finally{acquired.Dispose();}}throw new InvalidOperationException("Rally disposed during acquisition");}
   mDriver=acquired;if(!Ready||mDriver==null)throw new InvalidOperationException("Rally acquisition invalid");
   mDriver.SetActor("x",mActor);if(mNeedsProp){mDriver.SetActor("megaphone",mProp);
   mDriver.AddPersistentSynchronousScriptEventHandler(100,delegate(StateMachineClient sm,IEvent e){Hide();});
   mDriver.AddPersistentSynchronousScriptEventHandler(101,delegate(StateMachineClient sm,IEvent e){if(!Ready||mProp.HasBeenDestroyed||mActor.GetObjectInRightHand()!=null||!mProp.ParentToSlot(mActor,Sim.ContainmentSlots.RightHand)){mFailed=true;return;}mProp.SetHiddenFlags(HiddenFlags.Nothing);Bootstrap.Trace("PERK_MEGAPHONE_ATTACHED; sim="+mActor.SimDescription.SimDescriptionId);});
   mDriver.AddPersistentSynchronousScriptEventHandler(102,delegate(StateMachineClient sm,IEvent e){Hide();});
   }
   mDriver.EnterState("x","Enter");
  }
  private void Hide(){if(mProp==null||mProp.HasBeenDestroyed)return;mProp.SetHiddenFlags(HiddenFlags.Everything);if(mProp.Parent!=null)mProp.UnParent();Bootstrap.Trace("PERK_MEGAPHONE_HIDDEN; sim="+mActor.SimDescription.SimDescriptionId);}
  public bool Phase(string state)
  {if(!Ready||mDriver==null)return false;Bootstrap.Trace("PERK_RALLY_PHASE; sim="+mActor.SimDescription.SimDescriptionId+"; state="+state);mDriver.RequestState(true,"x",state);mDriver.FlushEventQueue();return Ready;}
  // Request the final pose/exit only from the interaction body, never in finally.
  public void Finish(){if(Ready&&mDriver!=null){if(!mNeedsProp||Phase("End"))ClothingAnimationHandoff.Exit(mActor,mDriver,mGeneration);}}
  public void Dispose()
  {
   if(mDisposed)return;mDisposed=true;Active.Remove(this);StateMachineClient driver=mDriver;mDriver=null;
   try{if(driver!=null)driver.Reset();}catch(SacsErrorException ex){Bootstrap.Error("PerkRally.Reset",ex);}
   finally{try{if(driver!=null)driver.Dispose();}finally{Hide();BusinessAnimationProp prop=mProp;mProp=null;if(prop!=null&&!prop.HasBeenDestroyed)prop.Destroy();}}
  }
  public static void Shutdown(){foreach(BusinessPerkRallyScene scene in new List<BusinessPerkRallyScene>(Active))scene.Dispose();}
 }
}
