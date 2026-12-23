using System;
using System.Collections.Generic;
using System.Text;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 // Passive observations only. The unified debug sink owns activation and I/O.
 // These hooks never start transactions, schedule tasks or change game state.
 public static class CheckoutDiagnostics
 {
  public static bool Enabled{get{return OFBDebug.Enabled;}}
  private delegate void DiagnosticAction();
  private static void Observe(string step,DiagnosticAction action)
  {if(!Enabled)return;try{action();}catch(Exception ex){try{Bootstrap.Trace("CHECKOUT_OBSERVER_ERROR; step="+step+"; exception="+ex);}catch{}}}
  public static void Begin(CheckoutCycle cycle)
  {Observe("Begin",delegate{
   if(cycle==null)return;Step(cycle,"Begin");int index=0;
   foreach(BasketItem item in cycle.Items)if(item!=null){GameObject obj=item.Object;Bootstrap.Trace("CHECKOUT_ITEM; buyer="+cycle.Visit.SimId+"; item="+(index++)+"; price="+item.Price+"; original="+(obj==null?"none":obj.GetType().FullName+"/"+obj.ObjectId));}
  });}
  public static void Step(CheckoutCycle cycle,string stage)
  {Observe("Step",delegate{if(cycle!=null)Bootstrap.Trace("CHECKOUT_STEP; buyer="+(cycle.Visit==null?0:cycle.Visit.SimId)+"; register="+(cycle.Register==null?"none":cycle.Register.ObjectId.ToString())+"; stage="+stage+"; generation="+cycle.Generation+"; "+Pair(cycle));});}
  public static void Scene(Sim buyer,string step)
  {Observe("Scene",delegate{Bootstrap.Trace("CHECKOUT_SCENE_OBSERVED; step="+step+"; buyer{"+Actor(buyer)+"}");});}
  public static void Trade(VisitData visit,int price,int buyerBefore,int buyerAfter,int sellerBefore,int sellerAfter)
  {Observe("Trade",delegate{
   if(visit==null)return;CheckoutCycle cycle=visit.CheckoutCycle;bool moved=cycle!=null;int index=0;
   if(cycle!=null)foreach(BasketItem item in cycle.Items){GameObject obj=item==null?null:item.Object;string detail;bool arrived=GoodsArrived(visit,obj,out detail);if(!arrived)moved=false;Bootstrap.Trace("CHECKOUT_ITEM_TRANSFER; buyer="+visit.SimId+"; item="+(index++)+"; original="+(obj==null?"none":obj.GetType().FullName+"/"+obj.ObjectId)+"; "+detail);}
   Bootstrap.Trace("CHECKOUT_COMMIT; buyer="+visit.SimId+"; price="+price+"; buyerBefore="+buyerBefore+"; buyerAfter="+buyerAfter+"; sellerBefore="+sellerBefore+"; sellerAfter="+sellerAfter+"; buyerDelta="+(buyerBefore-buyerAfter)+"; sellerDelta="+(sellerAfter-sellerBefore)+"; originalGoodsTransferred="+moved+"; receipt="+visit.Completed);
  });}
  private static bool GoodsArrived(VisitData visit,GameObject obj,out string detail)
  {
   bool destroyed=obj==null||obj.HasBeenDestroyed;
   Sim buyer=visit==null?null:visit.Sim;
   bool personal=!destroyed&&buyer!=null&&buyer.Inventory!=null&&buyer.Inventory.Contains(obj);
   SharedFamilyInventory shared=buyer==null||buyer.Household==null?null:buyer.Household.SharedFamilyInventory;
   bool familyOwner=shared!=null&&!shared.HasBeenDestroyed&&shared.OwnerHousehold==buyer.Household;
   bool family=!destroyed&&familyOwner&&shared.Inventory!=null&&shared.Inventory.Contains(obj);
   // ParentInventory cannot identify out-of-world household merchandise
   // without ItemComp. Inspect exact references in the buyer's native containers.
   detail="destroyed="+destroyed+"; personalContains="+personal+"; familyContains="+family+"; familyOwner="+familyOwner+"; destination="+(personal?"personal":family?"family":"missing");
   return !destroyed&&(personal||family);
  }
  public static void Released(CheckoutCycle cycle)
  {Observe("Released",delegate{if(cycle!=null)Bootstrap.Trace("CHECKOUT_RELEASE; buyer="+(cycle.Visit==null?0:cycle.Visit.SimId)+"; stage="+cycle.Stage+"; result="+cycle.Result+"; evidence="+cycle.Evidence+"; "+Pair(cycle));});}
  private static string Actor(Sim sim)
  {
   if(sim==null||sim.HasBeenDestroyed)return "missing";
   InteractionInstance action=sim.CurrentInteraction;
   return "id="+sim.SimDescription.SimDescriptionId+",name="+sim.SimDescription.FullName+",action="+Action(action)+",sync="+sim.SynchronizationLevel+",target="+(sim.SynchronizationTarget==null?"none":sim.SynchronizationTarget.ObjectId.ToString())+",exit="+sim.ExitReason+",position="+sim.Position+",carry="+(sim.CarryStateMachine==null?"none":sim.CarryStateMachine.Name)+",queue="+Queue(sim);
  }
  private static string Action(InteractionInstance action)
  {return action==null?"none":action.GetType().FullName+"[priority="+action.GetPriority()+",autonomous="+action.Autonomous+",cancellable="+action.CancellableByPlayer+"]";}
  private static string Queue(Sim sim)
  {
   if(sim.InteractionQueue==null)return "missing";
   List<string> actions=new List<string>();
   foreach(InteractionInstance action in sim.InteractionQueue.InteractionList){if(action==sim.CurrentInteraction)continue;actions.Add(Action(action));}
   return String.Join("|",actions.ToArray());
  }
  public static string Snapshot(Lot lot)
  {
   if(!Enabled)return "";
   StringBuilder text=new StringBuilder("SNAPSHOT; passive=true; ready="+Bootstrap.Ready+"; generation="+Bootstrap.Generation+"; registryBusinesses="+Registry.Data.Businesses.Count+"; lot="+(lot==null?"none":lot.LotId.ToString())+"\n");
   foreach(string graph in new string[]{"ElanvrOFBCheckoutNovice","ElanvrOFBCheckoutNoviceChild","ElanvrOFBCheckoutTrained","ElanvrOFBCheckoutTrainedChild","ElanvrOFBCarryShoppingBag","social_askFor"}){
    ResourceKey key=new ResourceKey(ResourceUtils.HashString64(graph),0x02D5DF13,0);
    text.AppendLine("CHECKOUT_RESOURCE; name="+graph+"; key="+key+"; exists="+World.ResourceExists(key));
   }
   if(lot==null)return text.ToString();
   BusinessData business=Registry.At(lot);
   text.AppendLine("BUSINESS; registered="+(business!=null)+(business==null?"":"; open="+business.Open+"; staffOnDuty="+business.StaffOnDuty));
   foreach(BusinessRegister register in lot.GetObjects<BusinessRegister>())text.AppendLine("REGISTER; id="+register.ObjectId+"; parent="+(register.Parent==null?"none":register.Parent.GetType().FullName)+"; cashierId="+register.CashierSimId+"; position="+register.Position+"; destroyed="+register.HasBeenDestroyed);
   foreach(Sim sim in lot.GetSims()){WorkRegister work=sim.CurrentInteraction as WorkRegister;text.AppendLine("SIM; "+Actor(sim)+"; workReady="+(work!=null&&work.Ready));}
   foreach(BusinessSession session in Market.Sessions)if(session.Lot==lot&&!session.SituationExited)foreach(VisitData visit in session.Customers)text.AppendLine("VISITOR; id="+visit.SimId+"; phase="+visit.Phase+"; activity="+visit.Activity+"; completedServices="+visit.CompletedActivities+"; admission="+visit.AdmissionAccepted+"; basket="+visit.BasketCount+"; pending="+visit.Pending+"; paid="+visit.Completed+"; register="+visit.RegisterId+"; cashier="+visit.CashierSimId+"; patience="+CustomerBehaviour.Brain(visit).QueuePatience+"; abandoning="+CustomerBehaviour.Brain(visit).Abandoning+"; queueRegister="+CustomerBehaviour.Brain(visit).QueueRegister+"; failures="+visit.CheckoutFailures+"; cycle="+(visit.CheckoutCycle==null?"none":visit.CheckoutCycle.Stage+"; result="+visit.CheckoutCycle.Result+"; "+visit.CheckoutCycle.Evidence));
   return text.ToString();
  }
  private static string Pair(CheckoutCycle cycle){return "customer{"+Actor(cycle.Buyer)+"}; cashier{"+Actor(cycle.Cashier)+"}; owns="+cycle.OwnsVisit;}
  public static void Shutdown(){}
 }
}
