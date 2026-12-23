using System;
using System.Reflection;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
class DebugSimTests0291{
 static int checks;static Sim actor,target;static Lot home,shop;
 static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
 static void Reset(){
  Registry.Data=new SaveData();Registry.TalentsById.Clear();Registry.Lots.Clear();Market.Owned.Clear();SimDescription.All.Clear();GameUtils.World=1;Bootstrap.Ready=true;OFBDebug.Enabled=true;Bootstrap.Traces.Clear();Bootstrap.Errors.Clear();Bootstrap.Notices.Clear();BadgeHeadlines.Entries.Clear();BadgeHeadlines.Throw=false;BadgeSkillsPanel.Dirties=0;
  actor=new Sim(1);target=new Sim(2);home=new Lot{LotId=10};shop=new Lot{LotId=20};actor.LotCurrent=target.LotCurrent=shop;
 }
 static DebugSimInteractions.Definition Def(DebugSimInteractions.Command command){return new DebugSimInteractions.Definition(command);}
 static bool Run(DebugSimInteractions.Command command){return new DebugSimInteractions{Actor=actor,Target=target,InteractionDefinition=Def(command)}.Invoke();}
 static BusinessData Business(ulong lot,int world,bool valid,bool community){BusinessData b=new BusinessData{LotId=lot,World=world,PublicSalon=community};Registry.Data.Businesses.Add(b);Registry.Lots[b]=lot==shop.LotId?shop:home;if(valid)Market.Owned.Add(b);return b;}
 static void Menus(){
  Reset();DebugSimInteractions.Bind(target);Check(target.Interactions.Count==4,"four definitions bind");DebugSimInteractions.Bind(target);Check(target.Interactions.Count==4,"rebinding does not duplicate definitions");
  DebugSimInteractions.Definition bronze=Def(DebugSimInteractions.Command.Bronze),gold=Def(DebugSimInteractions.Command.Gold),manager=Def(DebugSimInteractions.Command.ForceManager);
  Check(bronze.GetPath(false).Length==2&&bronze.GetPath(false)[0]=="OFBDEBUG"&&bronze.GetPath(false)[1]=="Añadir todas las insignias a este sim","badge nested menu path");Check(manager.GetPath(false).Length==1&&manager.GetPath(false)[0]=="OFBDEBUG","manager direct debug menu path");
  Check(bronze.Available(actor,target)&&gold.Available(actor,target)&&!manager.Available(actor,target),"badges available to human nonemployee but force hidden");
  GreyedOutTooltipCallback tip=null;MethodInfo test=typeof(DebugSimInteractions.Definition).GetMethod("Test",BindingFlags.NonPublic|BindingFlags.Instance);Check(!(bool)test.Invoke(bronze,new object[]{actor,target,true,tip}),"no autonomous debug actions");
  OFBDebug.Enabled=false;foreach(InteractionObjectPair pair in target.Interactions)Check(!((DebugSimInteractions.Definition)pair.InteractionDefinition).Available(actor,target),"already bound menu hides when off");Check(!Run(DebugSimInteractions.Command.Gold)&&Registry.TalentsById.Count==0,"off rejects stale action without creating record");
  OFBDebug.Enabled=true;Check(bronze.Available(actor,target),"already bound menu returns when enabled");Bootstrap.Ready=false;Check(!bronze.Available(actor,target)&&!DebugSimInteractions.ApplyBadges(target,1),"world unloaded disables direct and menu grant");Bootstrap.Ready=true;
  target.SimDescription.IsPet=true;Check(!gold.Available(actor,target)&&!Run(DebugSimInteractions.Command.Gold),"pet excluded");target.SimDescription.IsPet=false;target.SimDescription.IsDead=true;Check(!gold.Available(actor,target),"dead Sim excluded");target.SimDescription.IsDead=false;target.SimDescription.TeenOrAbove=false;Check(!gold.Available(actor,target),"underteen excluded");target.SimDescription.TeenOrAbove=true;target.HasBeenDestroyed=true;Check(!gold.Available(actor,target),"destroyed target excluded");target.HasBeenDestroyed=false;actor.HasBeenDestroyed=true;Check(!gold.Available(actor,target),"destroyed actor excluded");
 }
 static void BindingPreservesOthers(){
  Reset();InteractionDefinition ordinary=new InteractionDefinition();target.AddInteraction(ordinary);DebugSimInteractions.Bind(target);DebugSimInteractions.Bind(target);int own=0,other=0;foreach(InteractionObjectPair pair in target.Interactions){if(pair.InteractionDefinition is DebugSimInteractions.Definition)own++;if(pair.InteractionDefinition==ordinary)other++;}Check(own==4&&other==1,"native single-removal rebinding preserves ordinary definitions");
 }
 static void Badges(){
  for(int level=1;level<=3;level++){
   Reset();TalentData t=Registry.Talents(2);t.BadgeSchema=0;for(int n=0;n<7;n++){t.Experience[n]=80+n;t.BadgeTicks[n]=50.5;}
   Check(Run((DebugSimInteractions.Command)level),"executes actual interaction badge level "+level);Check(t.BadgeSchema==1&&t.RecruitmentBadgesInitialized,"schema and recruitment flag normalized");
   for(int n=0;n<7;n++){Check(t.Experience[n]==333*level&&t.Badge((BadgeKind)n)==level&&t.BadgeTicks[n]==0,"all seven real model thresholds and ticks "+n+" level "+level);}
   Check(BadgeHeadlines.Entries.Count==7&&BadgeSkillsPanel.Dirties>=1,"real Changed queues seven gains and refreshes panel");Check(Bootstrap.Traces.Exists(delegate(string text){return text.IndexOf("DEBUG_BADGES; sim=2")>=0;}),"grant action logged with target identity");
   int count=BadgeHeadlines.Entries.Count;Check(DebugSimInteractions.ApplyBadges(target,level)&&BadgeHeadlines.Entries.Count==count,"same level refresh does not fabricate gain");
   t.EnsureBadges();for(int n=0;n<7;n++)Check(t.Experience[n]==333*level,"post-save normalization retains points");
  }
  Reset();Check(DebugSimInteractions.ApplyBadges(target,3),"gold before downgrade");BadgeHeadlines.Entries.Clear();int dirty=BadgeSkillsPanel.Dirties;Check(DebugSimInteractions.ApplyBadges(target,1),"explicit bronze sets exact desired level");for(int n=0;n<7;n++)Check(Registry.Talents(2).Badge((BadgeKind)n)==1,"downgrade exact level "+n);Check(BadgeHeadlines.Entries.Count==0&&BadgeSkillsPanel.Dirties>dirty,"downgrade updates panel without false gain headline");
  Reset();Check(!DebugSimInteractions.ApplyBadges(target,0)&&!DebugSimInteractions.ApplyBadges(target,4)&&Registry.TalentsById.Count==0,"invalid levels rejected before mutation");
  BadgeHeadlines.Throw=true;Check(DebugSimInteractions.ApplyBadges(target,2),"presentation failure does not stop committed grants");for(int n=0;n<7;n++)Check(Registry.Talents(2).Badge((BadgeKind)n)==2,"presentation failure leaves all seven committed "+n);Check(Bootstrap.Errors.Count==7,"presentation errors retained individually");
 }
 static void Managers(){
  Reset();BusinessData b=Business(20,1,true,false);StaffData staff=new StaffData{SimId=2,Job=StaffJob.Stylist,HourlyWage=41,UnpaidWages=9.5,ManagerSchema=1,OnBreak=true,Unassigned=true,SentHome=true,HasUniform=true,BusinessUniformId=91,UniformApplied=true,BreakUntil=300};b.Employees.Add(staff);object household=target.SimDescription.Household;
  Check(Def(DebugSimInteractions.Command.ForceManager).Available(actor,target),"actual employee enables force without badge qualification");Check(Run(DebugSimInteractions.Command.ForceManager)&&staff.Manager,"actual force promotion bypasses qualification");Check(staff.Job==StaffJob.Stylist&&staff.HourlyWage==41&&staff.UnpaidWages==9.5&&staff.OnBreak&&staff.Unassigned&&staff.SentHome&&staff.BreakUntil==300,"force preserves task wage and rest state");Check(staff.HasUniform&&staff.UniformApplied&&staff.BusinessUniformId==91&&target.SimDescription.Household==household,"force preserves uniform and household");Check(!Def(DebugSimInteractions.Command.ForceManager).Available(actor,target)&&!Run(DebugSimInteractions.Command.ForceManager),"already manager hides option and stale force rejected");Check(Bootstrap.Traces.Exists(delegate(string text){return text.IndexOf("DEBUG_FORCE_MANAGER; sim=2")>=0;}),"force logged with target identity");
  Reset();b=Business(10,1,true,false);staff=new StaffData{SimId=2,ManagerSchema=1,Job=StaffJob.Restock};b.Employees.Add(staff);Check(Run(DebugSimInteractions.Command.ForceManager)&&staff.Manager&&staff.Job==StaffJob.Restock,"explicit debug force allowed on residential business without changing task");
  Reset();b=Business(20,1,true,true);staff=new StaffData{SimId=2,ManagerSchema=1};b.Employees.Add(staff);Check(Run(DebugSimInteractions.Command.ForceManager)&&staff.Manager,"public community registered employee can be forced");
  Reset();b=Business(20,2,true,false);staff=new StaffData{SimId=2,ManagerSchema=1};b.Employees.Add(staff);Check(!Def(DebugSimInteractions.Command.ForceManager).Available(actor,target)&&!Run(DebugSimInteractions.Command.ForceManager)&&!staff.Manager,"foreign world employee excluded");
  Reset();b=Business(20,1,false,false);staff=new StaffData{SimId=2,ManagerSchema=1};b.Employees.Add(staff);Check(!Def(DebugSimInteractions.Command.ForceManager).Available(actor,target)&&!Run(DebugSimInteractions.Command.ForceManager)&&!staff.Manager,"lost property employee excluded");
  Reset();b=Business(20,1,true,false);staff=new StaffData{SimId=2,ManagerSchema=1,Quit=true};b.Employees.Add(staff);Check(!Run(DebugSimInteractions.Command.ForceManager)&&!staff.Manager,"former employee excluded");
  Reset();b=Business(20,1,true,false);staff=new StaffData{SimId=2,ManagerSchema=1};b.Employees.Add(staff);target.SimDescription.Household=null;Check(!Def(DebugSimInteractions.Command.ForceManager).Available(actor,target)&&!Run(DebugSimInteractions.Command.ForceManager),"stale employee without household excluded");
  Reset();BusinessData remote=Business(10,1,true,false);StaffData remoteRow=new StaffData{SimId=2,ManagerSchema=1};remote.Employees.Add(remoteRow);b=Business(20,1,true,false);staff=new StaffData{SimId=2,ManagerSchema=1};b.Employees.Add(staff);Check(Run(DebugSimInteractions.Command.ForceManager)&&staff.Manager&&!remoteRow.Manager,"current business wins over unrelated duplicate employee row");
  Reset();b=Business(20,1,true,false);staff=new StaffData{SimId=2,ManagerSchema=1};b.Employees.Add(staff);Check(Def(DebugSimInteractions.Command.ForceManager).Available(actor,target),"force offered before mode toggle");OFBDebug.Enabled=false;Check(!Run(DebugSimInteractions.Command.ForceManager)&&!staff.Manager,"off blocks previously offered force action");
 }
 static void ForceGuards(){
  Reset();BusinessData b=Business(20,1,true,false);StaffData staff=new StaffData{SimId=2,ManagerSchema=1};b.Employees.Add(staff);
  OFBDebug.Enabled=false;Check(!BusinessManagers.ForcePromote(b,staff)&&!staff.Manager,"force API debug required");OFBDebug.Enabled=true;Bootstrap.Ready=false;Check(!BusinessManagers.ForcePromote(b,staff),"force API world required");Bootstrap.Ready=true;
  Check(!BusinessManagers.ForcePromote(null,staff)&&!BusinessManagers.ForcePromote(b,null),"force API null rows rejected");
  Registry.Data.Businesses.Remove(b);Check(!BusinessManagers.ForcePromote(b,staff),"force API registration required");Registry.Data.Businesses.Add(b);
  b.World=2;Check(!BusinessManagers.ForcePromote(b,staff),"force API current world required");b.World=1;
  Market.Owned.Remove(b);Check(!BusinessManagers.ForcePromote(b,staff),"force API property required");Market.Owned.Add(b);
  b.Employees.Remove(staff);Check(!BusinessManagers.ForcePromote(b,staff),"force API exact employed row required");b.Employees.Add(staff);
  staff.Quit=true;Check(!BusinessManagers.ForcePromote(b,staff),"force API hired required");staff.Quit=false;
  target.SimDescription.IsDead=true;Check(!BusinessManagers.ForcePromote(b,staff),"force API live description required");target.SimDescription.IsDead=false;
  object household=target.SimDescription.Household;target.SimDescription.Household=null;Check(!BusinessManagers.ForcePromote(b,staff),"force API household required");target.SimDescription.Household=household;
  b.Revenue=51;b.StockExpenses=9;b.WageExpenses=13;Check(BusinessManagers.ForcePromote(b,staff)&&b.Revenue==51&&b.StockExpenses==9&&b.WageExpenses==13,"force API records no financial debit or credit");
 }
 static void Main(){Menus();BindingPreservesOthers();Badges();Managers();ForceGuards();Console.WriteLine(checks+" debug Sim checks PASS (production definitions/actions/model and extracted badge/force methods; native pie menu not executed)");}
}
