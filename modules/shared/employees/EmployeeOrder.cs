using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public sealed class EmployeeOrder:OriginalBusinessSocial
 {
  public EmployeeManagement.Definition Order;public int Wage=-1;private WageReaction Reaction;public BusinessUniformData Uniform;
  // Manager AI "Sell Lemonade": after the scene the worker is sent to this stand.
  internal object Stand;
  // 0.38.31 (user: «si falla 3 veces que pruebes mover a los empleados de lugar para dar espacio»): when the owner
  // cannot reach the employee (boxed in between objects), the employee steps into open space and the order is
  // tried again, three times in all.
  internal int Attempt;
  // 0.40.10: how the employee took the order; it chooses the scene and the relationship change.
  private bool Accepted=true;
  [DoesntRequireTuning]public new sealed class Definition:SocialInteractionA.Definition
  {
   public string Name;public Definition():base("Chat",new string[0],null,false){}public Definition(string name):this(){Name=name;}
   protected override string GetInteractionName(Sim actor,Sim target,InteractionObjectPair pair){return Name??OFBLocalization.Text("Asignar");}
   protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters parameters){EmployeeOrder order=new EmployeeOrder();order.Init(ref parameters);return order;}
   protected override bool Test(Sim actor,Sim target,bool auto,ref GreyedOutTooltipCallback tip){BusinessData b;StaffData e;return !auto&&EmployeeManagement.Context(actor,target,out b,out e);}
  }
  public static bool Queue(Sim actor,Sim target,EmployeeManagement.Definition definition)
  {
   BusinessData b;StaffData e;if(actor==null||actor.InteractionQueue==null||!definition.Available(actor,target)||!EmployeeManagement.Context(actor,target,out b,out e))return false;
   Bootstrap.Trace("EMPLOYEE_ORDER_QUEUE; action="+definition.Action+"; job="+definition.Job+"; employee="+e.SimId+"; "+EmployeeManagement.BusyText(b,e));
   if(EmployeeManagement.Busy(b,e)){Bootstrap.Notify(actor,OFBLocalization.Text("Espera a que termine el servicio para cambiar las tareas de este empleado."),false);return true;}
   EmployeeOrder order=new Definition(definition.Label(actor,target)).CreateInstance(target,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true)as EmployeeOrder;
   if(order==null)return false;order.Order=definition;sAsking=actor;sAsked=target;try{
   // 0.38.31 (benches 20261210_234829..20261211_015646): after an order whose pairing failed, the idle owner kept
   // "CanceledByScript/SynchronizationFailed" and every later order was refused by the queue. An idle Sim has no
   // action those flags could belong to.
   if(actor.CurrentInteraction==null&&actor.HasExitReason(ExitReason.CanceledByScript|ExitReason.SynchronizationFailed|ExitReason.RouteFailed|ExitReason.UserCanceled)){Bootstrap.Trace("EMPLOYEE_ORDER_STALE_EXIT; actor="+actor.SimDescription.SimDescriptionId+"; exit="+actor.ExitReason);actor.ClearExitReasons();}
   bool added=actor.InteractionQueue.Add(order);if(!added){InteractionInstanceParameters ip=order.GetInteractionParameters();GreyedOutTooltipCallback why=null;InteractionTestResult result=order.InteractionDefinition.Test(ref ip,ref why);Bootstrap.Trace("EMPLOYEE_ORDER_REJECTED; employee="+e.SimId+"; result="+result+"; target="+(target.CurrentInteraction==null?"idle":target.CurrentInteraction.GetType().Name+"@"+target.CurrentInteraction.GetPriority().Level));}return added;
   }finally{sAsking=null;sAsked=null;}
  }
  // The duty interactions (register, salon chair, kitchen, podium) refuse socials; the owner's own order is the
  // exception, both while the queue tests it (sAsking) and while it runs.
  [Persistable(false)]private static Sim sAsking,sAsked;
  internal static bool Allows(Sim a,Sim b)
  {
   if(a==null||b==null)return false;
   if(sAsking!=null&&(sAsking==a&&sAsked==b||sAsking==b&&sAsked==a))return true;
   return Ordered(a,b)||Ordered(b,a);
  }
  private static bool Ordered(Sim boss,Sim worker)
  {
   if(boss.InteractionQueue==null)return false;
   foreach(InteractionInstance i in boss.InteractionQueue.InteractionList){EmployeeOrder o=i as EmployeeOrder;if(o!=null&&o.Target==worker)return true;}
   return false;
  }

  private bool RunLemonade()
  {
   BusinessData b;StaffData e;if(!EmployeeManagement.Context(Actor,Target,out b,out e)||EmployeeManagement.Busy(b,e))return false;
   BusinessData expected=b;StaffData employee=e;int generation=Bootstrap.Generation;
   bool done=OriginalScene(delegate{if(!EmployeeManagement.Context(Actor,Target,out b,out e)||b!=expected||e!=employee||EmployeeManagement.Busy(b,e))return null;return "OrderAccept";},null);
   bool context=generation==Bootstrap.Generation&&EmployeeManagement.Context(Actor,Target,out b,out e)&&b==expected&&e==employee;
   bool sent=done&&context&&!EmployeeManagement.Busy(b,e)&&ManagerLemonade.Send(Target,Stand);
   Bootstrap.Trace("EMPLOYEE_ORDER_LEMONADE; employee="+employee.SimId+"; done="+done+"; context="+context+"; sent="+sent);return sent;
  }
  // 0.38.31 (bench 20261210_234829): a fixed post waits at High priority, so the order's social could not
  // reach an employee sitting at the stand or standing by the table. A customer being served is never cut
  // (stand buyer, massage in progress); a pitcher being made is (its supplies are only paid once it is done).
  // The service puts the employee back if the post is still theirs.
  private void YieldPost()
  {
   InteractionInstance current=Target==null?null:Target.CurrentInteraction;bool idle=false;
   LemonadeOperate stand=current as LemonadeOperate;if(stand!=null&&stand.Target!=null&&stand.Target.Waiting==null)idle=true;
   MassageAttend table=current as MassageAttend;if(table!=null&&table.Target!=null&&table.Target.Session==null)idle=true;
   if(VenuePosts.Waiting(Target))idle=true;
   // Waiting duties (no customer reserved: Busy() is checked before the order runs) end too.
   BusinessData b;StaffData e;if((current is WorkRegister||current is SalonWork||current is RestaurantChefDuty||current is RestaurantHostDuty||current is RestaurantWaiterDuty)&&EmployeeManagement.Context(Actor,Target,out b,out e)&&!EmployeeManagement.Busy(b,e))idle=true;
   if(!idle||Target.InteractionQueue==null)return;
   Bootstrap.Trace("EMPLOYEE_ORDER_YIELD_POST; employee="+Target.SimDescription.SimDescriptionId+"; post="+current.GetType().Name);
   Target.InteractionQueue.CancelInteraction(current,false);
  }
  protected override bool Run()
  {
   ulong called=Target==null?0:Target.SimDescription.SimDescriptionId;BusinessUI.Ordering.Add(called);
   try{Bootstrap.Trace("EMPLOYEE_ORDER_RUN; employee="+called+"; target="+(Target==null||Target.CurrentInteraction==null?"idle":Target.CurrentInteraction.GetType().Name));YieldPost();
    // An autonomous social reaction (High) cut the order's conversation and the order was lost without a word
    // (bench 20261226 post_swap); cancelling it still works.
    if(GetPriority().Level<InteractionPriorityLevel.High)SetPriority(new InteractionPriority(InteractionPriorityLevel.High));
    return RunOrder();}finally{BusinessUI.Ordering.Remove(called);}
  }
  private bool Retry(StaffData employee)
  {
   if(Actor.InteractionQueue==null||Target.InteractionQueue==null)return false;
   Target.ClearExitReasons();
   Target.RouteAway(1.5f,3f,false,new InteractionPriority(InteractionPriorityLevel.UserDirected),true,true,false,RouteDistancePreference.PreferNearestToRouteOrigin);
   EmployeeOrder again=new Definition(Order.Label(Actor,Target)).CreateInstance(Target,Actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true)as EmployeeOrder;
   if(again==null)return false;again.Order=Order;again.Attempt=Attempt+1;
   bool added;sAsking=Actor;sAsked=Target;try{added=Actor.InteractionQueue.Add(again);}finally{sAsking=null;sAsked=null;}
   Bootstrap.Trace("EMPLOYEE_ORDER_RETRY; employee="+employee.SimId+"; attempt="+again.Attempt+"; queued="+added+"; position="+Target.Position+"; owner="+Actor.Position);
   return added;
  }
  private bool RunOrder()
  {
   if(Stand!=null)return RunLemonade();
   BusinessData b;StaffData e;if(Order==null||!Order.Available(Actor,Target)||!EmployeeManagement.Context(Actor,Target,out b,out e)||EmployeeManagement.Busy(b,e)){Bootstrap.Trace("EMPLOYEE_ORDER_STALE; order="+(Order!=null)+"; target="+(Target==null?"none":Target.CurrentInteraction==null?"idle":Target.CurrentInteraction.GetType().Name));return false;}
   BusinessData expected=b;StaffData employee=e;int generation=Bootstrap.Generation;
   bool done=OriginalScene(delegate{
    if(!EmployeeManagement.Context(Actor,Target,out b,out e)||b!=expected||e!=employee||EmployeeManagement.Busy(b,e))return null;
    EmployeeManagement.Command action=Order.Action;
    if(action==EmployeeManagement.Command.Wage){int? chosen=WageDialog.Show(Actor,Target,b,e);if(chosen==null)return null;Wage=BusinessRules.ClampWage(chosen.Value);Reaction=EmployeeFeelings.React(Target,e.HourlyWage,Wage);return "Wage"+Reaction;}
    if(action==EmployeeManagement.Command.Fire){if(!TwoButtonDialog.Show(OFBLocalization.Text("¿Despedir a {0} y liquidar su salario pendiente?",Target.FullName),OFBLocalization.Text("Despedir"),OFBLocalization.Text("Cancelar")))return null;Accepted=EmployeeFeelings.TakesItWell(Actor,Target,true);return Accepted?"FireCry":"FireAngry";}
    if(action==EmployeeManagement.Command.LayOff){if(!TwoButtonDialog.Show(OFBLocalization.Text("¿Prescindir de {0} en buenos términos y liquidar su salario pendiente?",Target.FullName),OFBLocalization.Text("Aceptar"),OFBLocalization.Text("Cancelar")))return null;Accepted=EmployeeFeelings.TakesItWell(Actor,Target,false);return Accepted?"LayOffDisappointed":"LayOffAngry";}
    if(action==EmployeeManagement.Command.Uniform){Uniform=BusinessUniformDialog.Show(Actor,Target,b,e);if(Uniform==null)return null;return "OrderAccept";}
    if(action==EmployeeManagement.Command.Assign||action==EmployeeManagement.Command.RemoveUniform)return "OrderAccept";
    if(action==EmployeeManagement.Command.Demote)return "Demote";
    if(action==EmployeeManagement.Command.Home)return "GoHome";
    if(action==EmployeeManagement.Command.Resume){Accepted=!EmployeeNeeds.MustStop(Target,b,e,Bootstrap.Now);return Accepted?"ResumeAccept":"ResumeReject";}
    return "Appreciate";
   },null);
   bool context=generation==Bootstrap.Generation&&EmployeeManagement.Context(Actor,Target,out b,out e)&&b==expected&&e==employee;
   Bootstrap.Trace("EMPLOYEE_ORDER_SCENE; action="+Order.Action+"; job="+Order.Job+"; employee="+employee.SimId+"; done="+done+"; context="+context+"; "+(context?EmployeeManagement.BusyText(b,e):""));
   if(!done&&OriginalRouteFailed&&context&&!EmployeeManagement.Busy(b,e)&&Attempt<2&&Retry(employee))return false;
   if(!done||!context||EmployeeManagement.Busy(b,e))return false;
   bool applied=EmployeeManagement.Apply(Actor,Target,Order,this);
   if(applied&&Order.Action==EmployeeManagement.Command.Wage)EmployeeFeelings.Bond(Actor,Target,WageReactionRules.Relationship(Reaction),WageReactionRules.Social(Reaction));
   else if(applied)EmployeeFeelings.Order(expected,Actor.SimDescription,Target.SimDescription,Order.Action.ToString(),Accepted);
   Bootstrap.Trace("EMPLOYEE_ORDER_APPLIED; action="+Order.Action+"; employee="+employee.SimId+"; result="+applied+"; job="+employee.Job+"; unassigned="+employee.Unassigned);
   return applied;
  }
 }
 internal static class EmployeeZombies
 {
  // 0.38.31 (user, 11/12/2026: «los empleados no deberian poder volverse zombies»): the full moon's temporary
  // zombie (and the freeze that precedes a zombie bite) is lifted from every employee of the business. A
  // permanent zombie hired as such keeps its state.
  public static void Lift(BusinessData b)
  {
   if(b==null)return;
   foreach(StaffData e in b.Employees){
    Sims3.Gameplay.CAS.SimDescription d=e==null?null:Sims3.Gameplay.CAS.SimDescription.Find(e.SimId);Sim sim=d==null?null:d.CreatedSim;
    if(sim==null||sim.HasBeenDestroyed||sim.BuffManager==null)continue;
    foreach(Sims3.Gameplay.ActorSystems.BuffNames buff in new[]{Sims3.Gameplay.ActorSystems.BuffNames.Zombie,Sims3.Gameplay.ActorSystems.BuffNames.ZombieFreeze})
     if(sim.BuffManager.HasElement(buff)){sim.BuffManager.RemoveElement(buff);Bootstrap.Trace("EMPLOYEE_UNZOMBIFIED; employee="+e.SimId+"; buff="+buff);}
   }
  }
 }
 // TS2 Manager Behavior: the coordinating manager walks to the worker and plays the
 // original Assign Job scene (OrderAccept); the duty changes when the scene completes.
 internal static class ManagerOrders
 {
  public static object Queue(Sim manager,Sim worker,StaffJob job)
  {
   if(manager==null||worker==null||manager.InteractionQueue==null)return null;
   EmployeeManagement.Definition assign=new EmployeeManagement.Definition(EmployeeManagement.Command.Assign,job);if(!assign.Available(manager,worker))return null;
   EmployeeOrder order=new EmployeeOrder.Definition(assign.Label(manager,worker)).CreateInstance(worker,manager,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true)as EmployeeOrder;
   if(order==null)return null;order.Order=assign;return manager.InteractionQueue.Add(order)?order:null;
  }
  public static object QueueLemonade(Sim manager,Sim worker,object stand)
  {
   if(manager==null||worker==null||manager.InteractionQueue==null||stand==null)return null;BusinessData b;StaffData e;if(!EmployeeManagement.Context(manager,worker,out b,out e)||EmployeeManagement.Busy(b,e))return null;
   EmployeeOrder order=new EmployeeOrder.Definition(MassageLemonadeText.Text(MassageLemonadeText.SellLemonade)).CreateInstance(worker,manager,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true)as EmployeeOrder;
   if(order==null)return null;order.Stand=stand;return manager.InteractionQueue.Add(order)?order:null;
  }
  public static bool Running(Sim manager,object order){return manager!=null&&order!=null&&manager.CurrentInteraction==order;}
  public static bool Waiting(Sim manager,object order)
  {if(manager==null||order==null||manager.InteractionQueue==null)return false;if(manager.CurrentInteraction==order)return true;foreach(InteractionInstance i in manager.InteractionQueue.InteractionList)if(i==order)return true;return false;}
  public static void Cancel(Sim manager,object order)
  {InteractionInstance action=order as InteractionInstance;if(action!=null&&manager.CurrentInteraction!=action&&Waiting(manager,order))manager.InteractionQueue.CancelInteraction(action,false);}
 }
}
