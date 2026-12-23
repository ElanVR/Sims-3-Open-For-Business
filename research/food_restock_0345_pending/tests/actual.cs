using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.Objects.CookingObjects;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;
class FoodRestockTests0345{
 static int checks;static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
 static ServingContainer Meal(string key){return new ServingContainer{CookingProcess=new Process{Recipe=new Recipe{Key=key}},LotCurrent=Registry.LotValue};}
 static StockData Setup(Sim sim){Registry.Data.Stock.Clear();Registry.LotValue.Items.Clear();Registry.OwnerHousehold=new Household();Registry.OwnerSim=null;Registry.Business.Employees.Clear();SimDescription.Entries.Clear();Market.Sessions.Clear();Bootstrap.Ready=true;Bootstrap.Generation=1;TradeAnimationSession.Starts=0;TradeAnimationSession.Hook=null;Market.FailPlacement=false;BusinessUI.Choice=null;sim.Inventory=new Inventory();sim.LotCurrent=Registry.LotValue;sim.IsSelectable=true;var old=Meal("Pasta");var s=new StockData{Manufactured=true,SoldOut=true,Name=old.CatalogName,Parent=new RefrigeratedDisplay(),Display=null,Sign=new GameObject()};FoodRestock.Capture(s,old);Registry.Data.Stock.Add(s);return s;}
 static RestockItem Action(Sim sim,StockData s){return new RestockItem{Actor=sim,Target=s.Sign,InteractionDefinition=new RestockItem.Definition{Stock=s}};}
 static void Main(){var sim=new Sim();StockData s=Setup(sim);ServingContainer bad=Meal("Soup"),good=Meal("Pasta");sim.Inventory.Add(bad);sim.Inventory.Add(good);Check(FoodRestock.Find(s,sim)==good,"same recipe chosen, not generic catalog name");Check(Action(sim,s).Execute()&&s.Display==good&&sim.Inventory.Contains(bad)&&!sim.Inventory.Contains(good),"actual Run transfers one real plate and keeps wrong recipe");Check(TradeAnimationSession.Starts==1&&Registry.OwnerHousehold.FamilyFunds==1000,"prepared stock is not cloned or charged again");
 s=Setup(sim);good=Meal("Pasta");Registry.OwnerHousehold.SharedFamilyInventory.Inventory.Add(good);Check(FoodRestock.AnySupply(s),"manager detects prepared family supplies without paying again");Check(Action(sim,s).Execute()&&s.Display==good,"family inventory supplies restock");
 s=Setup(sim);good=Meal("Pasta");Registry.LotValue.Items.Add(good);Check(Action(sim,s).Execute()&&s.Display==good,"available lot food supplies restock");
 s=Setup(sim);good=Meal("Pasta");sim.Inventory.Add(good);var family=Meal("Pasta");Registry.OwnerHousehold.SharedFamilyInventory.Inventory.Add(family);Check(FoodRestock.Find(s,sim)==good,"worker inventory precedes family storage");
 s=Setup(sim);good=Meal("Pasta");var foreign=new Inventory();foreign.Add(good);Registry.LotValue.Items.Add(good);Check(FoodRestock.Find(s,sim)==null,"other Sims inventories cannot be taken");
 s=Setup(sim);Check(!FoodRestock.AnySupply(s),"no restock work assigned without actual supplies");Check(!Action(sim,s).Execute()&&TradeAnimationSession.Starts==0,"no supplies means no misleading restock animation");
 s=Setup(sim);good=Meal("Pasta");good.IsSpoiled=true;sim.Inventory.Add(good);Check(FoodRestock.Find(s,sim)==null,"spoiled food excluded");good.IsSpoiled=false;good.Left=0;Check(FoodRestock.Find(s,sim)==null,"empty plate excluded");good.Left=3;good.UseCount=1;Check(FoodRestock.Find(s,sim)==null,"in-use food excluded");good.UseCount=0;good.IsOnHandTool=true;Check(FoodRestock.Find(s,sim)==null,"hand-tool food excluded");good.IsOnHandTool=false;good.HasBeenDestroyed=true;Check(FoodRestock.Find(s,sim)==null,"destroyed object excluded");
 s=Setup(sim);good=Meal("Pasta");sim.Inventory.Add(good);Registry.Data.Stock.Add(new StockData{Display=good});Check(FoodRestock.Find(s,sim)==null,"another product is not stolen as a supply");
 s=Setup(sim);good=Meal("Pasta");sim.Inventory.Add(good);var session=new BusinessSession();session.DiningParties.Add(new RestaurantParty());session.DiningParties[0].Diners.Add(new RestaurantDiner{Plate=good});Market.Sessions.Add(session);Check(FoodRestock.Find(s,sim)==null,"restaurant customer's reserved meal excluded");
 s=Setup(sim);ServingContainer single=new SingleMeal{CookingProcess=new Process{Recipe=new Recipe{Key="Pasta"}}};sim.Inventory.Add(single);Check(FoodRestock.Find(s,sim)==null,"single serving cannot replace family platter");
 s=Setup(sim);good=Meal("Pasta");sim.Inventory.Add(good);Market.FailPlacement=true;Check(!Action(sim,s).Execute()&&sim.Inventory.Contains(good)&&s.SoldOut&&!good.HasBeenDestroyed,"failed placement returns same food to inventory");
 s=Setup(sim);good=Meal("Pasta");good.Position=new Vector3{X=8};Registry.LotValue.Items.Add(good);Market.FailPlacement=true;Check(!Action(sim,s).Execute()&&good.InWorld&&good.Position.X==8&&!good.HasBeenDestroyed,"failed lot placement retains original position");
 s=Setup(sim);good=Meal("Pasta");sim.Inventory.Add(good);TradeAnimationSession.Hook=delegate{good.IsSpoiled=true;};Check(!Action(sim,s).Execute()&&sim.Inventory.Contains(good)&&s.SoldOut,"food is revalidated after animation");
 s=Setup(sim);good=Meal("Pasta");sim.Inventory.Add(good);TradeAnimationSession.Hook=delegate{Bootstrap.Generation++;};Check(!Action(sim,s).Execute()&&sim.Inventory.Contains(good),"world change cannot consume supply");
 s=Setup(sim);good=Meal("Pasta");sim.Inventory.Add(good);good.CatalogName="Localized name changed";Check(Action(sim,s).Execute(),"stable recipe identity survives language change");
 s=Setup(sim);s.FoodRecipeKey=s.FoodContainerType=null;good=Meal("Pasta");sim.Inventory.Add(good);Check(FoodRestock.Find(s,sim)==null&&FoodRestock.Resolve(s,sim,false)==null,"old unknown recipe never guessed by autonomous worker");BusinessUI.Choice=good;Check(Action(sim,s).Execute()&&s.FoodRecipeKey=="Pasta","manual legacy choice records recipe only after success");
 s=Setup(sim);s.FoodRecipeKey=s.FoodContainerType=null;good=Meal("Pasta");sim.Inventory.Add(good);Check(!Action(sim,s).Execute()&&sim.Inventory.Contains(good)&&s.FoodRecipeKey==null,"cancelled picker leaves food and metadata intact");
 s=Setup(sim);good=Meal("Pasta");sim.Inventory.Add(good);Check(Market.Restock(s,sim,null)&&s.Display==good,"direct employee path also resolves supplies");Check(!Market.Restock(s,sim,null),"second restock cannot duplicate a completed unit");
 s=Setup(sim);good=Meal("Pasta");sim.Inventory.Add(good);Registry.OwnerSim=sim;Check(FoodRestock.AnySupply(s),"manager sees on-lot owner supplies");Registry.OwnerSim=null;SimDescription.Entries[9]=new SimDescription{CreatedSim=sim};Registry.Business.Employees.Add(new StaffData{SimId=9});Check(FoodRestock.AnySupply(s),"manager sees on-lot employee supplies");Registry.Business.Employees[0].Quit=true;Check(!FoodRestock.AnySupply(s),"quit employee inventory is not counted as a supply");Console.WriteLine(checks+" food supply/production Run/production Market assertions; native boundaries simulated.");}
}
namespace Sims3.SimIFace{public struct Vector3{public float X;}public enum Slot{None}public static class World{public static void ObjectSetColorTint(object id,float a,float b,float c,float d){}public static void ObjectSetOpacity(object id,float a,float b){}}}
namespace Sims3.Gameplay.Core{public class Lot{public List<GameObject> Items=new List<GameObject>();public T[] GetObjects<T>()where T:GameObject{var result=new List<T>();foreach(var obj in Items)if(obj is T)result.Add((T)obj);return result.ToArray();}}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public string CatalogName="Serving platter";public bool HasBeenDestroyed,IsOnHandTool,InWorld=true;public int UseCount;public GameObject Parent;public Lot LotCurrent;public Inventory Inv;public Vector3 Position,ForwardVector;public object ObjectId=new object();public void Destroy(){HasBeenDestroyed=true;}public void AddToWorld(){InWorld=true;}public void RemoveFromWorld(){InWorld=false;}public void SetPosition(Vector3 v){Position=v;}public void SetForward(Vector3 v){ForwardVector=v;}public bool ParentToSlot(GameObject parent,Slot slot){Parent=parent;return true;}public Slot[] GetContainmentSlots(){return new Slot[0];}public GameObject GetContainedObject(Slot slot){return null;}public string GetLocalizedName(){return CatalogName;}}
 public class FailureObject:GameObject{}public class Inventory{List<GameObject> items=new List<GameObject>();public static Inventory ParentInventory(GameObject o){return o.Inv;}public void Add(GameObject o){items.Add(o);o.Inv=this;o.InWorld=false;}public bool Contains(GameObject o){return items.Contains(o);}public bool TryToRemove(GameObject o){if(!items.Remove(o))return false;o.Inv=null;return true;}public bool TryToMove(GameObject o){if(o.Inv!=null)o.Inv.TryToRemove(o);Add(o);return true;}public List<T> FindAll<T>(bool nested)where T:GameObject{var r=new List<T>();foreach(var o in items)if(o is T)r.Add((T)o);return r;}}
}
namespace Sims3.Gameplay.Objects.CookingObjects{public class Recipe{public string Key;}public class Process{public Recipe Recipe;}public class PreparedFood:GameObject{public bool IsSpoiled;}public class ServingContainer:PreparedFood{public Process CookingProcess;public int Left=8;public bool IsEdible(){return UseCount==0&&Left>0&&!IsSpoiled;}}public class SingleMeal:ServingContainer{}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class RefrigeratedDisplay:GameObject{}}
namespace Sims3.Gameplay.Actors{public class Sim:GameObject{public Inventory Inventory=new Inventory();public bool IsSelectable;public Description SimDescription=new Description();}public class Description{public ulong SimDescriptionId;}}
namespace Sims3.Gameplay.CAS{public class SimDescription{public Sim CreatedSim;public static Dictionary<ulong,SimDescription> Entries=new Dictionary<ulong,SimDescription>();public static SimDescription Find(ulong id){SimDescription result;return Entries.TryGetValue(id,out result)?result:null;}}public class Household{public int FamilyFunds=1000;public Shared SharedFamilyInventory=new Shared();public void ModifyFamilyFunds(int n){FamilyFunds+=n;}}public class Shared{public Inventory Inventory=new Inventory();}}
namespace Sims3.UI{public class ObjectPicker{public class RowInfo{}}}
namespace Elanvr.OpenForBusiness{
 public class StockData{public bool Manufactured,SoldOut,Removed,Clothing,Pets;public object SmallPet;public string FoodRecipeKey,FoodContainerType,Name;public GameObject Display,Parent,Template,Sign;public Slot ParentSlot;public Vector3 Position,Forward;}
 public class Data{public List<StockData> Stock=new List<StockData>();}public class BusinessData{public int StockExpenses;public List<StaffData> Employees=new List<StaffData>();public object Employee(ulong id){return null;}public void Record(double now,LedgerText text,int cost){}}
 public class StaffData{public ulong SimId;public bool Quit;}public class RestaurantDiner{public bool Removed;public GameObject Plate;}public class RestaurantParty{public List<RestaurantDiner> Diners=new List<RestaurantDiner>();}public class BusinessSession{public List<RestaurantParty> DiningParties=new List<RestaurantParty>();}
 public static class Registry{public static Data Data=new Data();public static Lot LotValue=new Lot();public static Household OwnerHousehold=new Household();public static BusinessData Business=new BusinessData();public static Sim OwnerSim;public static BusinessData ForStock(StockData s){return s==null?null:Business;}public static Household Household(BusinessData b){return b==null?null:OwnerHousehold;}public static Lot Lot(BusinessData b){return LotValue;}public static Sim Owner(BusinessData b){return OwnerSim;}public static bool Owns(Sim actor,BusinessData b){return true;}public static StockData StockFor(GameObject obj){foreach(var s in Data.Stock)if(s.Display==obj)return s;return null;}public static Talent Talents(ulong id){return new Talent();}}
 public class Talent{public int Badge(BadgeKind kind){return 0;}}public enum BadgeKind{Restock}public static class TalentBadges{public static void Completed(Sim sim,BadgeKind kind){}}
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static double Now;public static void Bind(GameObject obj){}public static void Trace(string s){}public static void Error(string s,Exception e){throw e;}}
 public static class BusinessUI{public static object Choice;public static Sims3.UI.ObjectPicker.RowInfo ObjectRow(object item,GameObject obj,string name,string state){return new Sims3.UI.ObjectPicker.RowInfo();}public static object Pick(string title,List<Sims3.UI.ObjectPicker.RowInfo> rows){return Choice;}}public static class OFBLocalization{public static string Text(string s){return s;}}
 public class LedgerText{public LedgerText(string s,params object[] args){}}public class ResetException:Exception{}
 public static class Market{public static bool FailPlacement;public static List<BusinessSession> Sessions=new List<BusinessSession>();public static bool OwnsBusinessProperty(BusinessData b){return true;}public static bool CanMark(GameObject obj){return true;}public static int CostToRestock(StockData stock){return 10;}private static GameObject CloneTemplateForRestock(StockData stock){return new GameObject();}private static bool Place(StockData s,GameObject o){if(FailPlacement)return false;o.Parent=s.Parent;o.AddToWorld();return true;}
        public static bool Restock(StockData s,Sim worker,GameObject replacement)
        {

#if GAME
            if(s!=null&&s.SmallPet!=null)return SmallPetRetail.Restock(s,worker,false);
#endif
            if(s!=null&&s.Pets)return PetShop.Restock(s,worker);
            if(s!=null&&s.Clothing)return ClothingRetail.Restock(s,worker);
            BusinessData b=Registry.ForStock(s);if(b==null||s.Removed||!s.SoldOut||worker==null||(!Registry.Owns(worker,b)&&b.Employee(worker.SimDescription.SimDescriptionId)==null)||!OwnsBusinessProperty(b))return false;
            Household owner=Registry.Household(b);if(owner==null)return false;
            GameObject obj=replacement;int cost=0;bool matchingFood=false;
#if GAME
            if(s.Manufactured&&FoodRestock.Applies(s)){if(obj==null)obj=FoodRestock.Find(s,worker);if(!FoodRestock.Matches(s,worker,obj))return false;matchingFood=true;}
#endif

            if(s.Manufactured) {if(obj==null||obj.HasBeenDestroyed||!CanMark(obj)||obj.UseCount>0||(!matchingFood&&s.Name!=obj.CatalogName)||Registry.StockFor(obj)!=null)return false;Inventory inv=Inventory.ParentInventory(obj);if(inv!=worker.Inventory&&inv!=owner.SharedFamilyInventory.Inventory&&obj.LotCurrent!=Registry.Lot(b))return false;}
            else {cost=CostToRestock(s);if(owner.FamilyFunds<cost||s.Template==null||s.Template.HasBeenDestroyed)return false;obj=CloneTemplateForRestock(s);if(obj==null||obj==s.Template||obj is FailureObject){if(obj!=null&&obj!=s.Template)obj.Destroy();return false;}}
            Inventory prior=Inventory.ParentInventory(obj);Vector3 oldPosition=obj.Position,oldForward=obj.ForwardVector;GameObject oldParent=obj.Parent as GameObject;Slot oldSlot=default(Slot);if(oldParent!=null)foreach(Slot slot in oldParent.GetContainmentSlots())if(oldParent.GetContainedObject(slot)==obj){oldSlot=slot;break;}
            if(prior!=null&&!prior.TryToRemove(obj)){if(!s.Manufactured)obj.Destroy();return false;}
            bool placed=Place(s,obj);
            if(!placed) {if(prior!=null)prior.TryToMove(obj);else if(!s.Manufactured)obj.Destroy();else{if(oldParent!=null&&!oldParent.HasBeenDestroyed) obj.ParentToSlot(oldParent,oldSlot);else {obj.SetPosition(oldPosition);obj.SetForward(oldForward);obj.AddToWorld();}}return false;}
            if(cost>0){owner.ModifyFamilyFunds(-cost);b.StockExpenses+=cost;b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("ReposiciÃ³n: {0}",s.Name),-cost);}
            if(s.Sign!=null&&!s.Sign.HasBeenDestroyed)s.Sign.Destroy();s.Sign=null;s.Display=obj;s.SoldOut=false;
            World.ObjectSetColorTint(obj.ObjectId,1,1,1,0);World.ObjectSetOpacity(obj.ObjectId,1,0);
            TalentBadges.Completed(worker,BadgeKind.Restock);

#if GAME
            if(matchingFood)FoodRestock.Capture(s,obj);
#endif
            Bootstrap.Bind(obj);return true;
        }
 }
 public static class SmallPetRetail{public static bool Restock(StockData stock,Sim sim,bool publicShop){return false;}}public static class PetShop{public static bool Restock(StockData stock,Sim sim){return false;}}public static class ClothingRetail{public static bool Restock(StockData stock,Sim sim){return false;}}
 public static class CommercialBusiness{public static bool RouteRestock(Sim sim,GameObject target){return true;}}public static class BadgeServiceRules{public static int RestockLoops(int badge){return 1;}}
 public class TradeAnimationSession:IDisposable{public static int Starts;public static Action Hook;public string EventSummary="";public bool RestockEventsComplete=true;public static TradeAnimationSession Restock(Sim actor){Starts++;return new TradeAnimationSession();}public bool Phase(string name,bool wait){return true;}public bool RestockWork(int loops){if(Hook!=null)Hook();return true;}public void Stop(){}public void Dispose(){}}
 public class RestockItem{public class Definition{public StockData Stock;}public Sim Actor;public GameObject Target;public object InteractionDefinition;public bool Autonomous;void StandardEntry(){}void StandardExit(){}void BeginCommodityUpdates(){}void EndCommodityUpdates(bool done){}public bool Execute(){return Run();}
        private bool Run()
        {
            try{
                Definition def=InteractionDefinition as Definition;int generation=Bootstrap.Generation;
                if(!Bootstrap.Ready||def==null||def.Stock==null||!def.Stock.SoldOut||!CommercialBusiness.RouteRestock(Actor,Target)||generation!=Bootstrap.Generation)return false;
                GameObject replacement=null;
#if GAME
                if(FoodRestock.Applies(def.Stock)){replacement=FoodRestock.Resolve(def.Stock,Actor,Actor.IsSelectable&&!Autonomous);if(replacement==null){Bootstrap.Trace("FOOD_RESTOCK_UNAVAILABLE; product="+def.Stock.Name);return false;}}
#endif
                StandardEntry();BeginCommodityUpdates();bool done=false;
                try{
                    int badge=Registry.Talents(Actor.SimDescription.SimDescriptionId).Badge(BadgeKind.Restock);
                    using(TradeAnimationSession motion=TradeAnimationSession.Restock(Actor)){
                        if(!motion.Phase("Start",true))return false;
                        bool ran=motion.RestockWork(BadgeServiceRules.RestockLoops(badge));
                        bool complete=ran&&motion.Phase("End",true)&&motion.RestockEventsComplete;
                        if(!complete)Bootstrap.Trace("Restock animation incomplete: received="+motion.EventSummary+"; stock retained.");
                        motion.Stop();if(!complete)return false;
                    }
                    done=Bootstrap.Ready&&generation==Bootstrap.Generation&&Market.Restock(def.Stock,Actor,replacement);return done;
                }finally{EndCommodityUpdates(done);StandardExit();}
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Restock",ex);return false;}
        }
 }
}
