using System;using Elanvr.OpenForBusiness;using Sims3.Gameplay;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Objects.Electronics;
class ManagerCallTests{
 static int checks;static Sim actor;static BusinessData business;
 static void Check(bool value,string name){if(!value)throw new Exception(name);checks++;}
 static void Reset(){Bootstrap.Ready=true;Bootstrap.Generation=1;Bootstrap.Now=100;Bootstrap.Notices=0;BusinessManagers.Checked=0;Sims3.UI.SimpleMessageDialog.Count=0;actor=new Sim();actor.Inventory.Phone=new PhoneCell();business=new BusinessData();}
 static BusinessManagerCall Queued(){return (BusinessManagerCall)actor.InteractionQueue.InteractionList[0];}
 static void Run(){
  Reset();Check(BusinessManagerCall.Queue(actor,business),"native call queued");Check(BusinessManagers.Checked==0&&Sims3.UI.SimpleMessageDialog.Count==0,"queue never completes or displays report early");Check(!BusinessManagerCall.Queue(actor,business)&&actor.InteractionQueue.InteractionList.Count==1,"duplicate pending call rejected");Queued().Execute();Check(BusinessManagers.Checked==1&&Sims3.UI.SimpleMessageDialog.Count==1&&!business.Due,"completed conversation commits check and report once");Check(Queued().Started&&Queued().Stage.Minutes==3,"native timed stage created");
  Reset();BusinessManagerCall.Queue(actor,business);actor.Step=delegate{actor.AddExitReason(ExitReason.Canceled);};Queued().Execute();Check(BusinessManagers.Checked==0&&business.Due&&Sims3.UI.SimpleMessageDialog.Count==0,"cancelled conversation does not consume daily call");
  Reset();BusinessManagerCall.Queue(actor,business);actor.Step=delegate{Bootstrap.Generation++;};Queued().Execute();Check(BusinessManagers.Checked==0&&actor.HasExitReason(ExitReason.ObjectStateChanged),"world change cancels in-flight conversation");
  Reset();BusinessManagerCall.Queue(actor,business);actor.Step=delegate{business.Managed=false;};Queued().Execute();Check(BusinessManagers.Checked==0&&business.Due,"loss of last manager during call cannot commit");
  Reset();BusinessManagerCall.Queue(actor,business);actor.Step=delegate{actor.Owns=false;};Queued().Execute();Check(BusinessManagers.Checked==0,"ownership change during call cannot commit");
  Reset();BusinessManagerCall.Queue(actor,business);Bootstrap.Generation++;Queued().Execute();Check(!Queued().Started&&BusinessManagers.Checked==0,"stale queued call does not enter conversation");
  Reset();actor.Inventory.Phone=null;actor.LotCurrent.Objects.Add(new Phone());Check(BusinessManagerCall.Queue(actor,business)&&Queued().Target is Phone,"landline fallback");
  Reset();actor.Inventory.Phone=null;Check(!BusinessManagerCall.Queue(actor,business)&&Bootstrap.Notices==1,"no phone produces no call");
  Reset();((Phone)actor.Inventory.Phone).Usable=false;Check(!BusinessManagerCall.Queue(actor,business),"unusable phone rejected");
  Reset();actor.InteractionQueue.Accept=false;Check(!BusinessManagerCall.Queue(actor,business)&&BusinessManagers.Checked==0,"queue rejection does not record check");
  Reset();business.Due=false;Check(!BusinessManagerCall.Queue(actor,business),"already reviewed business cannot start another call today");
  Reset();actor.Owns=false;Check(!BusinessManagerCall.Queue(actor,business),"another household cannot queue call");
 }
 static void Main(){try{Run();Console.WriteLine(checks+" queued manager call checks PASS; native phone callback order mocked, actual handset and rendering not executed.");}catch(Exception error){Console.Error.WriteLine(error);Environment.ExitCode=1;}}
}
