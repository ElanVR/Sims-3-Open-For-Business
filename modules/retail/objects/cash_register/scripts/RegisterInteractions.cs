using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public sealed class AssignRegister:ImmediateInteraction<Sim,GameObject>
 {
  [DoesntRequireTuning]
  public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,AssignRegister>
  {
   public override string[] GetPath(bool female){return new string[0];}
   protected override string GetInteractionName(Sim sim,GameObject target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar");}
   protected override bool Test(Sim sim,GameObject target,bool autonomous,ref GreyedOutTooltipCallback tooltip){using(BusinessTravel.Assume(sim,target,autonomous))return TestHere(sim,target,autonomous,ref tooltip);}private bool TestHere(Sim sim,GameObject target,bool autonomous,ref GreyedOutTooltipCallback tooltip){return !autonomous&&target is BusinessRegister&&BusinessUI.Valid(sim,Registry.At(target.LotCurrent));}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run()
  {if(BusinessTravel.Defer(Actor,Target,InteractionDefinition,Autonomous))return true;
   try{
    BusinessRegister register=Target as BusinessRegister;BusinessData b=Registry.At(Target.LotCurrent);if(register==null||!BusinessUI.Valid(Actor,b))return false;
    int generation=Bootstrap.Generation;ulong registerId=register.ObjectId.Value;
    object picked=BusinessUI.AssignStaff(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar cajero"),b,null,delegate(ulong id){StaffData s=b.Employee(id);return s!=null&&s.PreferredRegisterId==registerId;},null,null,false);
    StaffData chosen=picked is ulong?b.Employee((ulong)picked):null;
    if(generation!=Bootstrap.Generation||chosen==null||chosen.Quit||!b.Employees.Contains(chosen)||register.HasBeenDestroyed||register.LotCurrent!=Registry.Lot(b)||!BusinessUI.Valid(Actor,b))return false;
    BusinessSession session=Market.Session(b,false);
    if((session!=null&&session.CheckoutReserved(chosen.SimId))||(register.HasCashier&&session!=null&&session.CheckoutReserved(register.CashierSimId))){Bootstrap.Notify(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Espera a que termine el cobro actual antes de cambiar el cajero."),true);return false;}
    foreach(StaffData other in b.Employees)if(other!=chosen&&other.PreferredRegisterId==register.ObjectId.Value){other.PreferredRegisterId=0;if(session!=null)session.ReleaseEmployee(other.SimId);}
    if(register.HasCashier&&register.CashierSimId!=chosen.SimId&&session!=null)session.ReleaseEmployee(register.CashierSimId);
    if(session!=null)session.ReleaseEmployee(chosen.SimId);
    BusinessUI.ReleasePosts(b,chosen.SimId,register);chosen.Job=StaffJob.Cashier;chosen.PreferredRegisterId=register.ObjectId.Value;
    Bootstrap.Notify(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cajero asignado. Atenderá esta caja durante su turno; conserva sus descansos programados."),false);return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("AssignRegister",ex);return false;}
  }
 }
 public sealed class PayAtRegister:ImmediateInteraction<Sim,GameObject>
 {
  [DoesntRequireTuning]
  public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,PayAtRegister>
  {
   protected override string GetInteractionName(Sim sim,GameObject target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pagar por los artículos");}
   protected override bool Test(Sim sim,GameObject target,bool autonomous,ref GreyedOutTooltipCallback tooltip){return !autonomous&&Available(sim,target);}
  }
  // Entering the queue must be possible while Browsing. CanCheckout is the
  // stricter settlement guard and requires a queue that has already begun.
  public static bool Available(Sim sim,GameObject target)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||sim==null||sim.HasBeenDestroyed||target==null||target.HasBeenDestroyed||!(target is BusinessRegister)||sim.LotCurrent!=target.LotCurrent)return false;
   BusinessData business=Registry.At(target.LotCurrent);VisitData visit=Market.Visit(sim,business);
   if(business==null||!Registry.Data.Businesses.Contains(business)||visit==null||visit.Business!=business||visit.Completed||visit.Pending||MixedBusiness.UnpaidItems(visit)<=0)return false;
   return business.Open&&visit.Phase==VisitPhase.Browsing||visit.Phase==VisitPhase.WaitingForCheckout&&(business.Open||business.StaffOnDuty);
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run(){try{if(!Available(Actor,Target))return false;VisitData visit=Market.Visit(Actor,Registry.At(Target.LotCurrent));BusinessSession session=Market.Session(visit.Business,true);CustomerBehaviour.ChooseRegister(visit,Target as BusinessRegister);session.BeginCheckout(visit);if(!visit.Pending)Bootstrap.Notify(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Estás en la cola de cobro. Espera a que haya un cajero disponible."),false);return true;}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PayAtRegister",ex);return false;}}
 }
}
