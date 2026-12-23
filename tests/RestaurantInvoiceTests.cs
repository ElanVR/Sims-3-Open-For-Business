using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
namespace Sims3.Gameplay.Abstracts {public class GameObject{public bool HasBeenDestroyed;}}
namespace Sims3.Gameplay.CAS {
 public class Household {
  public static Dictionary<ulong,Household> All=new Dictionary<ulong,Household>();
  public ulong HouseholdId;public int FamilyFunds,UnpaidBills;public Lot LotHome;
  public bool ThrowBefore,ThrowAfter;public Action OnFunds;
  public static Household Find(ulong id){Household h;return All.TryGetValue(id,out h)?h:null;}
  public void ModifyFamilyFunds(int amount){if(ThrowBefore)throw new Exception("pre-commit");FamilyFunds=(int)Math.Min(99999999L,(long)FamilyFunds+amount);if(OnFunds!=null)OnFunds();if(ThrowAfter)throw new Exception("post-commit");}
 }
}
namespace Sims3.Gameplay.Core {
 public class Lot{public Mailbox Box;}
 public class Bill:GameObject{public uint Amount;public Household OriginatingHousehold;}
 public class Mailbox:GameObject {
  public List<Bill> InvisibleMail=new List<Bill>();public bool Refuse;public int Adds;
  public static Mailbox GetMailboxOnLot(Lot lot){return lot==null?null:lot.Box;}
  public bool AddMail(GameObject obj,bool visible){Adds++;if(visible)throw new Exception("native invoice uses invisible path");if(Refuse||InvisibleMail.Contains((Bill)obj))return false;InvisibleMail.Add((Bill)obj);return true;}
 }
}
namespace Sims3.Gameplay {
 public static class GlobalFunctions{public static int Created;public static bool Fail;public static GameObject CreateObjectOutOfWorld(string name){if(name!="Bill")throw new Exception("wrong native resource");Created++;return Fail?null:new Bill();}}
}
namespace Elanvr.OpenForBusiness {
 public class Bootstrap{public static double Now;public static void Error(string name,Exception ex){}}
 public class BusinessData {public ulong OwnerHouseholdId;public long Revenue;public List<RestaurantDebt> RestaurantDebts=new List<RestaurantDebt>();public int Records;public void Record(double time,string text,int amount){Records++;}}
 public class RestaurantDebt {public long PartyId;public ulong DebtorHouseholdId,OwnerHouseholdId,SimId;public int Amount;public bool Paid,OwnerCredited,FoldedIntoBills;public GameObject BillObject;public Receipt Receipt=new Receipt();}
}
class RestaurantInvoiceTests
{
 static int assertions;
 static void Check(bool condition,string message){assertions++;if(!condition)throw new Exception(message);}
 static RestaurantDebt Debt(BusinessData b){return new RestaurantDebt{OwnerHouseholdId=b.OwnerHouseholdId,DebtorHouseholdId=2,Amount=100};}
 static void Main(){
  Household owner=new Household{HouseholdId=1,FamilyFunds=1000};
  Mailbox mailbox=new Mailbox();Household debtor=new Household{HouseholdId=2,FamilyFunds=0,LotHome=new Lot{Box=mailbox},UnpaidBills=55};
  Household.All[1]=owner;Household.All[2]=debtor;BusinessData business=new BusinessData{OwnerHouseholdId=1};RestaurantDebt debt=Debt(business);
  Check(RestaurantInvoices.Materialize(debt,business),"invoice publishes and owner credited");
  Check(debt.FoldedIntoBills&&debt.OwnerCredited&&debt.Receipt.Completed&&!debt.Paid,"published is not paid");
  Bill original=(Bill)debt.BillObject;Check(original.Amount==100&&original.OriginatingHousehold==debtor&&mailbox.InvisibleMail.Count==1,"native Bill amount/owner/invisible mail");
  Check(owner.FamilyFunds==1100&&debtor.FamilyFunds==0&&debtor.UnpaidBills==55&&business.Revenue==100,"debt materialization does not debit twice or add weekly unpaid balance");
  original.HasBeenDestroyed=true;for(int i=0;i<10;i++)Check(RestaurantInvoices.Materialize(debt,business),"repeated invocation remains completed");
  Check(owner.FamilyFunds==1100&&mailbox.InvisibleMail.Count==1&&!debt.Paid,"destroyed native bill never recreates or falsely marks paid");
  RestaurantDebt refused=Debt(business);mailbox.Refuse=true;Check(!RestaurantInvoices.Materialize(refused,business)&&!refused.FoldedIntoBills&&!refused.OwnerCredited&&owner.FamilyFunds==1100,"failed mailbox publication does not credit");
  GameObject retryBill=refused.BillObject;mailbox.Refuse=false;Check(RestaurantInvoices.Materialize(refused,business)&&refused.BillObject==retryBill,"retry reuses unpublished native object");
  RestaurantDebt delayed=Debt(business);Household.All.Remove(1);Check(!RestaurantInvoices.Materialize(delayed,business)&&delayed.FoldedIntoBills&&!delayed.OwnerCredited,"missing proprietor retains invoice and pending single credit");
  int adds=mailbox.Adds;Household.All[1]=owner;Check(RestaurantInvoices.Materialize(delayed,business)&&mailbox.Adds==adds&&owner.FamilyFunds==1300,"restored proprietor credits once without new bill");
  RestaurantDebt noHome=Debt(business);Lot home=debtor.LotHome;debtor.LotHome=null;Check(!RestaurantInvoices.Materialize(noHome,business)&&noHome.BillObject==null,"homeless debtor keeps durable unfurled debt");debtor.LotHome=home;
  RestaurantDebt reentrant=Debt(business);owner.OnFunds=delegate{Check(!RestaurantInvoices.Materialize(reentrant,business),"funds observer cannot reenter invoice");};Check(RestaurantInvoices.Materialize(reentrant,business)&&owner.FamilyFunds==1400,"one credit with synchronous observer");owner.OnFunds=null;
  RestaurantDebt before=Debt(business);owner.ThrowBefore=true;bool failed=false;try{RestaurantInvoices.Materialize(before,business);}catch{failed=true;}
  Check(failed&&before.FoldedIntoBills&&!before.OwnerCredited&&!before.Receipt.InFlight,"pre-credit exception leaves retryable single published bill");owner.ThrowBefore=false;Check(RestaurantInvoices.Materialize(before,business)&&owner.FamilyFunds==1500,"pre-credit exception retry works");
  RestaurantDebt after=Debt(business);owner.ThrowAfter=true;Check(RestaurantInvoices.Materialize(after,business)&&owner.FamilyFunds==1600&&after.OwnerCredited,"post-credit observer exception cannot duplicate proprietor revenue");owner.ThrowAfter=false;
  RestaurantDebt same=Debt(business);same.DebtorHouseholdId=1;Check(!RestaurantInvoices.Materialize(same,business),"same family never invoices itself");
  RestaurantDebt wrong=Debt(business);wrong.OwnerHouseholdId=77;Check(!RestaurantInvoices.Materialize(wrong,business),"invalid owner identity refuses publication");
  Check(business.Revenue==600&&business.Records==6,"ledger credits correspond to six distinct native invoices");
  business.RestaurantDebts.Add(debt);business.RestaurantDebts.Add(after);business.RestaurantDebts.Add(noHome);RestaurantInvoices.Tick(business);Check(owner.FamilyFunds==1700&&noHome.FoldedIntoBills,"tick retries pending debt only");
  Console.WriteLine("RestaurantInvoiceTests: "+assertions+" assertions passed");
 }
}
