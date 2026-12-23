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
  public EmployeeManagement.Definition Order;public int Wage=-1;public BusinessUniformData Uniform;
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
   if(EmployeeManagement.Busy(b,e)){Bootstrap.Notify(actor,OFBLocalization.Text("Espera a que termine el servicio para cambiar las tareas de este empleado."),false);return true;}
   EmployeeOrder order=new Definition(definition.Label(actor,target)).CreateInstance(target,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true)as EmployeeOrder;
   if(order==null)return false;order.Order=definition;return actor.InteractionQueue.Add(order);
  }

  protected override bool Run()
  {
   BusinessData b;StaffData e;if(Order==null||!Order.Available(Actor,Target)||!EmployeeManagement.Context(Actor,Target,out b,out e)||EmployeeManagement.Busy(b,e))return false;
   BusinessData expected=b;StaffData employee=e;int generation=Bootstrap.Generation;
   bool done=OriginalScene(delegate{
    if(!EmployeeManagement.Context(Actor,Target,out b,out e)||b!=expected||e!=employee||EmployeeManagement.Busy(b,e))return null;
    EmployeeManagement.Command action=Order.Action;
    if(action==EmployeeManagement.Command.Wage){string value=StringInputDialog.Show(OFBLocalization.Text("Cambiar salario"),OFBLocalization.Text("Salario por hora en simoleones"),e.HourlyWage.ToString(),true,6);int amount;if(value==null||!int.TryParse(value,out amount))return null;Wage=BusinessRules.ClampWage(amount);return Wage>=e.HourlyWage?"WagePositiveAppreciative":"WageNegativeDisappointed";}
    if(action==EmployeeManagement.Command.Fire){if(!TwoButtonDialog.Show(OFBLocalization.Text("¿Despedir a {0} y liquidar su salario pendiente?",Target.FullName),OFBLocalization.Text("Despedir"),OFBLocalization.Text("Cancelar")))return null;return "FireAngry";}
    if(action==EmployeeManagement.Command.Uniform){Uniform=BusinessUniformDialog.Show(Actor,Target,b,e);if(Uniform==null)return null;return "OrderAccept";}
    if(action==EmployeeManagement.Command.Assign||action==EmployeeManagement.Command.RemoveUniform)return "OrderAccept";
    if(action==EmployeeManagement.Command.Demote)return "Demote";
    if(action==EmployeeManagement.Command.Home)return "GoHome";
    if(action==EmployeeManagement.Command.Resume)return EmployeeNeeds.MustStop(Target,b,e,Bootstrap.Now)?"ResumeReject":"ResumeAccept";
    return "Appreciate";
   },null);
   if(!done||generation!=Bootstrap.Generation||!EmployeeManagement.Context(Actor,Target,out b,out e)||b!=expected||e!=employee||EmployeeManagement.Busy(b,e))return false;
   return EmployeeManagement.Apply(Actor,Target,Order,this);
  }
 }
}
