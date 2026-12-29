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
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    public static class CustomerBehaviour
    {
        public static CustomerBrain Brain(VisitData v)
        {
            if(v.Shopping==null)v.Shopping=new CustomerBrain();
            // BCON 0167 stores (lower bound, range), not (minimum, maximum).
            if(!v.Shopping.Initialized){v.Shopping.Shopping=RandomUtil.GetInt(-80,-41);v.Shopping.Initialized=true;}
            CustomerConversation.Track(v);
            return v.Shopping;
        }
        public static int OfferedPrice(VisitData v,StockData s)
        {return s==null?0:v.Stock==s&&Brain(v).BargainPrice>0?Brain(v).BargainPrice:BusinessRules.Price(s.Price,100-v.DiscountPercent);}
        public static int Budget(VisitData v)
        {
            long reserved=0;if(v.BasketItems!=null)foreach(BasketItem item in v.BasketItems)if(item!=null&&!item.Paid&&!item.Returned)reserved+=item.Price;
            return v.Sim==null?0:(int)Math.Max(0,(long)v.Sim.FamilyFunds-reserved);
        }
        public static bool Afford(VisitData v,StockData stock){return stock!=null&&OfferedPrice(v,stock)<=Budget(v);}
        public static void Interest(VisitData v,StockData stock,bool advance)
        {
            CustomerBrain brain=Brain(v);int price=OfferedPrice(v,stock),value=Math.Max(1,stock.Value);
            CustomerProductSelection.Describe(stock);brain.ProductKey=stock.CatalogKey;
            if(brain.InterestPrice!=price||brain.InterestValue!=value){brain.InterestPrice=price;brain.InterestValue=value;}
            Sim sim=v.Sim;if(sim==null)return;double hunger=sim.Motives.GetValue(CommodityKind.Hunger);int loyalty=v.Business.Customer(v.SimId).Loyalty;
            // 0.38.41: TS2 «Crapness Score» of the item for sale (dirty, broken or spoiled), read live like the TS2 object data.
            stock.Crapness=MerchandiseCondition.Score(stock);
            // TS2 stores the Lua result in an integer Temp and Person Data field.
            if(brain.Interest<0&&brain.Interest!=-50)brain.Interest=(int)CustomerRules.InitialInterest(price,value,brain.Shopping,hunger,loyalty,stock.Crapness,false,v.Business.BestOfTheBest,RandomUtil.GetInt(1,10),RandomUtil.RandomChance(50));
            else if(advance)brain.Interest=(int)CustomerRules.AdvanceInterest(brain.Interest,price,value,brain.BrowseMinutes,brain.Shopping,hunger,loyalty,stock.Crapness,false,brain.ForceGoodDeal);
        }
        public static void Decision(VisitData v,StockData stock,bool bought)
        {
            CustomerIndicators.Hide(v);CustomerBrain brain=Brain(v);if(brain.DecisionRecorded)return;brain.DecisionRecorded=true;
            brain.Shopping=CustomerRules.ShoppingAfterBrowse(brain.Shopping,bought);
            if(brain.ProductKey!=0){ulong key=brain.ProductKey;if(!brain.Viewed.Contains(key))brain.Viewed.Add(key);CustomerData customer=v.Business.Customer(v.SimId);if(customer.ConsideredProducts==null)customer.ConsideredProducts=new List<ulong>();if(!customer.ConsideredProducts.Contains(key))customer.ConsideredProducts.Add(key);}
            if(bought&&stock!=null)CustomerReview.Change(v,CustomerRules.LoyaltyForProfit(brain.InterestPrice,stock.Value));
            else if(brain.BrowseCycles>=15)CustomerReview.Change(v,-20);
            brain.Interest=-1;v.Stock=null;v.NextAction=Bootstrap.Now+2;
        }
        public static bool WantsToLeave(VisitData v)
        {
            Sim sim=v.Sim;if(sim==null)return true;CustomerBrain brain=Brain(v);
            return brain.WantsToLeave||brain.Shopping>=100||sim.IsSleeping||
                sim.Motives.GetValue(CommodityKind.Energy)<-85||sim.Motives.GetValue(CommodityKind.Hunger)<-85||
                sim.Motives.GetValue(CommodityKind.Bladder)<-85;
        }
        public static void Think(BusinessSession session,VisitData v,double now)
        {
            Sim sim=v.Sim;if(sim==null)return;CustomerBrain brain=Brain(v);
            if(WantsToLeave(v)){if(v.BasketCount>0)session.BeginCheckout(v);else session.Remove(v,true);return;}
            if(brain.NeedsHelp){QueueHelp(session,v);return;}
            ShoppingChoice choice=brain.Reporter?CustomerRules.ReporterChoice(RandomUtil.GetInt(0,99)):CustomerRules.Choose(RandomUtil.GetInt(0,99));v.NextAction=now+5;
            List<StockData> available=new List<StockData>();
            // A pet display refuses a customer whose household cannot take that pet, counting
            // pets already in the bag (PetShopBrowse, TS2 native capacity test), so it is not an
            // option for them; with nothing else to browse, a customer with a basket goes to the
            // register as anywhere else (0.36.23).
            bool petBlocked=!MixedBusiness.CanBrowsePets(v);
            foreach(StockData stock in Registry.StockAt(v.Business))if(stock.Available&&!session.IsReserved(stock,v)&&stock.Display.UseCount==0&&!(stock.Display is PetShopDisplay&&(petBlocked||!PetShop.CanNpcBuy(v,(PetShopDisplay)stock.Display)))&&CustomerProductSelection.Accessible(sim,stock.Shown))available.Add(stock);
            if(available.Count==0){
                if(choice==ShoppingChoice.AskForHelp){CustomerReview.BeginActivity(v);v.Stock=null;brain.NewProduct(0,0);brain.NeedsHelp=true;brain.HelpStarted=-1;CustomerIndicators.Hide(v);QueueHelp(session,v);return;}
                if(v.BasketCount>0)session.BeginCheckout(v);else{brain.Shopping=CustomerRules.ShoppingAfterBrowse(brain.Shopping,false);v.NextAction=now+5;}return;
            }
            CustomerReview.BeginActivity(v);
            if(choice==ShoppingChoice.Idle){if(v.BasketCount==0)sim.Autonomy.TryFindBestAction();return;}
            StockData selected=null;
            if(choice==ShoppingChoice.LookForBetter){
                selected=CustomerProductSelection.Better(v,available);
            }
            if(selected==null)selected=RandomUtil.GetRandomObjectFromList(available);
            bool changed=v.Stock!=selected;v.Stock=selected;if(changed||brain.DecisionRecorded)brain.NewProduct(OfferedPrice(v,selected),selected.Value);
            if(choice==ShoppingChoice.AskForHelp){
                // EP9 ShoppingNeedHelp 1052 selects only a route destination.
                // NeedHelp 101C starts after that route; it never starts a buy bar.
                brain.NeedsHelp=true;brain.HelpStarted=-1;brain.Interest=-1;CustomerIndicators.Hide(v);QueueHelp(session,v);return;
            }
            InteractionInstance action=RetailConsideration.CreateBrowse(selected,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected));
            if(!sim.InteractionQueue.Add(action)){v.Stock=null;brain.Interest=-1;}
        }
        public static bool HelpReady(VisitData visit)
        {
            WaitForHelp wait=visit==null||visit.Sim==null?null:visit.Sim.CurrentInteraction as WaitForHelp;
            return wait!=null&&wait.Visit==visit&&wait.HelpActive&&Brain(visit).NeedsHelp;
        }
        public static ulong HelpDesired(VisitData visit)
        {WaitForHelp wait=visit==null||visit.Sim==null?null:visit.Sim.CurrentInteraction as WaitForHelp;return wait!=null&&wait.Visit==visit&&wait.HelpActive?wait.WantedProduct:0;}
        public static ulong DesiredProduct(VisitData visit)
        {
            if(visit==null||visit.Completed)return 0;CustomerBrain brain=Brain(visit);ulong active=HelpDesired(visit);if(active!=0){brain.DesiredProduct=active;return active;}if(brain.DesiredProduct!=0)return brain.DesiredProduct;

            // NeedHelp 101E independently chooses an available sale GUID, then
            // falls back to a previously bought GUID. This is a second random
            // choice, not the random object used by 1052 as a route destination.
            List<StockData> available=CustomerOffer.Available(visit);
            if(available.Count>0){StockData desired=RandomUtil.GetRandomObjectFromList(available);CustomerProductSelection.Describe(desired);brain.DesiredProduct=desired.CatalogKey;return brain.DesiredProduct;}
            CustomerData customer=visit.Business.Customer(visit.SimId);List<ulong> owned=new List<ulong>();
            if(customer.OwnedProducts!=null)foreach(CustomerProduct item in customer.OwnedProducts)if(item!=null&&item.Key!=0&&!owned.Contains(item.Key))owned.Add(item.Key);
            brain.DesiredProduct=owned.Count==0?0:RandomUtil.GetRandomObjectFromList(owned);return brain.DesiredProduct;
        }
        public static bool QueueHelp(BusinessSession session,VisitData visit)
        {
            if(visit==null||visit.Sim==null||session==null||!Brain(visit).NeedsHelp||BusinessSession.HasPendingInteraction(visit.Sim))return false;
            GameObject destination=visit.Stock==null?null:visit.Stock.Shown;
            if(destination==null||destination.HasBeenDestroyed)destination=Market.Register(visit.Business);
            if(destination==null){Brain(visit).NeedsHelp=false;visit.Stock=null;return false;}
            bool queued=visit.Sim.InteractionQueue.Add(new WaitForHelp.Definition(visit).CreateInstance(destination,visit.Sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));
            if(!queued){Brain(visit).NeedsHelp=false;Brain(visit).Interest=-1;visit.Stock=null;}
            visit.NextAction=Bootstrap.Now+2;return queued;
        }
        public static void TickQueue(BusinessSession session,VisitData v,double now)
        {
            CustomerBrain brain=Brain(v);Sim sim=v.Sim;if(sim==null)return;
            if(brain.Abandoning){if(CustomerComplaint.Waiting(v))return;if(!CustomerBasket.RequestAbandon(v)){CustomerBasket.Abandon(v);session.Remove(v,!sim.IsSelectable);}return;}
            // Protect the same two motives as register BHAV 2026, only for NPCs.
            if(!sim.IsSelectable){foreach(CommodityKind kind in new CommodityKind[]{CommodityKind.Energy,CommodityKind.Hunger})if(sim.Motives.GetValue(kind)<-85)sim.Motives.SetValue(kind,-85);}
            if(v.Pending){session.TryCheckout(v);return;}
            session.TryCheckout(v);if(v.Pending)return;
            if(now<brain.QueueNext)return;brain.QueueNext=now+2;brain.QueuePatience-=2;
            int stage=CustomerRules.QueueStage(brain.QueuePatience);
            while(brain.QueueStage<stage){brain.QueueStage++;CustomerReview.Change(v,CustomerRules.QueuePenalty(brain.QueueStage));}
            if(brain.QueuePatience<=0){Bootstrap.Trace("BAG_QUEUE_EXPIRED; customer="+v.SimId+"; waited="+(now-v.QueueStarted)+"; patience="+brain.QueuePatience+"; register="+brain.QueueRegister+"; pending="+v.Pending);CustomerReview.Change(v,-150);brain.Abandoning=true;if(!CustomerBasket.RequestAbandon(v)){CustomerBasket.Abandon(v);session.Remove(v,!sim.IsSelectable);}return;}
            if(!BusinessSession.HasPendingInteraction(sim))QueuePosition(session,v);
            else if(brain.QueueRegister!=0){
                // 0.40.17: nobody attends this register and another one is attended: go to the end of that line.
                ulong better=SelectRegister(session,v);
                if(better!=0&&better!=brain.QueueRegister){Bootstrap.Trace("REGISTER_CHANGED; customer="+v.SimId+"; from="+brain.QueueRegister+"; to="+better);JoinLine(v,better);}
            }
        }
        private static void JoinLine(VisitData v,ulong register)
        {CustomerBrain brain=Brain(v);brain.QueueRegister=register;brain.RouteFailures=0;v.QueueStarted=Bootstrap.Now;}
        // The player clicked this register: pay here, even if another one has a shorter line.
        public static void ChooseRegister(VisitData v,BusinessRegister register)
        {
            if(v==null||register==null||v.Pending||!(register.Parent is Sims3.Gameplay.Objects.Counters.Counter))return;
            CustomerBrain brain=Brain(v);ulong id=register.ObjectId.Value;brain.ChosenRegister=id;if(brain.FailedRegister==id)brain.FailedRegister=0;
            if(brain.QueueRegister!=id)JoinLine(v,id);
        }
        private static double Distance(Sim sim,GameObject target)
        {Vector3 way=target.Position-sim.Position;return Math.Sqrt(way.x*way.x+way.z*way.z)+(Math.Abs(way.y)>1.5f?20:0);} // another floor means stairs
        private static int LineLength(BusinessSession session,VisitData v,ulong register)
        {int length=0;foreach(VisitData other in session.Customers)if(other!=v&&!other.Completed&&other.Phase==VisitPhase.WaitingForCheckout&&Brain(other).QueueRegister==register)length++;return length;}
        private static ulong SelectRegister(BusinessSession session,VisitData v)
        {
            CustomerBrain brain=Brain(v);
            List<CustomerQueueCandidate> candidates=new List<CustomerQueueCandidate>();
            foreach(BusinessRegister register in session.Lot.GetObjects<BusinessRegister>()){
                if(register.HasBeenDestroyed||!(register.Parent is Sims3.Gameplay.Objects.Counters.Counter))continue;
                int length=LineLength(session,v,register.ObjectId.Value);
                Sims3.Gameplay.CAS.SimDescription d=Sims3.Gameplay.CAS.SimDescription.Find(register.CashierSimId);
                bool staffed=register.HasCashier&&d!=null&&d.CreatedSim!=null&&!d.CreatedSim.IsSleeping&&d.CreatedSim.LotCurrent==session.Lot;
                candidates.Add(new CustomerQueueCandidate{Id=register.ObjectId.Value,Staffed=staffed,Waiting=length,Distance=Distance(v.Sim,register)});
            }
            return CustomerQueueRules.Select(candidates,brain.QueueRegister,brain.FailedRegister,brain.RetryRegisterAfter,Bootstrap.Now,brain.ChosenRegister);
        }
        public static void QueuePosition(BusinessSession session,VisitData v)
        {
            CustomerBrain brain=Brain(v);
            if(brain.RouteFailures>=10){brain.FailedRegister=brain.QueueRegister;brain.RetryRegisterAfter=Bootstrap.Now+10;brain.QueueRegister=0;brain.ChosenRegister=0;brain.RouteFailures=0;}
            ulong chosen=SelectRegister(session,v);
            BusinessRegister selected=GameObject.GetObject(new ObjectGuid(chosen)) as BusinessRegister;if(selected==null)return;
            if(brain.QueueRegister!=chosen)Bootstrap.Trace("REGISTER_CHOSEN; customer="+v.SimId+"; register="+chosen+"; line="+LineLength(session,v,chosen)+"; distance="+Distance(v.Sim,selected).ToString("0.0"));
            brain.QueueRegister=chosen;
            v.Sim.InteractionQueue.Add(new WaitForCheckout.Definition(v).CreateInstance(selected,v.Sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));
        }
        public static void Bought(VisitData v,IEnumerable<BasketItem> items,int price)
        {
            CustomerData customer=v.Business.Customer(v.SimId);if(customer.OwnedProducts==null)customer.OwnedProducts=new List<CustomerProduct>();
            foreach(BasketItem item in items)if(item.Object!=null&&item.Stock!=null){ulong key=item.Object.GetResourceKey().InstanceId;CustomerProduct record=null;foreach(CustomerProduct old in customer.OwnedProducts)if(old.Key==key){record=old;break;}if(record==null){record=new CustomerProduct{Key=key,Category=item.Object.GetType().FullName};customer.OwnedProducts.Add(record);}record.Value=Math.Max(record.Value,item.Stock.Value);record.Count++;}
            Brain(v).Shopping=CustomerRules.ShoppingAfterPayment(Brain(v).Shopping,price);
        }
        public static bool ResumeShopping(VisitData visit)
        {
            if(visit==null||visit.Receipt==null||!visit.Receipt.Completed||visit.Pending)return false;
            if(visit.BasketItems!=null)foreach(BasketItem item in visit.BasketItems)if(item!=null&&!item.Paid&&!item.Returned)return false;
            // A new receipt is created only after the linked checkout has left
            // both interaction queues. A late callback cannot repay the old basket.
            if(visit.BasketItems!=null)visit.BasketItems.Clear();if(visit.Basket!=null)visit.Basket.Clear();visit.BrowseSince=Bootstrap.Now;
            visit.Receipt=new Receipt();visit.Stock=null;visit.RegisterId=0;visit.CashierSimId=0;visit.NativeAction=null;visit.Phase=VisitPhase.Browsing;visit.NextAction=Bootstrap.Now+2;
            CustomerBrain brain=Brain(visit);brain.NewProduct(0,0);brain.NeedsHelp=false;brain.Abandoning=false;brain.QueueRegister=0;brain.ChosenRegister=0;brain.QueuePatience=50;brain.QueueStage=0;brain.RouteFailures=0;
            return true;
        }
    }
    public sealed class WaitForHelp:Interaction<Sim,GameObject>
    {
        public bool Ready {get;private set;}
        public ulong WantedProduct {get;private set;}
        public bool HelpActive {get{Definition definition=InteractionDefinition as Definition;return Ready&&definition!=null&&Live(Visit,definition.Generation);}}
        private Receipt mReceipt;
        public VisitData Visit {get{Definition definition=InteractionDefinition as Definition;return definition==null?null:definition.Visit;}}
        [DoesntRequireTuning] public sealed class Definition:InteractionDefinition<Sim,GameObject,WaitForHelp>
        {
            public VisitData Visit;public Receipt Receipt;public int Generation;public Definition(){}public Definition(VisitData visit){Visit=visit;Receipt=visit.Receipt;Generation=Bootstrap.Generation;}
            protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Esperar ayuda sobre este producto");}
            protected override bool Test(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip){return Bootstrap.Ready&&Generation==Bootstrap.Generation&&Visit!=null&&Visit.Receipt==Receipt&&Market.Visit(a,Visit.Business)==Visit&&!Visit.Completed&&Visit.Phase==VisitPhase.Browsing&&CustomerBehaviour.Brain(Visit).NeedsHelp;}
        }
        private bool Live(VisitData visit,int generation)
        {return Bootstrap.Ready&&generation==Bootstrap.Generation&&visit!=null&&visit.Sim==Actor&&visit.Receipt==mReceipt&&Market.Visit(Actor,visit.Business)==visit&&!visit.Completed&&visit.Business.Open&&visit.Phase==VisitPhase.Browsing&&Target!=null&&!Target.HasBeenDestroyed&&Actor.LotCurrent==Target.LotCurrent&&CustomerBehaviour.Brain(visit).NeedsHelp;}
        private static ulong DesiredProduct(VisitData visit){return CustomerBehaviour.DesiredProduct(visit);}
        private bool Notice(VisitData visit,ulong wanted)
        {
            if(wanted==0)return false;BusinessSession session=Market.Session(visit.Business,false);
            foreach(StockData stock in Registry.StockAt(visit.Business)){
                if(stock==null||!stock.Available||stock.Display==null||stock.Display.HasBeenDestroyed||stock.Shown.LotCurrent!=Actor.LotCurrent||stock.Display.UseCount!=0||(session!=null&&session.IsReserved(stock,visit)))continue;
                CustomerProductSelection.Describe(stock);
                if(stock.CatalogKey!=wanted||(stock.Shown.Position-Actor.Position).LengthSqr()>16||!Actor.CanSeeObject(stock.Shown))continue;
                StockData previous=visit.Stock;visit.Stock=stock;CustomerBrain brain=CustomerBehaviour.Brain(visit);brain.NewProduct(CustomerBehaviour.OfferedPrice(visit,stock),stock.Value);brain.NeedsHelp=false;
                if(RetailConsideration.Continue(visit,stock,this,0)){brain.HelpStarted=0;return true;}
                brain.NeedsHelp=true;visit.Stock=previous;return false;
            }
            return false;
        }
        protected override bool Run()
        {
            Definition definition=InteractionDefinition as Definition;VisitData visit=Visit;mReceipt=definition==null?null:definition.Receipt;
            if(definition==null||!Live(visit,definition.Generation))return false;
            CustomerBrain brain=CustomerBehaviour.Brain(visit);
            // Original 1052/1053 routes near a sale object, or near a register if
            // that route fails. Neither routing nor this passive help owns interest.
            if(!Actor.RouteToObjectRadialRange(Target,2,5)){
                BusinessRegister register=Market.Register(visit.Business);
                if(register==null||register==Target||!Actor.RouteToObjectRadialRange(register,2,5)){
                    if(Live(visit,definition.Generation)){brain.NeedsHelp=false;brain.HelpStarted=0;brain.Interest=-1;visit.Stock=null;visit.NextAction=Bootstrap.Now+2;}
                    return false;
                }
            }
            if(!Live(visit,definition.Generation))return false;
            CustomerIndicators.Hide(visit);WantedProduct=DesiredProduct(visit);if(!Live(visit,definition.Generation))return false;
            Ready=true;if(brain.HelpStarted<0)brain.HelpStarted=Bootstrap.Now;
            ulong wanted=WantedProduct;StandardEntry(false);BeginCommodityUpdates();bool done=false;
            Bootstrap.Trace("RETAIL_HELP; phase=ready; customer="+visit.SimId+"; wanted="+wanted);
            try{
                int pose=0;if(!BusinessSoloScene.Play(this,Actor,"NeedHelplookAround1start"))return false;
                while(Live(visit,definition.Generation)){
                    if(Bootstrap.Now-brain.HelpStarted>45){
                        CustomerReview.Change(visit,-50);brain.NeedsHelp=false;brain.HelpStarted=0;brain.Interest=-1;visit.Stock=null;visit.NextAction=Bootstrap.Now+2;
                        Bootstrap.Trace("RETAIL_HELP; phase=timeout; customer="+visit.SimId);done=true;return true;
                    }
                    if(Notice(visit,wanted)){done=true;return true;}
                    // NeedHelp 101C wanders on 10% of passes. This stays in the
                    // business room and keeps help active, rather than free autonomy.
                    // Original indecision/look-around phases, with the same wander policy.
                    if(RandomUtil.GetInt(0,99)<10)Actor.Wander(.5f,2,RouteDistancePreference.NoPreference,new int[]{Actor.RoomId},false);
                    else if(!BusinessSoloScene.Play(this,Actor,RandomUtil.RandomChance(50)?"NeedHelpindecision"+(1+pose++%2):"NeedHelplookAround1loop"+(1+pose++%5)))return false;
                    if(!Live(visit,definition.Generation)||!DoTimedLoop(2,ExitReason.Default))return false;
                }
                done=true;return true;
            }finally{Ready=false;EndCommodityUpdates(done);StandardExit(false);}
        }
    }
    public sealed class WaitForCheckout:Interaction<Sim,BusinessRegister>,IPreventSocialization
    {
        public bool SocializationAllowed(Sim simA,Sim simB){Definition d=InteractionDefinition as Definition;return d!=null&&d.Visit!=null&&d.Visit.CheckoutCycle!=null&&d.Visit.CheckoutCycle.AllowsPartner(simA,simB);}
        public string GreyedOutTooltipText(Sim simA,Sim simB){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está esperando su turno para pagar.");}
        [DoesntRequireTuning] public sealed class Definition:InteractionDefinition<Sim,BusinessRegister,WaitForCheckout>
        {
            public VisitData Visit;public int Generation;public Definition(){}public Definition(VisitData visit){Visit=visit;Generation=Bootstrap.Generation;}
            protected override string GetInteractionName(Sim a,BusinessRegister t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Esperar en la fila de caja");}
            protected override bool Test(Sim a,BusinessRegister t,bool auto,ref GreyedOutTooltipCallback tip){return Bootstrap.Ready&&Generation==Bootstrap.Generation&&Visit!=null&&!Visit.Completed&&Visit.Phase==VisitPhase.WaitingForCheckout;}
        }
        protected override bool Run()
        {
            VisitData visit=((Definition)InteractionDefinition).Visit;BusinessSession session=visit==null?null:Market.Session(visit.Business,false);
            if(session==null||!Bootstrap.Ready||((Definition)InteractionDefinition).Generation!=Bootstrap.Generation||visit.Pending||visit.Completed||visit.Phase!=VisitPhase.WaitingForCheckout)return false;
            CustomerBasket.EnsureCarry(visit);if(!Bootstrap.Ready||((Definition)InteractionDefinition).Generation!=Bootstrap.Generation||visit.Completed||visit.Pending)return false;int previousPosition=-1;ulong previousCashier=ulong.MaxValue;
            StandardEntry();BeginCommodityUpdates();bool done=false;
            try{
                while(Bootstrap.Ready&&((Definition)InteractionDefinition).Generation==Bootstrap.Generation&&!visit.Completed&&!visit.Pending&&visit.Phase==VisitPhase.WaitingForCheckout&&!CustomerBehaviour.Brain(visit).Abandoning&&CustomerBehaviour.Brain(visit).QueueRegister==Target.ObjectId.Value&&!Target.HasBeenDestroyed&&Actor.LotCurrent==session.Lot){
                    int position=0;foreach(VisitData other in session.Customers)if(other!=visit&&!other.Completed&&other.Phase==VisitPhase.WaitingForCheckout&&(other.Pending&&other.RegisterId==Target.ObjectId.Value||CustomerBehaviour.Brain(other).QueueRegister==Target.ObjectId.Value&&RegisterRules.Before(other.QueueStarted,other.SimId,visit.QueueStarted,visit.SimId)))position++; // 0.40.4: a buyer already paying here keeps the checkout spot, even one dispatched before joining the line
                    if(position!=previousPosition||Target.CashierSimId!=previousCashier){
                        Sims3.Gameplay.CAS.SimDescription d=Sims3.Gameplay.CAS.SimDescription.Find(Target.CashierSimId);Sim cashier=d==null?null:d.CreatedSim;
                        bool routed=cashier==null?RegisterRouting.RouteQueuedCustomer(Actor,Target,position):RegisterRouting.RouteQueuedCustomer(Actor,Target,position,cashier.Position);
                        if(!routed){CustomerBehaviour.Brain(visit).RouteFailures++;return false;}
                        if(!Bootstrap.Ready||((Definition)InteractionDefinition).Generation!=Bootstrap.Generation||visit.Completed||visit.Pending)return false;
                        CustomerBehaviour.Brain(visit).RouteFailures=0;previousPosition=position;previousCashier=Target.CashierSimId;
                    }
                    if(position==0)FoldUmbrella(Actor);
                    if(!DoTimedLoop(2,ExitReason.Default))return false;
                }
                done=true;return true;
            }finally{EndCommodityUpdates(done);StandardExit();}
        }
        // Paying needs the buyer's left hand (CheckoutScene hands check). TS3 sims open an umbrella
        // to walk in the rain; the customer at the front of the line folds it with TS3's own exit,
        // so the first checkout attempt no longer fails on a busy hand (0.36.23). TS3 opens it
        // again on the route to the payment slot, so Checkout folds it there too.
        internal static void FoldUmbrella(Sim sim)
        {
            try{for(Posture p=sim.Posture;p!=null;p=p.PreviousPosture){Sims3.Gameplay.Objects.Umbrella.HoldingUmbrella u=p as Sims3.Gameplay.Objects.Umbrella.HoldingUmbrella;if(u==null)continue;if(!u.IsExitingWhileRouting){u.StopHoldingUmbrella();Bootstrap.Trace("CHECKOUT_UMBRELLA_FOLDED; buyer="+sim.SimDescription.SimDescriptionId);}return;}}
            catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("FoldUmbrella",ex);}
        }
    }
}
