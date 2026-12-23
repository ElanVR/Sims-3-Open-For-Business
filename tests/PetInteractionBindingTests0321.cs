using System;using System.Collections.Generic;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;using Elanvr.OpenForBusiness;
namespace Sims3.Gameplay.Interactions {public class InteractionDefinition{}public class InteractionObjectPair{public InteractionDefinition InteractionDefinition;public InteractionObjectPair(InteractionDefinition d){InteractionDefinition=d;}}}
namespace Sims3.Gameplay.Abstracts {
 public class GameObject {
  private List<InteractionObjectPair> mInteractions=new List<InteractionObjectPair>();public List<InteractionObjectPair> Interactions{get{return mInteractions;}}
  public void AddInteraction(InteractionDefinition d){mInteractions.Add(new InteractionObjectPair(d));}public void RemoveInteraction(InteractionObjectPair p){mInteractions.Remove(p);}
  /* NATIVE REMOVAL */
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness {public class PetShopDisplay:GameObject{}}
namespace Elanvr.OpenForBusiness {
 public class StockData{}public static class Registry{public static StockData Stock;public static StockData StockFor(PetShopDisplay d){return Stock;}}
 public class RestockItem {public class Definition:InteractionDefinition{public StockData Stock;public Definition(){}public Definition(StockData stock){Stock=stock;}}}
 public class PetShopInteraction {
  public enum Command{Buy,ChangeBreed,Restock,Browse}public class Definition:InteractionDefinition{public Command Action;public Definition(){}public Definition(Command a){Action=a;}}
  /* PET BIND */
  /* REMOVE ALL */
 }
 public class PetDisplayManagement {
  public enum Command{Price,PriceType,ShowObject}public class Definition:InteractionDefinition{public Command Action;public Definition(){}public Definition(Command a){Action=a;}}
  /* MANAGEMENT BIND */
 }
}
class PetInteractionBindingTests0321 {
 class OtherMod:InteractionDefinition{}static int N;static void Check(bool b,string s){N++;if(!b)throw new Exception(s);}
 static int Count<T>(PetShopDisplay d)where T:InteractionDefinition{int n=0;foreach(InteractionObjectPair p in d.Interactions)if(p.InteractionDefinition is T)n++;return n;}
 static void Main(){
  PetShopDisplay d=new PetShopDisplay();OtherMod other=new OtherMod();d.AddInteraction(other);Registry.Stock=new StockData();
  for(int n=0;n<25;n++){d.AddInteraction(new PetDisplayManagement.Definition((PetDisplayManagement.Command)(n%3)));d.AddInteraction(new PetShopInteraction.Definition(PetShopInteraction.Command.Buy));d.AddInteraction(new RestockItem.Definition(Registry.Stock));}
  PetShopInteraction.Bind(d);Check(Count<PetDisplayManagement.Definition>(d)==3,"removes every saved duplicate using real native single-match deletion");Check(Count<PetShopInteraction.Definition>(d)==3,"exactly three pet choices");Check(Count<RestockItem.Definition>(d)==1,"one restock choice");
  for(int n=0;n<100;n++){PetShopInteraction.Bind(d);Check(d.Interactions.Count==8,"binding repeatedly never grows menu");}
  int[] management=new int[3];foreach(InteractionObjectPair p in d.Interactions){PetDisplayManagement.Definition def=p.InteractionDefinition as PetDisplayManagement.Definition;if(def!=null)management[(int)def.Action]++;}foreach(int count in management)Check(count==1,"each management action exactly once");Check(Count<OtherMod>(d)==1&&d.Interactions.Exists(delegate(InteractionObjectPair p){return p.InteractionDefinition==other;}),"unrelated interaction and identity retained");
  Registry.Stock=null;PetShopInteraction.Bind(d);Check(Count<RestockItem.Definition>(d)==0&&d.Interactions.Count==7,"unmarked case removes obsolete restock choice");Registry.Stock=new StockData();PetShopInteraction.Bind(d);Check(Count<RestockItem.Definition>(d)==1,"remark rebinds one current restock choice");
  Console.WriteLine("PASS "+N+" binding assertions using original native removal implementation.");
 }
}
