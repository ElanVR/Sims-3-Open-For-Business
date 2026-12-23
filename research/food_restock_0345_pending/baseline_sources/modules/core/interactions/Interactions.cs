using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.InteractionsShared;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.Register;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    public sealed class BusinessPhone:ImmediateInteraction<Sim,GameObject>
    {
        [DoesntRequireTuning]
        public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,BusinessPhone>
        {
            public int Command;public bool Mobile;
            public Definition(){} public Definition(int command){Command=command;}public Definition(int command,bool mobile){Command=command;Mobile=mobile;}
            public override string[] GetPath(bool female){return Mobile?new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Smartphone{0}",Localization.Ellipsis),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Negocio{0}",Localization.Ellipsis)}:new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Negocio{0}",Localization.Ellipsis)};}
            protected override string GetInteractionName(Sim a,GameObject o,InteractionObjectPair p){return Command==0?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Abrir Negocio en Casa"):Command==1?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Contratar empleados para este solar"):Command==2?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cerrar Negocio"):Command==4?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Seguimiento del negocio"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ver inf. del negocio del solar");}
            protected override bool Test(Sim a,GameObject o,bool autonomous,ref GreyedOutTooltipCallback tip){if(autonomous||!Bootstrap.Ready||a==null||!a.SimDescription.YoungAdultOrAbove||(o is Sim&&o!=a))return false;if(Command==4)return BusinessManagers.CanCheckIn(a);BusinessData b=Registry.At(a.LotCurrent);return Command==0?a.LotCurrent==a.LotHome&&Registry.At(a.LotHome)==null:BusinessUI.Valid(a,b)&&(Command!=2||Market.IsHomeBusiness(b));}
        }
        public static readonly InteractionDefinition Start=new Definition(0),Hire=new Definition(1),Close=new Definition(2),Info=new Definition(3);
        protected override bool Run(){try{Definition d=InteractionDefinition as Definition;if(d.Command==3||d.Command==4){BusinessUI.PhoneAction(Actor,d.Command);return true;}return BusinessDeviceAction.Queue(Actor,Target,d.Command);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("BusinessPhone",ex);return false;}}
    }
    public sealed class RegisterPrice:ImmediateInteraction<Sim,GameObject>
    {
        [DoesntRequireTuning]
        public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,RegisterPrice>
        {
            protected override string GetInteractionName(Sim a,GameObject o,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ajustar precio a todo");}
            protected override bool Test(Sim a,GameObject o,bool autonomous,ref GreyedOutTooltipCallback tip){return !autonomous&&BusinessUI.Valid(a,Registry.At(o.LotCurrent))&&Market.IsTerminal(o);}
        }
        public static readonly InteractionDefinition Singleton=new Definition();
        protected override bool Run(){return BusinessPriceAction.Queue(Actor,Target);}
    }
    public sealed class BusinessSign:Interaction<Sim,GameObject>
    {
        [DoesntRequireTuning]
        public sealed class Definition:InteractionDefinition<Sim,GameObject,BusinessSign>
        {
            public int Command;
            public Definition(){ }
            public Definition(int command){Command=command;}
            public override string[] GetPath(bool female){return new string[0];}
            protected override string GetInteractionName(Sim a,GameObject o,InteractionObjectPair p){BusinessData b=Registry.At(o.LotCurrent);return Command==1?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Convocar empleados"):Command==2?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Enviar personal a casa"):b!=null&&b.Open?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cerrar negocio"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Abrir negocio");}
            protected override bool Test(Sim a,GameObject o,bool autonomous,ref GreyedOutTooltipCallback tooltip){BusinessData b=o==null?null:Registry.At(o.LotCurrent);return !autonomous&&Bootstrap.Ready&&Authorized(a,o,b)&&(Command==0||Command==1&&SignRules.CanSummon(b)||Command==2&&SignRules.CanDismiss(b));}
        }
        public static readonly InteractionDefinition Open=new Definition(0),Call=new Definition(1),Dismiss=new Definition(2);
        public static bool Authorized(Sim actor,GameObject target,BusinessData b)
        {if(actor==null||actor.HasBeenDestroyed||actor.SimDescription==null||target==null||target.HasBeenDestroyed||!Market.IsBusinessSign(target)||b==null||!Registry.Data.Businesses.Contains(b))return false;StaffData e=b.Employee(actor.SimDescription.SimDescriptionId);bool manager=BusinessManagers.IsManager(e);return SignRules.CanOperate(Registry.Owns(actor,b),manager,actor.SimDescription.TeenOrAbove,Market.OwnsBusinessProperty(b));}
        protected override bool Run()
        {
            try{Definition d=InteractionDefinition as Definition;BusinessData b=Registry.At(Target.LotCurrent);if(d==null||!Bootstrap.Ready||!Authorized(Actor,Target,b)||!Actor.RouteToObjectRadius(Target,1f))return false;
                if(!Bootstrap.Ready||!Authorized(Actor,Target,b))return false;bool desired=!b.Open;StandardEntry();BeginCommodityUpdates();bool done=false;
                try{Actor.PlaySoloAnimation("a2o_object_genericSwipe_x",true);if(Actor.HasExitReason(ExitReason.Default)||!Bootstrap.Ready||!Authorized(Actor,Target,b))return false;
                    if(d.Command==1){if(!SignRules.CanSummon(b))return false;done=Market.CallStaff(b)>0;}
                    else if(d.Command==2){if(!SignRules.CanDismiss(b))return false;Market.DismissStaff(b);done=true;}
                    else done=Market.SetOpen(b,desired);return done;
                }finally{EndCommodityUpdates(done);StandardExit();}
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("BusinessSign",ex);return false;}
        }
    }
    public sealed class Manage:ImmediateInteraction<Sim,GameObject>
    {
        [DoesntRequireTuning]
        public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,Manage>
        {
            public override string[] GetPath(bool female){return new string[0];}
            protected override string GetInteractionName(Sim actor,GameObject obj,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Administrar negocios");}
            protected override bool Test(Sim actor,GameObject obj,bool autonomous,ref GreyedOutTooltipCallback tooltip){return !autonomous&&Bootstrap.Ready&&actor!=null&&actor.SimDescription.YoungAdultOrAbove;}
        }
        public static readonly InteractionDefinition Singleton=new Definition();
        protected override bool Run(){try{BusinessUI.Show(Actor,Target as Lot ?? Target.LotCurrent);return true;}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Manage",ex);return false;}}
    }
    public sealed class StockControl:ImmediateInteraction<Sim,GameObject>
    {
        [DoesntRequireTuning]
        public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,StockControl>
        {
            public bool Price;public Definition(){}public Definition(bool price){Price=price;}
            public override string[] GetPath(bool female){return new string[0];}
            protected override string GetInteractionName(Sim actor,GameObject obj,InteractionObjectPair pair){return OFBLocalization.Text(Price?"Cambiar precio":Registry.StockFor(obj)==null?"Poner a la venta":"Retirar de la venta");}
            protected override bool Test(Sim actor,GameObject obj,bool autonomous,ref GreyedOutTooltipCallback tooltip)
            {BusinessData b;StockData stock;return !autonomous&&Context(actor,obj,out b,out stock)&&(Price?stock!=null:stock==null?Market.CanMark(obj):!InBasket(stock));}
        }
        public static readonly InteractionDefinition Singleton=new Definition(),PriceSingleton=new Definition(true);
        public static bool Context(Sim actor,GameObject obj,out BusinessData business,out StockData stock)
        {business=obj==null?null:Registry.At(obj.LotCurrent);stock=Registry.StockFor(obj);return Bootstrap.Ready&&actor!=null&&obj!=null&&!obj.HasBeenDestroyed&&obj.InWorld&&actor.LotCurrent==obj.LotCurrent&&Registry.Owns(actor,business)&&(stock==null||!stock.Removed&&Registry.ForStock(stock)==business);}
        public static bool InBasket(StockData stock)
        {if(stock==null)return false;PetShopDisplay display=stock.Display as PetShopDisplay;if(display!=null&&display.ReservedBy!=0)return true;foreach(BusinessSession session in Market.Sessions)foreach(VisitData visit in session.Customers)if(!visit.Completed&&visit.BasketItems!=null)foreach(BasketItem item in visit.BasketItems)if(item.Stock==stock)return true;if(Registry.Data.PendingReturns!=null)foreach(BasketItem item in Registry.Data.PendingReturns)if(item.Stock==stock)return true;return false;}
        public static void Bind(GameObject obj)
        {if(obj==null)return;if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is Definition)obj.RemoveInteractionByType(pair.InteractionDefinition);if(Registry.At(obj.LotCurrent)==null)return;if(Market.CanMark(obj)||Registry.StockFor(obj)!=null||obj is RestockSign||obj is PetShopDisplay){obj.AddInteraction(Singleton);if(!(obj is PetShopDisplay))obj.AddInteraction(PriceSingleton);}}
        protected override bool Run()
        {
            try{Definition definition=InteractionDefinition as Definition;BusinessData b;StockData stock;if(definition==null||!Context(Actor,Target,out b,out stock))return false;
                if(definition.Price)return stock!=null&&PetPriceDialog.ShowStock(Actor,b,Target);
                if(stock!=null){if(InBasket(stock))return false;Market.RemoveStock(stock);Bootstrap.Trace("STOCK_UNMARK; lot="+b.LotId+"; object="+Target.ObjectId);return true;}
                if(!Market.CanMark(Target)||Market.Mark(b,Target)==null)return false;Bootstrap.Trace("STOCK_MARK; lot="+b.LotId+"; object="+Target.ObjectId);return true;
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("StockControl",ex);return false;}
        }
    }
    public sealed class Browse:Interaction<Sim,GameObject>
    {
        [DoesntRequireTuning]
        public sealed class Definition:InteractionDefinition<Sim,GameObject,Browse>
        {
            public StockData Stock;
            public Definition(){ }
            public Definition(StockData stock){Stock=stock;}
            public override string[] GetPath(bool female){return new string[0];}
            protected override string GetInteractionName(Sim a,GameObject o,InteractionObjectPair p){StockData s=Stock??Registry.StockFor(o);return s==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Examinar mercancía"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar");}
            protected override bool Test(Sim a,GameObject o,bool autonomous,ref GreyedOutTooltipCallback tooltip)
            {StockData s=Stock??Registry.StockFor(o);BusinessData b=Registry.ForStock(s);return Bootstrap.Ready&&s!=null&&!s.Clothing&&!s.Pets&&!ClothingRetail.IsFixture(o)&&s.Available&&b!=null&&b.Open&&!Registry.Owns(a,b);}
        }
        public static readonly InteractionDefinition Singleton=new Definition();
        protected override bool Run()
        {
            VisitData visit=null;bool decided=false;int generation=Bootstrap.Generation;
            try {
                Definition def=InteractionDefinition as Definition;StockData stock=def==null?null:def.Stock??Registry.StockFor(Target);BusinessData b=Registry.ForStock(stock);
                if(!Bootstrap.Ready||stock==null||stock.Clothing||stock.Pets||ClothingRetail.IsFixture(Target)||!stock.Available||b==null||!b.Open||Registry.Owns(Actor,b))return false;
                BusinessSession session=Market.Session(b,true);visit=Actor.IsSelectable?session.AdmitPlayer(Actor):session.Admit(Actor);
                if(visit==null||!TicketAdmission.Gate(Actor,b)||!MixedBusiness.CanShop(Actor,b)||session.IsReserved(stock,visit)||visit.Phase!=VisitPhase.Browsing)return false;
                CustomerBrain brain=CustomerBehaviour.Brain(visit);
                if(visit.Stock!=stock||brain.DecisionRecorded)brain.NewProduct(CustomerBehaviour.OfferedPrice(visit,stock),stock.Value);
                visit.Activity=CustomerActivity.Shopping;visit.Stock=stock;visit.Completed=false;
                if(!CommercialBusiness.RouteBrowse(Actor,Target)){visit.Stock=null;brain.Interest=-1;visit.NextAction=Bootstrap.Now+5;return false;}
                if(!Bootstrap.Ready||generation!=Bootstrap.Generation||visit.Stock!=stock||!stock.Available)return false;
                // A player-directed purchase already expresses the decision.
                // NPC consideration below retains its original loop and scoring.
                if(Actor.IsSelectable&&!Autonomous){
                    if(!CustomerBehaviour.Afford(visit,stock)){Bootstrap.Notify(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("No tienes suficiente dinero para añadir este artículo a la compra."),true);return false;}
                    if(!FixtureMotion.Pick(this,visit,Target))return false;
                    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!b.Open||!stock.Available||visit.Stock!=stock||visit.Phase!=VisitPhase.Browsing||session.Find(visit.SimId)!=visit)return false;
                    if(!Market.TakeForBasket(visit,stock))return false;
                    CustomerBehaviour.Decision(visit,stock,true);decided=true;
                    try{CustomerBasket.EnsureCarry(visit);}
                    finally{if(Bootstrap.Ready&&generation==Bootstrap.Generation&&session.Find(visit.SimId)==visit&&!visit.Completed&&visit.BasketCount>0)session.BeginCheckout(visit);}
                    return true;
                }
                // The original finite browse phases preserve the basket posture.
                if(!Bootstrap.Ready||generation!=Bootstrap.Generation||visit.Stock!=stock||!stock.Available)return false;
                StandardEntry();BeginCommodityUpdates();bool finished=false;
                try {
                    string browseHeight=BusinessSoloScene.Height(Actor,Target);int browsePhase=0;
                    if(!BusinessSoloScene.Play(this,Actor,"Browse"+browseHeight+"start"))return false;
                    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!b.Open||!stock.Available||visit.Stock!=stock||visit.Phase!=VisitPhase.Browsing)return false;
                    if(!RetailConsideration.Begin(visit,stock,this))return false;
                    while(Bootstrap.Ready&&generation==Bootstrap.Generation&&b.Open&&stock.Available&&visit.Stock==stock&&visit.Phase==VisitPhase.Browsing&&!brain.NeedsHelp&&brain.Interest<99&&!CustomerRules.BrowseFailed(brain)){
                        if(!BusinessSoloScene.Play(this,Actor,"Browse"+browseHeight+"loop"+(1+(browsePhase++%5))))return false;
                        if(!Bootstrap.Ready||generation!=Bootstrap.Generation||visit.Stock!=stock||!RetailConsideration.Considering(visit))return false;
                        RetailConsideration.Advance(visit,stock,this);
                    }
                    finished=Bootstrap.Ready&&generation==Bootstrap.Generation&&b.Open&&stock.Available&&visit.Stock==stock&&visit.Phase==VisitPhase.Browsing&&!brain.NeedsHelp;
                    if(finished&&!BusinessSoloScene.Play(this,Actor,"Browse"+browseHeight+"stop"))finished=false;
                }finally{EndCommodityUpdates(finished);StandardExit();}
                if(!finished)return false;
                int price=CustomerBehaviour.OfferedPrice(visit,stock);
                bool buy=brain.Interest>=99;
                if(Actor.IsSelectable)buy=Sims3.UI.TwoButtonDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("¿Comprar {0} por §{1}?",stock.Name,price),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Seguir mirando"));
                if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!b.Open||!stock.Available||visit.Stock!=stock||visit.Phase!=VisitPhase.Browsing||session.Find(visit.SimId)!=visit)return false;
                if(buy&&!CustomerBehaviour.Afford(visit,stock)){Bootstrap.Notify(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("No tienes suficiente dinero para añadir este artículo a la compra."),true);buy=false;}
                if(buy&&!FixtureMotion.Pick(this,visit,Target))return false;
                if(buy&&!Market.TakeForBasket(visit,stock))return false;
                CustomerBehaviour.Decision(visit,stock,buy);decided=true;
                if(buy)CustomerBasket.EnsureCarry(visit);
                if(!Bootstrap.Ready||generation!=Bootstrap.Generation)return false;
                if(!Actor.IsSelectable&&CustomerBehaviour.WantsToLeave(visit)&&visit.BasketCount>0)session.BeginCheckout(visit);
                return true;
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Browse",ex);return false;}
            finally{RetailConsideration.End(visit,this);if(visit!=null&&generation==Bootstrap.Generation){if(!decided&&visit.Stock!=null&&!visit.Stock.Available){visit.Stock=null;CustomerBehaviour.Brain(visit).Interest=-1;}} }
        }
    }

    public sealed class WorkRegister:Interaction<Sim,GameObject>,IPreventSocialization,IBePushedCanCancel
    {
        public bool Ready;public BusinessRegister Register{get{return Target as BusinessRegister;}}
        public bool SocializationAllowed(Sim simA,Sim simB){BusinessData b=Target==null?null:Registry.At(Target.LotCurrent);BusinessSession session=Market.Session(b,false);return session!=null&&session.CheckoutReserved(Actor.SimDescription.SimDescriptionId)&&simA.CurrentInteraction is Checkout;}
        public string GreyedOutTooltipText(Sim simA,Sim simB){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está atendiendo la caja. Espera a que termine su turno o esté de descanso.");}
        [DoesntRequireTuning]
        public sealed class Definition:InteractionDefinition<Sim,GameObject,WorkRegister>
        {
            public bool TheseCustomers;public Definition(){}public Definition(bool theseCustomers){TheseCustomers=theseCustomers;}
            public override string[] GetPath(bool f){return new string[0];}
            protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text(TheseCustomers?"Cobrar a estos clientes":"Ser personal de caja");}
            protected override bool Test(Sim a,GameObject t,bool autonomous,ref GreyedOutTooltipCallback tooltip)
            {BusinessData b=Registry.At(t.LotCurrent);return Bootstrap.Ready&&t is BusinessRegister&&CanWork(a,b)&&(!TheseCustomers||Waiting(b,t as BusinessRegister)>0);}
        }
        public static readonly InteractionDefinition Singleton=new Definition();
        public static readonly InteractionDefinition TheseCustomersSingleton=new Definition(true);
        private bool TheseCustomers{get{Definition d=InteractionDefinition as Definition;return d!=null&&d.TheseCustomers;}}
        private static int Waiting(BusinessData b,BusinessRegister register){BusinessSession session=Market.Session(b,false);if(session==null||register==null)return 0;int count=0;foreach(VisitData visit in session.Customers)if(!visit.Completed&&visit.Phase==VisitPhase.WaitingForCheckout&&visit.BasketCount>0&&(visit.Shopping==null||visit.Shopping.QueueRegister==0||visit.Shopping.QueueRegister==register.ObjectId.Value))count++;return count;}
        private bool ReceiverQueued(){if(Actor==null||Actor.InteractionQueue==null)return false;foreach(InteractionInstance action in Actor.InteractionQueue.InteractionList){Checkout.Definition d=action.InteractionDefinition as Checkout.Definition;if(d!=null&&d.Cycle!=null&&!d.Cycle.Released&&d.Cycle.ClerkAction==action&&d.Cycle.Cashier==Actor&&d.Cycle.Register==Register)return true;}return false;}
        public override void Resume(){base.Resume();ShouldReenque=false;Ready=false;}

        public static bool CanWork(Sim sim,BusinessData b)
        {if(sim==null||b==null||!Market.AllowRegisterWork(b))return false;if(Registry.Owns(sim,b))return true;StaffData e=b.Employee(sim.SimDescription.SimDescriptionId);return b.StaffOnDuty&&e!=null&&!e.Quit&&!e.SentHome&&!e.OnBreak&&e.Job==StaffJob.Cashier;}
        protected override bool Run()
        {
            ShouldReenque=false;try {
                BusinessData b=Registry.At(Target.LotCurrent);BusinessRegister register=Register;Counter counter=register==null?null:register.Parent as Counter;
                if(!Bootstrap.Ready||!CanWork(Actor,b)||counter==null||!register.Claim(Actor)||!counter.RouteToObjectOnSurface(Actor,register))return false;
                if(!Bootstrap.Ready||!CanWork(Actor,b))return false;
                Ready=true;StandardEntry();BeginCommodityUpdates();bool finished=false;
                try{using(BadgePractice badgePractice=TalentBadges.Begin(Actor,BadgeKind.Cashier,100))using(TradeAnimationSession motion=TradeAnimationSession.CashierIdle(Actor)){if(!motion.Phase("Loop",false))return false;finished=DoLoop(ExitReason.Default,DutyLoop,null,.5f);return finished;}}
                finally{EndCommodityUpdates(finished);StandardExit();}
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("WorkRegister",ex);return false;}
            finally{Ready=false;BusinessRegister r=Register;BusinessData b=Target==null?null:Registry.At(Target.LotCurrent);BusinessSession s=Market.Session(b,false);if(r!=null&&Actor!=null&&(b==null||b.Employee(Actor.SimDescription.SimDescriptionId)==null)&&(s==null||!s.CheckoutReserved(Actor.SimDescription.SimDescriptionId)))r.Release(Actor.SimDescription.SimDescriptionId);}
        }
        private bool CanYieldRegister()
        {BusinessData b=Target==null?null:Registry.At(Target.LotCurrent);BusinessSession session=Market.Session(b,false);return Bootstrap.Ready&&Register!=null&&!Register.HasBeenDestroyed&&CanWork(Actor,b)&&(session==null||!session.CheckoutReserved(Actor.SimDescription.SimDescriptionId));}
        public BePushedCanCancelResult CanBePushedCancel(Sim pusher){return EmployeeRouting.Permit(this,Actor,pusher,Ready&&CanYieldRegister(),CanYieldRegister);}
        private void DutyLoop(StateMachineClient machine,LoopData loop)
        {if(CanYieldRegister()&&EmployeeRouting.YieldIdle(Actor,this)){Ready=false;return;}BusinessData b=Target==null?null:Registry.At(Target.LotCurrent);BusinessSession session=Market.Session(b,false);
         if(!Bootstrap.Ready||!CanWork(Actor,b)||Register==null||Register.HasBeenDestroyed){Actor.AddExitReason(ExitReason.Finished);return;}
         if(session!=null&&session.CheckoutReserved(Actor.SimDescription.SimDescriptionId)){if(ReceiverQueued()){ShouldReenque=true;Bootstrap.Trace("REGISTER_TURN_YIELD; sim="+Actor.SimDescription.SimDescriptionId+"; theseCustomers="+TheseCustomers);Actor.AddExitReason(ExitReason.Finished);}return;}
         if(TheseCustomers&&Waiting(b,Register)==0){Bootstrap.Trace("REGISTER_QUEUE_DRAINED; sim="+Actor.SimDescription.SimDescriptionId);Actor.AddExitReason(ExitReason.Finished);}
        }
    }
    public sealed class RestockItem:Interaction<Sim,GameObject>
    {
        [DoesntRequireTuning]
        public sealed class Definition:InteractionDefinition<Sim,GameObject,RestockItem>
        {
            public StockData Stock;public Definition(){ }public Definition(StockData stock){Stock=stock;}
            public override string[] GetPath(bool f){return new string[0];}
            protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Reponer");}
            protected override bool Test(Sim a,GameObject t,bool autonomous,ref GreyedOutTooltipCallback tooltip){BusinessData b=Registry.ForStock(Stock);return Bootstrap.Ready&&Stock!=null&&Stock.SoldOut&&!Stock.Removed&&(Registry.Owns(a,b)||(b!=null&&b.Employee(a.SimDescription.SimDescriptionId)!=null));}
        }
        protected override bool Run()
        {
            try{
                Definition def=InteractionDefinition as Definition;int generation=Bootstrap.Generation;
                if(!Bootstrap.Ready||def==null||def.Stock==null||!def.Stock.SoldOut||!CommercialBusiness.RouteRestock(Actor,Target)||generation!=Bootstrap.Generation)return false;
                StandardEntry();BeginCommodityUpdates();bool done=false;
                try{
                    int badge=Registry.Talents(Actor.SimDescription.SimDescriptionId).Badge(BadgeKind.Restock);
                    using(TradeAnimationSession motion=TradeAnimationSession.Restock(Actor)){
                        if(!motion.Phase("Start",true))return false;
                        bool ran=motion.RestockWork(BadgeServiceRules.RestockLoops(badge));
                        bool complete=ran&&motion.Phase("End",true)&&motion.RestockEventsComplete;
                        if(!complete)Bootstrap.Trace("Restock animation incomplete: received="+motion.EventSummary+"; stock retained.");
                        motion.Stop();if(!complete)return false;
                    }
                    done=Bootstrap.Ready&&generation==Bootstrap.Generation&&Market.Restock(def.Stock,Actor,null);return done;
                }finally{EndCommodityUpdates(done);StandardExit();}
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Restock",ex);return false;}
        }
    }
    public sealed class VenueEntry:ImmediateInteraction<Sim,Lot>
    {
        [DoesntRequireTuning]
        public sealed class Definition:ImmediateInteractionDefinition<Sim,Lot,VenueEntry>
        {
            public override string[] GetPath(bool f){return new string[0];}
            protected override string GetInteractionName(Sim a,Lot lot,InteractionObjectPair p){BusinessData b=Registry.At(lot);VisitData v=Market.Visit(a);return v!=null&&v.Business==b&&v.AdmissionAccepted?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Finalizar entrada de pago"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Aceptar entrada · §{0}/h",(b==null?0:b.AdmissionHourly));}
            protected override bool Test(Sim a,Lot lot,bool auto,ref GreyedOutTooltipCallback tip){BusinessData b=Registry.At(lot);return !auto&&Bootstrap.Ready&&a!=null&&a.IsSelectable&&a.LotCurrent==lot&&b!=null&&b.Open&&b.AdmissionEnabled&&!Registry.Owns(a,b);}
        }
        public static readonly InteractionDefinition Singleton=new Definition();
        protected override bool Run(){try{BusinessData b=Registry.At(Target);if(!Bootstrap.Ready||b==null||!b.Open||Actor.LotCurrent!=Target||!b.AdmissionEnabled||Registry.Owns(Actor,b))return false;BusinessSession session=Market.Session(b,true);VisitData current=session.Find(Actor.SimDescription.SimDescriptionId);if(TicketAdmission.Controlled(b)){if(current!=null&&current.AdmissionAccepted&&current.AdmissionTicket!=0){TicketAdmission.End(current);current.AdmissionLeaving=true;return true;}TicketAdmission.Gate(Actor,b);return false;}if(current!=null&&current.AdmissionAccepted){current.AdmissionAccepted=false;return true;}if(!Sims3.UI.TwoButtonDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Entrada a {0}\nTarifa: §{1} por hora simulada, cobrada mientras permanezcas en el solar. Puedes finalizar la entrada desde este mismo menú.",b.Name,b.AdmissionHourly),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Aceptar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cancelar")))return false;if(!Bootstrap.Ready||!b.Open||Actor.LotCurrent!=Target||Actor.FamilyFunds<1)return false;if(!b.AdmissionEnabled)return false;current=session.AdmitPlayer(Actor);if(current==null)return false;current.AdmissionAccepted=true;return true;}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("VenueEntry",ex);return false;}}
    }
}
