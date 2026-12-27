using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    [Persistable(false)]public sealed class ClothingFittingJourney:IDisposable
    {
        public delegate bool FittingWait(float minutes);
        private readonly InteractionInstance mOwner;private readonly Sim mActor;private readonly ClothingRack mRack;private readonly int mGeneration;
        private readonly FittingWait mWait;private readonly ClothingCategory? mCategory;
        private FittingBooth mBooth;private ClothingTrial mTrial;private ClothingOutfitLine mLine;private ClothingParcel mParcel;private StateMachineClient mCarry;
        private bool mHidden,mHandedOff,mDone,mDisposed,mCarryReady;private ClothingRackUse mRackUse;
        public ClothingFittingJourney(InteractionInstance owner,Sim actor,ClothingRack rack,FittingWait wait)
         :this(owner,actor,rack,wait,null){}
        public ClothingFittingJourney(InteractionInstance owner,Sim actor,ClothingRack rack,FittingWait wait,ClothingCategory? category)
        {mOwner=owner;mActor=actor;mRack=rack;mWait=wait;mCategory=category;mGeneration=Bootstrap.Generation;}
        private bool Current{get{return Bootstrap.Ready&&mGeneration==Bootstrap.Generation&&mActor!=null&&!mActor.HasBeenDestroyed&&!mActor.HasExitReason(ExitReason.Canceled|ExitReason.InterruptionRequested);}}
        private void Stage(string stage){ClothingDiagnostics.Record("try-on",stage,mActor,mBooth);}
        public bool Execute()
        {
            if(!Current||mRack==null||mRack.HasBeenDestroyed||mRack.Quantity<=0||!AcquireRack())return false;
            if(!mOwner.Autonomous&&mActor.IsSelectable){
                ClothingCategory category=ClothingCategoryMenu.Resolve(mCategory,mActor.SimDescription);Stage("category from interaction; category="+category);if(!ClothingCategoryMenu.Allowed(mActor.SimDescription,category))return false;
                mLine=ClothingActions.Select(mActor,mActor.SimDescription,category,false);if(mLine==null)return false;
                if(mLine.CollectionOnly||mLine.Outfit==null){Bootstrap.Notify(mActor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Para probar un conjunto, elige ropa de cuerpo entero o combina una parte superior y una inferior."),false);return false;}mLine.Wear=false;
            }else{Stage("choose temporary autonomous trial");mLine=ClothingTrialSelection.Automatic(mActor);if(mLine==null)return false;}
            Stage("route rack");if(!Current||!ClothingActions.RouteRack(mActor,mRack))return false;
            VisitData visit=Market.Visit(mActor);if(visit!=null&&visit.BasketCount>0)CustomerBasket.RemoveCarry(visit);
            if(mActor.GetObjectInLeftHand()!=null||mActor.GetObjectInRightHand()!=null)return false;
            mParcel=ClothingActions.Parcel();Stage("collect garments");
            using(ClothingChildStool stool=mActor.SimDescription.Child?ClothingChildStool.Entrance(mActor,mRack):null){if(mActor.SimDescription.Child&&stool==null)return false;
                using(ClothingAnimationSession motion=ClothingAnimationSession.Rack(mActor,mRack,mParcel)){if(!motion.Phase("GetClothes",true)||!motion.ParcelAttached)return false;StartCarry();motion.Stop();}if(stool!=null&&!stool.Finish())return false;}
            ReleaseRack();RebuildCarryAfterScene("rack");Stage("carry garments");
            if(!RouteFreeBooth())return false;mBooth.Occupant=mActor;
            // Keep carrying through GetIn. Release the mask only once the
            // completed entry has hidden the Sim inside the booth.
            using(ClothingAnimationSession motion=ClothingAnimationSession.Booth(mActor,mBooth,null)){
                Stage("enter booth");if(!motion.Phase("GetIn",true))return false;mBooth.HideActor(mActor);mHidden=true;
                StopCarry();mParcel.UnParent();mParcel.Destroy();mParcel=null;
                if(mLine!=null){mTrial=new ClothingTrial(mActor,mBooth,mLine);Stage("preview clothes");if(!motion.Change(delegate{if(!mTrial.Apply())throw new InvalidOperationException("No se pudo mostrar la ropa de prueba.");}))return false;}
                Stage("inside booth");mBooth.TrialRack=mRack;mBooth.AcceptingJoin=true;
                try{for(int minute=0;minute<ClothingRules.TryOnMinutes;minute++){
                    if(!mWait(1))return false;
                    if(mBooth.RequestedPartner!=null){mHandedOff=ClothingBoothSocials.QueueFromInside(mBooth,mActor,mBooth.RequestedPartner,mBooth.RequestedBaby,mBooth.RequestedAccepted);if(mHandedOff){if(mTrial!=null)mTrial.Restore();motion.Stop();mDone=true;return true;}mBooth.RequestedPartner=null;}
                }}
                finally{mBooth.AcceptingJoin=false;mBooth.TrialRack=null;if(!mHandedOff)mBooth.RequestedPartner=null;}
                // A refused joiner reacting on the entrance: let it finish and step aside first.
                for(int wait=0;wait<10&&mBooth.EntranceUser!=null&&!mBooth.EntranceUser.HasBeenDestroyed;wait++){if(wait==0)Stage("wait for entrance");if(!mWait(1))return false;}
                Stage("leave wearing trial clothes");if(!motion.LeaveBooth("GetOut",mActor))return false;mHidden=false;if(mTrial!=null&&!mTrial.EnsureApplied())return false;motion.Stop();mBooth.Occupant=null;
            }
            if(mTrial!=null&&!mTrial.EnsureApplied())return false;if(!InspectMirror())return false;
            if(!Current||!ClothingBoothRouting.Front(mActor,mBooth,null))return false;mBooth.Occupant=mActor;
            using(ClothingAnimationSession motion=ClothingAnimationSession.Booth(mActor,mBooth,null)){
                Stage("return to booth");if(!motion.Phase("GetIn",true))return false;mBooth.HideActor(mActor);mHidden=true;
                Stage("restore original clothes");if(mTrial!=null&&!motion.Change(mTrial.Restore))return false;
                // Prepare the return grip while still inside, before GetOut
                // can reveal the Sim. Keep the parcel hidden until that marker.
                Stage("prepare return garments inside booth");mParcel=ClothingActions.Parcel();if(!mParcel.ParentToSlot(mActor,Sim.ContainmentSlots.RightHand))return false;StartCarry();
                if(!motion.LeaveBooth("GetOut",mActor,ShowCarriedGarments))return false;mHidden=false;motion.Stop();mBooth.Occupant=null;
            }
            RebuildCarryAfterScene("booth");Stage("carry clothes back to rack");
            if(!Current)return false;ClothingRack returning=ClothingRackUse.Find(mActor,mRack,false);mRackUse=ClothingRackUse.Claim(mActor,returning);
            if(mRackUse==null){Stage("all racks busy; release temporary garments without waiting");StopCarry();mDone=true;return true;}
            if(!ClothingActions.RouteRack(mActor,returning))return false;Stage("put clothes back");
            using(ClothingChildStool stool=mActor.SimDescription.Child?ClothingChildStool.Entrance(mActor,returning):null){if(mActor.SimDescription.Child&&stool==null)return false;
                using(ClothingAnimationSession motion=ClothingAnimationSession.Return(mActor,returning,mParcel,StopCarry)){if(!motion.Phase("PutBack",true)||!motion.ParcelReturned)return false;motion.Stop();}if(stool!=null&&!stool.Finish())return false;}
            mDone=true;Stage("trial complete; no stock consumed");return true;
        }
        private bool RouteFreeBooth()
        {
            List<FittingBooth> candidates=new List<FittingBooth>();foreach(FittingBooth booth in mActor.LotCurrent.GetObjects<FittingBooth>())if(!booth.HasBeenDestroyed&&!booth.Busy&&booth.UseCount==0)candidates.Add(booth);
            candidates.Sort(delegate(FittingBooth a,FittingBooth b){return(a.Position-mActor.Position).Length().CompareTo((b.Position-mActor.Position).Length());});
            foreach(FittingBooth booth in candidates){if(!Current)return false;if(!booth.Claim(mActor,null))continue;mBooth=booth;Stage("route free booth");if(ClothingBoothRouting.Front(mActor,booth,null))return true;booth.Release(mActor);mBooth=null;if(mActor.HasExitReason(ExitReason.Canceled))return false;mActor.RemoveExitReason(ExitReason.RouteFailed);}
            return false;
        }
        private bool InspectMirror()
        {
            Stage("find mirror");List<GameObject> mirrors=new List<GameObject>();foreach(GameObject obj in mActor.LotCurrent.GetObjects<GameObject>())if(obj is IMirror&&!obj.HasBeenDestroyed&&obj.UseCount==0)mirrors.Add(obj);
            mirrors.Sort(delegate(GameObject a,GameObject b){return(a.Position-mActor.Position).Length().CompareTo((b.Position-mActor.Position).Length());});
            foreach(GameObject mirror in mirrors){if(!Current)return false;Stage("route mirror");using(ClothingMirrorUse use=ClothingMirrorUse.Claim(mActor,mirror)){if(use==null)continue;ExitReason previous=mActor.ExitReason;if(!use.Route()){mActor.RemoveExitReason((ExitReason.RouteFailed|ExitReason.ObjectInUse|ExitReason.TimedOut)&~previous);continue;}
                Stage("inspect trial outfit in mirror");if(mActor.SimDescription.Child)return mWait(3);
                using(ClothingAnimationSession motion=ClothingAnimationSession.Mirror(mActor,mirror)){string[] phases={"Casual","Teeth","Twist"};int first=RandomUtil.GetInt(0,2);for(int n=0;n<3;n++)if(!motion.Phase(phases[(first+n)%3],true)||!motion.IdleBetweenPhases()||!mWait(1))return false;motion.Stop();}return true;}
            }
            // Original branch tolerates no reachable mirror and continues the
            // return/restore path; it must not strand the temporary outfit.
            return mWait(2);
        }
        private bool AcquireRack(){if(!Current)return false;mRackUse=ClothingRackUse.Claim(mActor,mRack);return mRackUse!=null;}
        private void ReleaseRack(){if(mRackUse!=null){mRackUse.Dispose();mRackUse=null;}}
        public static void RecoverOrphans()
        {foreach(ClothingParcel parcel in Sims3.Gameplay.Queries.GetObjects<ClothingParcel>())if(parcel.BuyerId==0&&!parcel.Paid){Sim actor=parcel.Parent as Sim;if(actor!=null){StateMachineClient carry=actor.CarryStateMachine;if(carry!=null&&carry.Name==parcel.CustomCarryGraphName){actor.CarryStateMachine=null;try{carry.Reset();}finally{carry.Dispose();}}}if(parcel.Parent!=null)parcel.UnParent();parcel.Destroy();}}
        private void CarryGarmentReady(StateMachineClient driver,IEvent ev)
        {if(driver==mCarry&&Current&&mParcel!=null&&!mParcel.HasBeenDestroyed&&mParcel.Parent==mActor){if(!mCarryReady)mParcel.SetHiddenFlags(mHidden?HiddenFlags.Everything:HiddenFlags.Nothing);mCarryReady=true;}}
        private void ShowCarriedGarments(){if(Current&&mCarryReady&&mCarry!=null&&mParcel!=null&&!mParcel.HasBeenDestroyed&&mParcel.Parent==mActor)mParcel.SetHiddenFlags(HiddenFlags.Nothing);}
        private void StartCarry(){StartCarry(false);}
        private void StartCarry(bool walking)
        {
            mCarryReady=false;
            // During the hidden preparation the prop waits for its pose event.
            // A walking replacement keeps the already visible prop in hand.
            if(!walking)mParcel.SetHiddenFlags(HiddenFlags.Everything);
            CarryUtils.Acquire(mActor,mParcel.CustomCarryGraphName);mCarry=mActor.CarryStateMachine;
            if(!Current)throw new InvalidOperationException("El transporte pertenece a otra escena.");
            if(mCarry==null)throw new InvalidOperationException("No se pudo preparar el transporte de prendas.");
            // Early grip is a partial overlay on a live full-body scene.
            // Fresh walking initialization may adopt only completed standing,
            // matching the working native EnterWhileHolding path in 0.26.6.
            mCarry.UseActorBridgeOrigins=walking;
            mCarry.AddPersistentSynchronousScriptEventHandler(49002,CarryGarmentReady);
            StateMachineClient carry=mCarry;
            try{CarrySystem.EnterWhileHolding(mActor,mParcel);}
            finally{carry.UseActorBridgeOrigins=false;}
            if(!Current||mCarry!=carry)throw new InvalidOperationException("El transporte de prendas se interrumpio.");
            long deadline=Simulator.TicksElapsed()+150;while(Current&&!mCarryReady&&Simulator.TicksElapsed()<deadline)Simulator.Sleep(0u);
            if(!Current||!mCarryReady)throw new InvalidOperationException("La prenda no confirmo su pose en la mano.");
            Stage(walking?"fresh native walking carry ready":"early garment grip ready");
        }
        private void RebuildCarryAfterScene(string previous)
        {
            if(!Current||mCarry==null||mActor.CarryStateMachine!=mCarry||mParcel==null||mParcel.HasBeenDestroyed||mParcel.Parent!=mActor||mActor.GetObjectInRightHand()!=mParcel)throw new InvalidOperationException("Las prendas ya no pertenecen a este transporte.");
            BridgeOrigin origin=mActor.BridgeOrigin;
            if(origin!=null&&(mActor.Standing==null||!origin.IsOnStateMachine(mActor.Standing.CurrentStateMachine)))throw new InvalidOperationException("El relevo corporal de las prendas sigue pendiente.");
            Stage("fresh native Enter to Carry after "+previous+" scene disposal");
            // CarryTrash has no Carry -> Carry edge. Retire the earlier overlay
            // without touching the prop, then use a fresh native Enter -> Carry
            // after the finite body/stool scene has completely released it.
            StopCarry(false);
            // Native EnterWhileHolding adds its user unconditionally.
            if(mParcel.IsActorUsingMe(mActor))mParcel.RemoveFromUseList(mActor);
            StartCarry(true);
        }
        private void StopCarry(){StopCarry(true);}
        private void StopCarry(bool conceal)
        {
            if(conceal&&mParcel!=null&&!mParcel.HasBeenDestroyed)mParcel.SetHiddenFlags(HiddenFlags.Everything);
            StateMachineClient carry=mCarry;mCarry=null;
            if(carry!=null){ClothingAnimationHandoff.Forget(mActor,carry);try{carry.Reset();}finally{carry.Dispose();if(mActor.CarryStateMachine==carry)mActor.CarryStateMachine=null;}}
        }
        public void Dispose()
        {
            if(mDisposed)return;mDisposed=true;Stage("end; success="+mDone+"; handoff="+mHandedOff);
            Cleanup(delegate{if(mHidden&&!mHandedOff&&mBooth!=null)mBooth.ShowActor(mActor);});
            Cleanup(delegate{if(mTrial!=null){mTrial.Dispose();mTrial=null;mLine=null;}else ClothingOutfits.Release(mLine);mLine=null;});
            Cleanup(ReleaseRack);Cleanup(StopCarry);Cleanup(delegate{if(mParcel!=null&&!mParcel.HasBeenDestroyed){if(mParcel.Parent!=null)mParcel.UnParent();mParcel.Destroy();mParcel=null;}});
            Cleanup(delegate{if(mBooth!=null&&!mHandedOff)mBooth.Release(mActor);});
        }
        private static void Cleanup(Sims3.Gameplay.Function action){try{action();}catch(Exception ex){Bootstrap.Error("Fitting journey cleanup",ex);}}
    }
}
