using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.HobbiesSkills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    public static class MixedBusiness
    {
        public static bool HasRetail(BusinessData business)
        {if(business!=null)foreach(StockData stock in Registry.StockAt(business))if(!stock.Removed)return true;return false;}
        public static bool HasDining(BusinessData business)
        {return business!=null&&RestaurantFlow.Podium(business)!=null;}
        public static bool HasStyling(BusinessData business)
        {if(SalonService.HasChairs(business))return true;Lot lot=business==null?null:Registry.Lot(business);if(lot!=null)foreach(StylingStation station in lot.GetObjects<StylingStation>())if(!station.HasBeenDestroyed&&station.InWorld)return true;return false;}
        public static string Description(BusinessData business)
        {
            if(business==null)return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sin negocio");MixedBusinessRules.Migrate(business);
            string result="";
            if(HasRetail(business))result=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Tienda");
            if(HasDining(business))result+=global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0}Restaurante",(result.Length==0?"":" · "));
            if(HasStyling(business))result+=global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0}Estilismo",(result.Length==0?"":" · "));
            if(business.AdmissionEnabled)result+=global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0}Entrada por tiempo",(result.Length==0?"":" · "));
            return result.Length==0?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Negocio en preparación"):result;
        }
        public static int UnpaidItems(VisitData visit)
        {
            if(visit==null)return 0;
            if(visit.BasketItems!=null&&visit.BasketItems.Count>0){int count=0;foreach(BasketItem item in visit.BasketItems)if(!item.Paid&&!item.Returned)count++;return count;}
            return visit.Completed?0:visit.BasketCount;
        }
        public static bool CanStartService(VisitData visit)
        {return visit==null||MixedBusinessRules.CanStartService(visit.DiningParty!=null,visit.Pending,visit.Phase==VisitPhase.WaitingForCheckout,visit.Completed,UnpaidItems(visit));}
        // TS2 2014/2015: an NPC's pet sale is a fake shopping token in the normal bag, so
        // an unpaid basket does not stop them browsing another pet display (0.36.23).
        public static bool CanBrowsePets(VisitData visit)
        {return visit==null||MixedBusinessRules.CanStartService(visit.DiningParty!=null,visit.Pending,visit.Phase==VisitPhase.WaitingForCheckout,visit.Completed,0);}
        // 0.40.5: while a mixed-business visit runs one service the others stay visible but greyed,
        // with the reason. Null when nothing of the visit blocks (closed shop, completed visit and
        // other refusals keep their usual result). allowBasket: an unpaid basket does not block.
        public static string BusyReason(VisitData visit,bool allowBasket)
        {
            if(visit==null)return null;
            if(visit.DiningParty!=null)return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Termina tu visita al restaurante para poder hacer esto.");
            if(visit.Pending&&visit.Activity==CustomerActivity.Styling)return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Termina tu servicio de estilismo para poder hacer esto.");
            if(visit.Phase==VisitPhase.WaitingForCheckout||!allowBasket&&UnpaidItems(visit)>0)return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Paga primero tu compra en la caja para poder hacer esto.");
            if(!allowBasket&&visit.Pending)return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Termina primero la compra o el servicio pendiente.");
            return null;
        }
        public static bool Busy(Sim actor,BusinessData business,bool allowBasket,ref GreyedOutTooltipCallback tip)
        {string reason=actor==null||business==null?null:BusyReason(Market.Visit(actor,business),allowBasket);if(reason==null)return false;tip=delegate{return reason;};return true;}
        public static bool CanShop(Sim sim,BusinessData business)
        {VisitData visit=Market.Visit(sim,business);return visit==null||visit.DiningParty==null&&!(visit.Activity==CustomerActivity.Styling&&visit.Pending)&&!visit.Completed&&visit.Phase!=VisitPhase.WaitingForCheckout;}
        public static string DiagnosticDescription(BusinessData business)
        {return business==null?"none":"mixed; servicesSchema="+business.MixedServicesVersion+"; admission="+business.AdmissionEnabled;}
        public static bool FinishDining(BusinessSession session,VisitData visit,bool player)
        {
            if(!session.Business.Open||visit.Sim==null)return false;
            if(player){if(!visit.AdmissionAccepted||!session.Business.AdmissionEnabled)return false;visit.Activity=CustomerActivity.None;visit.Phase=VisitPhase.Browsing;return true;}
            return !visit.Sim.IsSelectable&&(TicketAdmission.Remains(visit)||!CustomerBehaviour.WantsToLeave(visit))&&FinishService(visit,CustomerActivity.Dining,Offers(session));
        }
        // 0.40.10: a customer who gets no table leaves the queue, not the business (TS2 100B only locks the request).
        public static bool KeepBrowsing(BusinessSession session,VisitData visit)
        {
            if(!session.Business.Open||visit.Sim==null||visit.Sim.IsSelectable||!TicketAdmission.Remains(visit)&&CustomerBehaviour.WantsToLeave(visit))return false;
            CustomerIndicators.Hide(visit);CustomerReview.EndActivity(visit);
            visit.Activity=CustomerActivity.None;visit.Stock=null;visit.Phase=VisitPhase.Browsing;visit.NextAction=Bootstrap.Now+5;
            CustomerBrain brain=CustomerBehaviour.Brain(visit);brain.NewProduct(0,0);brain.NeedsHelp=false;
            return true;
        }
        public static void RecoverVisit(VisitData visit)
        {
            if(visit==null||visit.MixedServicesVersion>0)return;
            MixedBusinessRules.Migrate(visit.Business);
            visit.AdmissionAccepted=visit.Business.AdmissionEnabled&&(!visit.Business.TicketAdmissionEnabled||visit.AdmissionTicket!=0)&&(visit.Sim!=null&&!visit.Sim.IsSelectable||visit.Business.Kind==BusinessKind.Venue);
            visit.Activity=visit.DiningParty!=null?CustomerActivity.Dining:visit.Business.Kind==BusinessKind.Salon&&visit.BasketCount==0?CustomerActivity.Styling:visit.BasketCount>0?CustomerActivity.Shopping:CustomerActivity.None;
            visit.MixedServicesVersion=1;
        }
        public static CustomerActivity Offers(BusinessSession session)
        {
            CustomerActivity offered=CustomerActivity.None;BusinessData business=session.Business;
            if(Market.Register(business)!=null)foreach(StockData stock in Registry.StockAt(business))if(!stock.Removed&&stock.Available){offered|=CustomerActivity.Shopping;break;}
            string missing;if(HasDining(business)&&RestaurantFlow.Setup(business,out missing))offered|=CustomerActivity.Dining;
            if(HasStyling(business))offered|=CustomerActivity.Styling;
            if(business.AdmissionEnabled)offered|=CustomerActivity.Admission;
            return offered;
        }
        public static void Think(BusinessSession session,VisitData visit,double now,CustomerActivity offered)
        {
            // Merchandise in escrow always completes the proven checkout flow.
            if(UnpaidItems(visit)>0){visit.Activity=CustomerActivity.Shopping;CustomerBehaviour.Think(session,visit,now);return;}
            if(TicketAdmission.Remains(visit)&&CustomerBehaviour.Brain(visit).Shopping>=100){visit.Activity=CustomerActivity.Admission;visit.NextAction=now+5;return;}
            CustomerActivity open=now<visit.Business.Customer(visit.SimId).DiningLockUntil?offered&~CustomerActivity.Dining:offered;
            visit.Activity=MixedBusinessRules.Choose(visit.Activity,visit.CompletedActivities,open,visit.Sim.Motives.GetValue(CommodityKind.Hunger)<0,RandomUtil.GetInt(0,100));
            if(visit.Activity==CustomerActivity.Dining){Services.RequestDining(visit);visit.NextAction=now+15;return;}
            if(visit.Activity==CustomerActivity.Styling){
                if(SalonService.HasChairs(session.Business)){SalonService.Request(visit);visit.NextAction=now+10;return;}
                Sim stylist=session.Worker(StaffJob.Stylist,true);StylingStation station=Crafting.Station(session.Business);
                if(stylist!=null&&!RestaurantFlow.ReservedWorker(stylist.SimDescription.SimDescriptionId)&&station!=null)Crafting.RequestMakeover(visit,station,stylist);
                visit.NextAction=now+10;return;
            }
            if(visit.Activity==CustomerActivity.Shopping){CustomerBehaviour.Think(session,visit,now);return;}
            // A canceled salon attempt has no receipt to finish. Release an
            // autonomous salon-only visit once its animation queue has returned.
            bool exhaustedSalon=!visit.Sim.IsSelectable&&visit.Activity==CustomerActivity.None&&(visit.CompletedActivities&CustomerActivity.Styling)!=0&&(offered&~CustomerActivity.Admission)==CustomerActivity.Styling;
            if(!TicketAdmission.Remains(visit)&&(exhaustedSalon||CustomerBehaviour.WantsToLeave(visit)||now-visit.Started>=180)){session.Remove(visit,true);return;}
            visit.NextAction=now+5;
        }
        public static bool FinishService(VisitData visit,CustomerActivity activity,CustomerActivity offered)
        {
            if(visit==null||UnpaidItems(visit)>0||visit.Pending)return false;
            visit.CompletedActivities|=activity;
            if((offered&~visit.CompletedActivities&~CustomerActivity.Admission)==0&&!TicketAdmission.Remains(visit))return false;
            CustomerIndicators.Hide(visit);CustomerReview.EndActivity(visit);
            visit.Activity=CustomerActivity.None;visit.PaidService=false;visit.Stock=null;
            visit.Phase=VisitPhase.Browsing;visit.NextAction=Bootstrap.Now+2;
            CustomerBrain brain=CustomerBehaviour.Brain(visit);brain.NewProduct(0,0);brain.NeedsHelp=false;
            return true;
        }
    }
}
