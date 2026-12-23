using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;

namespace Elanvr.OpenForBusiness
{
 // Restaurant accounts never enter the validated retail register protocol.
 // Automatic exit pays each served diner; a directed bill pays the table.
 public static class RestaurantAccounting
 {
  private sealed class MealTransfer:ITrade
  {
   private readonly RestaurantParty Party;private readonly Household Buyer,Owner;private readonly int Amount;private readonly bool TipPayment;
   public MealTransfer(RestaurantParty party,Household buyer,Household owner,int amount):this(party,buyer,owner,amount,false){}
   public MealTransfer(RestaurantParty party,Household buyer,Household owner,int amount,bool tip){Party=party;Buyer=buyer;Owner=owner;Amount=amount;TipPayment=tip;}
   public int Price{get{return Amount;}}
   public bool Validate(){return RestaurantFlow.IsLive(Party)&&Buyer!=null&&Owner!=null&&Amount>0&&Buyer.FamilyFunds>=Amount&&(TipPayment||Registry.Household(Party.Business)==Owner);}
   public bool MoveItem(){return true;}public void UndoItemMove(){}
   public void ChangeBuyerFunds(int amount){Buyer.ModifyFamilyFunds(amount);}public void ChangeSellerFunds(int amount){Owner.ModifyFamilyFunds(amount);}
  }
  public static int Relationship(Sim a,Sim b){Relationship relation=a==null||b==null?null:Sims3.Gameplay.Socializing.Relationship.Get(a,b,false);return relation==null?0:(int)relation.LTR.Liking;}
  public static void Automatic(RestaurantParty party)
  {
   if(!RestaurantFlow.IsLive(party)||party.Receipt.Completed||party.Receipt.InFlight)return;
   party.Receipt.InFlight=true;
   try{foreach(RestaurantDiner diner in party.Diners)if(!diner.Removed)AutomaticMember(party,diner);bool complete=true;foreach(RestaurantDiner diner in party.Diners)if(!diner.Removed&&!diner.Receipt.Completed)complete=false;if(complete)party.Receipt.Completed=true;}
   finally{party.Receipt.InFlight=false;}
  }
  public static void AutomaticMember(RestaurantParty party,RestaurantDiner diner)
  {
   if(diner==null||diner.Receipt.Completed||!RestaurantFlow.IsLive(party))return;
   int amount=(int)Math.Min(Int32.MaxValue,(long)diner.CarriedBill+(diner.Served&&!diner.Complimentary?diner.Price:0));
   if(amount==0){diner.Receipt.Completed=true;if(diner.Served)Tip(party,diner);return;}
   ReviewBill(party,diner);
   Sim buyer=diner.Sim;SimDescription description=SimDescription.Find(diner.SimId);Household buyerHome=buyer==null?(description==null?null:description.Household):buyer.Household;Household owner=Registry.Household(party.Business);if(buyerHome==null||owner==null)return;
   int buyerBefore=buyerHome.FamilyFunds,ownerBefore=owner.FamilyFunds;
   if(Transaction.Execute(diner.Receipt,new MealTransfer(party,buyerHome,owner,amount))){diner.CashPaid+=amount;party.CashPaid+=amount;Record(party,diner.SimId,description==null?"Comensal "+diner.SimId:description.FullName,amount,false);RestaurantDiagnostics.Event(party,"FUNDS: buyer "+buyerBefore+" -> "+buyerHome.FamilyFunds+"; owner "+ownerBefore+" -> "+owner.FamilyFunds,diner);Tip(party,diner);return;}
   if(buyerHome.FamilyFunds<amount){Debt(party,diner.SimId,buyerHome,amount);diner.DeferredAmount=amount;party.DeferredAmount+=amount;diner.Receipt.Completed=true;RestaurantDiagnostics.Event(party,"DEFERRED BILL "+amount,diner);}
  }
  public static void Manual(RestaurantParty party,Sim payer)
  {
   if(!RestaurantFlow.IsLive(party)||party.Receipt.Completed||party.Receipt.InFlight||payer==null||payer.Household==null||RestaurantFlow.Member(party,payer.SimDescription.SimDescriptionId)==null)return;
   int raw=party.Bill;
   foreach(RestaurantDiner d in party.Diners)if(d.Served&&!d.Complimentary&&d.Price>0)ReviewBill(party,d);
   party.GlobalCompPercent=RestaurantRules.CompPercent(Relationship(payer,Registry.Owner(party.Business)),RandomUtil.GetInt(0,99),true);
   int amount=RestaurantRules.AdjustedBill(raw,party.GlobalCompPercent,party.ExtraPenalty);
   if(amount==0){party.Receipt.Completed=true;foreach(RestaurantDiner d in party.Diners){d.Receipt.Completed=true;if(d.Served)Tip(party,d);}return;}
   Household owner=Registry.Household(party.Business);if(owner==null)return;
   int buyerBefore=payer.FamilyFunds,ownerBefore=owner.FamilyFunds;
   if(Transaction.Execute(party.Receipt,new MealTransfer(party,payer.Household,owner,amount))){party.CashPaid+=amount;foreach(RestaurantDiner d in party.Diners){d.CashPaid+=RestaurantCourses.Due(d);d.Receipt.Completed=true;}Record(party,payer,amount,true);RestaurantDiagnostics.Event(party,"GROUP FUNDS: buyer "+buyerBefore+" -> "+payer.FamilyFunds+"; owner "+owner.FamilyFunds,null);foreach(RestaurantDiner d in party.Diners)if(!d.Removed)Tip(party,d);return;}
   if(payer.FamilyFunds<amount){Debt(party,payer.SimDescription.SimDescriptionId,payer.Household,amount);party.DeferredAmount+=amount;party.Receipt.Completed=true;foreach(RestaurantDiner d in party.Diners){d.DeferredAmount+=RestaurantCourses.Due(d);d.Receipt.Completed=true;}RestaurantDiagnostics.Event(party,"DEFERRED GROUP BILL "+amount,null);}
  }
  private static void Record(RestaurantParty party,Sim buyer,int amount,bool group)
  {Record(party,buyer.SimDescription.SimDescriptionId,buyer.FullName,amount,group);}
  private static void ReviewBill(RestaurantParty p,RestaurantDiner d)
  {if(d.BillReviewRecorded)return;d.BillReviewRecorded=true;CustomerData c=p.Business.Customer(d.SimId);VisitData v=RestaurantCustomers.Visit(p,d);if(v!=null)CustomerReview.BeginActivity(v);RestaurantCustomers.Change(p,d,RestaurantRules.BadValueLoyaltyDelta(d.MenuDecision==2?d.MenuPricePercent:p.MenuPricePercent,c.Loyalty,d.EntryLoyalty));RestaurantCustomers.EndActivity(p,d);}
  private static void Record(RestaurantParty party,ulong simId,string name,int amount,bool group)
  {
   party.Business.Revenue+=amount;party.Business.Sales++;party.Business.Record(Bootstrap.Now,(group?new global::Elanvr.OpenForBusiness.LedgerText("Cuenta de mesa: {0}",name):new global::Elanvr.OpenForBusiness.LedgerText("Cuenta: {0}",name)),amount);
   party.Business.Customer(simId).Purchases++;party.Business.AwardRank(Registry.Talents(party.Business.OwnerSimId));
   RestaurantDiagnostics.Event(party,"PAYMENT "+amount,null);
  }
  private static void Debt(RestaurantParty p,ulong simId,Household buyer,int amount)
  {
   if(p.Business.RestaurantDebts==null)p.Business.RestaurantDebts=new System.Collections.Generic.List<RestaurantDebt>();
   foreach(RestaurantDebt debt in p.Business.RestaurantDebts)if(debt.PartyId==p.Id&&debt.SimId==simId&&!debt.Paid)return;
   p.Business.RestaurantDebts.Add(new RestaurantDebt{PartyId=p.Id,SimId=simId,DebtorHouseholdId=buyer.HouseholdId,OwnerHouseholdId=p.Business.OwnerHouseholdId,Amount=amount});
  }
  private static void Tip(RestaurantParty p,RestaurantDiner d)
  {
   if(d.TipHandled||!d.Served||d.WaterRequested||p.DashStarted>=0||d.Sim==null)return;d.TipHandled=true;
   SimDescription desc=SimDescription.Find(p.WaiterId);Sim server=desc==null?null:desc.CreatedSim;
   if(server==null||server.Household==null||d.Sim.Household==null||server.Household==d.Sim.Household)return;
   // TS3 has no TS2 Comfort motive. Its current mood is the explicit target-
   // engine equivalent for the original comfortable-diner tipping test.
   int comfort=d.Sim.MoodManager==null?0:d.Sim.MoodManager.MoodValue;
   if(!RestaurantRules.ShouldTip(p.Business.Customer(d.SimId).Loyalty,comfort,RandomUtil.GetInt(0,39)))return;
   int amount=RandomUtil.GetInt(10,49);if(d.Sim.FamilyFunds<amount)return;
   if(RestaurantService.Handles(p)){d.TipAmount=amount;d.NextTip=0;RestaurantDiagnostics.Event(p,"TIP_RESERVED "+amount,d);return;}
   Receipt receipt=new Receipt();if(Transaction.Execute(receipt,new MealTransfer(p,d.Sim.Household,server.Household,amount,true))){d.TipAmount=amount;p.Business.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Propina para {0} (ingreso del empleado)",server.FullName),0);RestaurantDiagnostics.Event(p,"TIP "+amount,d);}
  }
  public static bool CompleteTip(RestaurantParty p,RestaurantDiner d,Sim server)
  {
   if(d.TipReceipt==null)d.TipReceipt=new Receipt();if(d.TipReceipt.Completed){d.TipAnimationDone=true;return true;}
   if(!RestaurantFlow.IsLive(p)||!d.TipHandled||d.TipAmount<=0||d.Sim==null||server==null||server.SimDescription.SimDescriptionId!=p.WaiterId||server.Household==null||d.Sim.Household==server.Household)return false;
   if(!Transaction.Execute(d.TipReceipt,new MealTransfer(p,d.Sim.Household,server.Household,d.TipAmount,true)))return false;
   d.TipAnimationDone=true;p.Business.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Propina para {0} (ingreso del empleado)",server.FullName),0);RestaurantDiagnostics.Event(p,"TIP_COMMITTED "+d.TipAmount,d);return true;
  }
 }
}
