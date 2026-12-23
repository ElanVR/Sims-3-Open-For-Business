using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;
public class GameObject{public bool HasBeenDestroyed;public object LotCurrent;public List<InteractionObjectPair>Interactions=new List<InteractionObjectPair>();public void AddInteraction(object d){Interactions.Add(new InteractionObjectPair{InteractionDefinition=d});}public void RemoveInteractionByType(object d){int n=Interactions.FindIndex(p=>p.InteractionDefinition.GetType()==d.GetType());if(n>=0)Interactions.RemoveAt(n);}}
class Sim:GameObject{}class RestaurantHostStand:GameObject{}class RestaurantStove:GameObject{}interface IEatingSurface{}class EatingSurface:GameObject,IEatingSurface{}
public class InteractionObjectPair{public object InteractionDefinition;}class BusinessData{}static class Registry{public static object BusinessLot=new object();public static BusinessData Business=new BusinessData();public static BusinessData At(object lot){return lot==BusinessLot?Business:null;}}
namespace Elanvr.OpenForBusiness{public class RestaurantInteractions{/*COMMANDS*/public class Definition{public Command Action;public Definition(){}public Definition(Command c){Action=c;}}/*BIND*/}}
class ForeignDefinition{}
class RestaurantBindingTests0362{
 static int checks;static void Check(bool b,string why){checks++;if(!b)throw new Exception(why);}
 static int Count(GameObject s,RestaurantInteractions.Command c){int n=0;foreach(var p in s.Interactions){var d=p.InteractionDefinition as RestaurantInteractions.Definition;if(d!=null&&d.Action==c)n++;}return n;}
 static void Main(){
  var home=new object();var worker=new Sim{LotCurrent=home};worker.AddInteraction(new ForeignDefinition());RestaurantInteractions.Bind(worker);
  Check(Count(worker,RestaurantInteractions.Command.Order)==1,"a worker instantiated or loaded at home already has menu templates");Check(Count(worker,RestaurantInteractions.Command.OrderFor)==1,"companion template exists before native travel");
  worker.LotCurrent=Registry.BusinessLot;Check(Count(worker,RestaurantInteractions.Command.Order)==1,"native travel cannot strand a waiter without an order definition");
  for(int i=0;i<5;i++)RestaurantInteractions.Bind(worker);Check(Count(worker,RestaurantInteractions.Command.Order)==1&&Count(worker,RestaurantInteractions.Command.OrderFor)==1&&Count(worker,RestaurantInteractions.Command.WaterFor)==1,"repeated native rebinding keeps one template of each command");Check(worker.Interactions.Exists(p=>p.InteractionDefinition is ForeignDefinition),"foreign definitions survive own-type removal");
  worker.LotCurrent=home;RestaurantInteractions.Bind(worker);Check(Count(worker,RestaurantInteractions.Command.Order)==1,"returning home retains context-tested global sim template");
  var stand=new RestaurantHostStand{LotCurrent=home};RestaurantInteractions.Bind(stand);Check(Count(stand,RestaurantInteractions.Command.Register)==1&&Count(stand,RestaurantInteractions.Command.Order)==0,"unregistered podium exposes registration only");
  var surface=new EatingSurface{LotCurrent=home};RestaurantInteractions.Bind(surface);Check(surface.Interactions.Count==0,"ordinary objects outside business do not receive merchant definitions");
  stand.LotCurrent=Registry.BusinessLot;RestaurantInteractions.Bind(stand);Check(Count(stand,RestaurantInteractions.Command.BeSeated)==1&&Count(stand,RestaurantInteractions.Command.Register)==0,"business podium replaces register command with dining commands");
  var dead=new Sim{HasBeenDestroyed=true,LotCurrent=Registry.BusinessLot};RestaurantInteractions.Bind(dead);Check(dead.Interactions.Count==0,"destroyed actors are not rebound");RestaurantInteractions.Bind(null);Check(true,"null registration is harmless");
  Console.WriteLine(checks+" production definition-registration assertions passed; native lot travel boundary simulated");
 }
}
