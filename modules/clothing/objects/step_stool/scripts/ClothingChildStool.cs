using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 // Original child rack clips use their normal floor root. The on/off clips
 // carry the 0.220703 m vertical and 0.211426 m forward stool displacement.
 // Shift the actor only BETWEEN those clips, so their motion is not doubled.
 [Persistable(false)]public sealed class ClothingChildStool : IDisposable
 {
  private static readonly List<ClothingChildStool> Active=new List<ClothingChildStool>();
  private readonly Sim mActor;
  private readonly int mGeneration;
  private readonly Vector3 mOrigin, mForward;
  private GameObject mStool;
  private bool mRaised, mFinished;
  private ClothingChildStool(Sim actor)
  {mActor=actor;mGeneration=Bootstrap.Generation;mOrigin=actor.Position;mForward=actor.ForwardVector;Active.Add(this);}

  public static ClothingChildStool Entrance(Sim actor,ClothingRack rack)
  {
   if(actor==null||rack==null||!actor.SimDescription.Child||!Bootstrap.Ready)return null;
   ClothingChildStool scope=new ClothingChildStool(actor);
   try{
    scope.mStool=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBClothingStepStool",ProductVersion.BaseGame) as GameObject;
    if(scope.mStool==null){scope.Dispose();return null;}
    ClothingStepStool tracked=scope.mStool as ClothingStepStool;
    if(tracked!=null){tracked.ActorId=actor.SimDescription.SimDescriptionId;tracked.Origin=scope.mOrigin;tracked.Forward=scope.mForward;}
    foreach(uint footprint in scope.mStool.GetFootprintNameHashes())scope.mStool.DisableFootprint(footprint);
    scope.mStool.SetPosition(scope.mOrigin+scope.mForward*0.21142578125f);
    scope.mStool.SetForward(scope.mForward);scope.mStool.AddToWorld();
    using(ClothingAnimationSession scene=ClothingAnimationSession.Stool(actor,scope.mStool)){
     if(!scene.Phase("StepOn",true)){scope.Dispose();return null;}
     scene.Stop();
    }
    if(!scope.Ready){scope.Dispose();return null;}
    scope.mRaised=true;
    actor.SetPosition(scope.mOrigin+scope.mForward*0.21142578125f+new Vector3(0f,0.220703125f,0f));
    Bootstrap.Trace("CLOTHING_CHILD_STOOL_ON; actor="+actor.ObjectId);
    return scope;
   }catch{scope.Dispose();throw;}
  }

  private bool Ready{get{return Bootstrap.Ready&&mGeneration==Bootstrap.Generation&&mActor!=null&&!mActor.HasBeenDestroyed&&mStool!=null&&!mStool.HasBeenDestroyed;}}

  // Call explicitly after the rack scene ends. This method may yield; Dispose
  // is deliberately non-yielding and safe in a C# finally/world reset path.
  public bool Finish()
  {
   if(mFinished)return true;
   mFinished=true;bool result=false;
   try{
    if(Ready){
     RestoreOrigin();
     using(ClothingAnimationSession scene=ClothingAnimationSession.Stool(mActor,mStool)){
      result=scene.Phase("StepOff",true);scene.Stop();
     }
     Bootstrap.Trace("CLOTHING_CHILD_STOOL_OFF; actor="+mActor.ObjectId+"; complete="+result);
    }
    return result;
   }finally{Dispose();}
  }

  private void RestoreOrigin(){RestoreOrigin(false);}
  private void RestoreOrigin(bool worldQuit)
  {
   if(!mRaised)return;mRaised=false;
   if(!GameStates.IsGameShuttingDown&&(worldQuit||Bootstrap.Ready&&mGeneration==Bootstrap.Generation)&&mActor!=null&&!mActor.HasBeenDestroyed){mActor.SetPosition(mOrigin);mActor.SetForward(mForward);}
  }

  public void Dispose()
  {
   Active.Remove(this);
   RestoreOrigin();GameObject stool=mStool;mStool=null;
   if(stool!=null&&!stool.HasBeenDestroyed)stool.Destroy();
  }
  public void Abort(){Dispose();}
  public static void Shutdown()
  {
   foreach(ClothingChildStool scope in new List<ClothingChildStool>(Active)){
    try{scope.RestoreOrigin(true);}catch(Exception ex){Bootstrap.Error("Clothing stool origin cleanup",ex);}
    finally{scope.Dispose();}
   }
   Active.Clear();
  }
 }
}
