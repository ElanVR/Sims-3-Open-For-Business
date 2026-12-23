using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.ElanvrBusiness;
// 0.38.3 Massage Business Mod (simler90) 'Manager Behavior': a manager never orders an employee who
// works as the masseuse. Real BusinessManagers/BusinessModel without GAME; order/stand/table doubles.
class MassageManagerTests0383
{
    static int checks;static BusinessData b;static BusinessSession session;static Lot lot;
    static void Check(bool value,string name){if(!value)throw new Exception(name);checks++;}
    static void Reset()
    {
        Registry.Data.Businesses.Clear();Registry.Lots.Clear();Registry.Owners.Clear();Registry.Stock.Clear();Registry.Talent.Clear();Registry.Merchandise.Clear();SimDescription.All.Clear();Market.Sessions.Clear();RestaurantFlow.Reserved.Clear();SalonService.Reserved.Clear();Bootstrap.Logs.Clear();Bootstrap.Ready=true;Bootstrap.Now=100;Market.PropertyValid=true;Sims3.SimIFace.GameUtils.World=1;
        ManagerOrders.Reset();ManagerLemonade.Reset();ManagerMassage.Masseuses.Clear();
        lot=new Lot();b=new BusinessData{World=1,LotId=(ulong)(200+checks),OwnerHouseholdId=1,Open=true,StaffOnDuty=true,ManagementSchema=1,LastManagerScan=-1};Registry.Data.Businesses.Add(b);Registry.Lots[b]=lot;Registry.Owners[b]=new Household{LotHome=new Lot()};session=Market.Session(b,true);Registry.Stock[b]=new List<StockData>();
    }
    static StaffData Add(ulong id,StaffJob job,bool manager)
    {var h=new Household();var d=new SimDescription{SimDescriptionId=id,Household=h};var sim=new Sim{SimDescription=d,LotCurrent=lot};d.CreatedSim=sim;SimDescription.All[id]=d;lot.Sims.Add(sim);h.SimDescriptions.Add(d);var e=new StaffData{SimId=id,Job=job,Manager=manager,ManagerSchema=1,HourlyWage=75};b.Employees.Add(e);return e;}
    static Sim S(StaffData e){return SimDescription.Find(e.SimId).CreatedSim;}
    static void Dirty(int count){for(int n=0;n<count;n++)lot.Objects.Add(new GameObject{LotCurrent=lot,Cleanable=new CleanableComponent{NeedsToBeCleaned=true}});}
    static void Main()
    {
        try{
            Reset();var m=Add(10,StaffJob.Sales,true);var masseuse=Add(11,StaffJob.Sales,false);var other=Add(12,StaffJob.Sales,false);ManagerMassage.Masseuses.Add(S(masseuse));Dirty(12);
            BusinessManagers.Tick(session,100);
            Check(ManagerOrders.Queued.Count==1&&ManagerOrders.Queued[0].Worker==S(other),"the urgent duty goes to the other employee, not to the masseuse");
            Reset();m=Add(10,StaffJob.Sales,true);masseuse=Add(11,StaffJob.Sales,false);ManagerMassage.Masseuses.Add(S(masseuse));Dirty(12);
            for(double t=100;t<=220;t+=30)BusinessManagers.Tick(session,t);
            Check(!ManagerOrders.Queued.Exists(delegate(FakeOrder o){return o.Worker==S(masseuse);})&&masseuse.Job==StaffJob.Sales,"with only the masseuse free, she is never reassigned");
            Reset();m=Add(10,StaffJob.Sales,true);masseuse=Add(11,StaffJob.Sales,false);Dirty(12);
            BusinessManagers.Tick(session,100);
            Check(ManagerOrders.Queued.Count==1&&ManagerOrders.Queued[0].Worker==S(masseuse),"control: the same employee is ordered once she leaves the table");
            // An order given before the owner made her the masseuse is dropped, never applied by its fallback.
            Reset();m=Add(10,StaffJob.Sales,true);masseuse=Add(11,StaffJob.Sales,false);Dirty(12);BusinessManagers.Tick(session,100);
            Check(ManagerOrders.Queued.Count==1&&ManagerOrders.Queued[0].Worker==S(masseuse),"order queued before the assignment");
            ManagerOrders.Queued.Clear();ManagerMassage.Masseuses.Add(S(masseuse));BusinessManagers.Tick(session,105);BusinessManagers.Tick(session,125);
            Check(masseuse.Job==StaffJob.Sales&&!masseuse.Unassigned,"the pending order is dropped once she works as the masseuse");
            Console.WriteLine(checks+" massage manager checks PASS (Massage Business Mod Manager Behavior; table simulated)");
        }catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}
    }
}
