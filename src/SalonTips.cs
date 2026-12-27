using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
namespace Elanvr.OpenForBusiness
{
 // Optional tip follows completed paid service. Its independent receipt and
 // atomic money transfer cannot mark the service unpaid or alter its revenue.
 public static class SalonTips
 {
  public static void Complete(VisitData visit,Sim stylist,int price)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||visit==null||stylist==null||stylist.HasBeenDestroyed||price<=0||!visit.PaidService||visit.Receipt==null||!visit.Receipt.Completed)return;
   if(visit.SalonTipForService==visit.Receipt&&visit.SalonTipReceipt!=null)return;
   visit.SalonTipForService=visit.Receipt;visit.SalonTipReceipt=new Receipt();
   Sim customer=visit.Sim;if(customer==null||customer.HasBeenDestroyed||customer.IsSelectable||visit.Business==null)return;
   if(!SalonRules.TipEligible(visit.Business.Customer(visit.SimId).Loyalty,RandomUtil.GetInt(0,99)))return;
   Household buyer=customer.Household,recipient=stylist.Household;
   if(buyer==null||recipient==null||buyer==recipient)return;
   int amount=SalonRules.TipAmount(RandomUtil.GetInt(0,39));if(buyer.FamilyFunds<amount)return;
   if(!Transaction.Execute(visit.SalonTipReceipt,new Transfer(visit,stylist,buyer,recipient,amount)))return;
   // 0.40.10 (user, TS2 difference 39): the chair never changes the relationship; a tip of 10 to 99 adds 3, 7F46B637:1005.
   try{Relationship relation=Relationship.Get(customer,stylist,true);if(relation!=null)relation.LTR.UpdateLiking(SalonRules.TipLiking);}catch(Exception ex){Bootstrap.Error("Salon relationship",ex);}
  }
  private sealed class Transfer:ITrade
  {
   private readonly VisitData Visit;private readonly Sim Stylist;private readonly Household Buyer,Recipient;private readonly int Amount,Generation=Bootstrap.Generation;private readonly Receipt Service;
   public Transfer(VisitData visit,Sim stylist,Household buyer,Household recipient,int amount){Visit=visit;Stylist=stylist;Buyer=buyer;Recipient=recipient;Amount=amount;Service=visit.Receipt;}
   public int Price{get{return Amount;}}
   public bool Validate(){return Bootstrap.Ready&&Generation==Bootstrap.Generation&&!ModRemoval.InProgress&&Visit.Receipt==Service&&Service.Completed&&Visit.PaidService&&Visit.Sim!=null&&!Visit.Sim.HasBeenDestroyed&&Visit.Sim.Household==Buyer&&!Stylist.HasBeenDestroyed&&Stylist.Household==Recipient&&Buyer!=Recipient&&Buyer.FamilyFunds>=Amount;}
   public bool MoveItem(){return true;}public void UndoItemMove(){}
   public void ChangeBuyerFunds(int amount){Buyer.ModifyFamilyFunds(amount);}
   public void ChangeSellerFunds(int amount){Recipient.ModifyFamilyFunds(amount);}
  }
 }
}
