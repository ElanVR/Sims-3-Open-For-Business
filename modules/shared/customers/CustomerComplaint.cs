using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // 0.40.10 (user, TS2 difference 8): after a rejected sale or after giving up at the register, one customer in ten
 // complains to the owner about the employee. It waits until both are free and never cuts a checkout, a table,
 // a styling or an order of the player; if there is no such moment in an hour the customer forgets it.
 public sealed class CustomerComplaint:OriginalBusinessSocial
 {
  private sealed class Grievance{public double Until;public int Generation;public CustomerComplaint Action;}
  [Persistable(false)]private static readonly Dictionary<VisitData,Grievance> Pending=new Dictionary<VisitData,Grievance>();
  [Persistable(false)]private VisitData Visit;private int Generation;
  [DoesntRequireTuning]public new sealed class Definition:SocialInteractionA.Definition
  {
   public Definition():base("Chat",new string[0],null,false){}
   protected override string GetInteractionName(Sim actor,Sim target,InteractionObjectPair pair){return OFBLocalization.Text("Quejarse");}
   protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){CustomerComplaint action=new CustomerComplaint();action.Init(ref p);return action;}
  }
  private static bool Resents(Sim customer,SimDescription other)
  {
   Relationship relation=Relationship.Get(customer.SimDescription,other,false);if(relation==null||relation.LTR==null)return true;double liking=relation.LTR.Liking;
   return CustomerComplaintRules.Resents(relation.STC!=null&&relation.STC.InNegativeContext?Math.Min(-30,liking):liking,liking);
  }
  private static bool About(VisitData v,SimDescription employee)
  {
   Sim customer=v==null?null:v.Sim;BusinessData b=v==null?null:v.Business;
   if(!Bootstrap.Ready||customer==null||customer.IsSelectable||b==null||!b.Open||b.PublicCommunity||employee==null||employee.SimDescriptionId==b.OwnerSimId)return false;
   if(b.Employee(employee.SimDescriptionId)==null||employee.CreatedSim==null||employee.CreatedSim.IsSelectable||!Resents(customer,employee))return false;
   return CustomerComplaintRules.Complains(RandomUtil.GetInt(0,99));
  }
  public static void Consider(VisitData v,SimDescription employee)
  {
   if(v==null||Pending.ContainsKey(v)||!About(v,employee))return;Grievance g=new Grievance();g.Until=Bootstrap.Now+60;g.Generation=Bootstrap.Generation;Pending[v]=g;
   Bootstrap.Trace("CUSTOMER_COMPLAINT_WAITING; customer="+v.SimId+"; employee="+employee.SimDescriptionId);
  }
  public static void Forget(VisitData v){if(v!=null)Pending.Remove(v);}
  // The complaint is queued or running.
  public static bool Waiting(VisitData v)
  {
   Grievance g;if(v==null||!Pending.TryGetValue(v,out g))return false;if(g.Action==null)return false;
   if(g.Generation==Bootstrap.Generation&&v.Sim!=null&&v.Sim.InteractionQueue!=null){if(v.Sim.CurrentInteraction==g.Action)return true;foreach(InteractionInstance i in v.Sim.InteractionQueue.InteractionList)if(i==g.Action)return true;}
   Pending.Remove(v);return false;
  }
  private static Sim Listener(BusinessSession session,Sim customer)
  {
   Sim owner=session==null||session.Business==null?null:Registry.Owner(session.Business);
   if(owner==null||owner==customer||owner.HasBeenDestroyed||owner.LotCurrent!=session.Lot||owner.IsSleeping||owner.InteractionQueue==null||!owner.SimDescription.TeenOrAbove||owner.Posture is Sims3.Gameplay.ActorSystems.SittingPosture)return null;
   ulong id=owner.SimDescription.SimDescriptionId;if(session.CheckoutReserved(id)||RestaurantFlow.ReservedWorker(id)||SalonService.ReservedWorker(id))return null;
   // Only idle or doing something autonomous: an order of the player is never interrupted.
   foreach(InteractionInstance i in owner.InteractionQueue.InteractionList)if(!i.Autonomous||i is SocialInteraction)return null;
   return Resents(customer,owner.SimDescription)?owner:null;
  }
  private static bool Push(VisitData v,Grievance g,Sim owner)
  {
   CustomerComplaint action=new Definition().CreateInstance(owner,v.Sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true)as CustomerComplaint;if(action==null)return false;
   action.Visit=v;action.Generation=Bootstrap.Generation;if(!v.Sim.InteractionQueue.Add(action))return false;
   g.Action=action;Bootstrap.Trace("CUSTOMER_COMPLAINT_QUEUED; customer="+v.SimId+"; owner="+owner.SimDescription.SimDescriptionId);return true;
  }
  // Browsing customers only, between two of their own actions.
  public static bool Launch(BusinessSession session,VisitData v,double now)
  {
   Grievance g;if(!Pending.TryGetValue(v,out g))return false;if(g.Action!=null)return Waiting(v);
   if(g.Generation!=Bootstrap.Generation||now>=g.Until){Pending.Remove(v);return false;}
   if(v.Phase!=VisitPhase.Browsing||v.DiningParty!=null||v.Pending||v.AdmissionPending||SalonOffers.Owns(v)||BusinessSession.HasPendingInteraction(v.Sim))return false;
   Sim owner=Listener(session,v.Sim);return owner!=null&&Push(v,g,owner);
  }
  public static bool AfterQueue(BusinessSession session,VisitData v)
  {
   Forget(v);ulong register=CustomerBehaviour.Brain(v).QueueRegister;BusinessRegister counter=null;if(session==null||session.Lot==null||register==0)return false;
   foreach(BusinessRegister r in session.Lot.GetObjects<BusinessRegister>())if(r.ObjectId.Value==register)counter=r;
   if(counter==null||!counter.HasCashier||!About(v,SimDescription.Find(counter.CashierSimId)))return false;
   Sim owner=Listener(session,v.Sim);if(owner==null)return false;
   Grievance g=new Grievance();g.Until=Bootstrap.Now+60;g.Generation=Bootstrap.Generation;Pending[v]=g;if(Push(v,g,owner))return true;Pending.Remove(v);return false;
  }
  protected override bool Run()
  {
   VisitData v=Visit;int generation=Generation;
   try{
    if(v==null||generation!=Bootstrap.Generation||!Bootstrap.Ready||v.Business==null||Target==null)return false;
    bool accepted=CustomerComplaintRules.Accepted(Registry.Talents(Target.SimDescription.SimDescriptionId).Badge(BadgeKind.Sales));
    if(!OriginalScene((Actor.SimDescription.Child?"ComplainChild":"Complain")+(accepted?"Accept":"Reject"))||generation!=Bootstrap.Generation)return false;
    Relationship relation=Relationship.Get(Actor,Target,true);if(relation!=null&&relation.LTR!=null)relation.LTR.UpdateLiking(CustomerComplaintRules.Relationship(accepted));
    CustomerReview.Change(v,CustomerComplaintRules.Loyalty(accepted));
    Bootstrap.Trace("CUSTOMER_COMPLAINT; customer="+v.SimId+"; accepted="+accepted);return true;
   }finally{Forget(v);}
  }
 }
}
