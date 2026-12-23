using System;
using System.Collections.Generic;
// 0.36.6 customer menus on restaurant staff, executed on the production
// helpers extracted by tools/verify_restaurant_customer_menus_0366.py.
// Expected rows follow TS2: host 7F57A034:1003, server 7FE2EAAA:1002 and the
// podium 7FDFFE55:201E/205B/203E tests.
namespace Elanvr.OpenForBusiness
{
 public enum StaffJob{Sales,Host,Waiter,Chef,Manager}
 public class SimDescriptionStub{public ulong SimDescriptionId;}
 public class GameObject{}
 public class RestaurantHostStand:GameObject{}
 public class Sim:GameObject{public SimDescriptionStub SimDescription=new SimDescriptionStub();public Sim(ulong id){SimDescription.SimDescriptionId=id;}}
 public class BusinessData{public Dictionary<ulong,StaffJob> Jobs=new Dictionary<ulong,StaffJob>();}
 public class RestaurantParty{public int OriginalDiningState;}
 public static class RestaurantFlow{public static bool AssignedTo(BusinessData b,ulong id,StaffJob job){StaffJob j;return b!=null&&b.Jobs.TryGetValue(id,out j)&&j==job;}}
 public static partial class RestaurantRules{public const int FinalState=5,CancelledState=99;}
 public static class Program
 {
  static int failures,checks;
  static void Check(bool ok,string what){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+what);}}
  public static int Main()
  {
   BusinessData b=new BusinessData();Sim host=new Sim(1),waiter=new Sim(2),cook=new Sim(3),diner=new Sim(4),bystander=new Sim(5);
   b.Jobs[1]=StaffJob.Host;b.Jobs[2]=StaffJob.Waiter;b.Jobs[3]=StaffJob.Chef;
   RestaurantHostStand podium=new RestaurantHostStand();GameObject table=new GameObject();
   // Be Seated / Be Seated at Counter / Use Coupon on Sims: host or server only.
   Check(RestaurantInteractions.CustomerStaff(b,host),"host offers customer menu");
   Check(RestaurantInteractions.CustomerStaff(b,waiter),"server offers customer menu (TS2 1002 Be Seated/Counter)");
   Check(!RestaurantInteractions.CustomerStaff(b,cook),"cook offers no customer menu");
   Check(!RestaurantInteractions.CustomerStaff(b,diner),"other diner offers no customer menu");
   Check(!RestaurantInteractions.CustomerStaff(b,bystander),"bystander offers no customer menu");
   Check(!RestaurantInteractions.CustomerStaff(b,null),"null target rejected");
   foreach(int state in new int[]{0,1,2,3,4,5,99}){
    RestaurantParty p=new RestaurantParty{OriginalDiningState=state};bool final=state==5||state==99;
    Check(RestaurantInteractions.CustomerSettlementTarget(b,podium,p),"podium settles in state "+state+" (201E has no state test)");
    Check(RestaurantInteractions.CustomerSettlementTarget(b,host,p)==final,"host settles only in final states, state "+state);
    Check(RestaurantInteractions.CustomerSettlementTarget(b,waiter,p)==final,"server settles only in final states, state "+state);
    Check(!RestaurantInteractions.CustomerSettlementTarget(b,cook,p),"cook never settles, state "+state);
    Check(!RestaurantInteractions.CustomerSettlementTarget(b,diner,p),"diner never settles, state "+state);
    Check(!RestaurantInteractions.CustomerSettlementTarget(b,bystander,p),"bystander never settles, state "+state);
    Check(!RestaurantInteractions.CustomerSettlementTarget(b,table,p),"table never settles, state "+state);
    Check(RestaurantRules.StaffSettlementMenu(state)==final,"rule matches 5/99, state "+state);
   }
   Check(!RestaurantInteractions.CustomerSettlementTarget(b,host,null),"no party, no staff settlement");
   Console.WriteLine(checks+" customer menu checks, "+failures+" failures");
   return failures==0?0:1;
  }
 }
}
