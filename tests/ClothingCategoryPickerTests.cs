using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Interactions;
public static class ClothingCategoryPickerTests{
 static int checks;static void Check(bool value,string why){checks++;if(!value)throw new Exception(why);}
 static void Leaves(MenuDefinition def,Sim actor,GameObject target,string path,int expected){
  List<InteractionObjectPair> leaves=def.Expand(actor,target);Check(leaves.Count==expected,"Category count for "+path);
  foreach(InteractionObjectPair pair in leaves){MenuDefinition leaf=pair.Definition;string[] actual=leaf.GetPath(false);Check(actual.Length==1,"Leaf has an interaction submenu");Check(path==null||actual[0]==path,"Correct submenu path");ClothingCategory? category=(ClothingCategory?)leaf.GetType().GetField("Category").GetValue(leaf);Check(category.HasValue&&ClothingCategoryMenu.Allowed(actor.SimDescription,category.Value),"Leaf carries its category");Check(leaf.Name(actor,target).StartsWith(ClothingCategoryMenu.Label(category.Value)),"Leaf shows the category");List<InteractionObjectPair> again=leaf.Expand(actor,target);Check(again.Count==1&&again[0].Definition==leaf,"Leaf retest cannot re-expand category tree");}
 }
 static int Main(){try{
  Sim actor=new Sim();GameObject rack=new GameObject();var booth=new Sims3.Gameplay.Objects.ElanvrBusiness.FittingBooth();
  Leaves(new ClothingTryOn.Definition(),actor,rack,"Probarse ropa...",7);Leaves(new ClothingWardrobe.Definition(false),actor,booth,"Cambiarse de ropa...",7);Leaves(new ClothingWardrobe.Definition(true),actor,booth,"Planificar atuendo...",7);Leaves(new ClothingBuy.Definition(),actor,rack,null,14);Leaves(new CollectionWardrobeAccess.Definition(),actor,rack,null,14);Leaves(new ClothingSuggest.Definition(),actor,rack,"Sugerir ropa para...",7);
  foreach(ClothingCategory category in ClothingCategoryMenu.Categories(actor.SimDescription))Check(ClothingCategoryMenu.Resolve(category,actor.SimDescription)==category,"Exact category survives to action");Check(ClothingCategoryMenu.Resolve(null,actor.SimDescription)==ClothingCategory.Everyday,"Saved/autonomous actions retain compatible default");
  GameUtils.Seasons=false;Leaves(new ClothingTryOn.Definition(),actor,rack,"Probarse ropa...",6);Check(!ClothingCategoryMenu.Allowed(actor.SimDescription,ClothingCategory.Outerwear),"No outerwear without Seasons");GameUtils.Seasons=true;
  actor.SimDescription.Child=true;Check(!ClothingCategoryMenu.Categories(actor.SimDescription).Contains(ClothingCategory.Athletic)&&ClothingCategoryMenu.Categories(actor.SimDescription).Contains(ClothingCategory.Underwear)&&ClothingCategoryMenu.Categories(actor.SimDescription).Contains(ClothingCategory.Formal),"Original child category restrictions");actor.SimDescription.Child=false;actor.SimDescription.IsUsingMaternityOutfits=true;Check(ClothingCategoryMenu.Categories(actor.SimDescription).Count<7,"Maternity categories filtered");Check(!ClothingCategoryMenu.Allowed(actor.SimDescription,(ClothingCategory)999),"Invalid saved category rejected");Console.WriteLine("Production clothing category menus PASS; checks="+checks+"; native_game_executed=false");return 0;
 }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
namespace Sims3.Gameplay.Actors{public class Sim{public Sims3.Gameplay.CAS.SimDescription SimDescription=new Sims3.Gameplay.CAS.SimDescription();}}
namespace Sims3.Gameplay.CAS{public class SimDescription{public bool Child,IsUsingMaternityOutfits;}}
namespace Sims3.Gameplay{}
namespace Sims3.SimIFace{public enum ProductVersion{EP8}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class FittingBooth:GameObject{}}
namespace Sims3.Gameplay.Interactions{
 public class InteractionObjectPair{public MenuDefinition Definition;public GameObject Target;public InteractionObjectPair(MenuDefinition d,GameObject t){Definition=d;Target=t;}}
 public abstract class MenuDefinition{public abstract string[] GetPath(bool female);public abstract List<InteractionObjectPair> Expand(Sim actor,GameObject target);public abstract string Name(Sim actor,GameObject target);}
 public abstract class MenuDefinition<T>:MenuDefinition where T:GameObject{protected abstract void AddInteractions(InteractionObjectPair p,Sim a,T t,List<InteractionObjectPair> r);protected abstract string GetInteractionName(Sim a,T t,InteractionObjectPair p);public override List<InteractionObjectPair> Expand(Sim a,GameObject t){var r=new List<InteractionObjectPair>();AddInteractions(new InteractionObjectPair(this,t),a,(T)t,r);return r;}public override string Name(Sim a,GameObject t){return GetInteractionName(a,(T)t,new InteractionObjectPair(this,t));}}
}
namespace Elanvr.OpenForBusiness{public class VisitData{}public class StockData{public bool Pets;public int Price=200;}public static class Registry{public static StockData StockFor(GameObject t){return new StockData();}}public static class GameUtils{public static bool Seasons=true;public static bool IsInstalled(Sims3.SimIFace.ProductVersion p){return Seasons;}}}
