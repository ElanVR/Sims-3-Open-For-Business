using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    // 2063/2066 suggests a category. Selection of the actual outfit belongs
    // to 2057/2069 AFTER the customer's independent purchase decision.
    public sealed class ClothingSuggest:Interaction<Sim,GameObject>
    {
        [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,GameObject,ClothingSuggest>
        {
            public ClothingCategory? Category;public Definition(){}public Definition(ClothingCategory category){Category=category;}
            public override string[] GetPath(bool female){return Category.HasValue?new[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sugerir ropa para...")}:new string[0];}
            protected override void AddInteractions(InteractionObjectPair pair,Sim actor,GameObject target,List<InteractionObjectPair> results){if(Category.HasValue){results.Add(pair);return;}foreach(ClothingCategory category in ClothingCategoryMenu.Categories(null))results.Add(new InteractionObjectPair(new Definition(category),target));}
            protected override string GetInteractionName(Sim actor,GameObject target,InteractionObjectPair pair){return Category.HasValue?ClothingCategoryMenu.Label(Category.Value):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sugerir ropa para...");}
            protected override bool Test(Sim actor,GameObject target,bool autonomous,ref GreyedOutTooltipCallback tip)
            {StockData stock=Registry.StockFor(target);return !autonomous&&actor!=null&&actor.IsSelectable&&Seller(actor,stock)&&Customers(actor,stock).Count>0;}
        }
        public static readonly InteractionDefinition Singleton=new Definition();
        internal static bool Seller(Sim actor,StockData stock)
        {BusinessData business=Registry.ForStock(stock);return Bootstrap.Ready&&actor!=null&&!actor.HasBeenDestroyed&&actor.SimDescription.TeenOrAbove&&stock!=null&&stock.Clothing&&stock.Available&&business!=null&&business.Open&&stock.Display!=null&&actor.LotCurrent==stock.Display.LotCurrent&&(Registry.Owns(actor,business)||business.Employee(actor.SimDescription.SimDescriptionId)!=null);}
        internal static bool Customer(Sim seller,Sim buyer,StockData stock)
        {
            if(!Seller(seller,stock)||buyer==null||buyer==seller||buyer.HasBeenDestroyed||buyer.LotCurrent!=seller.LotCurrent||!buyer.SimDescription.ChildOrAbove||!ClothingOutfits.EligibleRecipient(buyer.SimDescription))return false;
            BusinessData business=Registry.ForStock(stock);if(Registry.Owns(buyer,business)||business.Employee(buyer.SimDescription.SimDescriptionId)!=null)return false;
            VisitData visit=Market.Visit(buyer,business);return visit!=null&&!visit.Completed&&visit.Phase==VisitPhase.Browsing&&!visit.Pending&&visit.DiningParty==null;
        }
        private static List<Sim> Customers(Sim seller,StockData stock)
        {List<Sim> result=new List<Sim>();BusinessSession session=Market.Session(Registry.ForStock(stock),false);if(session!=null)foreach(VisitData visit in session.Customers)if(Customer(seller,visit.Sim,stock))result.Add(visit.Sim);return result;}
        protected override bool Run()
        {
            try{
                StockData stock=Registry.StockFor(Target);if(!Seller(Actor,stock)||!Actor.IsSelectable)return false;int generation=Bootstrap.Generation;
                List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(Sim buyer in Customers(Actor,stock))rows.Add(BusinessUI.Person(buyer,buyer.SimDescription,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cliente")));
                Sim customer=BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sugerir ropa para..."),rows)as Sim;if(customer==null||!Customer(Actor,customer,stock))return false;
                ClothingCategory? category=ClothingCategoryMenu.Resolve(((Definition)InteractionDefinition).Category,customer.SimDescription);if(!ClothingCategoryMenu.Allowed(customer.SimDescription,category.Value)||!Bootstrap.Ready||generation!=Bootstrap.Generation||!Customer(Actor,customer,stock))return false;
                ClothingSuggestionSocial action=new ClothingSuggestionSocial.Definition().CreateInstance(customer,Actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true)as ClothingSuggestionSocial;if(action==null)return false;action.Stock=stock;action.Category=category.Value;return Actor.InteractionQueue.AddNext(action);
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Suggest clothing category",ex);return false;}
        }
    }
    public sealed class ClothingSuggestionSocial:OriginalBusinessSocial
    {
        internal StockData Stock;internal ClothingCategory Category;
        [Persistable(false)]private VisitData mRetailVisit;[Persistable(false)]private Receipt mRetailReceipt;
        private AlarmHandle mAlarm=AlarmHandle.kInvalidHandle;
        [DoesntRequireTuning]public new sealed class Definition:SocialInteractionA.Definition
        {
            public Definition():base("Chat",new string[0],null,false){}
            protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){ClothingSuggestionSocial action=new ClothingSuggestionSocial();action.Init(ref p);return action;}
            protected override string GetInteractionName(Sim actor,Sim target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sugerir ropa");}
            protected override bool Test(Sim actor,Sim target,bool autonomous,ref GreyedOutTooltipCallback tip){return !autonomous&&Bootstrap.Ready&&actor!=null&&target!=null&&actor!=target&&actor.LotCurrent==target.LotCurrent;}
        }
        protected override bool OnBeginSocialInteractionDone()
        {if(!base.OnBeginSocialInteractionDone())return false;RetailConsideration.SalesReady(mRetailVisit,this);return true;}
        protected override SocialInteractionB CreateSocialB(InteractionDefinition definition)
        {
            SocialInteractionB.Definition native=definition as SocialInteractionB.Definition;SocialInteractionB receiver=native==null?base.CreateSocialB(definition):base.CreateSocialB(new BusinessSocialReceiver.Definition(native.Key,GetInteractionName(),native.AllowCarryChild));
            if(receiver!=null){mRetailVisit=Market.Visit(Target);mRetailReceipt=mRetailVisit==null?null:mRetailVisit.Receipt;RetailConsideration.BeginSales(mRetailVisit,this,receiver);}
            if(receiver!=null&&Target.InteractionQueue!=null)foreach(InteractionInstance current in new List<InteractionInstance>(Target.InteractionQueue.InteractionList))if(current is Browse||current is ClothingBrowse||current is WaitForHelp)Target.InteractionQueue.CancelInteraction(current,false);return receiver;
        }
        protected override bool Run()
        {
            int generation=Bootstrap.Generation;
            try{
                if(!ClothingSuggest.Customer(Actor,Target,Stock))return false;VisitData visit=Market.Visit(Target,Registry.ForStock(Stock));if(visit==null)return false;
                bool decision=false,cannotPay=false;if(!OriginalScene(delegate{cannotPay=CustomerAttention.CannotPay(visit,Stock);if(cannotPay){decision=CustomerCantAffordRules.Accepted(Registry.Talents(Actor.SimDescription.SimDescriptionId).Badge(BadgeKind.Sales));return BusinessSocial.CantAffordScene(decision);}decision=CustomerAttention.Decide(Actor,Target,visit,BusinessSocial.Mode.Show);return BusinessSocial.SceneName(BusinessSocial.Mode.Show,decision);},null)||!Bootstrap.Ready||generation!=Bootstrap.Generation||!ClothingSuggest.Customer(Actor,Target,Stock))return false;
                if(mRetailVisit!=null&&(visit!=mRetailVisit||visit.Receipt!=mRetailReceipt))return false;
                if(cannotPay){CustomerAttention.ApplyCantAfford(Actor,Target,visit,Stock,decision);return true;}
                bool accepted=CustomerAttention.Apply(Actor,Target,visit,BusinessSocial.Mode.Show,Stock,this,decision);
                Bootstrap.Trace("CLOTHING_SUGGESTION; buyer="+visit.SimId+"; category="+Category+"; accepted="+accepted);
                Bootstrap.Notify(Actor,accepted?global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} va a considerar la ropa sugerida.",Target.FullName):global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} ha rechazado la sugerencia.",Target.FullName),false);
                if(Actor.HasExitReason(ExitReason.Canceled|ExitReason.InterruptionRequested))return false;
                if(!accepted){if(RetailConsideration.HasDecision(visit,this))RetailConsideration.Continue(visit,visit.Stock,this,0);return true;}
                visit.HasClothingSuggestion=true;visit.SuggestedClothingCategory=(int)Category;visit.SuggestedClothingStock=Stock;
                return RetailConsideration.Continue(visit,Stock,this,0);
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Clothing sales social",ex);return false;}finally{RetailConsideration.End(mRetailVisit,this);RemoveAlarm();}
        }
        private void RemoveAlarm(){if(mAlarm!=AlarmHandle.kInvalidHandle){AlarmHandle alarm=mAlarm;mAlarm=AlarmHandle.kInvalidHandle;AlarmManager.Global.RemoveAlarm(alarm);}}
        public override void Cleanup(){try{RemoveAlarm();}finally{base.Cleanup();}}
    }
    // Keep the old type loadable for queued interactions saved in 0.15–0.18.
    // It releases any staged selection, then resumes normal consideration.
    public sealed class ClothingSuggestedPurchase:Interaction<Sim,GameObject>
    {
        internal StockData Stock=null;internal ClothingParcel Parcel;
        [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,GameObject,ClothingSuggestedPurchase>
        {protected override string GetInteractionName(Sim actor,GameObject target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Considerar ropa sugerida");}protected override bool Test(Sim actor,GameObject target,bool autonomous,ref GreyedOutTooltipCallback tip){return ClothingActions.TestShop(actor,target,Registry.StockFor(target),autonomous,ref tip);}}
        protected override bool Run(){if(Parcel!=null&&!Parcel.HasBeenDestroyed){ClothingActions.Release(Parcel);Parcel.Destroy();Parcel=null;}return Stock!=null&&Stock.Available&&Actor.InteractionQueue.AddNext(new ClothingBrowse.Definition(Stock).CreateInstance(Stock.Display,Actor,GetPriority(),false,true));}
    }
}
