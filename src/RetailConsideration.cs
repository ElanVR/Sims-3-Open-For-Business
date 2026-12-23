using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Autonomy;
namespace Elanvr.OpenForBusiness
{
 // A selected item is an intention. Only a positioned browse or its linked
 // sales conversation owns a live purchase decision. None of this survives load.
 public static class RetailConsideration
 {
  private sealed class State
  {public VisitData Visit;public StockData Stock;public Receipt Receipt;public InteractionInstance Owner,Receiver,Context;public int Generation,Bonus;public bool Ready;public double Last;}
  private static readonly Dictionary<VisitData,State> Active=new Dictionary<VisitData,State>();
  private static bool Live(State s)
  {return s!=null&&Bootstrap.Ready&&s.Generation==Bootstrap.Generation&&s.Visit.Receipt==s.Receipt&&!s.Visit.Completed&&s.Visit.Business!=null&&s.Visit.Business.Open&&s.Visit.Phase==VisitPhase.Browsing&&s.Visit.Stock==s.Stock&&s.Stock!=null&&s.Stock.Available&&s.Stock.Display!=null&&!s.Stock.Display.HasBeenDestroyed&&s.Visit.Sim!=null&&!s.Visit.Sim.HasBeenDestroyed&&s.Visit.Sim.LotCurrent==s.Stock.Display.LotCurrent;}
  public static bool Considering(VisitData visit)
  {State s;if(visit==null||!Active.TryGetValue(visit,out s)||!Live(s)||!s.Ready)return false;InteractionInstance current=visit.Sim.CurrentInteraction;return s.Receiver==null?(current==s.Owner||current==s.Context):current==s.Receiver;}
  public static bool Begin(VisitData visit,StockData stock,InteractionInstance owner)
  {
   if(visit==null||stock==null||owner==null||visit.Sim==null||visit.Stock!=stock)return false;
   InteractionInstance context=visit.Sim.CurrentInteraction;
   // The exposed-car command runs Browse inline; keep that specific parent
   // as the native queue context while the child owns its own cleanup.
   if(context!=owner&&!(context is BuyDisplayCar&&owner is Browse&&context.Target==stock.Display))return false;
   State probe=new State{Visit=visit,Stock=stock,Receipt=visit.Receipt,Generation=Bootstrap.Generation};if(!Live(probe))return false;State s;
   if(!Active.TryGetValue(visit,out s)||!Live(s)||s.Owner!=owner){CustomerBrain b=CustomerBehaviour.Brain(visit);b.NewProduct(CustomerBehaviour.OfferedPrice(visit,stock),stock.Value);s=new State{Visit=visit,Stock=stock,Receipt=visit.Receipt,Owner=owner,Generation=Bootstrap.Generation};Active[visit]=s;}
   s.Context=context;s.Receiver=null;s.Ready=true;s.Last=Bootstrap.Now;
   if(!Live(s))return false;
   CustomerBehaviour.Interest(visit,stock,false);
   if(s.Bonus!=0){CustomerBrain brain=CustomerBehaviour.Brain(visit);brain.Interest=CustomerRules.ClampSocialInterest(brain.Interest+s.Bonus);s.Bonus=0;}
   CustomerIndicators.Refresh(visit);Trace(s,"begin");return true;
  }
  public static void Advance(VisitData visit,StockData stock,InteractionInstance owner)
  {
   State s;if(!Active.TryGetValue(visit,out s)||s.Owner!=owner||s.Stock!=stock||!Considering(visit))return;
   CustomerBrain brain=CustomerBehaviour.Brain(visit);double now=Bootstrap.Now;brain.BrowseMinutes+=Math.Max(0,now-s.Last);s.Last=now;brain.BrowseCycles++;CustomerBehaviour.Interest(visit,stock,true);if(brain.Interest<=0)brain.EmptyCycles++;CustomerIndicators.Refresh(visit);
  }
  public static void End(VisitData visit,InteractionInstance owner)
  {State s;if(visit==null||!Active.TryGetValue(visit,out s)||s.Owner!=owner)return;Active.Remove(visit);CustomerIndicators.Hide(visit);if(s.Generation==Bootstrap.Generation&&visit.Receipt==s.Receipt&&visit.Stock==s.Stock){CustomerBrain brain=CustomerBehaviour.Brain(visit);if(!brain.DecisionRecorded){brain.NewProduct(0,0);if(!brain.NeedsHelp)visit.Stock=null;}}Trace(s,"end");}
  public static void BeginSales(VisitData visit,InteractionInstance seller,InteractionInstance receiver)
  {State s;if(visit==null)return;if(!Active.TryGetValue(visit,out s)||!Live(s)){s=new State{Visit=visit,Stock=visit.Stock,Receipt=visit.Receipt,Generation=Bootstrap.Generation};Active[visit]=s;}s.Owner=seller;s.Receiver=receiver;s.Ready=false;CustomerIndicators.Hide(visit);Trace(s,"sales-route");}
  public static void SalesReady(VisitData visit,InteractionInstance seller)
  {State s;if(visit!=null&&Active.TryGetValue(visit,out s)&&s.Owner==seller&&Live(s)){s.Ready=true;CustomerIndicators.Refresh(visit);Trace(s,"sales-ready");}}
  public static bool HasDecision(VisitData visit,InteractionInstance owner)
  {State s;return visit!=null&&Active.TryGetValue(visit,out s)&&Live(s)&&s.Owner==owner&&CustomerBehaviour.Brain(visit).Interest>=0;}
  public static void Adjust(VisitData visit,StockData stock,InteractionInstance owner,int points)
  {
   State s;if(Active.TryGetValue(visit,out s)&&Live(s)&&s.Owner!=owner)return;if(s!=null&&Live(s)&&s.Ready&&CustomerBehaviour.Brain(visit).Interest>=0){CustomerBrain brain=CustomerBehaviour.Brain(visit);brain.Interest=CustomerRules.ClampSocialInterest(brain.Interest+points);return;}
   if(owner==null)return;
   s=new State{Visit=visit,Stock=stock,Receipt=visit.Receipt,Generation=Bootstrap.Generation,Owner=owner,Bonus=points};Active[visit]=s;
  }
  public static InteractionInstance CreateBrowse(StockData stock,Sim sim,InteractionPriority priority)
  {
   if(stock==null||stock.Display==null||sim==null)return null;
   InteractionDefinition definition=stock.Pets?(InteractionDefinition)new PetShopBrowse.Definition(stock):stock.Clothing?(InteractionDefinition)new ClothingBrowse.Definition(stock):new Browse.Definition(stock);
   return definition.CreateInstance(stock.Display,sim,priority,false,true);
  }
  public static bool Continue(VisitData visit,StockData stock,InteractionInstance owner,int bonus)
  {
   if(visit==null||visit.Sim==null||stock==null||!stock.Available||visit.Completed||!visit.Business.Open||visit.Phase!=VisitPhase.Browsing)return false;
   State previous;Active.TryGetValue(visit,out previous);if(previous!=null&&Live(previous)&&previous.Owner!=owner)return false;
   InteractionInstance next=CreateBrowse(stock,visit.Sim,new InteractionPriority(InteractionPriorityLevel.UserDirected));
   if(next==null)return false;
   State s=previous!=null&&Live(previous)?previous:new State{Visit=visit,Stock=stock,Receipt=visit.Receipt,Generation=Bootstrap.Generation};s.Owner=next;s.Receiver=null;s.Ready=false;s.Bonus+=bonus;Active[visit]=s;CustomerIndicators.Hide(visit);
   bool queued=visit.Sim.InteractionQueue.PushAsContinuation(next,true);if(!queued)End(visit,next);else Trace(s,"resume-route");return queued;
  }
  public static void SuspendForFitting(VisitData visit,InteractionInstance owner)
  {State s;if(visit!=null&&Active.TryGetValue(visit,out s)&&Live(s)&&s.Owner==owner){s.Owner=null;s.Context=null;s.Receiver=null;s.Ready=false;CustomerIndicators.Hide(visit);Trace(s,"fitting");}}
  public static bool OwnsSales(VisitData visit,InteractionInstance owner)
  {State s;return visit!=null&&Active.TryGetValue(visit,out s)&&s.Generation==Bootstrap.Generation&&s.Receipt==visit.Receipt&&s.Owner==owner;}
  public static void Forget(VisitData visit){if(visit!=null)Active.Remove(visit);}
  public static void Stop(){Active.Clear();}
  private static void Trace(State s,string phase)
  {Bootstrap.Trace("RETAIL_CONSIDERATION; phase="+phase+"; customer="+s.Visit.SimId+"; product="+(s.Stock==null?"none":s.Stock.Name)+"; ready="+s.Ready+"; owner="+(s.Owner==null?"none":s.Owner.GetType().Name));}
 }
}
