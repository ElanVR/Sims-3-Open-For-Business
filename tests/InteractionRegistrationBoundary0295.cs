// Native boundary: removal deliberately removes only the first pair, like GameObject.
using System;
using System.Collections.Generic;
public class InteractionDefinition {
 public string Key="";
 public virtual string[] GetPath(bool female){return new string[0];}
 protected virtual string GetInteractionName(Sim a,Sim t,InteractionObjectPair p){return Key;}
 public string Name(){return GetInteractionName(null,null,null);}
}
public class ForeignDefinition:InteractionDefinition{}
public class InteractionObjectPair {public InteractionDefinition InteractionDefinition;}
public class GameObject {
 public struct Guid {public ulong Value;}private static ulong next;public Guid ObjectId=new Guid{Value=++next};
 public bool HasBeenDestroyed;public object LotCurrent;public List<InteractionObjectPair> Interactions=new List<InteractionObjectPair>();
 public void AddInteraction(InteractionDefinition d){Interactions.Add(new InteractionObjectPair{InteractionDefinition=d});}
 public void RemoveInteractionByType(InteractionDefinition d){for(int i=0;i<Interactions.Count;i++)if(Interactions[i].InteractionDefinition.GetType()==d.GetType()){Interactions.RemoveAt(i);return;}}
}
public class Sim:GameObject{}
public class ShopDisplay:GameObject{}
public class RestaurantHostStand:GameObject{}
public class RestaurantStove:GameObject{}
public interface IEatingSurface{}
public class Table:GameObject,IEatingSurface{}
public class FittingBooth:GameObject{}
public class ClothingRack:GameObject{}
public class SalonChair:GameObject{}
public class StylingStation:GameObject{}
public class InventionWorkbench:GameObject{}
public class SculptingStation:GameObject{}
public class BotMakingStation:GameObject{}
public class CommercialSign:GameObject{}
public class CarDisplay:GameObject{}
public class TicketMachine:GameObject{public bool Enabled,Configured;}
public class BusinessData{public bool TicketAdmissionEnabled,AdmissionEnabled;public int AdmissionHourly,AdmissionBaseRate;public ulong LotId;}
public static class Bootstrap{public static void Trace(string s){}}
public static class TicketVenueValue{public static void Refresh(BusinessData b,bool first){}}
public class CommercialControl{public enum Command{Subscribe,Unsubscribe,Power,Rate,Free,Create,Light,Rotate,MarkCar,PriceCar,RestockCar,BuyCar}public class Definition:InteractionDefinition{public Definition(){}public Definition(Command c){Key=c.ToString();}}}
public static class Registry {public static BusinessData Current=new BusinessData();public static BusinessData At(object lot){return Current;}}
public static class RestaurantCustomers {public static object Considering(object v){return null;}}
public static class Market {public static object Visit(Sim a){return null;}}
public static class ClothingCategoryMenu {public static string Label(object x){return "category";}}
public class DisplayControl {public class Definition:InteractionDefinition {public Definition(bool b){Key=b.ToString();}public Definition(){}}}
public class BoothRomance {public class Definition:InteractionDefinition {public Definition(bool a,bool b){Key=a+"/"+b;}public Definition(){}}}
public class SalonMenu {public class Definition:InteractionDefinition {public Definition(int n){Key=n.ToString();}public Definition(){}}}
public class SalonRequest {public class Definition:InteractionDefinition {public Definition(int n,bool b){Key=n+"/"+b;}public Definition(){Key="0/False";}}}
public class SalonWork {public class Definition:InteractionDefinition{}}
public class EndFitting {public class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition();}
public class Produce {public class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition();}
public class OfferStyling {public class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition();}
