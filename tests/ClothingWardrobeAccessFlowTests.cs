// Executes the production dresser/self interaction and install/default resolver.
// Routing, SACS and dialogs are boundaries; no native render is claimed.
using System;using System.Collections;using System.Collections.Generic;
using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Objects.ShelvesStorage;using Sims3.SimIFace;using Sims3.SimIFace.CAS;
class ClothingWardrobeAccessFlowTests
{
 static int checks;
 static void Check(bool value,string why){checks++;if(!value)throw new Exception(why);}
 static CollectionWardrobeAccess Action(Sim sim,GameObject target,bool plan,ClothingCategory category){return new CollectionWardrobeAccess{Actor=sim,Target=target,InteractionDefinition=new CollectionWardrobeAccess.Definition(plan,category)};}
 static Sim Actor(){var a=new Sim();foreach(ClothingCategory c in Enum.GetValues(typeof(ClothingCategory))){OutfitCategories native=ClothingOutfits.NativeCategory(c);if(a.SimDescription.GetOutfitCount(native)==0)a.SimDescription.AddOutfit(new SimOutfit((ulong)(100+(int)c)),native);}return a;}
 static ClothingOutfitLine Pick(ClothingCategory c,ulong key){var g=new ClothingGarment{Category=(int)c,Id=key};ClothingCollection.Owned.Garments.Add(g);return new ClothingOutfitLine{Outfit=new SimOutfit(key),Category=ClothingOutfits.NativeCategory(c),CollectionCategory=(int)c,Garments=new List<ClothingGarment>{g}};}
 static void PlanAndChange(bool dresser,bool trailer,ClothingCategory category)
 {
  var sim=Actor();Dresser cabinet=dresser?new Dresser{IsActorTrailerVariant=trailer}:null;GameObject target=cabinet==null?(GameObject)sim:cabinet;int initial=sim.SimDescription.GetOutfitCount(ClothingOutfits.NativeCategory(category));
  ClothingCollectionDialog.Next=Pick(category,1000+(ulong)category);int calls=ClothingCollectionDialog.Calls;
  Check(Action(sim,target,true,category).Execute(),"Plan completes");Check(ClothingCollectionDialog.Calls==calls+1,"Only plan opens selection");Check(sim.CurrentKey==ClothingCollectionDialog.Next.Outfit.Key,"Plan applies exact selected design");Check(ClothingCollectionDialog.Next.Delivered,"Installed plan remains owned by saved wardrobe");
  int count=sim.SimDescription.GetOutfitCount(ClothingOutfits.NativeCategory(category));Check(count==initial+1,"Plan installs its selection once");sim.CurrentKey=new ResourceKey(99999);ClothingCollectionDialog.Next=null;
  Check(Action(sim,target,false,category).Execute(),"Quick change completes with no dialog selection available");Check(ClothingCollectionDialog.Calls==calls+1,"Change never opens selector");Check(sim.CurrentKey.Id==1000+(ulong)category,"Change wears exact planned design");Check(sim.SimDescription.GetOutfitCount(ClothingOutfits.NativeCategory(category))==count,"Change never adds outfit");Check(sim.Marked==2,"Both user actions record clothing change");
  if(cabinet!=null)Check(cabinet.Opens==2&&cabinet.Closes==2&&cabinet.Users==0,"Both drawer interactions close and release use");
 }
 static int Main(){try{
  foreach(ClothingCategory category in Enum.GetValues(typeof(ClothingCategory))){PlanAndChange(false,false,category);PlanAndChange(true,false,category);PlanAndChange(true,true,category);}
  var sim=Actor();var dresser=new Dresser();int calls=ClothingCollectionDialog.Calls;ResourceKey original=sim.SimDescription.GetOutfit(OutfitCategories.Formalwear,0).Key;Check(Action(sim,dresser,false,ClothingCategory.Formal).Execute()&&sim.CurrentKey==original&&ClothingCollectionDialog.Calls==calls,"Unplanned category changes to existing native default");
  var missing=Actor();missing.SimDescription.GetOutfits(OutfitCategories.Formalwear).Clear();Check(!Action(missing,missing,false,ClothingCategory.Formal).Execute()&&ClothingCollectionDialog.Calls==calls,"Missing category fails without showing picker or using everyday clothes");
  ClothingCollectionDialog.Next=null;Check(!Action(sim,dresser,true,ClothingCategory.Everyday).Execute()&&dresser.Users==0,"Cancel planning closes drawer and grants nothing");
  dresser.RouteWorks=false;calls=ClothingCollectionDialog.Calls;Check(!Action(sim,dresser,false,ClothingCategory.Everyday).Execute()&&ClothingCollectionDialog.Calls==calls,"Failed route never opens selector");
  ClothingCollectionDialog.Next=Pick(ClothingCategory.Formal,50000);ClothingCollectionDialog.OnChoose=delegate{Bootstrap.Generation++;};dresser.RouteWorks=true;Check(!Action(sim,dresser,true,ClothingCategory.Formal).Execute()&&dresser.Users==0&&!ClothingCollectionDialog.Next.Delivered,"World change after selection rejects stale plan and closes drawer");ClothingCollectionDialog.OnChoose=null;
  Check(new CollectionWardrobeAccess.Definition(true,ClothingCategory.Everyday).GetPath(false)[0]=="Planificar atuendo...","Exact requested planning label");
  Console.WriteLine("Wardrobe plan/change production flow PASS; checks="+checks+"; native_game_executed=false");return 0;
 }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
namespace Sims3.SimIFace
{
 [AttributeUsage(AttributeTargets.Class)]public class DoesntRequireTuningAttribute:Attribute{}public class ResetException:Exception{}
 public struct ResourceKey{public ulong Id;public ResourceKey(ulong id){Id=id;}public static bool operator==(ResourceKey a,ResourceKey b){return a.Id==b.Id;}public static bool operator!=(ResourceKey a,ResourceKey b){return a.Id!=b.Id;}public override bool Equals(object o){return o is ResourceKey&&this==(ResourceKey)o;}public override int GetHashCode(){return Id.GetHashCode();}}
}
namespace Sims3.SimIFace.CAS{public enum OutfitCategories{Everyday,Formalwear,Sleepwear,Swimwear,Athletic,Outerwear}}
namespace Sims3.Gameplay.Autonomy{public delegate string GreyedOutTooltipCallback();}
namespace Sims3.Gameplay.Abstracts{public class GameObject{}}
namespace Sims3.Gameplay.CAS
{
 public class SimOutfit{public ResourceKey Key;public bool IsValid=true;public SimOutfit(ulong id){Key=new ResourceKey(id);}}
 public class SimDescription{public bool ChildOrAbove=true,IsHuman=true;public Dictionary<OutfitCategories,ArrayList> Wardrobe=new Dictionary<OutfitCategories,ArrayList>();public SimDescription(){foreach(OutfitCategories c in Enum.GetValues(typeof(OutfitCategories)))Wardrobe[c]=new ArrayList();}public ArrayList GetOutfits(OutfitCategories c){return Wardrobe[c];}public int GetOutfitCount(OutfitCategories c){return Wardrobe[c].Count;}public SimOutfit GetOutfit(OutfitCategories c,int n){return n>=0&&n<Wardrobe[c].Count?(SimOutfit)Wardrobe[c][n]:null;}public void AddOutfit(SimOutfit o,OutfitCategories c){Wardrobe[c].Add(o);}}
}
namespace Sims3.Gameplay.Actors
{
 [Flags]public enum ExitReason{Canceled=1,InterruptionRequested=2}
 public class ClothingPermission{public bool DisallowClothesChange(){return false;}}
 public class Sim:GameObject
 {
  public SimDescription SimDescription=new SimDescription();public bool IsSelectable=true;public ClothingPermission BuffManager=new ClothingPermission(),OccultManager=new ClothingPermission();public ResourceKey CurrentKey;public int Marked;public SwitchOutfitHelper Helper;
  public bool RouteToObjectRadius(GameObject obj,float radius){return true;}public bool HasExitReason(ExitReason reason){return false;}public void MarkUserDirectedClothingChange(){Marked++;}public bool SwitchToOutfitWithSpin(OutfitCategories c,int index){CurrentKey=SimDescription.GetOutfit(c,index).Key;return true;}
  public class SwitchOutfitHelper:IDisposable{Sim Actor;ResourceKey Key;public SwitchOutfitHelper(Sim actor,ResourceKey key){Actor=actor;Key=key;actor.Helper=this;}public void Start(){}public void Wait(bool v){}public void AddScriptEventHandler(object action){}public void ChangeOutfit(){Actor.CurrentKey=Key;}public void Dispose(){Actor.Helper=null;}}
 }
}
namespace Sims3.Gameplay.Objects.ShelvesStorage
{
 public class Dresser:GameObject{public bool IsActorTrailerVariant,RouteWorks=true;public int Opens,Closes,Users;public bool RouteAndOpenDrawer(object action,Sim actor){if(!RouteWorks)return false;Opens++;Users++;return true;}public bool CloseDrawerAndExit(object action,Sim actor){Closes++;Users--;return true;}public void UpdateFootprint(bool v,Sim actor){}public void RemoveFromUseList(Sim actor){Users--;}}
}
namespace Sims3.Gameplay.Interactions
{
 public class InteractionObjectPair{public InteractionObjectPair(object d,object t){}}
 public abstract class InteractionDefinition<A,T,I>{public virtual string[] GetPath(bool female){return new string[0];}protected virtual string GetInteractionName(A actor,T target,InteractionObjectPair pair){return "";}protected virtual void AddInteractions(InteractionObjectPair p,A a,T t,List<InteractionObjectPair> r){}protected virtual bool Test(A actor,T target,bool auto,ref Sims3.Gameplay.Autonomy.GreyedOutTooltipCallback tip){return true;}}
 public abstract class Interaction<A,T>where A:Sim{public A Actor;public T Target;public object InteractionDefinition;protected abstract bool Run();public bool Execute(){return Run();}public void StandardEntry(){}public void StandardExit(){}public void AnimateSim(string name){Actor.Helper.ChangeOutfit();}}
 public class InteractionDefinition{}
}
namespace Elanvr.OpenForBusiness
{
 public enum ClothingCategory{Everyday,Formal,Sleep,Swim,Athletic,Outerwear,Underwear}
 public class ClothingGarment{public ulong Id;public int Category;public bool SameDesign(ClothingGarment g){return g.Id==Id;}}
 public class HouseholdClothing{public List<ClothingGarment> Garments=new List<ClothingGarment>();}
 public class ClothingOutfitLine{public SimOutfit Outfit;public OutfitCategories Category;public int CollectionCategory;public List<ClothingGarment> Garments;public bool Delivered;}
 public static class ClothingCollection
 {public static bool Enabled=true;public static HouseholdClothing Owned=new HouseholdClothing();static Dictionary<SimDescription,Dictionary<ClothingCategory,ResourceKey>> Defaults=new Dictionary<SimDescription,Dictionary<ClothingCategory,ResourceKey>>();public static HouseholdClothing For(SimDescription sim){return Owned;}public static bool Compatible(ClothingGarment g,SimDescription sim,ClothingCategory c){return g.Category==(int)c;}public static void SetDefault(SimDescription sim,ClothingCategory c,ResourceKey key){if(!Defaults.ContainsKey(sim))Defaults[sim]=new Dictionary<ClothingCategory,ResourceKey>();Defaults[sim][c]=key;}public static SimOutfit DefaultOutfit(SimDescription sim,ClothingCategory c){if(Defaults.ContainsKey(sim)&&Defaults[sim].ContainsKey(c))foreach(SimOutfit o in sim.GetOutfits(ClothingOutfits.NativeCategory(c)))if(o.Key==Defaults[sim][c])return o;return sim.GetOutfit(ClothingOutfits.NativeCategory(c),0);}}
 public static class ClothingCollectionDialog{public static int Calls;public static ClothingOutfitLine Next;public static Action OnChoose;public static ClothingOutfitLine Choose(Sim actor,SimDescription sim,ClothingCategory c,bool catalog){Calls++;if(OnChoose!=null)OnChoose();return Next;}}
 public static class ClothingCategoryMenu{public static string Label(ClothingCategory c){return c.ToString();}public static IEnumerable<ClothingCategory> Categories(SimDescription s){return(ClothingCategory[])Enum.GetValues(typeof(ClothingCategory));}public static ClothingCategory? Resolve(ClothingCategory? c,SimDescription s){return c??ClothingCategory.Everyday;}public static bool Allowed(SimDescription s,ClothingCategory c){return(int)c>=0&&(int)c<7;}}
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static void Error(string message,Exception ex){throw new Exception(message,ex);}}
 public static partial class ClothingOutfits{public static void Release(ClothingOutfitLine line){}}
}
