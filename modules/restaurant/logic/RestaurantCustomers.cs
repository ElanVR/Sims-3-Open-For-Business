using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // The original podium is a service offer: value=100, price=its percentage
 // (7FDFFE55:208B/209D). It is never merchandise or a basket item. Share the
 // existing customer brain, original Lua rules, sales techniques and meter.
 public static class RestaurantCustomers
 {
  public static VisitData Visit(RestaurantParty p,RestaurantDiner d)
  {BusinessSession s=p==null?null:Market.Session(p.Business,false);VisitData v=s==null||d==null?null:s.Find(d.SimId);return v!=null&&v.DiningParty==p?v:null;}
  public static RestaurantDiner Considering(VisitData v)
  {RestaurantParty p=v==null?null:v.DiningParty;if(p==null||p.ReservationReleased||p.Stage!=RestaurantStage.Reception)return null;RestaurantDiner d=RestaurantFlow.Member(p,v.SimId);return d!=null&&d.MenuDecision==1?d:null;}
  public static int OfferPrice(RestaurantParty p,CustomerBrain b)
  {return b.BargainPrice>0?b.BargainPrice:p.MenuPricePercent;}
  public static bool Begin(RestaurantParty p,RestaurantDiner d)
  {
   VisitData v=Visit(p,d);if(v==null)return false;if(d.MenuDecision!=0)return true;
   CustomerBrain b=CustomerBehaviour.Brain(v);b.NewProduct(p.MenuPricePercent,100);d.MenuDecision=1;
   CustomerReview.BeginActivity(v);Interest(p,v,false);
   ShoppingChoice choice=b.Reporter?CustomerRules.ReporterChoice(RandomUtil.GetInt(0,99)):CustomerRules.Choose(RandomUtil.GetInt(0,99));
   if(choice==ShoppingChoice.AskForHelp&&b.Interest<99){b.NeedsHelp=true;b.HelpStarted=Bootstrap.Now;}
   CustomerIndicators.Refresh(v);RestaurantDiagnostics.Event(p,"DINING_CONSIDERATION_BEGIN",d);return true;
  }
  private static void Interest(RestaurantParty p,VisitData v,bool advance)
  {
   CustomerBrain b=CustomerBehaviour.Brain(v);Sim sim=v.Sim;if(sim==null)return;
   int price=OfferPrice(p,b),loyalty=p.Business.Customer(v.SimId).Loyalty;double hunger=sim.Motives.GetValue(CommodityKind.Hunger);
   b.InterestPrice=price;b.InterestValue=100;
   if(b.Interest<0&&b.Interest!=-50)b.Interest=(int)CustomerRules.InitialInterest(price,100,b.Shopping,hunger,loyalty,0,true,p.Business.BestOfTheBest,RandomUtil.GetInt(1,10),RandomUtil.RandomChance(50));
   else if(advance)b.Interest=(int)CustomerRules.AdvanceInterest(b.Interest,price,100,b.BrowseMinutes,b.Shopping,hunger,loyalty,0,true,b.ForceGoodDeal);
  }
  public static bool NeedsHelp(RestaurantParty p,RestaurantDiner d)
  {VisitData v=Visit(p,d);return v!=null&&d.MenuDecision==1&&CustomerBehaviour.Brain(v).NeedsHelp;}
  public static bool Failed(RestaurantParty p,RestaurantDiner d)
  {VisitData v=Visit(p,d);if(v==null)return true;CustomerBrain b=CustomerBehaviour.Brain(v);return CustomerRules.BrowseFailed(b)||b.WantsToLeave||b.Shopping>=100;}
  public static bool Ready(RestaurantParty p,RestaurantDiner d)
  {VisitData v=Visit(p,d);return v!=null&&CustomerBehaviour.Brain(v).Interest>=99;}
  public static void Advance(RestaurantParty p,RestaurantDiner d)
  {
   VisitData v=Visit(p,d);if(v==null||d.MenuDecision!=1)return;CustomerBrain b=CustomerBehaviour.Brain(v);
   b.BrowseCycles++;b.BrowseMinutes++;Interest(p,v,true);if(b.Interest<=0)b.EmptyCycles++;
   CustomerIndicators.Refresh(v);RestaurantDiagnostics.Event(p,"DINING_INTEREST "+b.Interest+"; cycles="+b.BrowseCycles+"; percent="+b.InterestPrice,d);
  }
  public static void FinishDecision(RestaurantParty p,RestaurantDiner d,bool accepted)
  {
   VisitData v=Visit(p,d);if(v==null||d.MenuDecision!=1)return;CustomerBrain b=CustomerBehaviour.Brain(v);
   d.MenuPricePercent=OfferPrice(p,b);d.MenuDecision=accepted?2:3;
   if(!b.DecisionRecorded){b.DecisionRecorded=true;b.Shopping=CustomerRules.ShoppingAfterBrowse(b.Shopping,accepted);
    if(accepted)CustomerReview.Change(v,CustomerRules.LoyaltyForProfit(d.MenuPricePercent,100));else if(b.BrowseCycles>=15)CustomerReview.Change(v,-20);
   }
   b.Interest=-1;b.NeedsHelp=false;CustomerIndicators.Hide(v);CustomerReview.EndActivity(v);
   if(accepted){d.Price=RestaurantRules.PercentPrice(d.BaseWholesale,d.MenuPricePercent);CustomerReview.BeginActivity(v);}
   RestaurantDiagnostics.Event(p,accepted?"DINING_ACCEPTED":"DINING_DECLINED",d);
  }
  public static bool ChooseAndFinish(RestaurantParty p,RestaurantDiner d)
  {
   if(d.MenuDecision==2)return d.FoodGuid!=0||RestaurantMenu.ChooseAutomatic(p,d,0);
   if(d.MenuDecision==3)return false;
   bool accept=Ready(p,d)&&RestaurantMenu.ChooseAutomatic(p,d,0);
   VisitData v=Visit(p,d);if(accept&&v!=null)accept=RestaurantRules.PercentPrice(d.BaseWholesale,OfferPrice(p,CustomerBehaviour.Brain(v)))<=d.Sim.FamilyFunds;
   if(!accept){d.FoodGuid=0;d.RecipeKey=null;d.Price=0;}
   FinishDecision(p,d,accept);return accept;
  }
  static double lastNoTable=-60;
  // The host's news: the customer reacts, and the player is told, at most once an hour for the other customers.
  public static void NoTable(RestaurantParty p,RestaurantDiner d)
  {
   Sim sim=d.Sim;if(sim==null||sim.HasBeenDestroyed)return;
   if(sim.IsSelectable||!p.Business.PublicCommunity&&(Bootstrap.Now<lastNoTable||Bootstrap.Now-lastNoTable>=60)){if(!sim.IsSelectable)lastNoTable=Bootstrap.Now;Bootstrap.Notify(sim,OFBLocalization.Text("No hay mesas disponibles para este grupo."),false);}
   SimDescription desc=SimDescription.Find(p.HostId);Sim host=desc==null?null:desc.CreatedSim;
   if(host!=null)try{sim.PlayReaction(ReactionTypes.WhyMe,host,ReactionSpeed.NowOrLater);}catch(Exception ex){Bootstrap.Error("No table reaction",ex);}
  }
  public static void Reject(BusinessSession s,RestaurantParty p,RestaurantDiner d)
  {if(d==null||d.MenuDecision!=3||d.Removed||SalesPending(d.Sim)||d.Sim!=null&&d.Sim.CurrentInteraction is RestaurantNativeAction)return;VisitData v=Visit(p,d);if(v==null)return;CustomerReview.EndActivity(v);CustomerIndicators.Hide(v);
   // 0.40.10 (user, TS2 difference 45): in an owned business 65 in 100 leave; the others stay and ask again later, 7FDFFE55:2067.
   p.Business.Customer(v.SimId).DiningLockUntil=Bootstrap.Now+RestaurantRules.NoTableLockMinutes;
   if(!p.Business.PublicCommunity&&v.Sim!=null&&!v.Sim.IsSelectable&&RandomUtil.GetInt(0,99)>=RestaurantRules.MenuRejectLeavePercent&&!CustomerBehaviour.WantsToLeave(v)){
    RestaurantFlow.RemoveMember(s,v);RestaurantDiagnostics.Event(p,"MENU_REJECTED_STAYS",d);if(MixedBusiness.KeepBrowsing(s,v))return;
   }
   s.Remove(v,v.Sim!=null&&!v.Sim.IsSelectable);}
  public static bool SalesPending(Sim sim)
  {if(sim==null||sim.InteractionQueue==null)return false;foreach(InteractionInstance i in sim.InteractionQueue.InteractionList)if(i is BusinessSocialReceiver||i is BusinessSocial)return true;return false;}
  public static bool WaitForHelp(BusinessSession s,RestaurantParty p,RestaurantDiner d)
  {
   if(!NeedsHelp(p,d))return false;VisitData v=Visit(p,d);CustomerBrain b=CustomerBehaviour.Brain(v);
   if(Ready(p,d)){b.NeedsHelp=false;return false;}
   if(Bootstrap.Now-b.HelpStarted>45){CustomerReview.Change(v,-50);b.WantsToLeave=true;FinishDecision(p,d,false);Reject(s,p,d);return true;}
   Sim seller=s.Worker(StaffJob.Sales,true);
   // 0.40.4: the diner holds the host at the podium while waiting. With no salesperson the request
   // lapses at once, and the owner alone gets 10 minutes; the diner then keeps reading the menu.
   if(seller==null||s.Worker(StaffJob.Sales,false)==null&&Bootstrap.Now-b.HelpStarted>10){b.NeedsHelp=false;CustomerIndicators.Refresh(v);RestaurantDiagnostics.Event(p,"DINING_HELP_LAPSED owner="+(seller!=null),d);return false;}
   if(!BusinessSession.HasPendingInteraction(seller)&&!SalesPending(d.Sim))BusinessSocial.Push(seller,d.Sim,BusinessSocial.Mode.Help);
   return true;
  }
  public static bool AllowsSales(RestaurantParty p,Sim a,Sim b)
  {
   if(p==null||a==null||b==null)return false;VisitData av=Market.Visit(a),bv=Market.Visit(b);
   Sim seller=av!=null&&av.DiningParty==p&&Considering(av)!=null?b:bv!=null&&bv.DiningParty==p&&Considering(bv)!=null?a:null;
   if(seller==null)return false;StaffData staff=p.Business.Employee(seller.SimDescription.SimDescriptionId);return Registry.Owns(seller,p.Business)||staff!=null&&!staff.OnBreak&&!staff.SentHome&&!staff.Unassigned&&(staff.Job==StaffJob.Sales||staff.Job==StaffJob.Host&&p.HostId==staff.SimId);
  }
  public static void YieldToSales(Sim sim)
  {
   VisitData v=Market.Visit(sim);if(Considering(v)==null)return;
   foreach(InteractionInstance i in new List<InteractionInstance>(sim.InteractionQueue.InteractionList)){
    RestaurantNativeAction action=i as RestaurantNativeAction;RestaurantNativeAction.Definition def=i.InteractionDefinition as RestaurantNativeAction.Definition;
    if(action!=null&&action.Party==v.DiningParty&&def!=null&&def.Task==RestaurantTask.BrowseMenu)sim.InteractionQueue.CancelInteraction(i,false);
   }
  }
  public static void Change(RestaurantParty p,RestaurantDiner d,int delta)
  {VisitData v=Visit(p,d);if(v!=null)CustomerReview.Change(v,delta);else p.Business.Customer(d.SimId).Change(delta);}
  public static void EndActivity(RestaurantParty p,RestaurantDiner d)
  {VisitData v=Visit(p,d);if(v!=null)CustomerReview.EndActivity(v);}
  public static bool ApplySales(Sim seller,Sim customer,VisitData v,BusinessSocial.Mode mode){return ApplySales(seller,customer,v,mode,null);}
  public static bool ApplySales(Sim seller,Sim customer,VisitData v,BusinessSocial.Mode mode,bool? decision)
  {
   RestaurantDiner d=Considering(v);if(d==null)return false;RestaurantParty p=v.DiningParty;CustomerBrain b=CustomerBehaviour.Brain(v);
   int generation=Bootstrap.Generation;
   TalentData talent=Registry.Talents(seller.SimDescription.SimDescriptionId);SalesTechnique technique=CustomerAttention.Technique(mode);Relationship r=Relationship.Get(seller,customer,true);
   double relation=r==null?0:r.LTR.Liking;if(r!=null&&r.STC!=null&&r.STC.InNegativeContext)relation=Math.Min(relation,-30);
   bool accepted=decision.HasValue?decision.Value:CustomerSalesRules.Accept(technique,talent.Badge(BadgeKind.Sales),customer.MoodManager.MoodValue,relation,CustomerAttention.Personality(technique==SalesTechnique.Dazzle?customer:seller,technique==SalesTechnique.Basic),customer.TraitManager.HasElement(TraitNames.Frugal));
   if(!decision.HasValue&&technique==SalesTechnique.Manipulate)accepted=customer.IsSelectable?Sims3.UI.TwoButtonDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("¿Aceptar la propuesta de comer aquí?"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Aceptar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Rechazar")):CustomerSalesRules.Accept(technique,0,customer.MoodManager.MoodValue,p.Business.Customer(v.SimId).Loyalty,0,false);
   if(Considering(v)!=d||!Bootstrap.Ready||generation!=Bootstrap.Generation||!RestaurantFlow.IsLive(p)||!p.Business.Open)return false;
   ulong product=p.Podium.GetResourceKey().InstanceId;int occurrence=b.RecordSale(seller.SimDescription.SimDescriptionId,product,(int)technique);int points=CustomerSalesRules.BuyBar(technique,accepted);
   if(talent.Perks[(int)PerkTrack.Perception]>=4)points+=points*30/100;
   b.Interest=CustomerRules.ClampSocialInterest(b.Interest+CustomerRules.SocialInterest(points,OfferPrice(p,b),occurrence));CustomerReview.Change(v,CustomerSalesRules.Loyalty(technique,accepted));
   CustomerAttention.Relate(seller,customer,r,technique,accepted);
   if(accepted&&technique==SalesTechnique.Discount){b.BargainPrice=CustomerSalesRules.DiscountedPrice(OfferPrice(p,b),100);b.InterestPrice=b.BargainPrice;}
   if(accepted&&technique==SalesTechnique.Dazzle)b.ForceGoodDeal=4;
   if(technique==SalesTechnique.Dazzle)seller.Motives.SetValue(CommodityKind.Energy,Math.Max(-100,seller.Motives.GetValue(CommodityKind.Energy)-15));
   if(technique==SalesTechnique.Manipulate)foreach(CommodityKind k in new CommodityKind[]{CommodityKind.Hunger,CommodityKind.Energy,CommodityKind.Bladder,CommodityKind.Fun,CommodityKind.Social,CommodityKind.Hygiene})seller.Motives.SetValue(k,Math.Max(-100,seller.Motives.GetValue(k)-35));
   if(technique==SalesTechnique.Help){b.NeedsHelp=false;b.HelpStarted=0;v.NextAction=Bootstrap.Now;}
   TalentBadges.Sale(seller,(int)technique,accepted);CustomerIndicators.Refresh(v);return accepted;
  }
 }
}
