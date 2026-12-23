// Temporary integration-test add-on. Loaded only while the local runner is
// active. It never saves, operates only in its named copied save, and exercises
// production pickup/queue/checkout against the real TS3 simulator.
using System;
using System.Collections.Generic;
using System.Reflection;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.GameEntry;

[assembly:Tunable]
[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]
namespace Elanvr.OFBAutomation
{
 public static class Driver
 {
  [Tunable] private static bool kEnabled=false;
  public const string SaveName="__FIXTURE__";
  private static readonly List<string> Lines=new List<string>();
  private static bool sStarted,sDone;
  static Driver(){World.OnWorldLoadFinishedEventHandler+=Loaded;World.OnStartupAppEventHandler+=Startup;Log("ASSEMBLY_INITIALIZED; fixture="+SaveName);Checkpoint("ASSEMBLY_INITIALIZED");}
  private static void Startup(object sender,EventArgs args){Log("BOOT; fixture="+SaveName+"; tuning="+kEnabled);Checkpoint("BOOT");Simulator.AddObject(new LoadTask());}
  public static bool TestWorld {get{string name=GameStates.LoadFileName;if(name==null)return false;name=name.Replace('\\','/');name=name.Substring(name.LastIndexOf('/')+1);return name.Equals(SaveName,StringComparison.OrdinalIgnoreCase)||name.Equals(SaveName.Substring(0,SaveName.Length-6),StringComparison.OrdinalIgnoreCase);}}
  // The embedded laboratory build invokes this after production initialization,
  // avoiding dependency on the separate assembly's tunable/startup event timing.
  public static void OnFixtureReady(){Loaded(null,EventArgs.Empty);}
  public static void Log(string line){if(Lines.Count<300)Lines.Add(DateTime.UtcNow.Ticks.ToString()+"; "+line);if(Bootstrap.Ready)Bootstrap.Trace("LAB; "+line);}
  private static void Checkpoint(string stage){uint file=0;try{Simulator.CreateScriptErrorFile(ref file);Simulator.AppendToScriptErrorFile(file,("<?xml version=\"1.0\"?><OFB_AutomationProgress fixture=\""+SaveName+"\" stage=\""+stage+"\" />\0").ToCharArray());}catch{}finally{if(file!=0)Simulator.CloseScriptErrorFile(file);}}
  private static void Loaded(object sender,EventArgs args){Log("WORLD_EVENT; name="+GameStates.LoadFileName+"; matches="+TestWorld);Checkpoint(TestWorld?"FIXTURE_LOADED":"OTHER_WORLD_LOADED");if(!TestWorld||sStarted)return;sStarted=true;Log("WORLD_LOADED; name="+GameStates.LoadFileName);Simulator.AddObject(new ProbeTask());}
  public static void Finish(string result,string detail)
  {
   if(sDone)return;sDone=true;Log("RESULT; "+result+"; "+detail);if(TestWorld)Log("NATIVE_QUIT_SCHEDULED; save=false");
   uint file=0;try{Simulator.CreateScriptErrorFile(ref file);string body=String.Join("\n",Lines.ToArray()).Replace("&","&amp;").Replace("<","&lt;").Replace(">","&gt;");Simulator.AppendToScriptErrorFile(file,("<?xml version=\"1.0\"?><OFB_Automation fixture=\""+SaveName+"\" result=\""+result+"\">"+body+"</OFB_Automation>\0").ToCharArray());}finally{if(file!=0)Simulator.CloseScriptErrorFile(file);}
   // Unsaved test changes are disposable. Never quit an unrelated save.
   if(TestWorld)Simulator.AddObject(new QuitTask());
  }
  [Persistable(false)] private sealed class LoadTask:Sims3.SimIFace.Task
  {
   private readonly DateTime Deadline=DateTime.UtcNow.AddMinutes(5);private DateTime Next;
   public override void Simulate()
   {
    if(sStarted||sDone){Simulator.DestroyObject(ObjectId);return;}
    if(DateTime.UtcNow<Next)return;Next=DateTime.UtcNow.AddSeconds(1);
    if(DateTime.UtcNow>Deadline){Finish("BLOCKED","Main menu/save did not become available");Simulator.DestroyObject(ObjectId);return;}
    try{
     PropertyInfo prop=typeof(GameStates).GetProperty("IsInMainMenuState",BindingFlags.NonPublic|BindingFlags.Static);
     if(prop==null){Finish("BLOCKED","Native main-menu state property unavailable");Simulator.DestroyObject(ObjectId);return;}
     if(!(bool)prop.GetValue(null,null)||Responder.Instance==null||Responder.Instance.MainMenuModel==null)return;
     SaveGameMetadata metadata=new SaveGameMetadata();metadata.mSaveFile=SaveName;
     Responder.Instance.MainMenuModel.GetSaveFileDetails(ref metadata);
     Log("LOAD_REQUEST; "+SaveName);Checkpoint("LOAD_REQUEST");
     bool accepted=Responder.Instance.MainMenuModel.LoadAndTransitionToSaveGame(SaveName,metadata);
     if(!accepted)Finish("BLOCKED","Native load rejected the copied fixture");
     Simulator.DestroyObject(ObjectId);
    }catch(Exception ex){Finish("ERROR",ex.ToString());Simulator.DestroyObject(ObjectId);}
   }
  }
  [Persistable(false)] private sealed class QuitTask:Sims3.SimIFace.Task
  {
   // Give the external archiver time to preserve evidence before world quit:
   // this installation removes ScriptError files during its exit sequence.
   private readonly DateTime Earliest=DateTime.UtcNow.AddSeconds(60);
   public override void Simulate(){if(DateTime.UtcNow<Earliest)return;Simulator.DestroyObject(ObjectId);if(TestWorld){Log("NATIVE_QUIT_REQUEST");GameStates.TransitionToGameStateQuitNoCheck();}}
  }
  [Persistable(false)] private sealed class ProbeTask:Sims3.SimIFace.Task
  {
   private readonly DateTime Deadline=DateTime.UtcNow.AddMinutes(15);private DateTime Next;
   private BusinessData Business;private Lot Lot;private BusinessSession Session;private Sim Owner,Customer;
   private VisitData Visit;private int Passed;private bool WorkQueued,TravelQueued;
   private readonly List<ulong> Used=new List<ulong>();
   public override void Simulate()
   {
    if(sDone||!TestWorld){Simulator.DestroyObject(ObjectId);return;}
    if(DateTime.UtcNow<Next)return;Next=DateTime.UtcNow.AddSeconds(1);
    if(DateTime.UtcNow>Deadline){Finish("INCONCLUSIVE","15-minute real-time deadline; purchases="+Passed);Simulator.DestroyObject(ObjectId);return;}
    if(!Bootstrap.Ready||!GameStates.IsLiveState)return;
    try{Step();}catch(ResetException){throw;}catch(Exception ex){Finish("ERROR",ex.ToString());}
   }
   private void Step()
   {
    Sims3.Gameplay.Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Normal,Sims3.Gameplay.Gameflow.SetGameSpeedContext.User);
    if(Business==null){
     Log("REGISTRY; businesses="+Registry.Data.Businesses.Count+"; stock="+Registry.Data.Stock.Count);
     foreach(BusinessData candidate in Registry.Data.Businesses)if(candidate.Kind==BusinessKind.Retail&&Registry.Lot(candidate)!=null&&Market.Register(candidate)!=null&&Registry.Owner(candidate)!=null){Business=candidate;break;}
     // A fresh copied save may have a placed register but no registered shop.
     // Use the same ownership, registration and marking APIs as normal play.
     // Never create merchandise or bypass settlement/affordability checks.
     if(Business==null&&Sim.ActiveActor!=null){
      foreach(BusinessRegister placed in Sims3.Gameplay.Queries.GetObjects<BusinessRegister>()){
       Lot site=placed.LotCurrent;Log("PLACED_REGISTER; id="+placed.ObjectId+"; lot="+(site==null?0:site.LotId)+"; parent="+(placed.Parent==null?"none":placed.Parent.GetType().FullName)+"; owned="+Market.OwnsLot(Sim.ActiveActor,site));
       if(site==null||!Market.OwnsLot(Sim.ActiveActor,site))continue;
       BusinessData candidate=Registry.At(site)??Market.Create(Sim.ActiveActor,site,BusinessKind.Retail,"Laboratorio de pago OFB");
       if(candidate==null||Market.Register(candidate)==null||Registry.Owner(candidate)==null)continue;
       Business=candidate;Log("FIXTURE_REGISTERED; lot="+site.LotId);break;
      }
     }
     if(Business==null){Finish("BLOCKED","Copied save has no existing retail business/register/owner");return;}
     Lot=Registry.Lot(Business);Owner=Registry.Owner(Business);
     int offered=0;foreach(StockData s in Registry.StockAt(Business))if(s.Available)offered++;
     if(offered<3)foreach(GameObject product in Lot.GetObjects<GameObject>()){
      if(offered>=3)break;
      if(!Market.CanMark(product)||Registry.StockFor(product)!=null||Math.Max(product.Cost,product.Value)>1000)continue;
      StockData marked=Market.Mark(Business,product);if(marked!=null){offered++;Log("FIXTURE_MARKED; id="+product.ObjectId+"; name="+product.CatalogName+"; price="+marked.Price);}
     }
     if(!Market.SetOpen(Business,true)){Finish("BLOCKED","Business cannot open");return;}
     Market.CallStaff(Business);Session=Market.Session(Business,true);
     Log("FIXTURE; business="+Business.Name+"; lot="+Lot.LotId+"; owner="+Owner.SimDescription.SimDescriptionId);
    }
    if(Owner.LotCurrent!=Lot){if(!TravelQueued){Travel(Owner);TravelQueued=true;}return;}
    BusinessRegister register=Market.Register(Business);
    if(!register.HasCashier){if(!WorkQueued){Owner.InteractionQueue.Add(WorkRegister.Singleton.CreateInstance(register,Owner,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));WorkQueued=true;Log("CASHIER_WORK_QUEUED");}return;}
    if(Customer==null){Customer=ChooseCustomer();if(Customer==null){Finish("BLOCKED","No eligible real NPC household with funds");return;}Log("CUSTOMER; id="+Customer.SimDescription.SimDescriptionId+"; name="+Customer.SimDescription.FullName+"; funds="+Customer.FamilyFunds);Travel(Customer);return;}
    if(Customer.LotCurrent!=Lot)return;
    if(Customer.CurrentInteraction!=null&&Customer.CurrentInteraction.Target==Lot)return;
    if(Visit==null){
     StockData stock=null;foreach(StockData s in Registry.StockAt(Business))if(s.Available&&!Session.IsReserved(s,null)&&s.Price>0&&s.Price<=Customer.FamilyFunds){stock=s;break;}
     if(stock==null){Finish("BLOCKED","No available affordable unreserved merchandise");return;}
     Visit=Session.Admit(Customer);if(Visit==null){Finish("BLOCKED","Production customer admission rejected NPC");return;}
     Visit.Phase=VisitPhase.Browsing;Visit.NextAction=Bootstrap.Now+1000;
     CheckoutDiagnostics.StartForBuyer(Lot,Visit.SimId);
     Log("PICKUP; original="+stock.Display.ObjectId+"; price="+stock.Price+"; cashier="+register.CashierSimId);
     if(!Market.TakeForBasket(Visit,stock)){Finish("FAIL","Production merchandise pickup failed");return;}
     CustomerBasket.EnsureCarry(Visit);Session.BeginCheckout(Visit);Log("PRODUCTION_CHECKOUT_QUEUED");return;
    }
    if(CheckoutDiagnostics.Enabled)return;
    if(!Visit.Completed||Visit.Pending||Visit.CheckoutCycle!=null||CheckoutDiagnostics.LastResult!="PASS"){
     Finish("FAIL","Buyer="+Visit.SimId+"; completed="+Visit.Completed+"; pending="+Visit.Pending+"; runtime="+CheckoutDiagnostics.LastResult);return;
    }
    Passed++;Used.Add(Visit.SimId);Log("CASE_PASS; buyer="+Visit.SimId+"; count="+Passed);
    if(Passed>=3){Finish("PASS","Three actual NPC purchases, verified production commits and cleanup");return;}
    Visit=null;Customer=null;
   }
   private Sim ChooseCustomer()
   {
    List<SimDescription> pool=new List<SimDescription>(Household.EverySimDescription());
    pool.Sort(delegate(SimDescription a,SimDescription b){int pa=a.SimDescriptionId==2314?0:a.SimDescriptionId==154?1:2;int pb=b.SimDescriptionId==2314?0:b.SimDescriptionId==154?1:2;return pa.CompareTo(pb);});
    foreach(SimDescription d in pool){
     if(d==null||!d.IsHuman||!d.ChildOrAbove||d.IsDead||d.Household==null||d.Household==Owner.Household||d.LotHome==null||d.AssignedRole!=null||Used.Contains(d.SimDescriptionId)||Business.Employee(d.SimDescriptionId)!=null)continue;
     Sim sim=d.CreatedSim;if(sim==null)sim=d.Instantiate(d.LotHome.Position);
     if(sim==null||sim.HasBeenDestroyed||sim.IsSelectable||sim.FamilyFunds<=0||sim.IsSleeping||sim.Occupation!=null&&sim.Occupation.IsAtWork||Session.Find(d.SimDescriptionId)!=null)continue;
     return sim;
    }return null;
   }
   private void Travel(Sim sim){InteractionDefinition definition=Lot.IsCommunityLot?VisitCommunityLot.Singleton:GoToLot.Singleton;sim.InteractionQueue.Add(definition.CreateInstance(Lot,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));}
  }
 }
}
