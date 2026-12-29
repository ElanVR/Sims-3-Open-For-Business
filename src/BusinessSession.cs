using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.Register;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.HobbiesSkills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    [Persistable]
    public sealed class VisitData:ICheckoutTicket
    {
        public BusinessData Business;
        public ulong SimId;
        public bool FromOutside; // 0.40.10: came from another lot, so the motives are set on arrival
        public StockData Stock;
        public List<StockData> Basket=new List<StockData>();
        public List<BasketItem> BasketItems=new List<BasketItem>();
        public int BasketCount{get{return BasketItems!=null&&BasketItems.Count>0?BasketItems.Count:Basket.Count;}}
        public double Started, NextAction, QueueStarted, AdmissionAccrued, BrowseSince;
        public VisitPhase Phase;
        public int MixedServicesVersion;
        public CustomerActivity Activity,CompletedActivities;
        public bool AdmissionAccepted,AdmissionLeaving;[Persistable(false)]public bool AdmissionPending,AdmissionDeciding;[Persistable(false)]public TicketUse AdmissionAction;
        public int AdmissionRate;
        public ulong AdmissionTicket;public double AdmissionPaidUntil,AdmissionChargeUntil;public double[] AdmissionMotives;public Receipt AdmissionChargeReceipt=new Receipt();
        public bool WasGreeted, OriginalMeta, Held, Pending, PaidService, AdmissionRewarded;
        public bool AutonomyLocked;
        public Receipt Receipt=new Receipt();
        public Receipt SalonTipForService,SalonTipReceipt;
        public bool Completed {get {return Receipt!=null&&Receipt.Completed;}set {if(Receipt==null)Receipt=new Receipt();Receipt.Completed=value;}}
        public int SalesAttempts, DiscountPercent;
        public ulong RegisterId,CashierSimId;
        public int CheckoutFailures;
        [Persistable(false)] public CheckoutCycle CheckoutCycle;
        public InteractionInstance NativeAction;
        [Persistable(false)]public InteractionInstance ArrivalAction;public bool ArrivalAttempted;
        public string RecipeKey;
        public RestaurantParty DiningParty;
        public float Desire;
        public bool HasClothingSuggestion;
        public int SuggestedClothingCategory;
        public StockData SuggestedClothingStock;
        public StockData ClothingTriedStock;
        public CustomerBrain Shopping;
        public GameObject ShoppingBag;
        public CustomerDepartureRequest Departure;
        public Sim Sim {get {SimDescription desc=SimDescription.Find(SimId);return desc==null?null:desc.CreatedSim;}}
        ulong ICheckoutTicket.CustomerId{get{return SimId;}}double ICheckoutTicket.Joined{get{return QueueStarted;}}
        bool ICheckoutTicket.Waiting{get{return Phase==VisitPhase.WaitingForCheckout;}}bool ICheckoutTicket.Dispatched{get{return Pending;}}bool ICheckoutTicket.Done{get{return Completed&&!Pending;}}
        ulong ICheckoutTicket.CashierId{get{return CashierSimId;}}ulong ICheckoutTicket.TillId{get{return RegisterId!=0?RegisterId:Shopping==null?0:Shopping.QueueRegister;}}
    }
    [Persistable]
    public sealed class BusinessSession:RootSituation
    {
        public BusinessData Business;
        public List<VisitData> Customers=new List<VisitData>();
        public List<RestaurantParty> DiningParties=new List<RestaurantParty>();
        public List<RestaurantOwnerDuty> DiningDuties=new List<RestaurantOwnerDuty>();
        private List<WorkerHold> mWorkers=new List<WorkerHold>();
        public BusinessSession(){ }
        public BusinessSession(BusinessData business,Lot lot):base(lot){Business=business;}
        public override bool AllowRoles {get {return false;}}
        public override bool AllowOutOfTown {get {return false;}}
        public override bool ShouldPauseFakeMetaAutonomy {get {return true;}}
        public VisitData Find(ulong id){foreach(VisitData v in Customers)if(v.SimId==id&&v.Phase!=VisitPhase.Leaving)return v;return null;}
        public int PendingCheckouts{get{int count=0;foreach(VisitData v in Customers)if(!v.Completed&&v.Phase==VisitPhase.WaitingForCheckout)count++;return count;}}
        public bool IsReserved(StockData stock,VisitData except)
        {if(Business!=null&&Business.PublicClothing&&stock!=null&&stock.Clothing)return false;foreach(VisitData v in Customers)if(v!=except&&(v.Stock==stock||((v.BasketItems==null||v.BasketItems.Count==0)&&v.Basket!=null&&v.Basket.Contains(stock)))&&!v.Completed&&v.Phase!=VisitPhase.Leaving)return true;return false;}
        public VisitData Admit(Sim sim)
        {
            if(sim==null||sim.Household==null||Registry.Owns(sim,Business)||sim.IsSelectable||!sim.SimDescription.ChildOrAbove||Business.Employee(sim.SimDescription.SimDescriptionId)!=null||TicketAdmission.RefusedHere(Business,sim.SimDescription.SimDescriptionId))return null;
            VisitData v=Find(sim.SimDescription.SimDescriptionId);if(v!=null)return v;
            v=new VisitData();v.Business=Business;v.SimId=sim.SimDescription.SimDescriptionId;v.Started=Bootstrap.Now;v.Phase=VisitPhase.Arriving;MixedBusinessRules.Migrate(Business);v.MixedServicesVersion=1;v.AdmissionAccepted=Business.AdmissionEnabled&&!Business.TicketAdmissionEnabled;
            v.FromOutside=ArrivalNeeds.Comes(sim,Lot);v.WasGreeted=sim.IsGreetedOnLot(Lot);v.OriginalMeta=sim.Autonomy.AllowedToRunMetaAutonomy;
            Customers.Add(v);if(!sim.Autonomy.SituationComponent.Situations.Contains(this))sim.AssignRole(this);v.Held=true;sim.Autonomy.AllowedToRunMetaAutonomy=false;
            if(!v.WasGreeted&&Lot.IsResidentialLot)sim.GreetSimOnLot(Lot);
            CustomerData customer=Business.Customer(v.SimId);customer.Visits++;customer.LastVisitMinutes=Bootstrap.Now;

            return v;
        }
        public VisitData AdmitPlayer(Sim sim)
        {
            if(sim==null||Registry.Owns(sim,Business)||sim.Household==null)return null;
            VisitData v=Find(sim.SimDescription.SimDescriptionId);if(v!=null)return v;
            v=new VisitData();v.Business=Business;v.SimId=sim.SimDescription.SimDescriptionId;v.Started=Bootstrap.Now;v.Phase=VisitPhase.Browsing;v.MixedServicesVersion=1;
            Customers.Add(v);CustomerData customer=Business.Customer(v.SimId);customer.Visits++;customer.LastVisitMinutes=Bootstrap.Now;return v; // never hold autonomy or assign a role to a playable shopper
        }
        public Sim Worker(StaffJob job,bool includeOwner)
        {
            foreach(StaffData e in Business.Employees)if(!e.Quit&&!e.SentHome&&!e.OnBreak&&!e.Unassigned&&(e.Job==job)){
                SimDescription d=SimDescription.Find(e.SimId);Sim sim=d==null?null:d.CreatedSim;
                if(sim!=null&&!sim.HasBeenDestroyed&&sim.LotCurrent==Lot&&!sim.IsSleeping&&(sim.Occupation==null||!sim.Occupation.IsAtWork))return sim;
            }
            Sim owner=includeOwner?Registry.Owner(Business):null;
            if(owner!=null&&owner.LotCurrent==Lot&&!owner.IsSleeping)return owner;
            return null;
        }
        public bool HasWorker(StaffJob job){return Worker(job,true)!=null;}
        public bool ReadyCashier(Sim sim)
        {
            if(sim==null||sim.LotCurrent!=Lot)return false;
            WorkRegister work=sim.CurrentInteraction as WorkRegister;return work!=null&&work.Ready&&work.Register!=null&&!work.Register.HasBeenDestroyed&&work.Register.LotCurrent==Lot&&!CheckoutReserved(sim.SimDescription.SimDescriptionId);
        }
        public Sim Cashier()
        {
            foreach(StaffData e in Business.Employees)if(!e.Quit&&!e.SentHome&&!e.OnBreak&&!e.Unassigned&&(e.Job==StaffJob.Cashier)){
                SimDescription d=SimDescription.Find(e.SimId);Sim sim=d==null?null:d.CreatedSim;if(ReadyCashier(sim))return sim;
            }
            Sim owner=Registry.Owner(Business);return ReadyCashier(owner)?owner:null;
        }
        public void Tick(double now,double elapsed)
        {
            if(SituationExited||Business==null||(!Business.Open&&!Business.StaffOnDuty&&DiningParties.Count==0))return;
            if(Business.StaffOnDuty){BusinessManagers.Tick(this,now);TickWorkers(now,elapsed);}
            MixedBusinessRules.Migrate(Business);
            if(MixedBusiness.HasDining(Business)||DiningParties.Count>0||DiningDuties.Count>0||Business.RestaurantDebts!=null&&Business.RestaurantDebts.Count>0)RestaurantFlow.Tick(this);
            CustomerActivity offered=MixedBusiness.Offers(this);
            CustomerWindowShopping.Tick(this);
            TicketVisitors.Observe(this);VenuePosts.Tick(this);
            foreach(VisitData v in new List<VisitData>(Customers)) {
                Sim sim=v.Sim;
                if(sim==null||sim.HasBeenDestroyed||v.Phase==VisitPhase.Leaving){Remove(v,sim!=null&&!sim.HasBeenDestroyed&&sim.LotCurrent==Lot);continue;} // 0.40.10: a customer the game reset during the visit goes home instead of standing on the lot.
                if(VisitLifecycle.Prune(this,v,false))continue;
                MixedBusiness.RecoverVisit(v);
                if(!sim.IsSelectable)EmployeeDuty.ReleaseCarried(sim);
                CustomerDuty.Refresh(v);
                CustomerBag bag=v.ShoppingBag as CustomerBag;if(bag!=null&&!bag.HasBeenDestroyed){bag.RefreshPlacement();if(sim.GetObjectInRightHand()==bag)ShoppingBagPosture.Hold(sim,bag);}
                CustomerIndicators.Refresh(v);
                if(!Business.Open&&v.Phase!=VisitPhase.WaitingForCheckout&&!v.Completed&&v.DiningParty==null){Remove(v,!sim.IsSelectable);continue;}
                if(TicketAdmission.Controlled(Business)){if(!TicketAdmission.Tick(this,v,now)||!Customers.Contains(v))continue;}
                else if(Business.AdmissionEnabled&&v.AdmissionAccepted){ChargeAdmission(v,elapsed);if(!Customers.Contains(v))continue;}
                if(v.DiningParty!=null)continue;
                if(sim.IsSelectable&&!v.Held){
                    if(sim.LotCurrent!=Lot){Remove(v,false);continue;}
                    if(v.Completed){if(TicketAdmission.Controlled(Business)&&v.AdmissionTicket!=0&&!v.AdmissionLeaving){if(!HasPendingInteraction(sim)&&CustomerBehaviour.ResumeShopping(v)){v.PaidService=false;v.Activity=CustomerActivity.None;}continue;}if(!HasPendingInteraction(sim)){if(Business.AdmissionEnabled&&v.AdmissionAccepted&&CustomerBehaviour.ResumeShopping(v)){v.PaidService=false;v.Activity=CustomerActivity.None;}else Remove(v,false);}continue;}
                    if(v.Phase==VisitPhase.WaitingForCheckout)CustomerBehaviour.TickQueue(this,v,now);
                    continue;
                } // player owns their shopping decisions
                if(sim.IsSelectable||(sim.Occupation!=null&&sim.Occupation.IsAtWork)){Remove(v,false);continue;}
                if(v.Phase==VisitPhase.Arriving){if(sim.LotCurrent==Lot){v.Phase=VisitPhase.Browsing;if(v.FromOutside){v.FromOutside=false;ArrivalNeeds.Set(sim,false);}}else if(!HasPendingInteraction(sim))QueueTravel(sim);continue;}
                if(sim.LotCurrent!=Lot){Remove(v,false);continue;}
                // Admission accrues independently of shopping, dining and styling.
                if(v.Completed){if(!HasPendingInteraction(sim)){CustomerReview.EndActivity(v);CustomerReview.Publish(v);bool leave=!TicketAdmission.Remains(v)&&(CustomerRules.LeavesAfterPayment(RandomUtil.GetInt(0,100))||CustomerBehaviour.WantsToLeave(v)||!Business.Open);CustomerActivity finished=v.Activity==CustomerActivity.Styling?CustomerActivity.Styling:CustomerActivity.Shopping;if(leave||!CustomerBehaviour.ResumeShopping(v))Remove(v,leave);else if(!MixedBusiness.FinishService(v,finished,offered)){if(finished!=CustomerActivity.Shopping)Remove(v,true);else v.Activity=CustomerActivity.Shopping;}}continue;}
                if(v.Phase==VisitPhase.WaitingForCheckout){
                    CustomerBehaviour.TickQueue(this,v,now);
                    continue;
                }
                if(ShoppingDeadline(v,sim,now,offered))continue;
                if(CustomerComplaint.Launch(this,v,now))continue;
                if(HasPendingInteraction(sim)||SalonOffers.Owns(v)||now<v.NextAction)continue;
                if(!CustomerBehaviour.Brain(v).NeedsHelp)CustomerReview.EndActivity(v);
                v.Pending=false;v.NativeAction=null;
                MixedBusiness.Think(this,v,now,offered);
                // The dispatcher keeps the selected activity stable across ticks.

            }
            if(Business.Open&&(!Business.PublicCommunity||(Business.PublicRestaurant||Business.PublicSalon)&&ClothingCommunity.Occupied(this))&&now-Business.LastRecruit>=Math.Max(CustomerRules.MinimumArrivalDelay,Business.RecruitDelay)){Business.LastRecruit=now;Recruit();}
        }
        private double mSalesIdle;
        private void TickWorkers(double now,double elapsed)
        {
            foreach(StaffData e in Business.Employees) {
                if(EmployeeResign.Waiting(e))continue;
                if(e.Quit||e.SentHome){SimDescription inactive=SimDescription.Find(e.SimId);EmployeeManagement.RestoreUniform(inactive==null?null:inactive.CreatedSim,e);ReleaseWorker(e.SimId);continue;}
                SimDescription d=SimDescription.Find(e.SimId);if(d==null||d.IsDead||d.Household==null){e.Quit=true;ReleaseWorker(e.SimId);continue;}
                // 0.38.37: an employee of an owned business whose household was evicted has no home to come from (d.Instantiate(null)).
                if(!Business.PublicCommunity&&d.LotHome==null&&d.CreatedSim==null){Bootstrap.Trace("EMPLOYEE_HOMELESS_QUIT; lot="+Business.LotId+"; sim="+e.SimId);Market.SettleWage(Business,e);e.Quit=true;ReleaseWorker(e.SimId);continue;}
                Sim sim=d.CreatedSim;
                if(sim==null){try{sim=Business.PublicCommunity?StaffArrival.Instantiate(d,Lot):d.Instantiate(d.LotHome);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Worker.Instantiate."+e.SimId,ex);continue;}if(sim==null)continue;Bootstrap.Bind(sim);}
                if(!EmployeeEmployment.Ensure(Business,e)){ReleaseWorker(e.SimId);continue;}
                if(sim.IsSelectable||(sim.Occupation!=null&&sim.Occupation.IsAtWork)||d.AssignedRole!=null){ReleaseWorker(e.SimId);continue;}
                // Breaks remain paid while the employee is physically at work (TS2 controller 1002).
                Sim present=sim;if(present!=null&&present.LotCurrent==Lot&&!present.IsSelectable&&(present.Occupation==null||!present.Occupation.IsAtWork)){if(e.Arriving){e.Arriving=false;if(!Business.PublicCommunity)ArrivalNeeds.Set(present,true);}e.Accrue(elapsed);if(e.UnpaidWages>=e.HourlyWage)Market.SettleWage(Business,e);}
                if(e.OnBreak){if(present!=null&&present.LotCurrent==Lot&&EmployeeNeeds.Review(present,Business,e,now)){EmployeeResign.Request(Business,e,present);continue;}ReleaseWorker(e.SimId,true);if(now>=e.BreakUntil&&present!=null&&!EmployeeNeeds.MustStop(present,Business,e,now)){e.OnBreak=false;EmployeeBreaks.Clear(e.SimId);}else{if(EmployeeBreaks.Unrecoverable(Business,e,present,now))Market.SendEmployeeHome(Business,e);continue;}}
                // Generated public service NPCs retain their established service policy;
                // the employee work/needs contract applies to a hired, owned business.
                if(Business.PublicCommunity){foreach(CommodityKind kind in new[]{CommodityKind.Hunger,CommodityKind.Energy,CommodityKind.Bladder,CommodityKind.Hygiene,CommodityKind.Social,CommodityKind.Fun})if(sim.Motives.GetValue(kind)<0)sim.Motives.SetValue(kind,50);e.Satisfaction=100;}
                // 0.40.10: somebody on the way to the shift gets the arrival motives first; the needs at home do not cancel it.
                if(!Business.PublicCommunity&&!e.Arriving&&EmployeeNeeds.MustStop(sim,Business,e,now)){if(CheckoutReserved(e.SimId)||RestaurantFlow.ReservedWorker(e.SimId)||SalonService.ReservedWorker(e.SimId))continue;EmployeeNeeds.StartBreak(e,now,true);ReleaseWorker(e.SimId,true);continue;}
                EmployeeBreaks.Clear(e.SimId);e.AutomaticNeedBreak=false;
                HoldWorker(sim);EmployeeManagement.ApplyUniform(sim,e);EmployeeDuty.ReleaseCarried(sim);EmployeeDuty.CancelDistractions(sim);EmployeeDuty.CancelIncomingSocials(sim);
                if(sim.LotCurrent!=Lot){if(!HasPendingInteraction(sim))QueueTravel(sim);continue;}
                if(!CheckoutReserved(e.SimId)&&!RestaurantFlow.ReservedWorker(e.SimId)&&!SalonService.ReservedWorker(e.SimId)&&EmployeeNeeds.Review(sim,Business,e,now)){EmployeeResign.Request(Business,e,sim);continue;}
                if(e.Unassigned||StaffOrders.Contains(e.SimId)||HasPendingInteraction(sim))continue;
                if(VenueRules.Is(e.Job)){VenuePosts.Work(Business,e,sim);continue;}
                if(!Business.Open){if((e.Job==StaffJob.Cashier)&&PendingCheckouts>0){BusinessRegister register=Market.Register(Business,sim);if(register!=null)sim.InteractionQueue.Add(WorkRegister.Singleton.CreateInstance(register,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));}else{if(e.Job==StaffJob.Restock)RestockNext(sim);if((e.Job==StaffJob.Clean)&&!CustomerBasket.RequestCleanup(sim,Business))Crafting.RequestClean(sim,Business);}continue;}
                if(e.Job==StaffJob.Stylist){foreach(SalonChair chair in Lot.GetObjects<SalonChair>())if(SalonWork.Maintain(sim,chair,Business))break;continue;}
                if(e.Job==StaffJob.Cashier){BusinessRegister register=Market.Register(Business,sim);if(register!=null)sim.InteractionQueue.Add(WorkRegister.Singleton.CreateInstance(register,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));if(e.Job==StaffJob.Cashier||register!=null)continue;}
                if(e.Job==StaffJob.Restock)RestockNext(sim);
                if(e.Job==StaffJob.Sales){VisitData v=NextCustomer();if(v==null&&now-mSalesIdle>=10){mSalesIdle=now;string seen="";foreach(VisitData c in Customers)seen+=c.SimId+":"+c.Phase+"/"+c.Activity+"/stock="+(c.Stock!=null)+"/considering="+RetailConsideration.Considering(c)+" ";Bootstrap.Trace("SALES_IDLE; seller="+e.SimId+"; customers="+seen);}if(v!=null&&v.Sim!=null){
                    BusinessSocial.Mode action=BusinessSocial.Mode.Help;
                    if(!CustomerBehaviour.Brain(v).NeedsHelp){SalesTechnique technique=CustomerSalesRules.Automatic(Registry.Talents(e.SimId).Badge(BadgeKind.Sales),RandomUtil.GetInt(0,99));action=technique==SalesTechnique.Dazzle?BusinessSocial.Mode.Dazzle:technique==SalesTechnique.HardSell?BusinessSocial.Mode.HardSell:BusinessSocial.Mode.Sell;}
                    bool pushed=BusinessSocial.Push(sim,v.Sim,action);
                    Bootstrap.Trace("SALES_DISPATCH; seller="+e.SimId+"; customer="+v.SimId+"; action="+action+"; queued="+pushed);
                }}
                if(e.Job==StaffJob.Clean&&!CustomerBasket.RequestCleanup(sim,Business))Crafting.RequestClean(sim,Business);
                if(e.Job==StaffJob.Craft)Crafting.RequestCraft(sim,Business);
                // RestaurantFlow owns chef, waiter and reception duties on mixed lots too.
            }
        }
        private VisitData NextCustomer(){foreach(VisitData v in Customers)if(v.Phase==VisitPhase.Browsing&&v.Sim!=null&&v.Sim.LotCurrent==Lot&&CustomerBehaviour.HelpReady(v))return v;foreach(VisitData v in Customers)if(v.Phase==VisitPhase.Browsing&&v.Sim!=null&&v.Stock!=null&&v.Sim.LotCurrent==Lot&&(RetailConsideration.Considering(v)||TicketAdmission.Considering(v)))return v;return null;}
        private void HoldWorker(Sim sim)
        {
            foreach(WorkerHold h in mWorkers)if(h.SimId==sim.SimDescription.SimDescriptionId&&h.Held){EmployeeDuty.Acquire(sim,h);return;}
            WorkerHold hold=null;foreach(WorkerHold previous in mWorkers)if(previous.SimId==sim.SimDescription.SimDescriptionId){hold=previous;break;}
            if(hold==null){hold=new WorkerHold();mWorkers.Add(hold);}hold.SimId=sim.SimDescription.SimDescriptionId;if(!hold.BreakActive){hold.OriginalMeta=sim.Autonomy.AllowedToRunMetaAutonomy;hold.WasGreeted=sim.IsGreetedOnLot(Lot);}
            EmployeeDuty.Acquire(sim,hold);try{if(!sim.Autonomy.SituationComponent.Situations.Contains(this))sim.AssignRole(this);hold.Held=true;hold.BreakActive=false;}catch{sim.Autonomy.AllowedToRunMetaAutonomy=hold.OriginalMeta;EmployeeDuty.Release(sim,hold);throw;}
            if(!hold.WasGreeted&&Lot.IsResidentialLot)sim.GreetSimOnLot(Lot);
        }
        private void ReleaseWorker(ulong id){ReleaseWorker(id,false);}
        private void ReleaseWorker(ulong id,bool needBreak)
        {
            Market.ReleaseRegisters(Business,id);
            foreach(WorkerHold h in mWorkers)if(h.SimId==id&&(h.Held||h.BreakActive)){SimDescription d=SimDescription.Find(id);Sim sim=d==null?null:d.CreatedSim;
                if(sim!=null){EmployeeDuty.Release(sim,h);if(h.Held){while(sim.Autonomy.SituationComponent.Situations.Contains(this))sim.RemoveRole(this);CancelOurInteractions(sim);StaffData post=Business.Employee(id);if(post!=null&&VenueRules.Is(post.Job))VenuePosts.Leave(sim);}h.Held=false;h.BreakActive=needBreak;if(needBreak)sim.Autonomy.AllowedToRunMetaAutonomy=false;else if(!h.WasGreeted&&Lot!=null)sim.RemoveSimGreetedOnLot(Lot);}else{h.Held=false;h.AutonomyLocked=false;h.BreakActive=false;}}
        }
        public void RecoverOnLoad()
        {
            // Keep persisted escrow and motives; discard only obsolete simulator actions.
            foreach(WorkerHold hold in new List<WorkerHold>(mWorkers))ReleaseWorker(hold.SimId);
            mWorkers.Clear();
            if(Business!=null){MixedBusinessRules.Migrate(Business);BusinessManagers.Migrate(Business);Business.LastManagerScan=-1;RestaurantFlow.Recover(this);}
            foreach(VisitData visit in new List<VisitData>(Customers)){
                TicketAdmission.Recover(visit);if(VisitLifecycle.Prune(this,visit,true))continue;Sim sim=visit.Sim;if(sim!=null)MixedBusiness.RecoverVisit(visit);if(visit.DiningParty!=null&&!visit.DiningParty.ReservationReleased){CancelOurInteractions(sim);CustomerDuty.Release(visit);if(sim!=null&&visit.Held&&!sim.IsSelectable){if(!sim.Autonomy.SituationComponent.Situations.Contains(this))sim.AssignRole(this);sim.Autonomy.AllowedToRunMetaAutonomy=false;CustomerDuty.Refresh(visit);}continue;}if(sim==null||sim.HasBeenDestroyed||visit.Completed||visit.Phase==VisitPhase.Leaving||Business==null||(!Business.Open&&visit.Phase!=VisitPhase.WaitingForCheckout)){Remove(visit,false);continue;}
                CancelOurInteractions(sim);visit.CheckoutCycle=null;visit.CheckoutFailures=0;visit.Pending=false;visit.NativeAction=null;visit.CashierSimId=0;visit.RegisterId=0;
                if(visit.Basket==null)visit.Basket=new List<StockData>();if(visit.BasketItems==null)visit.BasketItems=new List<BasketItem>();
                if(visit.Receipt==null)visit.Receipt=new Receipt();CustomerBrain brain=CustomerBehaviour.Brain(visit);brain.QueueNext=Bootstrap.Now+2;
                if(visit.Stock!=null&&!visit.Stock.Available){visit.Stock=null;brain.Interest=-1;brain.NeedsHelp=false;}
                visit.NextAction=Bootstrap.Now+2;
                if(visit.Held&&!sim.IsSelectable){if(!sim.Autonomy.SituationComponent.Situations.Contains(this))sim.AssignRole(this);sim.Autonomy.AllowedToRunMetaAutonomy=false;CustomerDuty.Refresh(visit);}
                if(sim.LotCurrent!=Lot)visit.Phase=VisitPhase.Arriving;
            }
        }
        public void ReleaseEmployee(ulong id){ReleaseWorker(id);}
        public void ReleaseEmployee(ulong id,bool onBreak){ReleaseWorker(id,onBreak);}
        public void HoldRestaurantOwner(Sim sim){HoldWorker(sim);EmployeeDuty.CancelDistractions(sim);EmployeeDuty.CancelIncomingSocials(sim);}
        public void CloseToCustomers(){foreach(VisitData v in new List<VisitData>(Customers))if(v.DiningParty==null||v.DiningParty.Stage==RestaurantStage.WaitingHost)Remove(v,true);}
        public void WakeStaff(){if(!SituationExited&&Business!=null&&Business.StaffOnDuty)TickWorkers(Bootstrap.Now,0);}
        private void Recruit()
        {
            CustomerReview.Daily(Business,RandomUtil.GetInt(0,99));
            Business.RecruitDelay=CustomerRules.ArrivalDelay(Business.Rank,BusinessRules.Rank(Business.TotalStars+1)>Business.Rank,Business.ReviewScore,RandomUtil.GetInt(0,9));
            int hourly=CustomerRules.HourlyCap((int)SimClock.HoursPassedOfDay,RandomUtil.GetInt(0,99),RandomUtil.RandomChance(50),RandomUtil.GetInt(0,99999));
            int size=CustomerRules.PartySize(CustomerRules.Population(Business.Rank,Business.ReviewScore,hourly)-Customers.Count,RandomUtil.GetInt(0,99999));if(size<=0)return;
            List<SimDescription> candidates=new List<SimDescription>();List<ulong> households=new List<ulong>();List<bool> returning=new List<bool>();
            foreach(Household household in Household.sHouseholdList)foreach(SimDescription description in household.SimDescriptions){
                if(description==null||description.IsDead||!description.IsHuman||!description.ChildOrAbove||description.LotHome==null||household.HouseholdId==Business.OwnerHouseholdId||Market.IsEmployeeAnywhere(description.SimDescriptionId)||description.AssignedRole!=null||TicketAdmission.RefusedHere(Business,description.SimDescriptionId))continue;
                Sim sim=description.CreatedSim;
                if(sim!=null&&(sim.HasBeenDestroyed||sim.IsSelectable||sim.IsSleeping||Market.Visit(sim)!=null||(sim.Occupation!=null&&sim.Occupation.IsAtWork)||!sim.Autonomy.AllowedToRunMetaAutonomy))continue;
                if(description.CareerManager!=null&&description.CareerManager.School!=null&&description.CareerManager.School.IsAtWork)continue;
                int stars=0;foreach(CustomerData previous in Business.Customers)if(previous.SimId==description.SimDescriptionId){stars=previous.Stars;break;}
                candidates.Add(description);households.Add(household.HouseholdId);returning.Add(CustomerRules.Returns(stars,RandomUtil.GetInt(0,99)));
            }
            foreach(int index in CustomerRules.Party(households,returning,size,delegate(int count){return RandomUtil.GetInt(0,count-1);})){
                SimDescription chosen=candidates[index];Sim customer=chosen.CreatedSim??chosen.Instantiate(chosen.LotHome);if(customer==null)continue;
                Bootstrap.Bind(customer);VisitData visit=Admit(customer);if(visit==null)continue;
                if(Business.CriticPending)CustomerReview.Start(visit);QueueTravel(customer);
            }
        }
        private void QueueTravel(Sim sim)
        {if(sim==null||sim.InteractionQueue==null)return;InteractionDefinition def=Lot.IsCommunityLot?VisitCommunityLot.Singleton:GoToLot.Singleton;InteractionInstance action=def.CreateInstance(Lot,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);VisitData arriving=Find(sim.SimDescription.SimDescriptionId);if(arriving!=null&&arriving.Phase==VisitPhase.Arriving){arriving.ArrivalAttempted=true;arriving.ArrivalAction=action;}sim.InteractionQueue.Add(action);}
        // 0.39.4: one test for every staff restock. Sold out (or a clothing rack short of stock) and this worker can really
        // restock it: plain goods the owner can pay for, a matching cooked dish or crafted piece within reach, or an
        // ingredient bought again wholesale (produce bins and hand-placed ingredients, ShopFixtures.Wholesale).
        // A product whose restock just failed waits one sim hour, so it cannot keep the worker from every other product.
        public static readonly Dictionary<StockData,double> RetryAt=new Dictionary<StockData,double>();
        public static bool CanRestock(StockData stock,Sim worker)
        {
            if(stock==null||stock.Removed||!(stock.SoldOut||ClothingRetail.NeedsRestock(stock)))return false;
            double retry;if(RetryAt.TryGetValue(stock,out retry)){if(Bootstrap.Now<retry)return false;RetryAt.Remove(stock);}
#if GAME
            if(ShopFixtures.Wholesale(stock))return true;if(stock.Stored){bool lacking;return ShopStorage.Restockable(stock,worker,out lacking);}
            if(stock.Manufactured)return worker==null?FoodRestock.AnySupply(stock)||CraftedRestock.AnySupply(stock)||HarvestRestock.AnySupply(stock):FoodRestock.Find(stock,worker)!=null||CraftedRestock.Find(stock,worker)!=null||HarvestRestock.Find(stock,worker)!=null;
#else
            if(stock.Manufactured)return false;
#endif
            // Never send a worker through the whole animation for a restock the owner cannot pay (pets of a public shop are free).
            BusinessData business=Registry.ForStock(stock);Household owner=Registry.Household(business);return owner!=null&&(stock.Pets&&business.PublicCommunity||owner.FamilyFunds>=Market.CostToRestock(stock));
        }
        // Each restock worker takes the first product nobody is restocking yet (before 0.39.4 every worker handed its
        // product to the first restocker on the lot, and stopped at the first sold-out product even when it was refused).
        private bool RestockNext(Sim sim){foreach(StockData stock in Registry.StockAt(Business))if(CanRestock(stock,sim)&&RequestRestock(stock,sim))return true;return false;}
        private bool Claimed(StockData s)
        {if(Lot==null)return false;foreach(Sim sim in Lot.GetSims())if(sim!=null&&sim.InteractionQueue!=null)foreach(InteractionInstance i in sim.InteractionQueue.InteractionList){if(i==null)continue;RestockItem.Definition d=i.InteractionDefinition as RestockItem.Definition;if(d!=null&&d.Stock!=null&&(d.Stock==s||s.BulkProduce&&d.Stock.BulkProduce&&d.Stock.Parent==s.Parent))return true;if(s.Clothing&&i is ClothingRestock&&i.Target==s.Display)return true;}return false;}
        public void RequestRestock(StockData s){RequestRestock(s,null);}
        public bool RequestRestock(StockData s,Sim worker)
        {if(worker==null)worker=Worker(StaffJob.Restock,false);if(worker==null||HasOurInteraction(worker)||s==null||Claimed(s))return false;
#if GAME
            if(s.Manufactured&&FoodRestock.Applies(s)&&FoodRestock.Find(s,worker)==null&&HarvestRestock.Find(s,worker)==null)return false;
            if(CraftedRestock.Applies(s)&&CraftedRestock.Find(s,worker)==null)return false;
#endif
            if(s.Pets){PetShopDisplay display=s.Display as PetShopDisplay;if(display==null||display.Stocked)return false;worker.InteractionQueue.Add(new RestockItem.Definition(s).CreateInstance(display,worker,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));return true;}if(s.Clothing){if(!ClothingRetail.NeedsRestock(s))return false;worker.InteractionQueue.Add(ClothingRestock.Singleton.CreateInstance(s.Display,worker,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));return true;}
#if GAME
            if(s.Stored){bool lacking;return ShopStorage.Restockable(s,worker,out lacking)&&worker.InteractionQueue.Add(new RestockItem.Definition(s).CreateInstance(s.Parent,worker,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));}
#endif
            if(s.Sign==null||s.Sign.HasBeenDestroyed)return false;worker.InteractionQueue.Add(new RestockItem.Definition(s).CreateInstance(s.Sign,worker,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));return true;}
        private void ChargeAdmission(VisitData v,double elapsed)
        {
            if(!Business.AdmissionEnabled||!v.AdmissionAccepted||v.Sim==null||v.Sim.LotCurrent!=Lot||Registry.Owns(v.Sim,Business))return;
            v.AdmissionAccrued+=Business.AdmissionHourly*elapsed/60.0;
            int due=BusinessRules.WageDue(v.AdmissionAccrued);if(due<=0)return;
            if(v.Sim.FamilyFunds<due){Remove(v,true);return;}
            Household owner=Registry.Household(Business);if(owner==null)return;
            v.Sim.Household.ModifyFamilyFunds(-due);owner.ModifyFamilyFunds(due);v.AdmissionAccrued-=due;Business.Revenue+=due;Business.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Entrada por tiempo"),due);
            if(Bootstrap.Now-v.Started>=60&&!v.AdmissionRewarded){Business.Customer(v.SimId).Change(50);v.AdmissionRewarded=true;}
        }
        public void Remove(VisitData v,bool sendHome)
        {
            bool settled=v.Completed||v.BasketCount==0;
            bool another=VisitLifecycle.OtherBusiness(this,v.Sim);
            if(v.DiningParty!=null)RestaurantFlow.RemoveMember(this,v);
            CustomerDuty.Release(v);
            v.Phase=VisitPhase.Leaving;Sim sim=v.Sim;
            CustomerComplaint.Forget(v);RetailConsideration.Forget(v);TicketBrowsing.Forget(v);CustomerIndicators.Hide(v);CustomerBasket.RemoveCarry(v);Market.ReturnBasket(v);
            if(sim!=null) {
                if(v.NativeAction!=null&&sim.InteractionQueue!=null)sim.InteractionQueue.CancelInteraction(v.NativeAction,false);
                v.NativeAction=null;
                if(!another)CancelVisitInteractions(sim,Lot);
                if(v.Held){v.Held=false;if(!another)sim.Autonomy.AllowedToRunMetaAutonomy=v.OriginalMeta;while(sim.Autonomy.SituationComponent.Situations.Contains(this))sim.RemoveRole(this);if(!v.WasGreeted&&Lot!=null)sim.RemoveSimGreetedOnLot(Lot);}
                bool resumed=CustomerDeparture.Resume(v,settled);
                if(sendHome&&!resumed&&!sim.IsSelectable&&sim.LotHome!=null){InteractionTestResult test;bool fallback;string detail;bool queued=LeaveForHome.Send(sim,out test,out fallback,out detail);Bootstrap.Trace("VISIT_SEND_HOME; sim="+v.SimId+"; queued="+queued+"; test="+test+"; fallback="+fallback+"; "+detail+"; home="+sim.LotHome.LotId+"; current="+(sim.LotCurrent==null?0:sim.LotCurrent.LotId)+"; head="+(sim.InteractionQueue.GetHeadInteraction()==null?"none":sim.InteractionQueue.GetHeadInteraction().GetType().Name));}
                if(sendHome&&!resumed)CustomerSendHome.Watch(sim,v.SimId,Lot);if(sendHome&&(resumed||sim.IsSelectable||sim.LotHome==null))Bootstrap.Trace("VISIT_SEND_HOME_SKIPPED; sim="+v.SimId+"; resumed="+resumed+"; selectable="+sim.IsSelectable+"; home="+(sim.LotHome!=null));
            }
            v.Departure=null;v.Stock=null;if(v.Basket!=null)v.Basket.Clear();Customers.Remove(v);
        }
        public void ReleaseStock(StockData s){foreach(VisitData v in Customers){if(v.Basket!=null)v.Basket.Remove(s);if(v.Stock==s){v.Stock=null;v.Pending=false;v.Phase=VisitPhase.Browsing;}}}
        // 0.40.4 (approved 23/12/2026): a store customer goes to the register with 3 items in the
        // basket or after 2 game hours of shopping; with nothing picked by then they leave. A busy
        // customer (long autonomous action) no longer browses all day. Salon, dining and admission
        // visits keep their own timing.
        private bool ShoppingDeadline(VisitData v,Sim sim,double now,CustomerActivity offered)
        {
            // 0.40.4 bench: the first item takes 85-105 game minutes; 150-180 (per Sim, so a group
            // does not reach the register together) leaves time for about two items.
            const int MaxBasketItems=3;double MaxBrowseMinutes=150+(double)(v.SimId%31UL);
            if(v.BrowseSince<=0||v.BrowseSince>now)v.BrowseSince=now;
            // Only while the visit is shopping: dining, styling and admission keep their own timing.
            if(v.DiningParty!=null||SalonOffers.Owns(v)||v.Pending||v.Activity!=CustomerActivity.Shopping&&!(v.Activity==CustomerActivity.None&&v.BasketCount>0))return false;
            bool late=now-v.BrowseSince>=MaxBrowseMinutes,full=v.BasketCount>=MaxBasketItems&&!HasPendingInteraction(sim);
            if(!late&&!full)return false;
            if(v.BasketCount==0){
                if(TicketAdmission.Controlled(Business)||Business.AdmissionEnabled&&v.AdmissionAccepted)return false;
                // A mixed lot: shopping is over, but another service still waiting keeps the customer.
                if((offered&~v.CompletedActivities&~CustomerActivity.Admission&~CustomerActivity.Shopping)!=0){
                    if(sim.InteractionQueue!=null)foreach(InteractionInstance i in new List<InteractionInstance>(sim.InteractionQueue.InteractionList))if(i.Autonomous||i.GetType().Namespace==typeof(BusinessSession).Namespace)sim.InteractionQueue.CancelInteraction(i,false);
                    v.CompletedActivities|=CustomerActivity.Shopping;v.Activity=CustomerActivity.None;v.Stock=null;CustomerIndicators.Hide(v);v.NextAction=now+1;
                    Bootstrap.Trace("CUSTOMER_SHOPPING_DEADLINE; sim="+v.SimId+"; action=next_service; minutes="+(int)(now-v.BrowseSince));return true;
                }
                Bootstrap.Trace("CUSTOMER_SHOPPING_DEADLINE; sim="+v.SimId+"; action=leave; minutes="+(int)(now-v.BrowseSince));Remove(v,true);return true;
            }
            if(late&&sim.InteractionQueue!=null)foreach(InteractionInstance i in new List<InteractionInstance>(sim.InteractionQueue.InteractionList))if(i.Autonomous||i.GetType().Namespace==typeof(BusinessSession).Namespace)sim.InteractionQueue.CancelInteraction(i,false);
            Bootstrap.Trace("CUSTOMER_SHOPPING_DEADLINE; sim="+v.SimId+"; action=checkout; basket="+v.BasketCount+"; minutes="+(int)(now-v.BrowseSince));
            BeginCheckout(v);return true;
        }
        public void BeginCheckout(VisitData v){CustomerIndicators.Hide(v);if(v==null||v.Completed||v.BasketCount==0)return;if(v.Phase!=VisitPhase.WaitingForCheckout){v.Phase=VisitPhase.WaitingForCheckout;v.QueueStarted=Bootstrap.Now;v.NextAction=Bootstrap.Now;CustomerBrain brain=CustomerBehaviour.Brain(v);brain.Interest=-1;brain.NeedsHelp=false;brain.QueuePatience=50;brain.QueueStage=0;brain.QueueNext=Bootstrap.Now+2;CustomerBehaviour.QueuePosition(this,v);}TryCheckout(v);}
        public static bool HasOurInteraction(Sim sim)
        { if(sim.InteractionQueue==null)return true;foreach(InteractionInstance i in sim.InteractionQueue.InteractionList)if(i.GetType().Namespace==typeof(BusinessSession).Namespace)return true;return false; }
        // 0.38.17: an option the player chose for ANOTHER lot (a trip to another business) is not part of this visit.
        private static void CancelOurInteractions(Sim sim){CancelVisitInteractions(sim,null);}
        private static void CancelVisitInteractions(Sim sim,Lot lot)
        {if(sim==null||sim.InteractionQueue==null)return;foreach(InteractionInstance i in new List<InteractionInstance>(sim.InteractionQueue.InteractionList))if(i.GetType().Namespace==typeof(BusinessSession).Namespace&&!ElsewhereChoice(i,lot))sim.InteractionQueue.CancelInteraction(i,false);}
        private static bool ElsewhereChoice(InteractionInstance i,Lot lot){Sims3.Gameplay.Interfaces.IGameObject t=i.Target;return lot!=null&&!i.Autonomous&&t!=null&&!t.HasBeenDestroyed&&t.LotCurrent!=null&&t.LotCurrent!=lot;}
        public static bool HasPendingInteraction(Sim sim){if(sim==null||sim.InteractionQueue==null)return true;foreach(InteractionInstance i in sim.InteractionQueue.InteractionList)return true;return false;}
        public bool CheckoutReserved(ulong id){foreach(VisitData v in Customers)if(v.Pending&&v.CashierSimId==id)return true;return false;}
        private static bool Queued(Sim sim,InteractionInstance action){if(sim==null||action==null||sim.InteractionQueue==null)return false;if(sim.CurrentInteraction==action)return true;foreach(InteractionInstance i in sim.InteractionQueue.InteractionList)if(i==action)return true;return false;}
        public void TryCheckout(VisitData v)
        {
            if(v.Pending){if(v.NativeAction!=null&&!Queued(v.Sim,v.NativeAction)){if(v.CheckoutCycle!=null)v.CheckoutCycle.Release();else{v.Pending=false;v.NativeAction=null;v.CashierSimId=0;v.RegisterId=0;}}else return;}
            if(v.Completed||CustomerBehaviour.Brain(v).Abandoning)return;
            if(Bootstrap.Now<v.NextAction)return;
            Sim sim=v.Sim,cashier=null;BusinessRegister register=null;if(sim==null)return;
            CustomerBrain brain=CustomerBehaviour.Brain(v);
            foreach(BusinessRegister candidate in Lot.GetObjects<BusinessRegister>()){
                if(candidate.HasBeenDestroyed||!candidate.HasCashier||!(candidate.Parent is Sims3.Gameplay.Objects.Counters.Counter))continue;
                SimDescription d=SimDescription.Find(candidate.CashierSimId);Sim ready=d==null?null:d.CreatedSim;if(!ReadyCashier(ready))continue;
                if(brain.QueueRegister!=0&&candidate.ObjectId.Value!=brain.QueueRegister)continue;
                if(RegisterRules.CanDispatch(v,Customers,ready.SimDescription.SimDescriptionId,candidate.ObjectId.Value)){cashier=ready;register=candidate;break;}
            }
            if(register==null)return;
            if(!RegisterRules.CanDispatch(v,Customers,cashier.SimDescription.SimDescriptionId,register.ObjectId.Value))return;
            bool dispatched=Checkout.Dispatch(v,cashier,register);
            if(!dispatched)return;
            foreach(InteractionInstance waiting in new List<InteractionInstance>(sim.InteractionQueue.InteractionList))if(waiting is WaitForCheckout)sim.InteractionQueue.CancelInteraction(waiting,false);
        }
        public override void OnReset(Sim sim){
            VisitData v=Find(sim.SimDescription.SimDescriptionId);if(v!=null){CustomerDuty.Release(v);v.Phase=VisitPhase.Leaving;v.Pending=false;if(v.Held)sim.Autonomy.AllowedToRunMetaAutonomy=v.OriginalMeta;}
            foreach(WorkerHold h in mWorkers)if(h.SimId==sim.SimDescription.SimDescriptionId&&h.Held)EmployeeDuty.Release(sim,h);
            // SituationComponent may be enumerating roles while invoking OnReset.
            ulong id=sim.SimDescription.SimDescriptionId;Bootstrap.Defer(delegate{if(!SituationExited)ReleaseWorker(id);});
        }
        protected override void OnParticipantDeleted(Sim sim){VisitData v=Find(sim.SimDescription.SimDescriptionId);if(v!=null)v.Phase=VisitPhase.Leaving;}
        public override void Destructor(){if(!HandOver()){foreach(VisitData v in new List<VisitData>(Customers))Remove(v,false);foreach(WorkerHold h in new List<WorkerHold>(mWorkers))ReleaseWorker(h.SimId);mWorkers.Clear();}base.Destructor();}
        private static bool sReleasing;
        public static void ReleaseAll(){sReleasing=true;try{foreach(Situation s in new List<Situation>(Situation.sAllSituations))if(s is BusinessSession)s.Exit();}finally{sReleasing=false;}}
        // 0.40.9: resetting one Sim from outside (NRaas StoryProgression does it every hour to starving or
        // miserable Sims, MasterController on request) exits every situation of that Sim. For a business that
        // meant dropping all its guests, meals and staff because one worn-out employee was reset. The mod's own
        // exits always leave the business closed and without staff, so any other exit hands everything over to a
        // new session. Roles are given back on the next step: whoever is resetting never sees the new session.
        private bool ExitedFromOutside{get{return !sReleasing&&Bootstrap.Ready&&!GameStates.IsGameShuttingDown&&Business!=null&&(Business.Open||Business.StaffOnDuty)&&Market.Sessions.Contains(this)&&Registry.Data.Businesses.Contains(Business)&&Lot!=null&&Registry.Lot(Business)==Lot&&Market.OwnsBusinessProperty(Business);}}
        private bool HandOver()
        {
            if(!ExitedFromOutside)return false;
            BusinessSession next=new BusinessSession(Business,Lot);next.Customers=Customers;next.DiningParties=DiningParties;next.DiningDuties=DiningDuties;next.mWorkers=mWorkers;
            Customers=new List<VisitData>();DiningParties=new List<RestaurantParty>();DiningDuties=new List<RestaurantOwnerDuty>();mWorkers=new List<WorkerHold>();
            List<ulong> here=new List<ulong>();
            foreach(VisitData v in next.Customers)Leave(v.Sim,v.SimId,here);
            foreach(WorkerHold h in next.mWorkers){SimDescription d=SimDescription.Find(h.SimId);Leave(d==null?null:d.CreatedSim,h.SimId,here);}
            Market.Sessions.Add(next);Bootstrap.Trace("SESSION_HANDED_OVER; lot="+Business.LotId+"; customers="+next.Customers.Count+"; parties="+next.DiningParties.Count+"; staff="+next.mWorkers.Count);
            Bootstrap.Defer(delegate{next.Resume(here);});return true;
        }
        private void Leave(Sim sim,ulong id,List<ulong> here)
        {if(sim==null||sim.HasBeenDestroyed)return;if(sim.LotCurrent==Lot)here.Add(id);if(sim.Autonomy!=null)while(sim.Autonomy.SituationComponent.Situations.Contains(this))sim.RemoveRole(this);}
        // Only the Sim who was taken off the lot is let go; everybody else carries on.
        private void Resume(List<ulong> here)
        {
            if(SituationExited)return;
            foreach(VisitData v in new List<VisitData>(Customers)){Sim sim=v.Sim;if(!v.Held||sim==null||sim.HasBeenDestroyed)continue;if(here.Contains(v.SimId)&&sim.LotCurrent!=Lot)Remove(v,false);else Rejoin(sim);}
            foreach(WorkerHold h in new List<WorkerHold>(mWorkers)){if(!h.Held)continue;SimDescription d=SimDescription.Find(h.SimId);Sim sim=d==null?null:d.CreatedSim;if(sim==null||sim.HasBeenDestroyed||here.Contains(h.SimId)&&sim.LotCurrent!=Lot)ReleaseWorker(h.SimId);else Rejoin(sim);}
        }
        private void Rejoin(Sim sim){if(!sim.IsSelectable&&!sim.Autonomy.SituationComponent.Situations.Contains(this))sim.AssignRole(this);}
    }
    // TS2 guests leave the lot once the venue releases them. The native GoHome
    // is tried first. When TS3 refuses it only for motive, mood or stress
    // tuning (a released diner who is hungry or tired), or allows it but the
    // queue still rejects it (bench 20261203_120035: test=Pass, Add=false),
    // the same GoHome runs from this tuning-free definition. Fire, birth and
    // the other common tests still apply because they do not come from tuning.
    public sealed class LeaveForHome:GoHome
    {
        [DoesntRequireTuning]
        public new sealed class Definition:InteractionDefinition<Sim,Lot,LeaveForHome>
        {
            protected override bool Test(Sim a,Lot target,bool autonomous,ref GreyedOutTooltipCallback tooltip)
            {return a!=null&&target!=null&&target==a.LotHome&&a.LotCurrent!=a.LotHome&&!a.IsSelectable&&!(a.Parent is Sims3.Gameplay.Objects.Vehicles.HoverTrain);}
            protected override string GetInteractionName(Sim actor,Lot target,InteractionObjectPair iop)
            {return ((InteractionDefinition)GoHome.Singleton).GetInteractionName(actor,target,iop);}
        }
        public static new readonly InteractionDefinition Singleton=new Definition();
        // Records how the departure ended, so a released customer still on the lot can be explained (0.36.23).
        protected override bool Run()
        {
            bool ok=false;
            try{ok=base.Run();return ok;}
            finally{Bootstrap.Trace("LEAVE_FOR_HOME_END; sim="+Actor.SimDescription.SimDescriptionId+"; ok="+ok+"; atHome="+(Actor.LotCurrent==Actor.LotHome)+"; exit="+Actor.ExitReason+"; posture="+(Actor.Posture==null?"none":Actor.Posture.GetType().Name));}
        }
        public static bool Tuning(InteractionTestResult r)
        {
            switch(r){
                case InteractionTestResult.Tuning_TooStressed:case InteractionTestResult.Tuning_MotiveTooLow:case InteractionTestResult.Tuning_MotiveTooHigh:
                case InteractionTestResult.Tuning_MoodIsBad:case InteractionTestResult.Tuning_MoodIsNotBad:case InteractionTestResult.Tuning_MoodTooLow:case InteractionTestResult.Tuning_MoodTooHigh:return true;
                default:return false;
            }
        }
        public static bool Send(Sim sim,out InteractionTestResult test,out bool fallback,out string detail)
        {
            fallback=false;detail="detail=none";test=InteractionTestResult.GenericFail;if(sim==null||sim.LotHome==null||sim.InteractionQueue==null)return false;
            InteractionPriority priority=new InteractionPriority(InteractionPriorityLevel.UserDirected);
            InteractionInstance native=GoHome.Singleton.CreateInstance(sim.LotHome,sim,priority,false,true);
            InteractionInstanceParameters parameters=native.GetInteractionParameters();GreyedOutTooltipCallback tooltip=null;
            test=GoHome.Singleton.Test(ref parameters,ref tooltip);bool before=native.Test();
            if(IUtil.IsPass(test)){if(sim.InteractionQueue.Add(native)){detail="native=queued";return true;}}
            else if(!Tuning(test)){detail="native=refused";return false;}
            bool after=native.Test();InteractionInstance own=Singleton.CreateInstance(sim.LotHome,sim,priority,false,true);bool ownTest=own.Test();
            fallback=true;bool queued=sim.InteractionQueue.Add(own);
            detail="instanceTest="+before+"; afterAdd="+after+"; ownTest="+ownTest+"; own="+queued;return queued;
        }
    }
    // 0.40.10: a reaction or a chat can interrupt the way home of a dismissed customer, who then stood on the lot.
    // They are told again every 10 minutes, three times at most, unless they came back as customers or staff.
    public static class CustomerSendHome
    {
        private sealed class Entry{public double Next;public int Left;public ulong LotId;}
        private const double RetryMinutes=10;private const int Retries=3;
        private static readonly Dictionary<ulong,Entry> Watched=new Dictionary<ulong,Entry>();
        private static int sGeneration=-1;
        public static void Watch(Sim sim,ulong id,Lot lot)
        {
            if(sGeneration!=Bootstrap.Generation){sGeneration=Bootstrap.Generation;Watched.Clear();}
            if(sim==null||lot==null||sim.IsSelectable||sim.LotHome==null||sim.LotHome==lot)return;
            Watched[id]=new Entry{Next=Bootstrap.Now+RetryMinutes,Left=Retries,LotId=lot.LotId};
        }
        public static void Tick(BusinessData b,Lot lot,double now)
        {
            if(Watched.Count==0||lot==null||sGeneration!=Bootstrap.Generation)return;
            foreach(ulong id in new List<ulong>(Watched.Keys)){
                Entry entry=Watched[id];if(entry.LotId!=lot.LotId)continue;
                SimDescription d=SimDescription.Find(id);Sim sim=d==null?null:d.CreatedSim;
                if(sim==null||sim.HasBeenDestroyed||sim.IsSelectable||sim.InteractionQueue==null||sim.LotCurrent!=lot||sim.LotHome==null||b.Employee(id)!=null||Market.Visit(sim)!=null){Watched.Remove(id);continue;}
                if(now<entry.Next&&entry.Next-now<=RetryMinutes||EmployeeDeparture.Leaving(sim))continue;
                if(entry.Left--<=0){Watched.Remove(id);continue;}
                entry.Next=now+RetryMinutes;EmployeeDuty.CancelBreakSocials(sim);
                InteractionTestResult test;bool fallback;string detail;bool queued=LeaveForHome.Send(sim,out test,out fallback,out detail);
                Bootstrap.Trace("VISIT_SEND_HOME_AGAIN; sim="+id+"; left="+entry.Left+"; queued="+queued+"; test="+test+"; "+detail);
            }
        }
    }
    // 0.40.9: staff sent home got one native GoHome, which TS3 refuses to a Sim this tired or unhappy,
    // so they stood on the lot for hours. They now leave like the customers do, and are told again
    // until they are off the lot or called back.
    public static class EmployeeDeparture
    {
        private const double RetryMinutes=10;
        private static readonly Dictionary<ulong,double> Next=new Dictionary<ulong,double>();
        private static int sGeneration=-1;
        public static void Send(Sim sim,ulong id)
        {
            if(sGeneration!=Bootstrap.Generation){sGeneration=Bootstrap.Generation;Next.Clear();}
            if(sim==null||sim.IsSelectable||sim.LotHome==null||sim.InteractionQueue==null)return;
            Next[id]=Bootstrap.Now+RetryMinutes;EmployeeDuty.CancelBreakSocials(sim);if(Leaving(sim))return;
            InteractionTestResult test;bool fallback;string detail;bool queued=LeaveForHome.Send(sim,out test,out fallback,out detail);
            Bootstrap.Trace("EMPLOYEE_SEND_HOME; sim="+id+"; queued="+queued+"; test="+test+"; fallback="+fallback+"; "+detail);
        }
        public static void Tick(BusinessData b,Lot lot,double now)
        {
            if(Next.Count==0||sGeneration!=Bootstrap.Generation)return;
            foreach(StaffData e in b.Employees){
                double next;if(!Next.TryGetValue(e.SimId,out next))continue;
                SimDescription d=SimDescription.Find(e.SimId);Sim sim=d==null?null:d.CreatedSim;
                if(!e.SentHome||sim==null||sim.HasBeenDestroyed||sim.IsSelectable||sim.LotCurrent!=lot||sim.LotHome==lot){Next.Remove(e.SimId);continue;}
                if(now<next&&next-now<=RetryMinutes)continue;
                Send(sim,e.SimId);
            }
        }
        internal static bool Leaving(Sim sim)
        {if(sim.CurrentInteraction is GoHome)return true;foreach(InteractionInstance i in sim.InteractionQueue.InteractionList)if(i is GoHome&&!i.Cancelled)return true;return false;}
    }
}
