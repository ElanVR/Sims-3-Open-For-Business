using System;
using System.Collections.Generic;
using System.Reflection;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.UI;
class ManagerUiTests{
 static int checks;static Sim owner,worker;static BusinessData business;static StaffData staff;static Lot home,shop;
 static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
 static EmployeeManagement.Definition Def(EmployeeManagement.Command command){return new EmployeeManagement.Definition(command,StaffJob.Restock);}
 static bool Run(EmployeeManagement.Command command){return new EmployeeManagement{Actor=owner,Target=worker,InteractionDefinition=Def(command)}.Invoke();}
 static void Private(string method,params object[] args){typeof(BusinessUI).GetMethod(method,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,args);}
 static BusinessData Business(int id,bool owned,bool manager,int world){BusinessData b=new BusinessData{Name="Business "+id,LotId=(ulong)id,World=world};Registry.Data.Businesses.Add(b);Registry.Lots[b]=new Lot{Id=id,Name="Lot "+id};if(owned)Registry.Owned.Add(b);if(manager)b.Employees.Add(new StaffData{SimId=(ulong)(100+id),Manager=true,ManagerSchema=1,Job=StaffJob.Cashier});return b;}
 static void Reset(){
  Registry.Data=new SaveData();Registry.Lots.Clear();Registry.Owned.Clear();SimDescription.All.Clear();Bootstrap.Ready=true;Bootstrap.Generation=1;Bootstrap.Notices=0;
  home=new Lot{Id=1,Name="Home"};business=Business(20,true,false,1);shop=Registry.Lot(business);owner=new Sim(1){LotHome=home,LotCurrent=shop};worker=new Sim(2){LotHome=home,LotCurrent=shop};staff=new StaffData{SimId=2,Job=StaffJob.Stylist,HourlyWage=41,UnpaidWages=9.5,ManagerSchema=1};business.Employees.Add(staff);
  Market.Live=new BusinessSession();Market.Homes=Market.Settlements=0;SalonService.Reserved=RestaurantFlow.Reserved=false;
  BusinessManagers.Authority=BusinessManagers.Eligible=BusinessManagers.CanPhone=BusinessManagers.AcceptCheckIn=true;BusinessManagers.Promoted=BusinessManagers.Demoted=BusinessManagers.Minded=BusinessManagers.Checked=BusinessManagers.Reported=BusinessManagers.Directed=0;BusinessManagers.CheckedBusiness=null;
  BusinessUI.Answers.Clear();BusinessUI.DuringPick=null;BusinessUI.Offered=null;BusinessUI.Picks=0;BusinessUI.Executed=null;BusinessUI.ExecutedEmployee=0;StringInputDialog.Value=null;StringInputDialog.During=null;TwoButtonDialog.Answer=true;TwoButtonDialog.During=null;BusinessUniformDialog.During=null;BusinessUniformDialog.Choice=null;EmployeeUniforms.Assigns=0;SimpleMessageDialog.Count=0;
 }
 static void RankMenus(){
  Reset();EmployeeManagement.Bind(worker);Check(worker.Interactions.Count==21,"two appended commands bind without changing ordinary task options");EmployeeManagement.Bind(worker);Check(worker.Interactions.Count==21,"manager menu binding stays idempotent");Check((int)EmployeeManagement.Command.RemoveUniform==10&&(int)EmployeeManagement.Command.MindStore==11,"old command indices stay fixed");
  Check(Def(EmployeeManagement.Command.Promote).Available(owner,worker),"promotion delegates qualification");BusinessManagers.Eligible=false;Check(!Def(EmployeeManagement.Command.Promote).Available(owner,worker),"helper rejection hides promotion");BusinessManagers.Eligible=true;SalonService.Reserved=true;
  Check(Run(EmployeeManagement.Command.Promote)&&BusinessManagers.Promoted==1,"rank promotion can occur during salon without cancelling service");Check(Market.Live.Releases==0&&staff.Job==StaffJob.Stylist&&staff.HourlyWage==41&&staff.UnpaidWages==9.5,"UI promotion has no duty financial or release mutation");
  staff.Manager=true;Check(Run(EmployeeManagement.Command.Demote)&&BusinessManagers.Demoted==1&&Market.Live.Releases==0,"demotion delegates without releasing service");Check(Def(EmployeeManagement.Command.MindStore).Available(owner,worker)&&!Def(EmployeeManagement.Command.StopMindStore).Available(owner,worker),"mind-store options reflect independent flag");Check(Run(EmployeeManagement.Command.MindStore)&&BusinessManagers.Minded==1&&Market.Live.Releases==0,"mind-store request preserves linked service");staff.ManagerMindStore=true;Check(!Def(EmployeeManagement.Command.MindStore).Available(owner,worker)&&Def(EmployeeManagement.Command.StopMindStore).Available(owner,worker),"stop mind-store replaces active option");Check(Run(EmployeeManagement.Command.StopMindStore)&&BusinessManagers.Minded==2&&Market.Live.Releases==0,"stop coordination does not cancel service");
  SalonService.Reserved=false;Check(Def(EmployeeManagement.Command.Assign).Available(owner,worker),"manager keeps ordinary assignment menu");Check(Run(EmployeeManagement.Command.Assign)&&staff.Job==StaffJob.Restock&&staff.Manager,"assigning manager task keeps manager rank");Check(Run(EmployeeManagement.Command.Unassign)&&staff.Unassigned&&staff.Manager,"unassignment keeps rank");
  Check(BusinessUI.StaffRank(staff)=="Gerente"&&BusinessUI.StaffTask(staff)=="Sin asignar","rank and task render independently");staff.Unassigned=false;staff.Job=StaffJob.Stylist;Check(BusinessUI.StaffTask(staff)=="Estilismo","HUD displays stylist task for manager");staff.OnBreak=true;Check(BusinessUI.StaffRank(staff)=="Gerente"&&BusinessUI.StaffTask(staff)=="Descanso","break preserves visible manager rank");
 }
 static void ServiceGuards(){
  foreach(EmployeeManagement.Command command in new[]{EmployeeManagement.Command.Assign,EmployeeManagement.Command.Unassign,EmployeeManagement.Command.Break,EmployeeManagement.Command.Home,EmployeeManagement.Command.Fire,EmployeeManagement.Command.Uniform,EmployeeManagement.Command.RemoveUniform}){
   Reset();staff.HasUniform=true;SalonService.Reserved=true;Check(Run(command),"busy salon administrative request acknowledged "+command);Check(Market.Live.Releases==0&&Market.Homes==0&&!staff.Quit&&!staff.OnBreak&&staff.Job==StaffJob.Stylist,"busy salon task untouched "+command);
  }
  Reset();SalonService.Reserved=true;Market.Live=null;Check(Run(EmployeeManagement.Command.Home)&&Market.Homes==0,"salon guard works without session object");
  Reset();BusinessUniformDialog.Choice=new BusinessUniformData();BusinessUniformDialog.During=delegate{SalonService.Reserved=true;};Check(Run(EmployeeManagement.Command.Uniform)&&EmployeeUniforms.Assigns==0,"new salon reservation while uniform dialog open blocks commit");
  Reset();BusinessData replacement=Business(21,true,false,1);StaffData foreign=new StaffData{SimId=2};replacement.Employees.Add(foreign);TwoButtonDialog.During=delegate{owner.LotCurrent=worker.LotCurrent=Registry.Lot(replacement);};Check(Run(EmployeeManagement.Command.Fire)&&!staff.Quit&&!foreign.Quit,"confirmation cannot fire employee in replacement business");
  Reset();BusinessData wageReplacement=Business(21,true,false,1);StaffData foreignWage=new StaffData{SimId=2,HourlyWage=17};wageReplacement.Employees.Add(foreignWage);StringInputDialog.Value="90";StringInputDialog.During=delegate{owner.LotCurrent=worker.LotCurrent=Registry.Lot(wageReplacement);};Check(Run(EmployeeManagement.Command.Wage)&&staff.HourlyWage==41&&foreignWage.HourlyWage==17&&Market.Settlements==0,"wage modal cannot edit replacement business");
  Reset();StringInputDialog.Value="90";StringInputDialog.During=delegate{Bootstrap.Generation++;};Check(Run(EmployeeManagement.Command.Wage)&&staff.HourlyWage==41&&Market.Settlements==0,"world generation invalidates wage modal");
  Reset();BusinessUniformDialog.Choice=new BusinessUniformData();BusinessUniformDialog.During=delegate{Bootstrap.Generation++;};Check(Run(EmployeeManagement.Command.Uniform)&&EmployeeUniforms.Assigns==0,"world generation invalidates uniform modal");
  Reset();BusinessManagers.Authority=false;Check(!Def(EmployeeManagement.Command.Wage).Available(owner,worker),"authority delegated to business-scoped helper");BusinessManagers.Authority=true;worker.LotCurrent=home;Check(!Def(EmployeeManagement.Command.Wage).Available(owner,worker),"physical lot remains required");worker.LotCurrent=shop;worker.SimDescription=null;Check(!Def(EmployeeManagement.Command.Wage).Available(owner,worker),"missing description rejected safely");
 }
 static void PhoneFlow(){
  Reset();owner.LotCurrent=home;BusinessData remote=Business(30,true,true,1);Business(31,true,false,1);Business(32,false,true,1);Business(33,true,true,2);remote.Revenue=99;remote.WageExpenses=8;BusinessUI.Answers.Enqueue(remote);BusinessUI.PhoneAction(owner,4);
  Check(BusinessUI.Offered.Count==1&&BusinessUI.Offered[0].Item==remote,"phone lists only owned current-world businesses with manager");Check(BusinessManagers.Checked==1&&BusinessManagers.CheckedBusiness==remote&&BusinessManagers.Reported==1&&SimpleMessageDialog.Count==1,"phone checks chosen remote business and shows report");Check(remote.Revenue==99&&remote.WageExpenses==8&&Registry.At(home)==null,"phone neither books false income nor depends on local business");
  Reset();owner.LotCurrent=home;remote=Business(30,true,true,1);BusinessUI.Answers.Enqueue(remote);BusinessUI.DuringPick=delegate{Bootstrap.Generation++;};BusinessUI.PhoneAction(owner,4);Check(BusinessManagers.Checked==0,"world generation change cancels delayed check-in");
  Reset();owner.LotCurrent=home;remote=Business(30,true,true,1);BusinessUI.Answers.Enqueue(remote);BusinessData selected=remote;BusinessUI.DuringPick=delegate{selected.Employees[0].Quit=true;};BusinessUI.PhoneAction(owner,4);Check(BusinessManagers.Checked==0,"manager quitting in picker cancels check-in");
  Reset();owner.LotCurrent=home;remote=Business(30,true,true,1);BusinessUI.Answers.Enqueue(remote);selected=remote;BusinessUI.DuringPick=delegate{Registry.Owned.Remove(selected);};BusinessUI.PhoneAction(owner,4);Check(BusinessManagers.Checked==0,"ownership change cancels check-in");
  Reset();BusinessManagers.CanPhone=false;BusinessUI.PhoneAction(owner,4);Check(BusinessUI.Picks==0&&BusinessManagers.Checked==0,"unavailable phone check does not open selector");
  Reset();remote=Business(30,true,true,1);BusinessManagers.AcceptCheckIn=false;BusinessUI.Answers.Enqueue(remote);BusinessUI.PhoneAction(owner,4);Check(BusinessManagers.Checked==1&&BusinessManagers.Reported==0&&SimpleMessageDialog.Count==0,"failed helper check-in has no misleading report");
 }
 static void ManagementFlow(){
  Reset();BusinessUI.Answers.Enqueue(staff);BusinessUI.Answers.Enqueue("Promover a gerente");BusinessUI.Answers.Enqueue(null);Private("Managers",owner,business);Check(BusinessUI.Executed=="Promover a gerente"&&BusinessUI.ExecutedEmployee==2,"local manager selector dispatches selected employee command");
  Reset();owner.LotCurrent=home;BusinessUI.Answers.Enqueue(staff);BusinessUI.Answers.Enqueue(null);Private("Managers",owner,business);Check(BusinessUI.Executed==null&&SimpleMessageDialog.Count==1,"remote report menu cannot change local rank");
  Reset();BusinessUI.Answers.Enqueue("Report");BusinessUI.Answers.Enqueue(null);Private("Managers",owner,business);Check(BusinessManagers.Reported==1&&BusinessUI.Executed==null,"report menu reads helper without income mutation");
  Reset();staff.Manager=true;BusinessUI.Answers.Enqueue("CheckIn");BusinessUI.Answers.Enqueue(null);Private("Managers",owner,business);Check(BusinessManagers.Checked==1&&BusinessManagers.CheckedBusiness==business,"manager panel check-in stays scoped to business");
  Reset();BusinessUI.Answers.Enqueue(null);Private("Schedule",owner,business);bool removed=true,management=false;foreach(ObjectPicker.RowInfo row in BusinessUI.Offered){if(row.Item as string=="Gestión remota")removed=false;if(row.Item as string=="Gestión de gerentes")management=true;}Check(removed&&management,"schedule replaces arbitrary remote toggle with manager management");
  Reset();BusinessUI.Answers.Enqueue("Apertura automática");BusinessUI.DuringPick=delegate{Bootstrap.Generation++;};Private("Schedule",owner,business);Check(!business.AutomaticHours,"stale schedule dialog cannot mutate after world change");
 }
 static void Main(){RankMenus();ServiceGuards();PhoneFlow();ManagementFlow();Console.WriteLine(checks+" manager UI checks PASS (production interaction/UI methods, collaborator spies; no native game execution)");}
}
