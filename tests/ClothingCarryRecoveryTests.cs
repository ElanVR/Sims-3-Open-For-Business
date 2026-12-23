using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;
class ClothingCarryRecoveryTests{
 class Bag:Sims3.Gameplay.Interfaces.IGameObject{}
 static int checks;static void Check(bool yes,string why){checks++;if(!yes)throw new Exception(why);}
 static int Main(){try{Sim actor=new Sim();VisitData visit=new VisitData{Sim=actor,BasketCount=3};
  foreach(InteractionInstance action in new InteractionInstance[]{new ClothingBrowse(),new ClothingBuy(),new ClothingTryOn()}){actor.CurrentInteraction=action;CustomerBasket.DeferCarryRecovery(visit);Bootstrap.Run();Check(CustomerBasket.Recoveries==0&&visit.BasketCount==3,"Late recovery must not insert a bag into an active clothing scene or alter its basket");actor.InteractionQueue.Head=action;actor.CurrentInteraction=null;actor.Hand=new Bag();ShoppingBagPosture.Hold(actor,actor.Hand);Check(((ShoppingBagPosture)actor.Posture).GetTransition(action)==null,"Native pre-run transition carries the existing bag to the next clothing fixture");}
  actor.CurrentInteraction=new WaitForCheckout();CustomerBasket.DeferCarryRecovery(visit);Bootstrap.Run();Check(CustomerBasket.Recoveries==1&&visit.BasketCount==3,"After clothing the same unpaid basket can be carried to checkout");
  CustomerBasket.DeferCarryRecovery(visit);Bootstrap.Generation++;Bootstrap.Run();Check(CustomerBasket.Recoveries==1,"Old world cannot restore a bag");
  visit.Completed=true;CustomerBasket.DeferCarryRecovery(visit);Bootstrap.Run();Check(CustomerBasket.Recoveries==1,"Paid basket cannot regain a carry pose");visit.Completed=false;visit.BasketCount=0;CustomerBasket.DeferCarryRecovery(visit);Bootstrap.Run();Check(CustomerBasket.Recoveries==1,"Empty basket cannot create a bag");
  Console.WriteLine("Clothing carry recovery production PASS; checks="+checks+"; native_game_executed=false");return 0;
 }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
namespace Elanvr.OpenForBusiness{
 public partial class VisitData{public Sim Sim;}
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;static List<Action> Tasks=new List<Action>();public static void Defer(Action task){Tasks.Add(task);}public static void Run(){foreach(Action task in Tasks)task();Tasks.Clear();}}
 public static partial class CustomerBasket{public static int Recoveries;public static void EnsureCarry(VisitData v){Recoveries++;}}
}
