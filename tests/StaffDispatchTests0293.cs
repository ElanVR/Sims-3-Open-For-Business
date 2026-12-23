using System;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
class StaffDispatchTests0293 {
 static int Checks;
 static void Check(bool ok,string why){Checks++;if(!ok)throw new Exception(why);}
 static BusinessSession New(bool open,bool register){SimDescription.All.Clear();Registry.Stock.Clear();Registry.OwnerSim=null;Market.RegisterObject=register?new BusinessRegister():null;return new BusinessSession{Business=new BusinessData{Open=open,StaffOnDuty=true},Lot=new Lot()};}
 static Sim Add(BusinessSession s,ulong id,StaffJob job){Sim sim=new Sim{LotCurrent=s.Lot};SimDescription d=new SimDescription{SimDescriptionId=id,CreatedSim=sim};sim.SimDescription=d;SimDescription.All[id]=d;s.Business.Employees.Add(new StaffData{SimId=id,Job=job});return sim;}
 static StockData Stock(bool clothes){StockData t=new StockData{SoldOut=!clothes,Clothing=clothes,NeedRestock=clothes,Display=new object(),Sign=clothes?null:new object()};Registry.Stock.Add(t);return t;}
 static void Main(){
  foreach(bool clothes in new[]{false,true})foreach(bool register in new[]{false,true}){
   BusinessSession s=New(true,register);Sim cashier=Add(s,1,StaffJob.Cashier);StockData stock=Stock(clothes);s.Dispatch(1);
   Check(s.Business.Employees[0].Job==StaffJob.Cashier,"dispatch must preserve assigned cashier role");
   Check(cashier.InteractionQueue.InteractionList.Count==(register?1:0),"cashier only receives register duty, including absent register");
   if(register)Check(cashier.InteractionQueue.InteractionList[0] is WorkRegister,"only cash register duty queued for cashier");
   s.RequestRestock(stock);Check(cashier.InteractionQueue.InteractionList.Count==(register?1:0),"external restock request never selects cashier");
   Sim restocker=Add(s,2,StaffJob.Restock);s.RequestRestock(stock);
   Check(restocker.InteractionQueue.InteractionList.Count==1,"request selects explicitly assigned restocker");
   Check(clothes?restocker.InteractionQueue.InteractionList[0] is ClothingRestock:restocker.InteractionQueue.InteractionList[0] is RestockItem,"correct clothing or merchandise action");
   s.RequestRestock(stock);Check(restocker.InteractionQueue.InteractionList.Count==1,"active restocker does not receive duplicate action");
   Check(cashier.InteractionQueue.InteractionList.Count==(register?1:0),"busy restocker cannot cause fallback to cashier");
  }
  foreach(int pending in new[]{0,2}){
   BusinessSession s=New(false,true);s.PendingCheckouts=pending;Sim cashier=Add(s,3,StaffJob.Cashier);Stock(false);s.Dispatch(1);
   Check(cashier.InteractionQueue.InteractionList.Count==(pending>0?1:0),"closed business preserves cashier only to finish unpaid queue");
   if(pending>0)Check(cashier.InteractionQueue.InteractionList[0] is WorkRegister,"closed checkout never queues restock");
  }
  foreach(string state in new[]{"break","home","quit","unassigned","sleeping","offlot","work","selected","role","urgent","queued"}){
   BusinessSession s=New(true,true);Sim cashier=Add(s,4,StaffJob.Cashier);StaffData e=s.Business.Employees[0];Stock(false);
   if(state=="break"){e.OnBreak=true;e.BreakUntil=999;}if(state=="home")e.SentHome=true;if(state=="quit")e.Quit=true;if(state=="unassigned")e.Unassigned=true;if(state=="sleeping")cashier.IsSleeping=true;if(state=="offlot")cashier.LotCurrent=new Lot();if(state=="work")cashier.Occupation=new Occupation{IsAtWork=true};if(state=="selected")cashier.IsSelectable=true;if(state=="role")cashier.SimDescription.AssignedRole=new object();if(state=="urgent")cashier.Urgent=true;if(state=="queued")cashier.InteractionQueue.Add(new SalesAction());
   s.Dispatch(1);s.RequestRestock(Registry.Stock[0]);
   foreach(var action in cashier.InteractionQueue.InteractionList)Check(!(action is RestockItem)&&!(action is ClothingRestock),"no cashier restock in state "+state);
   Check(e.Job==StaffJob.Cashier,"work state does not rewrite cashier role: "+state);
  }
  Console.WriteLine(Checks+" staff dispatch checks passed; exact Worker/TickWorkers/RequestRestock with simulated native queue and needs.");
 }
}
