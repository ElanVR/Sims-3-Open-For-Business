using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;

class ManagerRestockTests0293
{
    static int checks;
    static BusinessData b;
    static BusinessSession session;
    static Lot lot;
    static void Check(bool value,string name){if(!value)throw new Exception(name);checks++;}
    static void Reset()
    {
        Registry.Data.Businesses.Clear();Registry.Lots.Clear();Registry.Owners.Clear();Registry.Stock.Clear();Registry.Talent.Clear();SimDescription.All.Clear();Market.Sessions.Clear();RestaurantFlow.Reserved.Clear();SalonService.Reserved.Clear();Bootstrap.Logs.Clear();Bootstrap.Ready=true;Bootstrap.Now=100;Market.PropertyValid=true;Sims3.SimIFace.GameUtils.World=1;
        lot=new Lot();b=new BusinessData{World=1,LotId=100,OwnerHouseholdId=1,Open=true,StaffOnDuty=true,ManagementSchema=1,LastManagerScan=-1};Registry.Data.Businesses.Add(b);Registry.Lots[b]=lot;Registry.Owners[b]=new Household{LotHome=new Lot()};session=Market.Session(b,true);
        var stock=new List<StockData>();for(int n=0;n<4;n++)stock.Add(new StockData{SoldOut=n==0});Registry.Stock[b]=stock;
    }
    static StaffData Add(ulong id,StaffJob job,bool manager)
    {
        var h=new Household();var d=new SimDescription{SimDescriptionId=id,Household=h};var sim=new Sim{SimDescription=d,LotCurrent=lot};d.CreatedSim=sim;SimDescription.All[id]=d;lot.Sims.Add(sim);h.SimDescriptions.Add(d);var e=new StaffData{SimId=id,Job=job,Manager=manager,ManagerSchema=1,HourlyWage=75};b.Employees.Add(e);return e;
    }
    static Sim S(StaffData e){return SimDescription.Find(e.SimId).CreatedSim;}
    static void Customer(bool help)
    {
        var sim=new Sim{LotCurrent=lot};session.Customers.Add(new VisitData{Sim=sim,Stock=new StockData(),Brain=new CustomerBrain{NeedsHelp=help}});
    }
    static void CashierRetainsDuty()
    {
        Reset();var manager=Add(10,StaffJob.Sales,true);var cashier=Add(11,StaffJob.Cashier,false);S(cashier).CurrentInteraction=new WorkRegister();lot.Objects.Add(new BusinessRegister());BusinessManagers.Tick(session,100);
        Check(cashier.Job==StaffJob.Cashier,"cashier waiting at till cannot become restocker");Check(!session.Released.Contains(cashier.SimId),"cashier till reservation not released between sales");Check(manager.Job==StaffJob.Restock&&manager.Manager,"manager takes missing restock without withdrawing cashier");
        Reset();manager=Add(10,StaffJob.Sales,true);cashier=Add(11,StaffJob.Cashier,false);BusinessManagers.Tick(session,100);Check(cashier.Job==StaffJob.Cashier,"idle cashier before till entry retains assigned role");Check(manager.Job==StaffJob.Restock,"idle cashier does not win over manager by nonmanager preference");
        Reset();manager=Add(10,StaffJob.Cashier,true);BusinessManagers.Tick(session,100);Check(manager.Job==StaffJob.Restock,"coordinating manager can leave temporary cashier task for urgent refill");
        Reset();manager=Add(10,StaffJob.Sales,true);cashier=Add(11,StaffJob.Cashier,false);cashier.Unassigned=true;BusinessManagers.Tick(session,100);Check(cashier.Job==StaffJob.Restock&&!cashier.Unassigned,"explicit unassignment permits a new duty");
    }
    static void ManagerTemporaryCashier()
    {
        Reset();var manager=Add(10,StaffJob.Sales,true);foreach(var stock in Registry.Stock[b])stock.SoldOut=false;lot.Objects.Add(new BusinessRegister());session.PendingCheckouts=4;BusinessManagers.Tick(session,100);
        Check(manager.Job==StaffJob.Cashier,"manager can cover urgent empty till");
        S(manager).CurrentInteraction=new WorkRegister();var cashier=Add(11,StaffJob.Cashier,false);S(cashier).CurrentInteraction=new WorkRegister();session.PendingCheckouts=0;Registry.Stock[b][0].SoldOut=true;BusinessManagers.Tick(session,130);
        Check(manager.Job==StaffJob.Restock&&manager.Manager,"manager returns from temporary till to urgent refill");Check(cashier.Job==StaffJob.Cashier&&!session.Released.Contains(cashier.SimId),"returning manager does not move ordinary cashier");
    }
    static void SalesCompletesThenRestocks()
    {
        Reset();var manager=Add(10,StaffJob.Sales,true);var social=new BusinessSocial();S(manager).CurrentInteraction=social;S(manager).Queued=true;Customer(false);BusinessManagers.Tick(session,100);
        Check(manager.Job==StaffJob.Restock,"urgent restock schedules after manager sales conversation");Check(manager.Manager&&manager.HourlyWage==75,"next duty preserves rank and wage");Check(session.Releases==0&&S(manager).CurrentInteraction==social&&S(manager).Queued,"sales handoff does not release worker or cancel social queue");Check(Bootstrap.Logs.Exists(delegate(string s){return s.Contains("MANAGER_ASSIGN")&&s.Contains("previous=Sales")&&s.Contains("afterCurrentSocial=True");}),"deferred duty and original duty logged");
        S(manager).CurrentInteraction=null;S(manager).Queued=false;BusinessManagers.Tick(session,130);Check(manager.Job==StaffJob.Restock,"completed social does not overwrite prepared restock duty");Check(BusinessManagers.Severity(session,StaffJob.Restock)==3,"restock demand remains urgent until actual refill");
        Reset();manager=Add(10,StaffJob.Sales,true);S(manager).CurrentInteraction=new object();Customer(false);BusinessManagers.Tick(session,100);Check(manager.Job==StaffJob.Sales&&session.Releases==0,"foreign explicit interaction is never retasked");
        Reset();manager=Add(10,StaffJob.Sales,true);S(manager).CurrentInteraction=new BusinessSocial();session.CashReserved.Add(manager.SimId);Customer(false);BusinessManagers.Tick(session,100);Check(manager.Job==StaffJob.Sales&&session.Releases==0,"reserved trade never receives next duty");
        Reset();manager=Add(10,StaffJob.Sales,true);S(manager).CurrentInteraction=new BusinessSocial();Customer(true);for(int n=0;n<21;n++)Registry.Stock[b].Add(new StockData());BusinessManagers.Tick(session,100);Check(BusinessManagers.Severity(session,StaffJob.Restock)==1&&manager.Job==StaffJob.Sales,"original priority keeps urgent requested sales help ahead of low restock");
    }
    static void FutureNeedsAndCoverage()
    {
        Reset();var manager=Add(10,StaffJob.Sales,true);S(manager).FutureUrgent=true;Customer(false);BusinessManagers.Tick(session,100);Check(manager.Job==StaffJob.Sales&&!manager.OnBreak&&session.Releases==0,"prospective low-restock badge need does not rewrite job into immediate break");Check(Bootstrap.Logs.Exists(delegate(string s){return s.Contains("MANAGER_NEEDS_REST")&&s.Contains("proposed=Restock");}),"prospective need rejection logged");
        Reset();manager=Add(10,StaffJob.Sales,true);S(manager).FutureUrgent=true;var helper=Add(11,StaffJob.Sales,false);Customer(false);BusinessManagers.Tick(session,100);Check(helper.Job==StaffJob.Restock&&manager.Job==StaffJob.Sales,"eligible helper covers refill instead of tired manager");Check(session.Released.Contains(helper.SimId),"free helper uses ordinary release for job change");
        Reset();manager=Add(10,StaffJob.Sales,true);var restocker=Add(11,StaffJob.Restock,false);S(restocker).CurrentInteraction=new object();Customer(false);BusinessManagers.Tick(session,100);Check(manager.Job==StaffJob.Sales&&session.Releases==0,"already staffed refill is not duplicated");
        Reset();manager=Add(10,StaffJob.Sales,true);manager.OnBreak=true;BusinessManagers.Tick(session,100);Check(manager.Job==StaffJob.Sales&&b.LastManagerScan==-1,"manager break still blocks coordination");
        Reset();manager=Add(10,StaffJob.Sales,true);Registry.Owners[b].FamilyFunds=0;BusinessManagers.Tick(session,100);Check(manager.Job==StaffJob.Sales&&session.Releases==0,"no unfunded replenishment assignment");
        Reset();manager=Add(10,StaffJob.Sales,true);b.LastManagerScan=100;S(manager).CurrentInteraction=new BusinessSocial();Customer(false);BusinessManagers.Tick(session,129);Check(manager.Job==StaffJob.Sales,"scan interval remains thirty simulated minutes");BusinessManagers.Tick(session,130);Check(manager.Job==StaffJob.Restock,"next scheduled scan can prepare refill");
        Check(ManagerRules.Priority(StaffJob.Restock,1)==100&&ManagerRules.Priority(StaffJob.Restock,2)==340&&ManagerRules.Priority(StaffJob.Restock,3)==405,"original restock priorities preserved");Check(ManagerRules.Priority(StaffJob.Sales,3)==375,"original sales priority preserved");
    }
    static void Main(){try{CashierRetainsDuty();ManagerTemporaryCashier();SalesCompletesThenRestocks();FutureNeedsAndCoverage();Console.WriteLine(checks+" manager refill/cashier assignment checks PASS; native queue completion and animation require TS3.");}catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}}
}
