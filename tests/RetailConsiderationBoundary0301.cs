// Explicit native boundary for RetailConsideration/CustomerIndicators tests.
// Full production helper, UI guard and CustomerBrain/CustomerRules are compiled.
// This boundary records native meter operations; it does not render a meter.
using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;

namespace Sims3.Gameplay.Interactions
{
 public class InteractionInstance { public object Target; }
 public abstract class InteractionDefinition{public abstract InteractionInstance CreateInstance(object target,Sim actor,Sims3.Gameplay.Autonomy.InteractionPriority p,bool autonomous,bool cancellable);}
 public class InteractionQueue
 {
  public bool Succeeds=true; public readonly List<InteractionInstance> Items=new List<InteractionInstance>();
  public bool PushAsContinuation(InteractionInstance next,bool immediate){Items.Add(next);return Succeeds;}
 }
}
namespace Sims3.Gameplay.Autonomy
{
 public enum InteractionPriorityLevel { Autonomous,UserDirected }
 public struct InteractionPriority { public InteractionPriority(InteractionPriorityLevel p){} }
}
namespace Sims3.Gameplay.Abstracts
{
 public class GameObject
 {
  public bool HasBeenDestroyed; public object LotCurrent;
  public object GetThumbnailKey(){return this;}
  public void Destroy(){HasBeenDestroyed=true;}
 }
}
namespace Sims3.Gameplay.Actors
{
 public class Sim:Sims3.Gameplay.Abstracts.GameObject
 {
  public InteractionInstance CurrentInteraction;
  public InteractionQueue InteractionQueue=new InteractionQueue();
  public Sims3.Gameplay.Core.ProgressMeter ProgressMeter;
  public Sims3.Gameplay.ThoughtBalloons.ThoughtBalloonManager ThoughtBalloonManager=new Sims3.Gameplay.ThoughtBalloons.ThoughtBalloonManager();
 }
}
namespace Sims3.Gameplay.Core
{
 public static class Cheats { public static bool sHeadlineEffectsHidden; }
 public class ProgressMeter:Sims3.Gameplay.Abstracts.GameObject
 {
  public enum GlowType { None,Strong }
  public float Value; public static int Shows,Hides;
  public static void ShowProgressMeterBase(Sim sim,float value,GlowType glow,string custom)
  {Shows++;if(sim.ProgressMeter==null)sim.ProgressMeter=new ElanvrBusinessDecisionMeter();sim.ProgressMeter.Value=value;}
  public static void HideProgressMeter(Sim sim,bool effect){Hides++;sim.ProgressMeter.Destroy();sim.ProgressMeter=null;}
 }
 public class ElanvrBusinessDecisionMeter:ProgressMeter { public void EnsureGlyph(){} }
}
namespace Sims3.Gameplay.ThoughtBalloons
{
 public class ThoughtBalloonManager
 {
  public int Shown; public class BalloonData{public BalloonData(object key){}}
  public void ShowBalloon(BalloonData data){Shown++;}
 }
}
namespace Sims3.SimIFace { public class ResetException:Exception{} }
namespace Sims3.Gameplay
{
 public static class Queries
 {public static T[] GetObjects<T>(){return new T[0];}}
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{public class PurchaseInterestGlyph:Sims3.Gameplay.Abstracts.GameObject{}}

namespace Elanvr.OpenForBusiness
{
 public class Receipt{}
 public enum VisitPhase { Arriving,Browsing,WaitingForCheckout,Served,Leaving }
 public class BusinessData {public bool Open=true;}
 public class StockData
 {public bool Pets;
  public bool Available=true,Clothing;public int Price=100,Value=100;public string Name="sample";
  public Sims3.Gameplay.Abstracts.GameObject Display=new Sims3.Gameplay.Abstracts.GameObject();
 }
 public class DiningParty {public Sims3.Gameplay.Abstracts.GameObject Podium;}
 public class VisitData
 {
  public Sim Sim;public StockData Stock;public BusinessData Business=new BusinessData();
  public Receipt Receipt=new Receipt();public CustomerBrain Shopping=new CustomerBrain();
  public bool Completed;public ulong SimId;public VisitPhase Phase=VisitPhase.Browsing;public DiningParty DiningParty;
 }
 public static class Bootstrap
 {
  public static bool Ready=true;public static int Generation,Errors;public static double Now;
  public static readonly List<string> Traces=new List<string>();
  public static void Trace(string text){Traces.Add(text);}
  public static void Error(string text,Exception error){Errors++;}
 }
 public static class CustomerBehaviour
 {
  public static int Initializations,Advances;public static StockData LastStock;
  public static CustomerBrain Brain(VisitData visit){return visit.Shopping;}
  public static int OfferedPrice(VisitData visit,StockData stock){return stock.Price;}
  // Deterministic collaborator: production CustomerRules are compiled, while
  // this isolates ownership/timing from random motives and live world state.
  public static void Interest(VisitData visit,StockData stock,bool advance)
  {LastStock=stock;if(visit.Shopping.Interest<0){visit.Shopping.Interest=20;Initializations++;}else if(advance){visit.Shopping.Interest+=5;Advances++;}}
 }
 public static class BusinessRules{public static int[] CustomerCaps=new int[11];}
 public static class PurchaseInterestDiagnostics
 {
  public static int ForeignBlocked,Shown,Dining,Hidden;public static void Failure(string text){throw new Exception(text);}
 }
 public static class RestaurantCustomers {public static bool Active;public static object Considering(VisitData visit){return Active?new object():null;}}
 public static class TicketAdmission {public static bool Active;public static bool Considering(VisitData visit){return Active;}}
 public static class SalonBrowsing {public static bool Active;public static bool Considering(VisitData visit){return Active;}}
 public class PetShopBrowse:InteractionInstance
 {
  public class Definition:InteractionDefinition
  {readonly StockData Stock;public Definition(StockData stock){Stock=stock;}public override InteractionInstance CreateInstance(object t,Sim a,Sims3.Gameplay.Autonomy.InteractionPriority p,bool auto,bool cancel){return Browse.FailCreate?null:new PetShopBrowse{Target=Stock.Display};}}
 }
 public class BuyDisplayCar:InteractionInstance{}
 public class Browse:InteractionInstance
 {
  public static bool FailCreate;
  public class Definition:InteractionDefinition
  {
   readonly StockData Stock;public Definition(StockData stock){Stock=stock;}
   public override InteractionInstance CreateInstance(object target,Sim actor,Sims3.Gameplay.Autonomy.InteractionPriority p,bool autonomous,bool cancellable)
   {return FailCreate?null:new Browse{Target=Stock.Display};}
  }
 }
 public class ClothingBrowse:InteractionInstance
 {
  public class Definition:InteractionDefinition
  {
   readonly StockData Stock;public Definition(StockData stock){Stock=stock;}
   public override InteractionInstance CreateInstance(object target,Sim actor,Sims3.Gameplay.Autonomy.InteractionPriority p,bool autonomous,bool cancellable)
   {return Browse.FailCreate?null:new ClothingBrowse{Target=Stock.Display};}
  }
 }
}
