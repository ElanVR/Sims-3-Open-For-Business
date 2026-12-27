#if GAME
using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    [Persistable]public sealed class ClothingBoothMemory
    {public ulong Lead,Partner;public double Time;public bool Accepted,TryForBaby,Public;}
    public static class ClothingBoothSocials
    {
        private static readonly List<BoothPair> Active=new List<BoothPair>();
        private static readonly ReactionBroadcasterParams PublicParams=new ReactionBroadcasterParams { PulseRadius=3f,AffectBroadcasterRoomOnly=true,ReactToMultiplePulses=false };
        public static void Bind(FittingBooth booth)
        {
            if(booth.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(booth.Interactions))if(pair!=null&&pair.InteractionDefinition is BoothRomance.Definition)booth.RemoveInteractionByType(new BoothRomance.Definition());
            booth.AddInteraction(new BoothRomance.Definition(false));
            booth.AddInteraction(new BoothRomance.Definition(true));
        }
        // TS2 rack TTAB "Ask To Join.../WooHoo|Try For Baby" (2018/201B).
        public static void BindRack(ClothingRack rack)
        {
            if(rack.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(rack.Interactions))if(pair!=null&&pair.InteractionDefinition is BoothAskToJoin.Definition)rack.RemoveInteractionByType(new BoothAskToJoin.Definition());
            rack.AddInteraction(new BoothAskToJoin.Definition(false));
            rack.AddInteraction(new BoothAskToJoin.Definition(true));
        }
        // 7FE10572:201B: the rack's own trial booth, its occupant still inside
        // trying clothes on and nobody else playing in yet.
        internal static FittingBooth TrialBooth(ClothingRack rack)
        {
            if(rack==null||rack.HasBeenDestroyed||rack.LotCurrent==null)return null;
            foreach(FittingBooth booth in rack.LotCurrent.GetObjects<FittingBooth>())if(!booth.HasBeenDestroyed&&booth.TrialRack==rack&&booth.AcceptingJoin&&booth.Occupant!=null)return booth;
            return null;
        }
        // 7F48AF7A:2005 PlayIn TEST: the occupant is inside trying clothes on,
        // the second place is free and the actor can join it.
        internal static bool CanPlayIn(Sim actor,FittingBooth booth,bool baby)
        {return booth!=null&&!booth.HasBeenDestroyed&&booth.AcceptingJoin&&booth.RequestedPartner==null&&booth.Occupant!=null&&booth.Occupant!=actor&&Eligible(booth.Occupant,actor,booth,baby);}
        internal static bool Eligible(Sim actor,Sim partner,FittingBooth booth,bool baby)
        {
            if(!Bootstrap.Ready || actor==null || partner==null || actor==partner || actor.HasBeenDestroyed || partner.HasBeenDestroyed || booth==null || booth.HasBeenDestroyed)return false;
            if(!actor.SimDescription.YoungAdultOrAbove || !partner.SimDescription.YoungAdultOrAbove || !actor.SimDescription.IsHuman || !partner.SimDescription.IsHuman || actor.LotCurrent!=partner.LotCurrent || actor.LotCurrent!=booth.LotCurrent)return false;
            // TS2 PlayIn TEST rejects family relationship types 1..8 only; it has
            // no liking gate. The TS3 counterpart of that family test is the
            // native blood/step relation rule used by every romance.
            if(actor.Genealogy!=null && partner.Genealogy!=null && actor.Genealogy.IsSufficientlyRelatedToRuleOutRomance(partner.Genealogy))return false;
            if(baby && !CanMakeBaby(actor,partner))return false;
            return true;
        }
        // TS2 "Pregnancy - Can We Get Pregnant?": the native fertility checks of
        // Pregnancy.CanTryForBaby without its CanGetRomantic liking gate.
        private static bool CanMakeBaby(Sim a,Sim b)
        {
            if(GameUtils.IsUniversityWorld() || a.SimDescription.Gender==b.SimDescription.Gender)return false;
            if(a.SimDescription.IsRobot || b.SimDescription.IsRobot || a.SimDescription.IsEP11Bot || b.SimDescription.IsEP11Bot || a.SimDescription.IsMummy || b.SimDescription.IsMummy)return false;
            Sim mother=a.SimDescription.IsFemale?a:b;Sims3.Gameplay.CAS.SimDescription description=mother.SimDescription;
            if(description.Elder || description.IsPregnant || mother.BuffManager.HasElement(BuffNames.Pregnant) || mother.BuffManager.HasTransformBuff())return false;
            return mother.Household!=null && !mother.Household.IsTouristHousehold && mother.LotHome!=null && mother.Household.CanAddSpeciesToHousehold(description.Species,1,true);
        }
        public static bool QueueFromInside(FittingBooth booth,Sim lead,Sim partner,bool baby,bool accepted)
        {
            if(!Eligible(lead,partner,booth,baby) || !booth.Owns(lead) || booth.Occupant!=lead)return false;
            BoothPair pair=new BoothPair(booth,lead,partner,baby,true);pair.PreAccepted=accepted;
            BoothRomance master=new BoothRomance.Definition(pair).CreateInstance(booth,lead,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true)as BoothRomance;
            if(master==null)return false;master.Pair=pair;master.IsLead=true;pair.LeadAction=master;
            if(!lead.InteractionQueue.AddNext(master))return false;
            Active.Add(pair);Bootstrap.Trace("CLOTHING_JOIN_HANDOFF_QUEUED; lead="+lead.SimDescription.SimDescriptionId+"; partner="+partner.SimDescription.SimDescriptionId);return true;
        }
        internal static void Registered(BoothPair pair){if(!Active.Contains(pair))Active.Add(pair);}
        internal static void Unregistered(BoothPair pair){Active.Remove(pair);}
        public static void Shutdown(){foreach(BoothPair pair in new List<BoothPair>(Active))pair.Release();Active.Clear();}
        // PlayIn asks the occupant already inside (slot 0) about the newcomer.
        // Ask To Join decided beforehand with the joiner as decider.
        internal static bool Accepted(BoothPair pair){return pair.PreAccepted || Decide(pair.Lead,pair.Partner);}
        internal static bool Decide(Sim decider,Sim other)
        {
            Relationship relation=Relationship.Get(decider,other,false);
            double longTerm=relation==null?0:relation.LTR.Liking;
            // TS3 has no independent permanent TS2 STR/personality data. Reuse
            // the established retail adapter and keep the exact TS2 thresholds.
            double shortTerm=longTerm;
            if(relation!=null && relation.STC!=null && relation.STC.InNegativeContext)shortTerm=System.Math.Min(shortTerm,-30);
            int outgoing=CustomerAttention.Personality(decider,false);
            if(decider.TraitManager.HasElement(TraitNames.PartyAnimal))outgoing=1000;
            return ClothingRomanceRules.Accept(decider.Motives.GetValue(CommodityKind.Social),longTerm,shortTerm,outgoing,relation!=null);
        }
        internal static ReactionBroadcaster PublicReaction(FittingBooth booth,BoothPair pair)
        {
            return new ReactionBroadcaster(booth,PublicParams,delegate(Sim witness,ReactionBroadcaster broadcaster)
            {
                if(pair.Current && witness!=null && witness!=pair.Lead && witness!=pair.Partner && witness.RoomId==booth.RoomId && witness.SimDescription.IsHuman && witness.SimDescription.ChildOrAbove && witness.InteractionQueue!=null && !BusinessSession.HasPendingInteraction(witness))
                {BoothPublicReaction reaction=new BoothPublicReaction.Definition(pair).CreateInstance(booth,witness,new InteractionPriority(InteractionPriorityLevel.Autonomous),true,true)as BoothPublicReaction;if(reaction!=null){reaction.Pair=pair;witness.InteractionQueue.Add(reaction);}}
            });
        }
        internal static void FinishEffects(BoothPair pair)
        {
            if(pair.EffectsDone || !pair.Current)return;pair.EffectsDone=true;
            CommodityKind[] motives={CommodityKind.Hunger,CommodityKind.Bladder,CommodityKind.Social,CommodityKind.Fun,CommodityKind.Energy};double[] lead=new double[5],partner=new double[5];for(int n=0;n<5;n++){lead[n]=pair.Lead.Motives.GetValue(motives[n]);partner[n]=pair.Partner.Motives.GetValue(motives[n]);}
            SocialCallback.RunPostWoohoo(pair.Lead,pair.Partner,pair.Booth);
            for(int n=0;n<5;n++){pair.Lead.Motives.SetValue(motives[n],(float)ClothingRomanceRules.CompletedMotive(lead[n],n));pair.Partner.Motives.SetValue(motives[n],(float)ClothingRomanceRules.CompletedMotive(partner[n],n));}
            if(pair.Baby && Eligible(pair.Lead,pair.Partner,pair.Booth,true) && Pregnancy.ShouldImpregnate(pair.Lead,pair.Partner,ClothingRomanceRules.TryForBabyChance))
                Pregnancy.Start(pair.Lead,pair.Partner);
            if(IsPublic(pair))
            {
                pair.Lead.BuffManager.AddElement(BuffNames.PublicWooHoo,Origin.FromWooHooInPublic);
                pair.Partner.BuffManager.AddElement(BuffNames.PublicWooHoo,Origin.FromWooHooInPublic);
            }
            RecordMemory(pair,true);
        }
        private static bool IsPublic(BoothPair pair){BusinessData business=Registry.At(pair.Booth.LotCurrent);return pair.Booth.LotCurrent!=null&&(pair.Booth.LotCurrent.LotType==LotType.Commercial||business!=null&&business.Open);}
        // 0.40.10 (user, TS2 difference 38): being turned away from the booth costs 5 of relationship, 7F48AF7A:2001.
        internal static void Refused(Sim decider,Sim other)
        {Relationship relation=Relationship.Get(decider,other,true);if(relation==null)return;relation.LTR.UpdateLiking(ClothingRules.RefusalLiking);Bootstrap.Trace("CLOTHING_REFUSED; decider="+decider.SimDescription.SimDescriptionId+"; other="+other.SimDescription.SimDescriptionId+"; liking="+relation.LTR.Liking);}
        internal static void RecordJoinRefusal(Sim joiner,Sim occupant,FittingBooth booth,bool baby)
        {if(Registry.Data.ClothingMemories==null)Registry.Data.ClothingMemories=new List<ClothingBoothMemory>();BusinessData business=Registry.At(booth.LotCurrent);Registry.Data.ClothingMemories.Add(new ClothingBoothMemory{Lead=occupant.SimDescription.SimDescriptionId,Partner=joiner.SimDescription.SimDescriptionId,Time=Bootstrap.Now,Accepted=false,TryForBaby=baby,Public=booth.LotCurrent!=null&&(booth.LotCurrent.LotType==LotType.Commercial||business!=null&&business.Open)});}
        internal static void RecordMemory(BoothPair pair,bool accepted)
        {if(Registry.Data.ClothingMemories==null)Registry.Data.ClothingMemories=new List<ClothingBoothMemory>();Registry.Data.ClothingMemories.Add(new ClothingBoothMemory{Lead=pair.Lead.SimDescription.SimDescriptionId,Partner=pair.Partner.SimDescription.SimDescriptionId,Time=Bootstrap.Now,Accepted=accepted,TryForBaby=pair.Baby,Public=IsPublic(pair)});Bootstrap.Trace("CLOTHING_PUBLIC_MEMORY; lead="+pair.Lead.SimDescription.SimDescriptionId+"; partner="+pair.Partner.SimDescription.SimDescriptionId+"; accepted="+accepted);}
    }

    [Persistable(false)]internal sealed class BoothPair
    {
        internal readonly FittingBooth Booth;
        internal readonly Sim Lead,Partner;
        internal readonly bool Baby,AlreadyInside;
        internal bool PreAccepted;
        internal readonly int Generation=Bootstrap.Generation;
        internal BoothRomance LeadAction,PartnerAction;
        internal ClothingAnimationSession Motion;
        internal ReactionBroadcaster PublicBroadcast,LeadJealousy,PartnerJealousy;
        internal bool Claimed,Done,Success,EffectsDone,Released;
        internal int RouteRequest,RouteCompleted;
        internal bool RouteToStage,RouteSucceeded;
        internal bool Current{get{return !Released && Bootstrap.Ready && Generation==Bootstrap.Generation && Lead!=null && Partner!=null && !Lead.HasBeenDestroyed && !Partner.HasBeenDestroyed && Booth!=null && !Booth.HasBeenDestroyed && Booth.Owns(Lead) && Booth.Owns(Partner);}}
        internal bool CanActivate(Sim actor,FittingBooth booth)
        {
            if(Released||Done||!Bootstrap.Ready||Generation!=Bootstrap.Generation||booth!=Booth||actor==null||(actor!=Lead&&actor!=Partner)||!ClothingBoothSocials.Eligible(Lead,Partner,booth,Baby))return false;
            // The queue re-tests a receiver AFTER its master reserves the
            // booth. A ticket admits only those reserved actors. The inside
            // handoff admits its existing lead before AdoptPartner runs.
            return Current || actor==Lead&&AlreadyInside&&booth.Owns(Lead)&&booth.Occupant==Lead;
        }
        internal BoothPair(FittingBooth booth,Sim lead,Sim partner,bool baby,bool inside)
        {Booth=booth;Lead=lead;Partner=partner;Baby=baby;AlreadyInside=inside;}
        internal void Hide(Sim sim){Booth.HideActor(sim);}
        internal void Show(Sim sim){Booth.ShowActor(sim);}
        internal void Release()
        {
            if(Released)return;Released=true;Done=true;ClothingBoothSocials.Unregistered(this);
            bool live=Generation==Bootstrap.Generation && !GameStates.IsGameShuttingDown;
            try{if(Motion!=null){Motion.Dispose();Motion=null;}}
            finally
            {
                try
                {
                    if(PublicBroadcast!=null){PublicBroadcast.Dispose();PublicBroadcast=null;}
                    if(LeadJealousy!=null){LeadJealousy.Dispose();LeadJealousy=null;}
                    if(PartnerJealousy!=null){PartnerJealousy.Dispose();PartnerJealousy=null;}
                }
                finally
                {
                    if(live)
                    {
                        if(Lead!=null && !Lead.HasBeenDestroyed)Booth.ShowActor(Lead);
                        if(Partner!=null && !Partner.HasBeenDestroyed)Booth.ShowActor(Partner);
                    }
                    if(Booth!=null && Lead!=null)Booth.Release(Lead);
                }
            }
        }
    }

    public sealed class BoothPublicReaction:Interaction<Sim,FittingBooth>
    {
        internal BoothPair Pair;
        [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,FittingBooth,BoothPublicReaction>
        {
            [Persistable(false)]private BoothPair mPair;
            public Definition(){}internal Definition(BoothPair pair){mPair=pair;}
            protected override string GetInteractionName(Sim actor,FittingBooth target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Reaccionar al ñiqui ñiqui público");}
            protected override bool Test(Sim actor,FittingBooth target,bool autonomous,ref GreyedOutTooltipCallback tip){return mPair!=null&&mPair.Current&&!mPair.Done&&target==mPair.Booth&&actor!=null&&actor!=mPair.Lead&&actor!=mPair.Partner&&!actor.HasBeenDestroyed&&actor.LotCurrent==target.LotCurrent&&actor.RoomId==target.RoomId;}
        }
        protected override bool Run()
        {
            if(Pair==null||!Pair.Current||Actor.RoomId!=Target.RoomId)return false;
            using(ClothingAnimationSession motion=ClothingAnimationSession.Extras(Actor,Target))
            {
                Relationship lead=Relationship.Get(Actor,Pair.Lead,false),partner=Relationship.Get(Actor,Pair.Partner,false);bool loves=lead!=null&&LTRData.Get(lead.CurrentLTR).IsRomantic||partner!=null&&LTRData.Get(partner.CurrentLTR).IsRomantic;
                int playful=Actor.TraitManager.HasElement(TraitNames.Childish)?800:500;
                bool rejects=ClothingRomanceRules.SpectatorRejects(CustomerAttention.Personality(Actor,false),playful,CustomerAttention.Personality(Actor,true),Actor.Motives.GetValue(CommodityKind.Social),RandomUtil.GetInt(0,799),loves);
                if(rejects){bool rejected=motion.Phase(new[]{"RejectDisagree","RejectMental","RejectTired"}[RandomUtil.GetInt(0,2)],true);motion.Stop();return rejected;}
                if(!motion.Phase("CheerStart",true))return false;
                for(int n=0;n<ClothingRomanceRules.BillowCycles&&Pair.Current;n++)if(!motion.Phase(new[]{"CheerBreathe","CheerClap","CheerWoohoo"}[RandomUtil.GetInt(0,2)],true))return false;
                bool done=motion.Phase("CheerStop",true);motion.Stop();return done;
            }
        }
    }
    public sealed class BoothRomance:Interaction<Sim,FittingBooth>
    {
        [DoesntRequireTuning]
        public sealed class Definition:InteractionDefinition<Sim,FittingBooth,BoothRomance>
        {
            // TS2 TTAB WooHoo/Try For Baby (2004/200B): the actor sneaks into a
            // booth where another adult is trying clothes on; the occupant decides.
            public bool Baby;
            [Persistable(false)]private BoothPair mTicket;
            public Definition(){}public Definition(bool baby){Baby=baby;}
            internal Definition(BoothPair ticket){mTicket=ticket;Baby=ticket.Baby;}
            protected override string GetInteractionName(Sim actor,FittingBooth target,InteractionObjectPair pair)
            {return Baby?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ir a por un bebé"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Hacer ñiqui ñiqui");}
            protected override bool Test(Sim actor,FittingBooth target,bool autonomous,ref GreyedOutTooltipCallback tip)
            {
                if(!Bootstrap.Ready || actor==null || target==null || target.HasBeenDestroyed)return false;
                if(mTicket!=null)return mTicket.CanActivate(actor,target);
                return !autonomous && ClothingBoothSocials.CanPlayIn(actor,target,Baby);
            }
        }
        internal BoothPair Pair;
        internal bool IsLead=true;
        private bool mEntered,mCommodities,mLinked,mSynced;
        private int mGeneration;
        private string mStage="activation";
        private void Stage(string stage){mStage=stage;ClothingDiagnostics.Record("romance",stage,Actor,Target);}
        protected override bool Run()
        {
            mGeneration=Bootstrap.Generation;bool result=false;
            ClothingDiagnostics.Begin("romance",Actor,Target);
            try
            {
                Definition definition=InteractionDefinition as Definition;
                if(definition==null || !Bootstrap.Ready)return false;
                Stage("begin; baby="+definition.Baby+"; lead="+IsLead);
                // The occupant's try-on hands the booth to a pair led from inside.
                // TS2 PlayIn routes to the entrance first; only then does the occupant
                // hand over the booth (a far receiver would miss the pair's sync).
                if(Pair==null)
                {
                    if(!ClothingBoothSocials.CanPlayIn(Actor,Target,definition.Baby))return false;
                    Stage("approach entrance");if(!ClothingBoothRouting.Stage(Actor,Target,Target.Occupant)){Actor.AddExitReason(ExitReason.RouteFailed);return false;}
                    return ClothingBoothSocials.CanPlayIn(Actor,Target,definition.Baby) && Target.RequestJoin(Actor,definition.Baby,false);
                }
                try{result=RunPair();}
                catch(ResetException){throw;}
                catch(Exception ex){ClothingDiagnostics.Record("romance","exception; last="+mStage+"; detail="+ex,Actor,Target);Bootstrap.Error("Clothing booth social",ex);Actor.AddExitReason(ExitReason.SynchronizationFailed);}
                if(!result)ClothingDiagnostics.Record("romance","failure before finishing; last="+mStage+"; pairCurrent="+(Pair!=null&&Pair.Current),Actor,Target);
                if(IsLead){
                    // Complete and dispose the shared native graph BEFORE the
                    // receiver can finish and leave its interaction. Checkout
                    // uses this same ordering; a still-bound scene must never
                    // outlive the two-Sim synchronization handshake.
                    if(Pair.Motion!=null){Stage("release scene before linked finish");try{if(Pair.Current&&Pair.Motion.Ready)Pair.Motion.Stop();}catch(SacsErrorException ex){result=false;Bootstrap.Error("Clothing booth exit",ex);}finally{Pair.Motion.Dispose();Pair.Motion=null;}}
                    Pair.Success=result;Pair.Done=true;
                }
                // Native linked completion belongs in Run, not a CLR finally.
                if(mSynced && Bootstrap.Ready && mGeneration==Bootstrap.Generation){Stage("finish linked; result="+result);FinishLinkedInteraction(IsLead);WaitForSyncComplete();ClothingAnimationHandoff.Idle(Actor,mGeneration);}
                return result;
            }
            finally
            {
                ClothingDiagnostics.Record("romance","end; success="+result+"; last="+mStage,Actor,Target);
                if(mLinked && Actor!=null && !Actor.HasBeenDestroyed && mGeneration==Bootstrap.Generation)
                {if(IsLead)Actor.AddExitReason(ExitReason.Finished);CopyExitReasonToLinkedInteraction();}
                if(mCommodities)EndCommodityUpdates(Pair!=null && Pair.Success);
                if(mEntered)StandardExit(false,false);
                LinkedInteractionInstance=null;
                if(IsLead && Pair!=null)Pair.Release();
            }
        }
        private bool RunPair()
        {
            if(Pair==null || Actor!=(IsLead?Pair.Lead:Pair.Partner))return false;
            if(IsLead)
            {
                Stage("reserve");Pair.Claimed=Pair.AlreadyInside?Target.AdoptPartner(Pair.Lead,Pair.Partner):Target.Claim(Pair.Lead,Pair.Partner);
                if(!Pair.Claimed)return false;Target.Occupant=Pair.Lead;
                BoothRomance receiver=new Definition(Pair).CreateInstance(Target,Pair.Partner,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,true)as BoothRomance;
                if(receiver==null)return false;receiver.Pair=Pair;receiver.IsLead=false;receiver.LinkedInteractionInstance=this;Pair.PartnerAction=receiver;
                if(!Pair.Partner.InteractionQueue.AddNext(receiver)){receiver.LinkedInteractionInstance=null;return false;}mLinked=true;
            }
            else mLinked=LinkedInteractionInstance==Pair.LeadAction;
            if(!mLinked || !Pair.Current || !SafeToSync())return false;
            Stage(IsLead?"route lead":"stage partner");
            bool routed=IsLead?(Pair.AlreadyInside||ClothingBoothRouting.Front(Actor,Target,Pair.Partner)):ClothingBoothRouting.Stage(Actor,Target,Pair.Lead);
            if(!routed){Actor.AddExitReason(ExitReason.RouteFailed);return false;}
            StandardEntry(false);mEntered=true;Actor.LoopIdle();
            Stage("start sync");if(!StartSync(IsLead,false,null,0f,false)){Actor.AddExitReason(ExitReason.SynchronizationFailed);return false;}mSynced=true;
            BeginCommodityUpdates();mCommodities=true;
            if(IsLead)return AnimatePair();
            long deadline=Simulator.TicksElapsed()+(long)(60*180/1.6);
            while(Pair.Current && !Pair.Done && !Actor.HasExitReason(ExitReason.Default) && Simulator.TicksElapsed()<deadline){ServiceRouteRequest();Simulator.Sleep(0u);}
            if(!Pair.Done)Actor.AddExitReason(ExitReason.SynchronizationFailed);
            return Pair.Done && Pair.Success;
        }
        private bool AnimatePair()
        {
            if(!Pair.Current)return false;
            Stage("first entry");if(!Pair.AlreadyInside){OpenPairScene();if(!Pair.Motion.Phase("FirstIn",true))return false;Pair.Hide(Pair.Lead);ClosePairScene();}
            // Release both native animation actors before either routes. The
            // receiver executes its own route on its own Sim task; the lead
            // waits for that ticket instead of routing the receiver itself.
            Stage("partner approaches freed entrance");if(!AwaitPartnerRoute(false))return false;OpenPairScene();
            Stage("second entry");
            if(!Pair.Motion.Phase("SecondIn",true))return false;Pair.Hide(Pair.Partner);
            bool accepted=ClothingBoothSocials.Accepted(Pair);
            Bootstrap.Trace("CLOTHING_ROMANCE_DECISION; lead="+Pair.Lead.SimDescription.SimDescriptionId+"; partner="+Pair.Partner.SimDescription.SimDescriptionId+"; accepted="+accepted+"; preAccepted="+Pair.PreAccepted+"; baby="+Pair.Baby);
            if(!accepted)
            {
                if(!Pair.Motion.LeaveBooth("RejectedOut",Pair.Partner))return false;
                ClosePairScene();if(!AwaitPartnerRoute(true))return false;
                OpenPairScene();if(!Pair.Motion.LeaveBooth("FirstOut",Pair.Lead))return false;
                Pair.Partner.PlayReaction(ReactionTypes.WhyMe,Pair.Lead,ReactionSpeed.NowOrLater);ClothingBoothSocials.RecordMemory(Pair,false);ClothingBoothSocials.Refused(Pair.Lead,Pair.Partner);return true;
            }
            Pair.PublicBroadcast=ClothingBoothSocials.PublicReaction(Target,Pair);
            Pair.LeadJealousy=new ReactionBroadcaster(Pair.Lead,Conversation.ReactToSocialParams,SocialComponent.ReactToJealousEventHigh);
            Pair.PartnerJealousy=new ReactionBroadcaster(Pair.Partner,Conversation.ReactToSocialParams,SocialComponent.ReactToJealousEventHigh);
            SocialComponent.SendCheatingEvents(Pair.Lead,Pair.Partner,true);SocialComponent.SendCheatingEvents(Pair.Partner,Pair.Lead,true);
            // TS2 draws loopBillow1-3 at random each cycle. SACS ignores a request for
            // the state already playing, so a repeated draw takes one of the other two.
            int billow=0;for(int n=0;n<ClothingRomanceRules.BillowCycles;n++){int next=RandomUtil.GetInt(1,3);if(next==billow)next=next%3+1;billow=next;if(!Pair.Motion.Phase("Billow"+billow,true))return false;}
            if(!Pair.Motion.LeaveBooth("FirstOut",Pair.Lead))return false;
            ClosePairScene();
            Stage("first actor clears shared exit");if(!ClothingBoothRouting.Stage(Pair.Lead,Target,Pair.Partner))return false;
            OpenPairScene();if(!Pair.Motion.LeaveBooth("SecondOut",Pair.Partner))return false;
            ClothingBoothSocials.FinishEffects(Pair);return true;
        }
        private void OpenPairScene()
        {if(Pair.Motion!=null)throw new InvalidOperationException("La escena anterior del probador sigue activa.");Stage("allocate pair scene");Pair.Motion=ClothingAnimationSession.PrepareBooth(Pair.Lead,Target,Pair.Partner);Pair.Motion.Initialize(this);}
        private void ClosePairScene()
        {if(Pair.Motion==null)return;try{if(Pair.Current&&Pair.Motion.Ready)Pair.Motion.Stop();}finally{Pair.Motion.Dispose();Pair.Motion=null;}}
        private bool AwaitPartnerRoute(bool stage)
        {
            if(!IsLead||!Pair.Current||Pair.Motion!=null)return false;
            int request=++Pair.RouteRequest;Pair.RouteToStage=stage;Pair.RouteSucceeded=false;
            long deadline=Simulator.TicksElapsed()+(long)(60*30/1.6);
            ClothingDiagnostics.Record("romance","partner route requested; ticket="+request+"; stage="+stage,Actor,Target);
            while(Pair.Current&&!Pair.Done&&Pair.RouteCompleted<request&&!Actor.HasExitReason(ExitReason.Default)&&Simulator.TicksElapsed()<deadline)Simulator.Sleep(0u);
            bool success=Pair.Current&&Pair.RouteCompleted==request&&Pair.RouteSucceeded;
            ClothingDiagnostics.Record("romance","partner route acknowledged; ticket="+request+"; completed="+Pair.RouteCompleted+"; success="+success,Actor,Target);return success;
        }
        internal void ServiceRouteRequest()
        {
            if(IsLead||Pair==null||!Pair.Current||Pair.Done||Pair.RouteCompleted>=Pair.RouteRequest)return;
            int request=Pair.RouteRequest;bool succeeded=false;
            try{Stage("execute own partner route; ticket="+request);succeeded=Pair.RouteToStage?ClothingBoothRouting.Stage(Actor,Target,Pair.Lead):ClothingBoothRouting.Front(Actor,Target,Pair.Lead);}
            finally{Pair.RouteSucceeded=succeeded;Pair.RouteCompleted=request;ClothingDiagnostics.Record("romance","own route complete; ticket="+request+"; success="+succeeded,Actor,Target);}
        }
        public override void Cleanup()
        {if(IsLead && Pair!=null)Pair.Release();base.Cleanup();}
    }
    // TS2 rack "Ask To Join..." pushes booth Join (7F48AF7A:200F/2011): the
    // joiner walks to the entrance and decides himself. Yes: play in without
    // asking the occupant. No, or the place was taken: refuse outside.
    public sealed class BoothAskToJoin:Interaction<Sim,ClothingRack>
    {
        [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,ClothingRack,BoothAskToJoin>
        {
            public bool Baby;
            public Definition(){}public Definition(bool baby){Baby=baby;}
            protected override string GetInteractionName(Sim actor,ClothingRack target,InteractionObjectPair pair)
            {return Baby?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Unirse para ir a por un bebé"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Unirse a hacer ñiqui ñiqui");}
            protected override bool Test(Sim actor,ClothingRack target,bool autonomous,ref GreyedOutTooltipCallback tip)
            {return !autonomous && Bootstrap.Ready && actor!=null && ClothingBoothSocials.CanPlayIn(actor,ClothingBoothSocials.TrialBooth(target),Baby);}
        }
        protected override bool Run()
        {
            Definition definition=InteractionDefinition as Definition;FittingBooth booth=ClothingBoothSocials.TrialBooth(Target);
            if(definition==null || booth==null || !ClothingBoothSocials.CanPlayIn(Actor,booth,definition.Baby))return false;
            Sim occupant=booth.Occupant;ClothingDiagnostics.Begin("ask to join",Actor,booth);
            if(!ClothingBoothRouting.Front(Actor,booth,occupant))return false;
            if(booth.Occupant!=occupant || !booth.AcceptingJoin){ClothingDiagnostics.Record("ask to join","occupant left before arrival",Actor,booth);return false;}
            bool free=ClothingBoothSocials.CanPlayIn(Actor,booth,definition.Baby);
            bool accepted=free && ClothingBoothSocials.Decide(Actor,occupant);
            Bootstrap.Trace("CLOTHING_JOIN_DECISION; joiner="+Actor.SimDescription.SimDescriptionId+"; occupant="+occupant.SimDescription.SimDescriptionId+"; free="+free+"; accepted="+accepted+"; baby="+definition.Baby);
            if(accepted && booth.RequestJoin(Actor,definition.Baby,true))return true;
            if(free)ClothingBoothSocials.RecordJoinRefusal(Actor,occupant,booth,definition.Baby);
            if(free&&!accepted)ClothingBoothSocials.Refused(Actor,occupant);
            // The refused Sim reacts on the entrance and then steps aside, so the occupant
            // never walks out through it (she waits while EntranceUser is set).
            booth.EntranceUser=Actor;
            try
            {
                bool refused;
                using(ClothingAnimationSession motion=ClothingAnimationSession.Extras(Actor,booth))
                {refused=motion.Phase(new[]{"RejectDisagree","RejectMental","RejectTired"}[RandomUtil.GetInt(0,2)],true);motion.Stop();}
                try{Actor.RouteAway(1.5f,3f,false,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true,true,RouteDistancePreference.PreferNearestToRouteOrigin);}
                catch(ResetException){throw;}catch(Exception ex){ClothingDiagnostics.Record("ask to join","step aside failed: "+ex.Message,Actor,booth);}
                return refused;
            }
            finally{if(booth.EntranceUser==Actor)booth.EntranceUser=null;}
        }
    }
}
#endif
