using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    public sealed class BusinessSocial:OriginalBusinessSocial
    {
        [Persistable(false)]private VisitData mTicketVisit;[Persistable(false)]private VisitData mRetailVisit;[Persistable(false)]private Receipt mRetailReceipt;[Persistable(false)]private ulong mRetailWanted;[Persistable(false)]private StockData mRetailOffer;
        [Persistable(false)]private SocialInteractionB mPartner;
        [Persistable(false)]private AlarmHandle mAttentionAlarm=AlarmHandle.kInvalidHandle;
        protected override bool OnBeginSocialInteractionDone()
        {
            Bootstrap.Trace("BUSINESS_SOCIAL_SYNC; actor="+Actor.SimDescription.SimDescriptionId+"; target="+Target.SimDescription.SimDescriptionId+"; actorExit="+Actor.ExitReason+"; targetExit="+Target.ExitReason+"; nativeResult="+mResultCode);
            if(!base.OnBeginSocialInteractionDone()||Actor.HasExitReason(ExitReason.Default)||Target.HasExitReason(ExitReason.Default)||mPartner==null||Target.CurrentInteraction!=mPartner)return false;RetailConsideration.SalesReady(mRetailVisit,this);TicketBrowsing.SalesReady(mTicketVisit,this);
            // The finite original scene owns its duration; no five-minute Chat alarm.
            return true;
        }
        public enum Mode { Help, Sell, Discount, HardSell, Dazzle, Assess, Encourage, Rally, Interest, Prospect, Manipulate, Network, Numbers, Speech, Teach, Show }
        private static string[] Names { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("¿Puedo ayudarle?"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Venta básica"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ofrecer descuento"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Venta agresiva"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Deslumbrar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Evaluar humor"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Animar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("¡Somos una piña!"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Evaluar deseo"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Buscar objetivo"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Manipular"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Red social"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Consultar presupuesto y fidelidad"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Discurso motivacional"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Enseñar insignia"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Mostrar este producto")}; } }
        [DoesntRequireTuning]
        public new sealed class Definition:SocialInteractionA.Definition
        {
            public Mode Action;
            private bool mBound;
            public Definition():base("Chat",new string[0],null,false){ }
            public Definition(Mode action):this(){Action=action;mBound=true;}
            protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){BusinessSocial i=new BusinessSocial();i.Init(ref p);return i;}
            public override string[] GetPath(bool female){if(Action==Mode.Assess||Action==Mode.Interest)return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Evaluar...")};if(Action==Mode.Encourage||Action==Mode.Speech||Action==Mode.Network)return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Hablar...")};if(Action==Mode.Numbers)return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Preguntar...")};if(Action==Mode.Rally||Action==Mode.Prospect||Action==Mode.Teach||Action==Mode.Show)return new string[0];return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ventas...")};}
            protected override string GetInteractionName(Sim a,Sim t,InteractionObjectPair p){if(Action==Mode.Network)return OFBLocalization.Text(BusinessPerkRuntime.Level(a,PerkTrack.Connections)>=5?"Red de poder":"Red");if(Action==Mode.Assess)return OFBLocalization.Text("Humor");if(Action==Mode.Interest)return OFBLocalization.Text("Deseo");if(Action==Mode.Sell&&RestaurantCustomers.Considering(Market.Visit(t))!=null)return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Recomendar comer aquí");return Names[(int)Action];}
            protected override void AddInteractions(InteractionObjectPair pair,Sim actor,Sim target,List<InteractionObjectPair> results){
                if(mBound){results.Add(pair);return;}
                foreach(Mode action in Enum.GetValues(typeof(Mode))){GreyedOutTooltipCallback tooltip=null;Definition d=new Definition(action);if(d.Test(actor,target,false,ref tooltip))results.Add(new InteractionObjectPair(d,target));}
            }
            protected override bool Test(Sim a,Sim t,bool autonomous,ref GreyedOutTooltipCallback tooltip){
                if(!Bootstrap.Ready||a==null||t==null||a==t||a.LotCurrent!=t.LotCurrent)return false;
                if(!mBound){foreach(Mode mode in Enum.GetValues(typeof(Mode))){GreyedOutTooltipCallback tip=null;if(new Definition(mode).Test(a,t,autonomous,ref tip))return true;}return false;}
                if(Action==Mode.Numbers||Action==Mode.Rally||Action==Mode.Prospect)return false; // Native phone/self trees.
                if(Action==Mode.Network||Action==Mode.Encourage||Action==Mode.Speech)return BusinessPerkRuntime.CanSocial(a,t,Action)&&(Action==Mode.Network||BusinessPerkRuntime.CanPayMotives(a,Action==Mode.Encourage?OriginalPerkRules.PerkUpCosts:OriginalPerkRules.SpeechCosts));
                if(Action==Mode.Assess)return BusinessPerkRuntime.Level(a,PerkTrack.Perception)>=1&&t.SimDescription.IsHuman;
                BusinessData b=Registry.At(a.LotCurrent);if(b==null)return false;
                bool owner=Registry.Owns(a,b);StaffData staff=b.Employee(a.SimDescription.SimDescriptionId);
                if(!owner&&staff==null&&Action!=Mode.Interest&&Action!=Mode.Manipulate)return false;
                int badge=Registry.Talents(a.SimDescription.SimDescriptionId).Badge(BadgeKind.Sales);
                TalentData talents=Registry.Talents(a.SimDescription.SimDescriptionId);
                int perception=talents.Perks[(int)PerkTrack.Perception];
                if(Action==Mode.Teach){if(!owner||b.Employee(t.SimDescription.SimDescriptionId)==null)return false;TalentData student=Registry.Talents(t.SimDescription.SimDescriptionId);for(int n=0;n<7;n++)if(talents.Badge((BadgeKind)n)>student.Badge((BadgeKind)n))return true;return false;}
                if(!b.Open)return false;VisitData v=Market.Visit(t,b);if(v==null||v.Business!=b||v.Completed||v.Phase==VisitPhase.Leaving)return false;
                BusinessSocial running=a.CurrentInteraction as BusinessSocial;bool handoff=running!=null&&running.InteractionDefinition==this&&running.Target==t&&running.OwnsOffer(v);
                bool dining=RestaurantCustomers.Considering(v)!=null,offer=handoff||RetailConsideration.Considering(v)||dining||TicketAdmission.Considering(v);
                if(Action==Mode.Discount)return badge>=1&&offer&&CustomerBehaviour.Brain(v).BargainPrice==0;
                if(Action==Mode.HardSell)return badge>=2&&offer;
                if(Action==Mode.Dazzle)return badge>=3&&offer;
                if(Action==Mode.Interest)return perception>=2;
                if(Action==Mode.Manipulate)return perception>=5&&v.Phase==VisitPhase.Browsing&&offer;
                if(Action==Mode.Show)return !dining&&!TicketAdmission.Considering(v)&&v.Phase==VisitPhase.Browsing&&CustomerOffer.Available(v).Count>0;
                return v.Phase==VisitPhase.Browsing&&(Action==Mode.Help?CustomerBehaviour.HelpReady(v)||handoff&&CustomerBehaviour.Brain(v).NeedsHelp:offer);
            }
            public bool TestForRun(Sim a,Sim t,ref GreyedOutTooltipCallback tip){return Test(a,t,false,ref tip);}
        }
        private bool Assess(Mode mode)
        {
            if(mode==Mode.Assess){SimpleMessageDialog.Show(OFBLocalization.Text("Evaluación del cliente"),Target.FullName+"\n"+OFBLocalization.Text("Estado de ánimo: {0}",OFBLocalization.Text(new string[]{"Muy mal","Mal","Normal","Bien","Muy bien"}[OriginalPerkRules.MoodBand(Target.MoodManager.MoodValue)])));return true;}
            VisitData visit=Market.Visit(Target);if(visit==null||visit.Completed||!visit.Business.Open)return false;StockData wanted=CustomerOffer.Desired(visit,CustomerBehaviour.DesiredProduct(visit));
            if(Actor.IsSelectable)SimpleMessageDialog.Show(OFBLocalization.Text("Evaluación del cliente"),Target.FullName+OFBLocalization.Text("\nProducto deseado: {0}",wanted==null?OFBLocalization.Text("Aún está explorando"):wanted.Name));return true;
        }
        public static readonly InteractionDefinition Singleton=new Definition();
        // The native receiver used to be classified as an unrelated Chat by
        // our duty filters. Keep the native routing/animation, with a receiver
        // owned by this business interaction on both queues.
        protected override SocialInteractionB CreateSocialB(InteractionDefinition definition)
        {
            SocialInteractionB.Definition native=definition as SocialInteractionB.Definition;
            if(native==null)return base.CreateSocialB(definition);
            SocialInteractionB receiver=base.CreateSocialB(new BusinessSocialReceiver.Definition(native.Key,GetInteractionName(),native.AllowCarryChild));
            mPartner=receiver;
            if(receiver!=null){RestaurantCustomers.YieldToSales(Target);if(mTicketVisit!=null)TicketBrowsing.AttachReceiver(mTicketVisit,this,receiver);else RetailConsideration.BeginSales(mRetailVisit,this,receiver);}
            return receiver;
        }
        private bool OwnsOffer(VisitData visit)
        {
            if(visit==null||visit.Completed||visit.Business==null||!visit.Business.Open||visit.Phase!=VisitPhase.Browsing)return false;
            if(visit==mTicketVisit)return TicketBrowsing.OwnsSales(visit,this);
            if(visit!=mRetailVisit||visit.Receipt!=mRetailReceipt||visit.Stock!=mRetailOffer||!RetailConsideration.OwnsSales(visit,this))return false;
            return mRetailOffer==null?CustomerBehaviour.Brain(visit).NeedsHelp:mRetailOffer.Available&&mRetailOffer.Display!=null&&!mRetailOffer.Display.HasBeenDestroyed&&mRetailOffer.Display.LotCurrent==Target.LotCurrent;
        }
        private bool PrepareCustomer()
        {
            Definition d=InteractionDefinition as Definition;VisitData candidate=Market.Visit(Target);
            bool sale=d!=null&&(d.Action==Mode.Help||d.Action==Mode.Show||d.Action==Mode.Sell||d.Action==Mode.HardSell||d.Action==Mode.Discount||d.Action==Mode.Dazzle||d.Action==Mode.Manipulate);
            if(sale){if(TicketBrowsing.BeginSales(candidate,this,null))mTicketVisit=candidate;else{mRetailVisit=candidate;mRetailReceipt=candidate==null?null:candidate.Receipt;mRetailWanted=CustomerBehaviour.HelpDesired(candidate);mRetailOffer=candidate==null?null:candidate.Stock;RetailConsideration.BeginSales(candidate,this,null);}}
            List<InteractionInstance> previous=new List<InteractionInstance>();
            if(Target.InteractionQueue!=null)foreach(InteractionInstance action in new List<InteractionInstance>(Target.InteractionQueue.InteractionList))if(action is Browse||action is ClothingBrowse||action is PetShopBrowse||action is WaitForHelp||mTicketVisit!=null&&action is TicketUse){previous.Add(action);Target.InteractionQueue.CancelInteraction(action,false);}
            int generation=Bootstrap.Generation;double until=Bootstrap.Now+5;if(candidate!=null)candidate.NextAction=Math.Max(candidate.NextAction,until);
            // Cancel before SocialRouteA borrows target synchronization. Waiting
            // lets the old interaction finish its own cleanup and carry handoff.
            while(previous.Contains(Target.CurrentInteraction)||Target.InteractionQueue!=null&&previous.Exists(delegate(InteractionInstance action){return new List<InteractionInstance>(Target.InteractionQueue.InteractionList).Contains(action);})){if(!Bootstrap.Ready||generation!=Bootstrap.Generation||Bootstrap.Now>=until||Actor.HasExitReason(ExitReason.Default))return false;Simulator.Sleep(0u);}
            Bootstrap.Trace("BUSINESS_SOCIAL_PREPARED; action="+(d==null?"none":d.Action.ToString())+"; actor="+Actor.SimDescription.SimDescriptionId+"; target="+Target.SimDescription.SimDescriptionId+"; released="+previous.Count);return Bootstrap.Ready&&generation==Bootstrap.Generation;
        }
        public static string CantAffordScene(bool accepted){return "CantAfford"+(accepted?"Accept":"Reject");}
        public static string SceneName(Mode mode,bool accepted)
        {string name=mode==Mode.Manipulate?"Manipulate":mode==Mode.Help?"SalesHelp":mode==Mode.Show?"SalesShow":mode==Mode.HardSell?"SalesHard":mode==Mode.Discount?"SalesDiscount":mode==Mode.Dazzle?"SalesDazzle":"SalesBasic";return name+(accepted?"Accept":"Reject")+(accepted&&mode==Mode.Show?"AndShowPoint":"");}
        public static bool Push(Sim actor,Sim target,Mode action){return actor!=null&&target!=null&&actor.InteractionQueue.Add(new Definition(action).CreateInstance(target,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));}
        protected override bool Run(){
            try{
                Definition def=InteractionDefinition as Definition;GreyedOutTooltipCallback tooltip=null;
                if(def==null||!def.TestForRun(Actor,Target,ref tooltip))return false;
                Bootstrap.Trace("BUSINESS_SOCIAL_BEGIN; action="+def.Action+"; actor="+Actor.SimDescription.SimDescriptionId+"; target="+Target.SimDescription.SimDescriptionId);
                StockData suggested=null;int generation=Bootstrap.Generation;
                if(def.Action==Mode.Assess||def.Action==Mode.Interest){if(!Actor.RouteToObjectRadius(Target,2))return false;StandardEntry();try{using(BusinessPerkRallyScene scene=BusinessPerkRallyScene.Solo(Actor,"ElanvrOFBAssessOriginal")){if(scene==null||!scene.Phase("Start"))return false;scene.Finish();}if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!def.TestForRun(Actor,Target,ref tooltip))return false;return Assess(def.Action);}finally{StandardExit();}}
                bool perkAccepted=BusinessPerkRuntime.AcceptsSocial(Actor,Target,def.Action);
                if(def.Action==Mode.Show){VisitData shopping=Market.Visit(Target);if(shopping==null)return false;suggested=CustomerOffer.Select(Actor,shopping);if(suggested==null||!Bootstrap.Ready||generation!=Bootstrap.Generation||!suggested.Available)return false;}
                if(!PrepareCustomer())return false;
                bool sceneAccepted=perkAccepted,cannotPay=false;StockData offered=null;
                bool result=def.Action==Mode.Teach?base.Run():OriginalScene(delegate{
                    if(def.Action==Mode.Network)return sceneAccepted?"NetworkAcceptAndHandshake":"NetworkReject";
                    if(def.Action==Mode.Encourage)return "Cheer"+(sceneAccepted?"Accept":"Reject");
                    if(def.Action==Mode.Speech)return "Speech"+(sceneAccepted?"Accept":"Reject");
                    VisitData current=Market.Visit(Target);if(current==null||current.Completed)return null;
                    if(def.Action==Mode.Help){suggested=CustomerOffer.Desired(current,mRetailWanted);if(suggested==null){sceneAccepted=false;return "AskedHelpdontHave";}}
                    offered=def.Action==Mode.Show||def.Action==Mode.Help?suggested:current.Stock;
                    cannotPay=def.Action!=Mode.Manipulate&&mTicketVisit==null&&CustomerAttention.CannotPay(current,offered);
                    if(cannotPay){sceneAccepted=CustomerCantAffordRules.Accepted(Registry.Talents(Actor.SimDescription.SimDescriptionId).Badge(BadgeKind.Sales));return CantAffordScene(sceneAccepted);}
                    sceneAccepted=CustomerAttention.Decide(Actor,Target,current,def.Action);
                    return SceneName(def.Action,sceneAccepted);
                },null);if(!result||!Bootstrap.Ready){Bootstrap.Trace("BusinessSocial incomplete: "+def.Action+"; actor="+Actor.ObjectId+"; target="+Target.ObjectId+"; nativeResult="+mResultCode+"; actorExit="+Actor.ExitReason+"; targetExit="+Target.ExitReason);if(Bootstrap.Ready)Bootstrap.Notify(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se pudo atender al cliente. Comprueba que ambos Sims puedan acercarse y que el cliente siga considerando la oferta."),true);return result;}
                if(def.Action==Mode.Network||def.Action==Mode.Encourage||def.Action==Mode.Speech){if(!BusinessPerkRuntime.CanSocial(Actor,Target,def.Action)||(def.Action!=Mode.Network&&!BusinessPerkRuntime.CanPayMotives(Actor,def.Action==Mode.Encourage?OriginalPerkRules.PerkUpCosts:OriginalPerkRules.SpeechCosts)))return false;BusinessPerkRuntime.Social(Actor,Target,def.Action,perkAccepted);return true;}
                BusinessData b=Registry.At(Actor.LotCurrent);if(b==null)return false;
                VisitData v=Market.Visit(Target,b);TalentData talents=Registry.Talents(Actor.SimDescription.SimDescriptionId);
                if(def.Action==Mode.Teach){TalentData student=Registry.Talents(Target.SimDescription.SimDescriptionId);List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(BadgeKind badge in Enum.GetValues(typeof(BadgeKind)))if(talents.Badge(badge)>student.Badge(badge))rows.Add(BusinessUI.Row(badge,global::Elanvr.OpenForBusiness.BadgeRules.Names[(int)badge],global::Elanvr.OpenForBusiness.OFBLocalization.Text("Enseñanza práctica · +20 minutos de experiencia")));object chosen=BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Enseñar una insignia"),rows);if(chosen is BadgeKind&&Bootstrap.Ready&&Registry.Owns(Actor,b)&&b.Employee(Target.SimDescription.SimDescriptionId)!=null){float learned=student.Experience[(int)(BadgeKind)chosen];if(BusinessRules.TeachBadge(talents,student,(BadgeKind)chosen,10))BusinessMemories.Badge(Target,(BadgeKind)chosen,learned,student.Experience[(int)(BadgeKind)chosen]);}return true;}
                if(!b.Open||v==null||v.Business!=b||v.Completed)return true;
                if(mRetailVisit!=null&&(v!=mRetailVisit||v.Receipt!=mRetailReceipt))return false;
                if(cannotPay){CustomerAttention.ApplyCantAfford(Actor,Target,v,offered,sceneAccepted);return true;}
                if(def.Action==Mode.Help){suggested=CustomerOffer.Desired(v,mRetailWanted);if(suggested==null){CustomerBrain lost=CustomerBehaviour.Brain(v);lost.NeedsHelp=false;lost.HelpStarted=0;lost.NewProduct(0,0);v.Stock=null;v.NextAction=Bootstrap.Now+2;CustomerReview.Change(v,CustomerSalesRules.Loyalty(SalesTechnique.Help,false));return true;}}
                bool accepted=mTicketVisit!=null?TicketBrowsing.ApplySales(Actor,Target,v,def.Action,this,sceneAccepted):CustomerAttention.Apply(Actor,Target,v,def.Action,suggested,this,sceneAccepted);
                if(!accepted&&def.Action!=Mode.Manipulate)CustomerComplaint.Consider(v,Actor.SimDescription);
                Bootstrap.Notify(Actor,accepted?global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} ha aceptado tu atención sobre el producto.",Target.FullName):global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} no ha aceptado la propuesta de venta.",Target.FullName),false);
                if(!Actor.HasExitReason(ExitReason.Canceled|ExitReason.InterruptionRequested)&&RestaurantCustomers.Considering(v)==null&&v.Stock!=null&&((accepted&&(def.Action==Mode.Show||def.Action==Mode.Help))||RetailConsideration.HasDecision(v,this)))RetailConsideration.Continue(v,v.Stock,this,0);
                return true;
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("BusinessSocial",ex);return false;}
            finally{TicketBrowsing.Continue(mTicketVisit,this);if(Bootstrap.Ready&&mRetailVisit!=null&&mRetailVisit.Receipt==mRetailReceipt&&mRetailVisit.Stock!=null&&RetailConsideration.OwnsSales(mRetailVisit,this))RetailConsideration.Continue(mRetailVisit,mRetailVisit.Stock,this,0);RetailConsideration.End(mRetailVisit,this);if(mAttentionAlarm!=AlarmHandle.kInvalidHandle){AlarmManager.Global.RemoveAlarm(mAttentionAlarm);mAttentionAlarm=AlarmHandle.kInvalidHandle;}}
        }
    }
    public sealed class BusinessSocialReceiver:SocialInteractionB
    {
        [DoesntRequireTuning]
        public new sealed class Definition:SocialInteractionB.Definition
        {
            public Definition(){}
            public Definition(string key,string name,bool carry):base(key,name,carry){}
            protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){BusinessSocialReceiver receiver=new BusinessSocialReceiver();receiver.Init(ref p);return receiver;}
        }
    }
}
