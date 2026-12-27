using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public static class CustomerAttention
 {
  public static SalesTechnique Technique(BusinessSocial.Mode mode){return mode==BusinessSocial.Mode.Help?SalesTechnique.Help:mode==BusinessSocial.Mode.HardSell?SalesTechnique.HardSell:mode==BusinessSocial.Mode.Dazzle?SalesTechnique.Dazzle:mode==BusinessSocial.Mode.Discount?SalesTechnique.Discount:mode==BusinessSocial.Mode.Manipulate?SalesTechnique.Manipulate:mode==BusinessSocial.Mode.Show?SalesTechnique.Show:SalesTechnique.Basic;}
  public static bool Decide(Sim seller,Sim customer,VisitData visit,BusinessSocial.Mode mode)
  {
   SalesTechnique technique=Technique(mode);TalentData talent=Registry.Talents(seller.SimDescription.SimDescriptionId);Relationship relation=Relationship.Get(seller,customer,true);double liking=relation==null?0:relation.LTR.Liking;
   if(relation!=null&&relation.STC!=null&&relation.STC.InNegativeContext)liking=Math.Min(liking,-30);
   if(technique==SalesTechnique.Manipulate)return customer.IsSelectable?Sims3.UI.TwoButtonDialog.Show(OFBLocalization.Text(RestaurantCustomers.Considering(visit)!=null?"¿Aceptar la propuesta de comer aquí?":"¿Aceptar la propuesta de compra?"),OFBLocalization.Text("Aceptar"),OFBLocalization.Text("Rechazar")):CustomerSalesRules.Accept(technique,0,customer.MoodManager.MoodValue,visit.Business.Customer(visit.SimId).Loyalty,0,false);
   return CustomerSalesRules.Accept(technique,talent.Badge(BadgeKind.Sales),customer.MoodManager.MoodValue,liking,Personality(technique==SalesTechnique.Dazzle?customer:seller,technique==SalesTechnique.Basic),customer.TraitManager.HasElement(TraitNames.Frugal));
  }
  // 0.40.10 (user, TS2 difference 9): a customer without the money says so instead of answering the sale.
  public static bool CannotPay(VisitData visit,StockData stock)
  {return visit!=null&&!visit.Completed&&stock!=null&&stock.Available&&!visit.Business.PublicClothing&&RestaurantCustomers.Considering(visit)==null&&!CustomerBehaviour.Afford(visit,stock);}
  public static void ApplyCantAfford(Sim seller,Sim customer,VisitData visit,StockData stock,bool accepted)
  {
   Relationship relation=Relationship.Get(seller,customer,true);if(relation!=null&&relation.LTR!=null)relation.LTR.UpdateLiking(CustomerCantAffordRules.Relationship(accepted));
   CustomerReview.Change(visit,CustomerCantAffordRules.Loyalty(accepted));
   CustomerBrain brain=CustomerBehaviour.Brain(visit);brain.NeedsHelp=false;brain.HelpStarted=0;
   // The product is out of reach: the customer looks for another one, so the seller does not insist on it.
   if(visit.Stock!=stock){CustomerProductSelection.Describe(stock);brain.ProductKey=stock.CatalogKey;}
   CustomerBehaviour.Decision(visit,stock,false);visit.Stock=null;
   Bootstrap.Trace("CUSTOMER_CANT_AFFORD; seller="+seller.SimDescription.SimDescriptionId+"; customer="+visit.SimId+"; price="+CustomerBehaviour.OfferedPrice(visit,stock)+"; budget="+CustomerBehaviour.Budget(visit)+"; accepted="+accepted);
   if(seller.IsSelectable||customer.IsSelectable)Bootstrap.Notify(seller,OFBLocalization.Text("{0} no tiene dinero suficiente para este producto.",customer.FullName),false);
  }
  public static void Relate(Sim seller,Sim customer,Relationship relation,SalesTechnique technique,bool accepted)
  {
   if(relation!=null)relation.LTR.UpdateLiking(CustomerSalesRules.Relationship(technique,accepted));
   int social=CustomerSalesRules.Social(technique,accepted);
   if(social!=0)foreach(Sim sim in new Sim[]{seller,customer})if(sim!=null&&sim.Motives!=null)sim.Motives.SetValue(Sims3.Gameplay.Autonomy.CommodityKind.Social,Math.Max(-100,Math.Min(100,sim.Motives.GetValue(Sims3.Gameplay.Autonomy.CommodityKind.Social)+social)));
  }
  public static int Personality(Sim sim,bool nice)
  {
   // TS3 traits replace TS2's Nice/Outgoing personality points at the adapter boundary.
   if(sim.TraitManager.HasElement(nice?TraitNames.Friendly:TraitNames.Schmoozer))return 800;
   if(sim.TraitManager.HasElement(nice?TraitNames.MeanSpirited:TraitNames.Loner))return 200;
   return 500;
  }
        public static bool Apply(Sim seller,Sim customer,VisitData visit,BusinessSocial.Mode mode)
        {return Apply(seller,customer,visit,mode,null);}
        public static bool Apply(Sim seller,Sim customer,VisitData visit,BusinessSocial.Mode mode,StockData suggested)
        {return Apply(seller,customer,visit,mode,suggested,null);}
        public static bool Apply(Sim seller,Sim customer,VisitData visit,BusinessSocial.Mode mode,StockData suggested,InteractionInstance owner){return Apply(seller,customer,visit,mode,suggested,owner,null);}
  public static bool Apply(Sim seller,Sim customer,VisitData visit,BusinessSocial.Mode mode,StockData suggested,InteractionInstance owner,bool? decision)
        {
   if(RestaurantCustomers.Considering(visit)!=null)return RestaurantCustomers.ApplySales(seller,customer,visit,mode,decision);
   if(owner!=null&&!RetailConsideration.OwnsSales(visit,owner))return false;
   StockData stock=(mode==BusinessSocial.Mode.Show||mode==BusinessSocial.Mode.Help)&&suggested!=null?suggested:visit.Stock;if(stock==null||!stock.Available)return false;
   CustomerBrain brain=CustomerBehaviour.Brain(visit);
   TalentData talent=Registry.Talents(seller.SimDescription.SimDescriptionId);SalesTechnique technique=Technique(mode);
   Relationship relation=Relationship.Get(seller,customer,true);
   double shortTerm=relation==null?0:relation.LTR.Liking;
   if(relation!=null&&relation.STC!=null&&relation.STC.InNegativeContext)shortTerm=Math.Min(shortTerm,-30);
   bool accepted=decision.HasValue?decision.Value:CustomerSalesRules.Accept(technique,talent.Badge(BadgeKind.Sales),customer.MoodManager.MoodValue,shortTerm,Personality(technique==SalesTechnique.Dazzle?customer:seller,technique==SalesTechnique.Basic),customer.TraitManager.HasElement(TraitNames.Frugal));
   int generation=Bootstrap.Generation;
   if(!decision.HasValue&&technique==SalesTechnique.Manipulate)accepted=customer.IsSelectable?Sims3.UI.TwoButtonDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("¿Aceptar la propuesta de compra?"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Aceptar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Rechazar")):CustomerSalesRules.Accept(technique,0,customer.MoodManager.MoodValue,visit.Business.Customer(visit.SimId).Loyalty,0,false);
   if(!Bootstrap.Ready||generation!=Bootstrap.Generation||visit.Completed||!visit.Business.Open||(!(technique==SalesTechnique.Show||technique==SalesTechnique.Help)&&visit.Stock!=stock)||!stock.Available)return false;
   if((technique==SalesTechnique.Show||technique==SalesTechnique.Help)&&accepted){if(!CustomerOffer.SelectForCustomer(visit,stock,true))return false;}
   ulong product=(stock.Template??stock.Display).GetResourceKey().InstanceId;
   int occurrence=brain.RecordSale(seller.SimDescription.SimDescriptionId,product,(int)technique);
   int points=CustomerSalesRules.BuyBar(technique,accepted);if(talent.Perks[(int)PerkTrack.Perception]>=4)points+=points*30/100;
   RetailConsideration.Adjust(visit,stock,owner,CustomerRules.SocialInterest(points,CustomerBehaviour.OfferedPrice(visit,stock),occurrence));
   CustomerReview.Change(visit,CustomerSalesRules.Loyalty(technique,accepted));
   Relate(seller,customer,relation,technique,accepted);
   if(accepted&&technique==SalesTechnique.Discount){brain.BargainPrice=CustomerSalesRules.DiscountedPrice(CustomerBehaviour.OfferedPrice(visit,stock),stock.Value);brain.InterestPrice=brain.BargainPrice;}
   if(accepted&&technique==SalesTechnique.Dazzle)brain.ForceGoodDeal=4;
   if(technique==SalesTechnique.Dazzle)seller.Motives.SetValue(Sims3.Gameplay.Autonomy.CommodityKind.Energy,Math.Max(-100,seller.Motives.GetValue(Sims3.Gameplay.Autonomy.CommodityKind.Energy)-15));
   // TS3 has six corresponding motives; TS2's separate Comfort motive is absent.
   if(technique==SalesTechnique.Manipulate)foreach(Sims3.Gameplay.Autonomy.CommodityKind kind in new Sims3.Gameplay.Autonomy.CommodityKind[]{Sims3.Gameplay.Autonomy.CommodityKind.Hunger,Sims3.Gameplay.Autonomy.CommodityKind.Energy,Sims3.Gameplay.Autonomy.CommodityKind.Bladder,Sims3.Gameplay.Autonomy.CommodityKind.Fun,Sims3.Gameplay.Autonomy.CommodityKind.Social,Sims3.Gameplay.Autonomy.CommodityKind.Hygiene})seller.Motives.SetValue(kind,Math.Max(-100,seller.Motives.GetValue(kind)-35));
   if(technique==SalesTechnique.Help){brain.NeedsHelp=false;brain.HelpStarted=0;visit.NextAction=Bootstrap.Now;}
   TalentBadges.Sale(seller,(int)technique,accepted);
   CustomerIndicators.Refresh(visit);Bootstrap.Trace("RETAIL_SALES; actor="+seller.SimDescription.SimDescriptionId+"; customer="+visit.SimId+"; technique="+technique+"; accepted="+accepted+"; points="+points+"; interest="+brain.Interest);
   return accepted;
  }
 }
}
