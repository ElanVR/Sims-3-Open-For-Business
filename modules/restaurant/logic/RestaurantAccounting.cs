using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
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
  // Both original comp routines resolve the host associated with this podium,
  // not the proprietor. A restaurant owner qualifies only while assigned host.
  private static bool HostForPodium(RestaurantParty party,BusinessSession session,ulong id)
  {
   if(!RestaurantFlow.AssignedTo(party.Business,id,StaffJob.Host))return false;
   foreach(StaffData staff in party.Business.Employees)if(staff.SimId==id&&staff.Job==StaffJob.Host)return true;
   foreach(RestaurantOwnerDuty duty in session.DiningDuties)if(duty.SimId==id&&duty.Active&&duty.Job==StaffJob.Host&&duty.Station==party.Podium)return true;
   return false;
  }
  public static Sim Host(RestaurantParty party)
  {
   if(party==null||party.Business==null||party.Podium==null||party.Podium.HasBeenDestroyed)return null;
   BusinessSession session=Market.Session(party.Business,false);if(session==null||session.Lot!=party.Podium.LotCurrent)return null;
   SimDescription description=SimDescription.Find(party.HostId);Sim host=description==null?null:description.CreatedSim;
   if(host!=null&&!host.HasBeenDestroyed&&host.LotCurrent==session.Lot&&HostForPodium(party,session,party.HostId))return host;
   foreach(StaffData staff in party.Business.Employees)if(staff.Job==StaffJob.Host&&RestaurantFlow.AssignedTo(party.Business,staff.SimId,StaffJob.Host)){
    description=SimDescription.Find(staff.SimId);host=description==null?null:description.CreatedSim;if(host!=null&&!host.HasBeenDestroyed&&host.LotCurrent==session.Lot)return host;
   }
   foreach(RestaurantOwnerDuty duty in session.DiningDuties)if(duty.Active&&duty.Job==StaffJob.Host&&duty.Station==party.Podium){
    description=SimDescription.Find(duty.SimId);host=description==null?null:description.CreatedSim;if(host!=null&&!host.HasBeenDestroyed&&host.LotCurrent==session.Lot)return host;
   }
   return null;
  }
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
  // A successful settlement closes Dining (original BillAmount=-1). Flow
  // cancels any unserved course; only the effective served/carried bill is paid.
  public static bool Manual(RestaurantParty party,Sim payer)
  {
   if(!RestaurantFlow.IsLive(party)||party.Receipt.Completed||party.Receipt.InFlight||payer==null||payer.Household==null||RestaurantFlow.Member(party,payer.SimDescription.SimDescriptionId)==null)return false;
   int raw=party.Bill;
   foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&!d.Receipt.Completed&&d.Served&&!d.Complimentary&&d.Price>0)ReviewBill(party,d);
   party.GlobalCompPercent=RestaurantRules.CompPercent(Relationship(payer,Host(party)),RandomUtil.GetInt(0,99),true);
   int amount=RestaurantRules.AdjustedBill(raw,party.GlobalCompPercent,party.ExtraPenalty);
   if(amount==0){party.Receipt.Completed=true;foreach(RestaurantDiner d in party.Diners)d.Receipt.Completed=true;return true;}
   Household owner=Registry.Household(party.Business);if(owner==null)return false;
   int buyerBefore=payer.FamilyFunds,ownerBefore=owner.FamilyFunds;
   if(Transaction.Execute(party.Receipt,new MealTransfer(party,payer.Household,owner,amount))){party.CashPaid+=amount;foreach(RestaurantDiner d in party.Diners){d.CashPaid+=RestaurantCourses.Due(d);d.Receipt.Completed=true;}Record(party,payer,amount,true);RestaurantDiagnostics.Event(party,"GROUP FUNDS: buyer "+buyerBefore+" -> "+payer.FamilyFunds+"; owner "+ownerBefore+" -> "+owner.FamilyFunds,null);return true;}
   if(payer.FamilyFunds<amount){Debt(party,payer.SimDescription.SimDescriptionId,payer.Household,amount);party.DeferredAmount+=amount;party.Receipt.Completed=true;foreach(RestaurantDiner d in party.Diners){d.DeferredAmount+=RestaurantCourses.Due(d);d.Receipt.Completed=true;}RestaurantDiagnostics.Event(party,"DEFERRED GROUP BILL "+amount,null);return true;}
   return false;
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
   if(p.PlayerParty||d.TipHandled||!d.Served||d.WaterRequested||p.DashStarted>=0||d.Sim==null)return;d.TipHandled=true;
   SimDescription desc=SimDescription.Find(p.WaiterId);Sim server=desc==null?null:desc.CreatedSim;
   if(server==null||server.Household==null||d.Sim.Household==null||server.Household==d.Sim.Household)return;
   // TS3 has no TS2 Comfort motive. Its current mood is the explicit target-
   // engine equivalent for the original comfortable-diner tipping test.
   int comfort=d.Sim.MoodManager==null?0:d.Sim.MoodManager.MoodValue;
   if(!RestaurantRules.ShouldTip(p.Business.Customer(d.SimId).Loyalty,comfort,RandomUtil.GetInt(0,39)))return;
   int amount=RandomUtil.GetInt(10,49);if(d.Sim.FamilyFunds<amount)return;
   if(RestaurantService.Handles(p)){d.TipAmount=amount;d.TipServerId=p.WaiterId;d.NextTip=0;RestaurantDiagnostics.Event(p,"TIP_RESERVED "+amount,d);return;}
   Receipt receipt=new Receipt();if(Transaction.Execute(receipt,new MealTransfer(p,d.Sim.Household,server.Household,amount,true))){d.TipAmount=amount;p.Business.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Propina para {0} (ingreso del empleado)",server.FullName),0);RestaurantDiagnostics.Event(p,"TIP "+amount,d);}
  }
  public static void CouponTips(RestaurantParty p){foreach(RestaurantDiner d in p.Diners)if(!d.Removed)Tip(p,d);}
  public static bool CanManualTip(RestaurantParty p,RestaurantDiner d,Sim server)
  {
   if(!RestaurantFlow.IsLive(p)||d==null||d.Removed||d.Sim==null||RestaurantFlow.Member(p,d.SimId)!=d||server==null||server.HasBeenDestroyed||d.Sim==server||d.Sim.Household==null||server.Household==null||d.Sim.Household==server.Household||d.Sim.LotCurrent!=server.LotCurrent||server.LotCurrent!=Registry.Lot(p.Business)||p.DashStarted>=0)return false;
   if(!RestaurantFlow.AssignedTo(p.Business,server.SimDescription.SimDescriptionId,StaffJob.Waiter)||RestaurantPeers.HasPending(p))return false;
   return d.Sim.FamilyFunds>=1&&!(d.TipHandled&&d.TipAmount>0&&!d.TipAnimationDone)&&!(d.TipReceipt!=null&&d.TipReceipt.InFlight);
  }
  private static bool ManualTipAmount(int amount){return amount==1||amount==5||amount==10||amount==25||amount==100;}
  public static bool CanManualTip(RestaurantParty p,RestaurantDiner d,Sim server,int amount)
  {return ManualTipAmount(amount)&&CanManualTip(p,d,server)&&d.Sim.FamilyFunds>=amount;}
  // Person 212F offers 1/5/10/25/100; 2130 passes that exact amount into
  // NPC-Tip. The random 10..49 fallback belongs to automatic tipping only.
  public static bool ManualTip(RestaurantParty p,RestaurantDiner d,Sim server)
  {return ManualTip(p,d,server,10);}
  public static bool ManualTip(RestaurantParty p,RestaurantDiner d,Sim server,int amount)
  {
   if(!CanManualTip(p,d,server,amount))return false;
   Receipt previousReceipt=d.TipReceipt;int previousAmount=d.TipAmount,previousAttempts=d.TipAttempts;ulong previousServer=d.TipServerId;bool previousHandled=d.TipHandled,previousDone=d.TipAnimationDone,previousEffects=d.TipEffectsApplied;double previousNext=d.NextTip;
   d.TipReceipt=new Receipt();d.TipHandled=true;d.TipAmount=amount;d.TipServerId=server.SimDescription.SimDescriptionId;d.TipAnimationDone=false;d.TipEffectsApplied=false;d.TipAttempts=0;d.NextTip=0;
   if(RestaurantPeers.Tip(p,d,server))return true;
   d.TipReceipt=previousReceipt;d.TipAmount=previousAmount;d.TipServerId=previousServer;d.TipHandled=previousHandled;d.TipAnimationDone=previousDone;d.TipEffectsApplied=previousEffects;d.TipAttempts=previousAttempts;d.NextTip=previousNext;return false;
  }
  // The approved TS3 adaptation applies the two directional TS2 STR changes
  // once to the shared relationship, while each participant keeps exact Social.
  private static void TipEffects(RestaurantDiner d,Sim server,bool success)
  {
   if(d.TipEffectsApplied)return;d.TipEffectsApplied=true;
   int gain=success?(d.TipAmount<10?2:d.TipAmount<100?3:5):-5;
   if(d.Sim.Motives!=null)d.Sim.Motives.SetValue(CommodityKind.Social,Math.Max(-100,Math.Min(100,d.Sim.Motives.GetValue(CommodityKind.Social)+gain)));
   if(server.Motives!=null)server.Motives.SetValue(CommodityKind.Social,Math.Max(-100,Math.Min(100,server.Motives.GetValue(CommodityKind.Social)+gain)));
   Relationship relation=Sims3.Gameplay.Socializing.Relationship.Get(d.Sim,server,true);if(relation!=null)relation.LTR.UpdateLiking(success?gain:-3);
  }
  public static bool CompleteTip(RestaurantParty p,RestaurantDiner d,Sim server)
  {
   if(d==null)return false;if(d.TipReceipt==null)d.TipReceipt=new Receipt();
   if(!RestaurantFlow.IsLive(p)||!d.TipHandled||d.TipAmount<=0||d.Sim==null||server==null||server.SimDescription.SimDescriptionId!=(d.TipServerId!=0?d.TipServerId:p.WaiterId)||server.Household==null||d.Sim.Household==server.Household)return false;
   if(d.TipReceipt.Completed){d.TipAnimationDone=true;TipEffects(d,server,true);return true;}
   if(d.TipAnimationDone&&d.TipEffectsApplied)return false;
   if(!Transaction.Execute(d.TipReceipt,new MealTransfer(p,d.Sim.Household,server.Household,d.TipAmount,true))){if(!d.TipReceipt.InFlight&&d.Sim.FamilyFunds<d.TipAmount){d.TipAnimationDone=true;TipEffects(d,server,false);}return false;}
   d.TipAnimationDone=true;TipEffects(d,server,true);p.Business.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Propina para {0} (ingreso del empleado)",server.FullName),0);RestaurantDiagnostics.Event(p,"TIP_COMMITTED "+d.TipAmount,d);return true;
  }
 }
}
