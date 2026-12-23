using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
namespace Elanvr.OpenForBusiness
{
    // TS2 global0452 creates a DiningBill token; bill Adjust101C incorporates it
    // and credits its verified owner. TS3 has a native Bill object instead of that token.
    // Publication is durable and never adds the same amount to Household.UnpaidBills.
    public static class RestaurantInvoices
    {
        public static void Tick(BusinessData business)
        {
            if(business==null || business.RestaurantDebts==null)return;
            foreach(RestaurantDebt debt in new List<RestaurantDebt>(business.RestaurantDebts)) {
                if(debt==null || debt.Paid || (debt.FoldedIntoBills && debt.OwnerCredited))continue;
                try { Materialize(debt,business); }
                catch(Exception ex) { Bootstrap.Error("Restaurant invoice",ex); }
            }
        }
        public static bool Materialize(RestaurantDebt debt,BusinessData business)
        {
            if(debt==null || business==null || debt.Amount<=0 || debt.Paid ||
               debt.OwnerHouseholdId!=business.OwnerHouseholdId || debt.DebtorHouseholdId==debt.OwnerHouseholdId)
                return false;
            if(debt.Receipt==null)debt.Receipt=new Receipt();
            if(debt.Receipt.InFlight)return false;
            if(debt.FoldedIntoBills && debt.OwnerCredited)return true;
            debt.Receipt.InFlight=true;
            try {
                Household debtor=Household.Find(debt.DebtorHouseholdId);
                if(!debt.FoldedIntoBills) {
                    if(debtor==null || debtor.LotHome==null)return false;
                    Mailbox mailbox=Mailbox.GetMailboxOnLot(debtor.LotHome);
                    if(mailbox==null || mailbox.HasBeenDestroyed)return false;
                    Bill bill=debt.BillObject as Bill;
                    if(bill==null || bill.HasBeenDestroyed) {
                        bill=GlobalFunctions.CreateObjectOutOfWorld("Bill") as Bill;
                        if(bill==null)return false;
                        debt.BillObject=bill;
                    }
                    bill.Amount=(uint)debt.Amount;
                    bill.OriginatingHousehold=debtor;
                    // Same invisible-mail path as Mailbox.CreateRegularBillForHousehold.
                    // It becomes visible and starts the native due/repo alarm with the mail carrier.
                    if(!mailbox.AddMail(bill,false))return false;
                    debt.FoldedIntoBills=true;
                }
                if(!debt.OwnerCredited) {
                    Household owner=Household.Find(debt.OwnerHouseholdId);
                    if(owner==null)return false;
                    int oldFunds=owner.FamilyFunds;
                    int expected=(int)Math.Min(99999999L,(long)oldFunds+debt.Amount);
                    // FamilyFundsChanged is synchronous and can re-enter this module.
                    // Reserve the credit before invoking it; receipt blocks duplicate publication.
                    debt.OwnerCredited=true;
                    try { owner.ModifyFamilyFunds(debt.Amount); }
                    catch {
                        if(owner.FamilyFunds!=expected) {
                            debt.OwnerCredited=false;
                            throw;
                        }
                        // A funds observer failed after the exact native balance committed.
                        // Retrying would pay the proprietor twice.
                    }
                    business.Revenue+=debt.Amount;
                    business.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Factura de restaurante enviada al hogar"),debt.Amount);
                }
                debt.Receipt.Completed=debt.FoldedIntoBills && debt.OwnerCredited;
                // Completed means the invoice was published/accounted, never 'customer paid'.
                // Bill destruction may also mean repossession or moving, so do not infer Paid.
                return debt.Receipt.Completed;
            }
            finally { debt.Receipt.InFlight=false; }
        }
    }
}
