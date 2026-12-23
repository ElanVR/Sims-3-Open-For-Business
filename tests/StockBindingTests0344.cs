using System;using System.Collections.Generic;
class InteractionDefinition{}class InteractionObjectPair{public InteractionDefinition InteractionDefinition;public InteractionObjectPair(InteractionDefinition d){InteractionDefinition=d;}}
class GameObject{private List<InteractionObjectPair> mInteractions=new List<InteractionObjectPair>();public List<InteractionObjectPair> Interactions{get{return mInteractions;}}public HashSet<InteractionObjectPair> Map=new HashSet<InteractionObjectPair>();public object LotCurrent=new object();public void AddInteraction(InteractionDefinition d){var pair=new InteractionObjectPair(d);mInteractions.Add(pair);Map.Add(pair);}public void RemoveInteraction(InteractionObjectPair p){mInteractions.Remove(p);Map.Remove(p);}
/* NATIVE REMOVAL */
}
class RestockSign:GameObject{}class PetShopDisplay:GameObject{}
class Registry{public static bool Business=true,Stock=true;public static object At(object lot){return Business?new object():null;}public static object StockFor(GameObject obj){return Stock?new object():null;}}
class Market{public static bool CanMark(GameObject obj){return Registry.Stock;}}
class StockControl{public class Definition:InteractionDefinition{public bool Price;public Definition(bool price){Price=price;}}public static InteractionDefinition Singleton=new Definition(false),PriceSingleton=new Definition(true);
/* PRODUCTION BIND */
}
class StockBindingTests0344{
 class Foreign:InteractionDefinition{}static int checks;static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);checks++;}
 static void Main(){var obj=new GameObject();var foreign=new Foreign();obj.AddInteraction(foreign);for(int i=0;i<100;i++)obj.AddInteraction(new StockControl.Definition(i%2==0));StockControl.Bind(obj);Check(obj.Interactions.Count==3&&obj.Map.Count==3,"saved duplicates removed from menu and native map");
 for(int i=0;i<250;i++){StockControl.Bind(obj);Check(obj.Interactions.Count==3&&obj.Map.Count==3,"repeated binding never grows definitions");}
 int price=0,toggle=0;foreach(var pair in obj.Interactions){var d=pair.InteractionDefinition as StockControl.Definition;if(d!=null){if(d.Price)price++;else toggle++;}}Check(price==1&&toggle==1,"one price and one toggle");Check(obj.Interactions.Exists(delegate(InteractionObjectPair p){return p.InteractionDefinition==foreign;}),"foreign interaction identity retained");Registry.Business=false;StockControl.Bind(obj);Check(obj.Interactions.Count==1&&obj.Map.Count==1,"business removal clears every old commercial choice");Registry.Business=true;Registry.Stock=false;StockControl.Bind(obj);Check(obj.Interactions.Count==1,"unrelated ineligible object receives nothing");Registry.Stock=true;var pet=new PetShopDisplay();StockControl.Bind(pet);Check(pet.Interactions.Count==1,"specialized pet price menu not duplicated");Console.WriteLine(checks+" production binding assertions; original native single-match removal used.");}
}
