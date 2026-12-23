using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public sealed class EmployeeResign:OriginalBusinessSocial
 {
  [Persistable(false)]private BusinessData Business;[Persistable(false)]private StaffData Employee;private int Generation;
  [Persistable(false)]private static readonly List<EmployeeResign> Pending=new List<EmployeeResign>();
  [DoesntRequireTuning]public new sealed class Definition:SocialInteractionA.Definition
  {
   public Definition():base("Chat",new string[0],null,false){}
   protected override string GetInteractionName(Sim actor,Sim target,InteractionObjectPair pair){return OFBLocalization.Text("Dejar de trabajar");}
   protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){EmployeeResign action=new EmployeeResign();action.Init(ref p);return action;}
  }
  public static bool Waiting(StaffData employee)
  {foreach(EmployeeResign action in new List<EmployeeResign>(Pending)){if(action.Generation!=Bootstrap.Generation||action.Actor==null||action.Actor.HasBeenDestroyed||action.Actor.InteractionQueue==null||action.Actor.CurrentInteraction!=action&&!new List<InteractionInstance>(action.Actor.InteractionQueue.InteractionList).Contains(action)){Pending.Remove(action);continue;}if(action.Employee==employee)return true;}return false;}
  public static void Request(BusinessData business,StaffData employee,Sim worker)
  {
   if(Waiting(employee))return;Sim owner=Registry.Owner(business);
   if(worker!=null&&owner!=null&&worker!=owner&&worker.LotCurrent==owner.LotCurrent&&worker.InteractionQueue!=null){BusinessSession session=Market.Session(business,false);if(session!=null)session.ReleaseEmployee(employee.SimId,false);EmployeeResign action=new Definition().CreateInstance(owner,worker,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true)as EmployeeResign;if(action!=null){action.Business=business;action.Employee=employee;action.Generation=Bootstrap.Generation;if(worker.InteractionQueue.AddNext(action)){Pending.Add(action);return;}}}
   Commit(business,employee,worker);
  }
  private static void Commit(BusinessData business,StaffData employee,Sim worker)
  {if(!Bootstrap.Ready||business==null||employee==null||business.Employee(employee.SimId)!=employee||employee.Quit)return;Market.SendEmployeeHome(business,employee);employee.Quit=true;Bootstrap.Notify(Registry.Owner(business),OFBLocalization.Text("{0} ha renunciado por las condiciones laborales.",worker==null?employee.SimId.ToString():worker.FullName),true);}
  public override void Cleanup()
  {bool pending=Pending.Remove(this);if(pending&&Generation==Bootstrap.Generation){int generation=Generation;Bootstrap.Defer(delegate{if(generation==Bootstrap.Generation)Commit(Business,Employee,Actor);});}base.Cleanup();}
  protected override bool Run()
  {try{if(Generation!=Bootstrap.Generation||Business==null||Employee==null||Employee.Quit)return false;OriginalScene("QuitDismissive");return true;}finally{Pending.Remove(this);if(Generation==Bootstrap.Generation){int generation=Generation;Bootstrap.Defer(delegate{if(generation==Bootstrap.Generation)Commit(Business,Employee,Actor);});}}}
 }
}
