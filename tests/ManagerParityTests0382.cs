using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.ElanvrBusiness;

// 0.38.2 TS2 manager parity (EP3/EP9 Employee Management Controller, getJobSeverity,
// Check In). Real BusinessManagers/BusinessModel without GAME; explicit doubles for
// the Assign Job social (ManagerOrders) and the lemonade stand (ManagerLemonade).
class ManagerParityTests0382
{
    static int checks;
    static BusinessData b;
    static BusinessSession session;
    static Lot lot;
    static void Check(bool value,string name){if(!value)throw new Exception(name);checks++;}
    static bool Logged(string text){return Bootstrap.Logs.Exists(delegate(string s){return s.Contains(text);});}
    static void Reset()
    {
        Registry.Data.Businesses.Clear();Registry.Lots.Clear();Registry.Owners.Clear();Registry.Stock.Clear();Registry.Talent.Clear();Registry.Merchandise.Clear();SimDescription.All.Clear();Market.Sessions.Clear();RestaurantFlow.Reserved.Clear();SalonService.Reserved.Clear();Bootstrap.Logs.Clear();Bootstrap.Ready=true;Bootstrap.Now=100;Market.PropertyValid=true;Sims3.SimIFace.GameUtils.World=1;
        ManagerOrders.Reset();ManagerLemonade.Reset();
        lot=new Lot();b=new BusinessData{World=1,LotId=(ulong)(100+checks),OwnerHouseholdId=1,Open=true,StaffOnDuty=true,ManagementSchema=1,LastManagerScan=-1};Registry.Data.Businesses.Add(b);Registry.Lots[b]=lot;Registry.Owners[b]=new Household{LotHome=new Lot()};session=Market.Session(b,true);
        Registry.Stock[b]=new List<StockData>();
    }
    static StaffData Add(ulong id,StaffJob job,bool manager)
    {
        var h=new Household();var d=new SimDescription{SimDescriptionId=id,Household=h};var sim=new Sim{SimDescription=d,LotCurrent=lot};d.CreatedSim=sim;SimDescription.All[id]=d;lot.Sims.Add(sim);h.SimDescriptions.Add(d);var e=new StaffData{SimId=id,Job=job,Manager=manager,ManagerSchema=1,HourlyWage=75};b.Employees.Add(e);return e;
    }
    static Sim S(StaffData e){return SimDescription.Find(e.SimId).CreatedSim;}
    static void Dirty(int count){for(int n=0;n<count;n++)lot.Objects.Add(new GameObject{LotCurrent=lot,Cleanable=new CleanableComponent{NeedsToBeCleaned=true}});}
    static void SoldOut(int empty,int total){for(int n=0;n<total;n++)Registry.Stock[b].Add(new StockData{SoldOut=n<empty});}
    static void Customer(){session.Customers.Add(new VisitData{Sim=new Sim{LotCurrent=lot},Stock=new StockData()});}

    // TS2: each AI manager gives at most ONE order per pass, for the most urgent unfilled duty.
    static void OneOrderPerPass()
    {
        Reset();var m=Add(10,StaffJob.Sales,true);var h1=Add(11,StaffJob.Sales,false);var h2=Add(12,StaffJob.Sales,false);Dirty(12);SoldOut(1,4);
        BusinessManagers.Tick(session,100);
        Check(ManagerOrders.Queued.Count==1,"one manager, one order per pass");var o=ManagerOrders.Queued[0];
        Check(o.Job==StaffJob.Clean&&o.Manager==S(m)&&(o.Worker==S(h1)||o.Worker==S(h2)),"most urgent duty (Tidy 495) goes to a free non-manager");
        Check(h1.Job==StaffJob.Sales&&h2.Job==StaffJob.Sales&&session.Releases==0,"duty does not change before the Assign Job scene");
        Check(Logged("MANAGER_ORDER;")&&Logged("task=Clean"),"order traced");
        StaffData cleaner=o.Worker==S(h1)?h1:h2,other=cleaner==h1?h2:h1;ManagerOrders.Complete(o,b);Check(cleaner.Job==StaffJob.Clean,"completed scene applies the duty");
        BusinessManagers.Tick(session,115);Check(ManagerOrders.Queued.Count==0,"no second order before the 30-minute pass");
        BusinessManagers.Tick(session,130);Check(ManagerOrders.Queued.Count==1&&ManagerOrders.Queued[0].Job==StaffJob.Restock&&ManagerOrders.Queued[0].Worker==S(other),"next pass: next unfilled duty (Restock 405)");
        Check(Logged("MANAGER_COVERED")&&Logged("task=Clean; worker="+cleaner.SimId),"the new cleaner covers Tidy on the next pass");
    }
    static void ManagersShareTheList()
    {
        Reset();var m1=Add(10,StaffJob.Sales,true);var m2=Add(11,StaffJob.Sales,true);var h1=Add(12,StaffJob.Sales,false);var h2=Add(13,StaffJob.Sales,false);Dirty(12);SoldOut(1,4);
        BusinessManagers.Tick(session,100);
        Check(ManagerOrders.Queued.Count==2,"two managers, two orders");
        var a=ManagerOrders.Queued[0];var c=ManagerOrders.Queued[1];
        Check(a.Manager==S(m1)&&a.Job==StaffJob.Clean&&c.Manager==S(m2)&&c.Job==StaffJob.Restock,"second manager takes the next duty of the shared list");
        Check(a.Worker!=c.Worker&&a.Worker!=S(m1)&&a.Worker!=S(m2)&&c.Worker!=S(m1)&&c.Worker!=S(m2),"distinct workers; another manager is never ordered");
        Check(h1.Job==StaffJob.Sales&&h2.Job==StaffJob.Sales,"no duty changes before the scenes");
    }
    static void FallbackWhenSceneNeverRuns()
    {
        Reset();var m=Add(10,StaffJob.Sales,true);var h=Add(11,StaffJob.Sales,false);Dirty(12);
        BusinessManagers.Tick(session,100);Check(ManagerOrders.Queued.Count==1,"order queued");
        BusinessManagers.Tick(session,119);Check(h.Job==StaffJob.Sales&&ManagerOrders.Queued.Count==1,"waiting order is respected before the fallback");
        ManagerOrders.Queued[0].Running=true;BusinessManagers.Tick(session,121);Check(h.Job==StaffJob.Sales&&ManagerOrders.Cancelled==0,"a scene already playing is never cut");
        ManagerOrders.Queued[0].Running=false;BusinessManagers.Tick(session,122);
        Check(h.Job==StaffJob.Clean&&ManagerOrders.Cancelled==1&&session.Released.Contains(h.SimId),"a stalled order gives way to the plain duty change");Check(Logged("MANAGER_ORDER_FALLBACK")&&Logged("timedOut=True"),"fallback traced");
        Reset();m=Add(10,StaffJob.Sales,true);h=Add(11,StaffJob.Sales,false);Dirty(12);BusinessManagers.Tick(session,100);ManagerOrders.Queued.Clear();
        BusinessManagers.Tick(session,105);Check(h.Job==StaffJob.Clean,"a social that ended without applying is completed directly");
        Reset();m=Add(10,StaffJob.Sales,true);h=Add(11,StaffJob.Sales,false);Dirty(12);BusinessManagers.Tick(session,100);h.Job=StaffJob.Restock;ManagerOrders.Queued.Clear();
        BusinessManagers.Tick(session,105);Check(h.Job==StaffJob.Restock,"a newer order of the owner is not overwritten");
        Reset();m=Add(10,StaffJob.Sales,true);h=Add(11,StaffJob.Sales,false);Dirty(12);ManagerOrders.Refuse=true;BusinessManagers.Tick(session,100);
        Check(h.Job==StaffJob.Clean&&ManagerOrders.Queued.Count==0,"an order that cannot be queued is applied directly");
    }
    static void ManagerDoesItHimself()
    {
        Reset();var m=Add(10,StaffJob.Sales,true);Dirty(12);BusinessManagers.Tick(session,100);
        Check(m.Job==StaffJob.Clean&&m.Manager&&ManagerOrders.Queued.Count==0,"TS2: the initiator takes the job directly, no social");
    }
    // The ordinary cashier no longer keeps the till against a more urgent duty (TS2).
    static void CashierFollowsTs2()
    {
        Reset();var m=Add(10,StaffJob.Sales,true);S(m).CurrentInteraction=new object();var cashier=Add(11,StaffJob.Cashier,false);SoldOut(1,4);
        BusinessManagers.Tick(session,100);Check(ManagerOrders.Queued.Count==1&&ManagerOrders.Queued[0].Worker==S(cashier)&&ManagerOrders.Queued[0].Job==StaffJob.Restock,"idle cashier can be sent to an urgent refill");
        Reset();m=Add(10,StaffJob.Sales,true);S(m).CurrentInteraction=new object();cashier=Add(11,StaffJob.Cashier,false);lot.Objects.Add(new BusinessRegister());session.PendingCheckouts=4;SoldOut(1,4);
        BusinessManagers.Tick(session,100);Check(ManagerOrders.Queued.Count==0&&cashier.Job==StaffJob.Cashier,"a cashier covering an urgent queue (500) keeps the till");
        Reset();m=Add(10,StaffJob.Sales,true);S(m).CurrentInteraction=new object();cashier=Add(11,StaffJob.Cashier,false);S(cashier).CurrentInteraction=new WorkRegister();lot.Objects.Add(new BusinessRegister());Customer();SoldOut(1,4);
        BusinessManagers.Tick(session,100);Check(ManagerOrders.Queued.Count==1&&ManagerOrders.Queued[0].Worker==S(cashier),"posted cashier with a lower-priority till (browsing 1) moves to refill 405");
    }
    static void CrafterFinishesPiece()
    {
        Reset();var m=Add(10,StaffJob.Sales,true);S(m).CurrentInteraction=new object();var crafter=Add(11,StaffJob.Craft,false);S(crafter).CurrentInteraction=new WorkbenchInteraction();lot.Objects.Add(new GameObject{Station=true,LotCurrent=lot});SoldOut(1,4);
        BusinessManagers.Tick(session,100);
        Check(crafter.Job==StaffJob.Restock&&!session.Released.Contains(crafter.SimId)&&S(crafter).CurrentInteraction is WorkbenchInteraction,"busy crafter gets the urgent duty after the piece in hand, without cancelling it");
        Check(ManagerOrders.Queued.Count==0&&Logged("afterCurrentSocial=True"),"handoff recorded, no scene interrupts the bench");
        Reset();m=Add(10,StaffJob.Sales,true);S(m).CurrentInteraction=new object();crafter=Add(11,StaffJob.Craft,false);S(crafter).CurrentInteraction=new object();SoldOut(1,4);
        BusinessManagers.Tick(session,100);Check(crafter.Job==StaffJob.Craft,"a foreign interaction is never retasked");
    }
    static void LemonadeStand()
    {
        Check(ManagerRules.LemonadeSeverity(0,-100)==0&&ManagerRules.LemonadeSeverity(1,50)==3&&ManagerRules.LemonadeSeverity(1,51)==2&&ManagerRules.LemonadeSeverity(1,75)==2&&ManagerRules.LemonadeSeverity(2,76)==1,"Sell Lemonade severity: stand, hunger <=50 / <=75");
        Check(ManagerRules.LemonadePriority(1)==280&&ManagerRules.LemonadePriority(2)==350&&ManagerRules.LemonadePriority(3)==440&&ManagerRules.LemonadePriority(0)==0,"BCON0162 Sell Lemonade priorities");
        Reset();var m=Add(10,StaffJob.Sales,true);S(m).CurrentInteraction=new object();var h=Add(11,StaffJob.Sales,false);ManagerLemonade.Stands=1;ManagerLemonade.Hunger=40;
        BusinessManagers.Tick(session,100);Check(ManagerOrders.Queued.Count==1&&ManagerOrders.Queued[0].Lemonade&&ManagerOrders.Queued[0].Worker==S(h),"hungry lot: the manager orders a worker to the stand");
        ManagerOrders.Complete(ManagerOrders.Queued[0],b);Check(ManagerLemonade.Operating(S(h))&&h.Job==StaffJob.Sales,"worker runs the stand and keeps its duty for afterwards");
        Customer();BusinessManagers.Tick(session,130);Check(Logged("task=Lemonade; worker=11"),"stand operator covers Sell Lemonade");
        Check(ManagerOrders.Queued.Count==0||ManagerOrders.Queued[0].Worker!=S(h),"stand operator is not counted as the idle seller");
        Reset();m=Add(10,StaffJob.Sales,true);S(m).CurrentInteraction=new object();h=Add(11,StaffJob.Sales,false);ManagerLemonade.Stands=1;ManagerLemonade.Hunger=40;BusinessManagers.Tick(session,100);ManagerOrders.Queued.Clear();
        BusinessManagers.Tick(session,105);Check(ManagerLemonade.Operating(S(h))&&Logged("task=Lemonade; sent=True"),"stalled lemonade order still sends the worker");
        Reset();m=Add(10,StaffJob.Sales,true);ManagerLemonade.Stands=1;ManagerLemonade.Hunger=40;BusinessManagers.Tick(session,100);Check(ManagerLemonade.Operating(S(m))&&ManagerOrders.Queued.Count==0,"alone, the manager runs the stand himself");
    }
    static void CraftSeverityRules()
    {
        Check(ManagerRules.CraftSeverity(0,0)==3&&ManagerRules.CraftSeverity(2,9)==3,"inventory <=2 is S3");
        Check(ManagerRules.CraftSeverity(5,6)==2&&ManagerRules.CraftSeverity(3,4)==2,"inventory below sold-out displays is S2");
        Check(ManagerRules.CraftSeverity(5,3)==1&&ManagerRules.CraftSeverity(10,0)==1,"inventory <=10 is S1");
        Check(ManagerRules.CraftSeverity(11,0)==0&&ManagerRules.CraftSeverity(40,12)==0,"plenty of stock: no craft need");
        Check(ManagerRules.Priority(StaffJob.Craft,2)==430&&ManagerRules.Priority(StaffJob.Craft,3)==330&&ManagerRules.Priority(StaffJob.Craft,1)==1,"original craft priorities 1/430/330");
    }
    static void CallOnlyFromAway()
    {
        Reset();Add(10,StaffJob.Sales,true);var home=Registry.Owners[b];var od=new SimDescription{SimDescriptionId=1,Household=home};var owner=new Sim{SimDescription=od,LotCurrent=lot};od.CreatedSim=owner;home.SimDescriptions.Add(od);SimDescription.All[1]=od;
        Check(!BusinessManagers.CallAvailable(b),"no call while someone of the household is on the lot");
        owner.LotCurrent=new Lot();Check(BusinessManagers.CallAvailable(b),"call offered when the business is left to the manager");
        b.LastManagerCheck=Bootstrap.Now;Check(!BusinessManagers.CallAvailable(b),"still once per day");
    }
    static void Main(){try{OneOrderPerPass();ManagersShareTheList();FallbackWhenSceneNeverRuns();ManagerDoesItHimself();CashierFollowsTs2();CrafterFinishesPiece();LemonadeStand();CraftSeverityRules();CallOnlyFromAway();Console.WriteLine(checks+" manager parity checks PASS (TS2 controller/getJobSeverity/Check In; native scene, routing and stand simulated)");}catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}}
}
