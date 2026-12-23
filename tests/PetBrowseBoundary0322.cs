// Native collaborators for the actual PetShopBrowse.Run and PetDisplayWait.
// No renderer, route planner or TS3 serializer is executed by this fixture.
using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Interactions;using Sims3.SimIFace;
namespace Sims3.SimIFace{public class DoesntRequireTuningAttribute:Attribute{}public delegate string GreyedOutTooltipCallback();public enum Slot{RoutingSlot_0}public enum ExitReason{Default}}
namespace Sims3.Gameplay.Autonomy{
 public class Autonomy{public int Count;public bool AllowedToRunMetaAutonomy=true;public bool AutonomyDisabled{get{return Count>0;}}public void IncrementAutonomyDisabled(){Count++;}public void DecrementAutonomyDisabled(){if(Count>0)Count--;}}
}
namespace Sims3.Gameplay.Interactions{
 public class InteractionObjectPair{}
 public class InteractionInstance{public bool Autonomous;}
 public class Queue{public List<InteractionInstance> InteractionList=new List<InteractionInstance>();public int Cancelled;public void CancelInteraction(InteractionInstance action,bool force){InteractionList.Remove(action);Cancelled++;}}
 public abstract class InteractionDefinition{}
 public abstract class InteractionDefinition<A,T,I>:InteractionDefinition{protected abstract string GetInteractionName(A a,T t,InteractionObjectPair p);protected abstract bool Test(A a,T t,bool auto,ref GreyedOutTooltipCallback tip);}
 public abstract class Interaction<A,T>:InteractionInstance{
  public A Actor;public T Target;public InteractionDefinition InteractionDefinition;
  public static bool LoopResult=true;public static Action Loop;public int Entries,Exits,Updates;public bool Finished;
  protected abstract bool Run();public bool Execute(){return Run();}protected void StandardEntry(){Entries++;}protected void StandardExit(){Exits++;}protected void BeginCommodityUpdates(){Updates++;}protected void EndCommodityUpdates(bool ok){Updates--;Finished=ok;}
  protected bool DoTimedLoop(int n,ExitReason r){if(Loop!=null)Loop();return LoopResult;}
 }
}
namespace Elanvr.OpenForBusiness{
 public enum CustomerActivity{Shopping}
 public class CustomerBrain{public bool DecisionRecorded,NeedsHelp;public ulong ProductKey;public int Interest=-1,BrowseCycles;public double BrowseMinutes;public void NewProduct(int p,int v){Interest=-1;DecisionRecorded=false;}}
 public static class CustomerRules{public static bool BrowseFailed(CustomerBrain b){return b.BrowseCycles>=10;}}
 public static class MixedBusiness{public static bool CanStartService(VisitData v){return !v.Completed;}}
 public static class RetailConsideration{
  public static int Begins,Ends,Advances;public static bool Current=true;
  public static bool Begin(VisitData v,StockData s,object owner){Begins++;CustomerBehaviour.Brain(v).Interest=20;return Current;}
  public static bool Considering(VisitData v){return Current;}
  public static void Advance(VisitData v,StockData s,object owner){Advances++;var b=CustomerBehaviour.Brain(v);b.BrowseCycles++;b.BrowseMinutes++;b.Interest=Math.Min(99,b.Interest+30);}
  public static void End(VisitData v,object owner){Ends++;}
 }
 public static class CustomerBasket{public static int Carries;public static void EnsureCarry(VisitData v){Carries++;}}
 public static class PetShopAnimation{public static bool Result=true;public static int Calls;public static Action After;public static bool Play(Sim a,PetShopDisplay d){Calls++;if(After!=null)After();return Result;}}
}
partial class PetCheckoutTests0320{
 static PetShopBrowse BrowseAction(){return new PetShopBrowse{Actor=Human,Target=Display,InteractionDefinition=new PetShopBrowse.Definition(Stock)};}
 static void FlowReset(){Reset();Human.IsSelectable=false;RetailConsideration.Begins=RetailConsideration.Advances=RetailConsideration.Ends=CustomerBasket.Carries=PetShopAnimation.Calls=CustomerBehaviour.Decisions=0;RetailConsideration.Current=PetShopAnimation.Result=true;PetShopAnimation.After=null;Human.RouteResult=true;Interaction<Sim,PetShopDisplay>.Loop=null;Interaction<Sim,PetShopDisplay>.LoopResult=true;Bootstrap.Generation=1;Bootstrap.Traces.Clear();}
 public static int FlowMain(){
  FlowReset();var action=BrowseAction();Check(action.Execute(),"complete full-interest pet browse");Check(Visit.Brain.Interest==99&&RetailConsideration.Advances==3,"decision reaches full meter after three positioned steps");Check(Visit.BasketItems.Count==1&&CustomerBasket.Carries==1&&!Display.Stocked&&Display.Animal==null&&Stock.SoldOut,"full meter creates unpaid token, bag and empty case");Check(Buyer.FamilyFunds==1000&&Seller.FamilyFunds==1000,"browse leaves payment to cash register");Check(action.Finished&&action.Entries==1&&action.Exits==1&&action.Updates==0&&Display.ReservedBy==0,"successful browse balances lifecycle and reservation");Check(Bootstrap.Traces.Exists(delegate(string s){return s.Contains("result=basket_added");}),"terminal trace confirms purchase");
  FlowReset();Human.RouteResult=false;action=BrowseAction();Check(!action.Execute()&&RetailConsideration.Begins==0&&RetailConsideration.Advances==0&&Visit.BasketItems.Count==0&&Display.Ready&&Display.ReservedBy==0,"failed approach never decides or consumes stock");
  FlowReset();GlobalFunctions.Refuse=true;action=BrowseAction();Check(action.Execute()&&Visit.Brain.Interest==99&&CustomerBasket.Carries==0&&Visit.BasketItems.Count==0&&Display.Ready&&Display.ReservedBy==0,"factory failure preserves animal, stock, funds and no fake bag");Check(Bootstrap.Traces.Exists(delegate(string s){return s.Contains("PET_TOKEN_FACTORY_FAILED");})&&Bootstrap.Traces.Exists(delegate(string s){return s.Contains("result=basket_failed");}),"technical failure is distinct from rejection in trace");
  FlowReset();PetShopAnimation.Result=false;action=BrowseAction();Check(!action.Execute()&&Visit.BasketItems.Count==0&&Display.Ready&&CustomerBasket.Carries==0&&Display.ReservedBy==0,"cancelled pickup cannot silently buy");
  FlowReset();PetShopAnimation.After=delegate{Bootstrap.Generation++;};action=BrowseAction();Check(!action.Execute()&&Visit.BasketItems.Count==0&&Display.Ready,"world changed during animation cannot consume stock");
  FlowReset();Buyer.RemainingSlots=0;action=BrowseAction();Check(!action.Execute()&&Human.Routes==0&&Visit.BasketItems.Count==0&&Display.Ready,"capacity checked before route");
  FlowReset();Interaction<Sim,PetShopDisplay>.LoopResult=false;action=BrowseAction();Check(!action.Execute()&&Visit.BasketItems.Count==0&&Display.Ready&&Display.ReservedBy==0&&action.Exits==1,"interrupted consideration releases reservation and commodities");
  FlowReset();Display.ReservedBy=99;action=BrowseAction();Check(!action.Execute()&&Display.ReservedBy==99,"failed contender cannot release another buyer reservation");
  FlowReset();var pet=new Sim();Display.Animal.Pet.CreatedSim=pet;Display.AnimalDisplayOwner=Display.ObjectId.Value;pet.Parent=Display;var pending=new InteractionInstance{Autonomous=true};var manual=new InteractionInstance();pet.InteractionQueue.InteractionList.Add(pending);pet.InteractionQueue.InteractionList.Add(manual);
  pet.DuringWait=delegate{Check(pet.Autonomy.Count==1&&!pet.Autonomy.AllowedToRunMetaAutonomy,"held technical animal autonomy disabled while displayed");Check(!pet.InteractionQueue.InteractionList.Contains(pending)&&pet.InteractionQueue.InteractionList.Contains(manual),"only autonomous foreign queued actions removed");return true;};
  var wait=new PetDisplayWait{Actor=pet,Target=Display};Check(wait.Execute()&&pet.Autonomy.Count==0&&pet.Autonomy.AllowedToRunMetaAutonomy,"wait restores only its native autonomy lock on exit");
  pet.Autonomy.Count=2;pet.DuringWait=delegate{Check(pet.Autonomy.Count==3&&!pet.Autonomy.AllowedToRunMetaAutonomy,"display adds one lock alongside other owners");return true;};Check(wait.Execute()&&pet.Autonomy.Count==2,"other autonomy lock owners preserved");
  pet.Parent=null;pet.InteractionQueue.InteractionList.Add(pending);PetDisplayWait.CancelAutonomous(pet,Display);Check(pet.InteractionQueue.InteractionList.Contains(pending)&&!wait.Execute(),"detached pet not governed by display policy");
  pet.Parent=Display;Display.Animal.Committed=true;Check(!wait.Execute(),"adopted pet never held by technical policy");
  Display.Animal.Committed=false;pet.DuringWait=delegate{throw new ResetException();};pet.Autonomy.Count=0;try{wait.Execute();}catch(ResetException){}Check(pet.Autonomy.Count==0&&pet.Autonomy.AllowedToRunMetaAutonomy,"reset restores owned native lock");
  pet.DuringWait=delegate{return true;};typeof(PetDisplayWait).GetField("OwnAutonomyLock",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(wait,true);typeof(PetDisplayWait).GetField("PreviousMetaAutonomy",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(wait,true);pet.Autonomy.Count=1;Display.Stocked=false;Check(!wait.Execute()&&pet.Autonomy.Count==0,"resumed empty case releases persisted owned counter");
  foreach(string failure in Failures)Console.Error.WriteLine(failure);Console.WriteLine("Pet browse/wait: "+Checks+" checks; failures="+Failures.Count+". Actual production controllers and token/stock methods; native boundaries doubled.");return Failures.Count==0?0:1;
 }
}
class PetFlowRunner{static int Main(){return PetCheckoutTests0320.FlowMain();}}
