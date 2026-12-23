// Native engine boundary only. Compiled into a separate assembly so the
// production ownership check can distinguish native and mod object types.
using System;using System.Collections.Generic;
namespace Sims3.Gameplay{public delegate void Function();public static class GameStates{public static bool IsGameShuttingDown;}}
namespace Sims3.SimIFace{
 public class ResetException:Exception{} public delegate int CommandHandler(object[] args);
 public static class CommandSystem{public static CommandHandler Handler;public static bool RegisterCommand(string a,string b,CommandHandler h,bool c){Handler=h;return true;}}
 public static class GameUtils{public static int World=1;public static int GetCurrentWorld(){return World;}}
 public static class Simulator{public static long Ticks;public static long TicksElapsed(){return Ticks;}public static void Sleep(uint n){Ticks+=1000;}}
}
namespace Sims3.Gameplay.Autonomy{public class BoundaryMarker{}}
namespace Sims3.Gameplay.Core{public class BoundaryMarker{}}
namespace Sims3.Gameplay.ActorSystems{public class Posture{public Posture PreviousPosture;}}
namespace Sims3.Gameplay.Abstracts{
 public class Component{public List<Sims3.Gameplay.Interactions.InteractionObjectPair> InteractionsInventory=new List<Sims3.Gameplay.Interactions.InteractionObjectPair>();}
 public class GameObject{public static List<GameObject> All=new List<GameObject>();public bool HasBeenDestroyed;public object LotCurrent;public GameObject Parent;public Sims3.Gameplay.CAS.Inventory Inventory;public Component ItemComp=new Component();public List<GameObject> Contents=new List<GameObject>();public List<Sims3.Gameplay.Interactions.InteractionObjectPair> Interactions=new List<Sims3.Gameplay.Interactions.InteractionObjectPair>();public GameObject(){All.Add(this);}public object GetContainmentSlots(){return null;}public List<T> GetContainedObjectList<T>(object slots)where T:GameObject{List<T> a=new List<T>();foreach(GameObject o in Contents)if(o is T)a.Add((T)o);return a;}public void UnParent(){if(Parent!=null)Parent.Contents.Remove(this);Parent=null;}public virtual void Destroy(){HasBeenDestroyed=true;}public void RemoveInteractionByType(Sims3.Gameplay.Interactions.InteractionDefinition d){Interactions.RemoveAll(delegate(Sims3.Gameplay.Interactions.InteractionObjectPair p){return p.InteractionDefinition.GetType()==d.GetType();});}}
 public class NativeDecor:GameObject{} public class NativeDefinition:Sims3.Gameplay.Interactions.InteractionDefinition{}
}
namespace Sims3.Gameplay.CAS{
 using Sims3.Gameplay.Abstracts;
 public class Inventory{public static bool MoveWorks=true;public List<GameObject> Items=new List<GameObject>();public bool IsEmpty{get{return Items.Count==0;}}public List<T> FindAll<T>(bool n)where T:GameObject{List<T> a=new List<T>();foreach(GameObject o in Items)if(o is T)a.Add((T)o);return a;}public bool TryToMove(GameObject o){if(!MoveWorks)return false;o.UnParent();if(!Items.Contains(o))Items.Add(o);return true;}public bool TryToRemove(GameObject o){return Items.Remove(o);}public static Inventory ParentInventory(GameObject o){foreach(Household h in Household.sHouseholdList)if(h.SharedFamilyInventory.Inventory.Items.Contains(o))return h.SharedFamilyInventory.Inventory;return null;}}
 public class SharedInventory{public Inventory Inventory=new Inventory();}public class SimDescription{public Sims3.Gameplay.Actors.Sim CreatedSim;}
 public class Household{public static List<Household> sHouseholdList=new List<Household>();public static Household ActiveHousehold;public SharedInventory SharedFamilyInventory=new SharedInventory();public List<SimDescription> SimDescriptions=new List<SimDescription>();}
}
namespace Sims3.Gameplay.Interactions{
 public class InteractionDefinition{}public class InteractionObjectPair{public InteractionDefinition InteractionDefinition;public InteractionObjectPair(InteractionDefinition d){InteractionDefinition=d;}}
 public class InteractionInstance{public InteractionDefinition InteractionDefinition=new InteractionDefinition();}
 public class Queue{public bool RefuseCancellation;public List<InteractionInstance> InteractionList=new List<InteractionInstance>();public Sims3.Gameplay.Actors.Sim Owner;public void CancelInteraction(InteractionInstance a,bool n){if(!RefuseCancellation){InteractionList.Remove(a);if(Owner.CurrentInteraction==a)Owner.CurrentInteraction=null;}}}
}
namespace Sims3.Gameplay.Actors{
 using Sims3.Gameplay.Interactions;
 public class Sim:Sims3.Gameplay.Abstracts.GameObject{public static Sim ActiveActor;public bool IsSelectable=true;public InteractionInstance CurrentInteraction;public Queue InteractionQueue;public Sims3.Gameplay.ActorSystems.Posture Posture;public List<InteractionObjectPair> SoloInteractions=new List<InteractionObjectPair>();public Sim(){InteractionQueue=new Queue{Owner=this};}public void PopPosture(){Posture=Posture.PreviousPosture;}}
}
namespace Sims3.Gameplay{public static class Queries{public static T[] GetObjects<T>()where T:Sims3.Gameplay.Abstracts.GameObject{List<T> a=new List<T>();foreach(var o in Sims3.Gameplay.Abstracts.GameObject.All)if(o is T&&!o.HasBeenDestroyed)a.Add((T)o);return a.ToArray();}}}
namespace Sims3.Gameplay.UI{public class Options{public bool SaveGameInProgress;}public class Responder{public static Responder Instance=new Responder();public Options OptionsModel=new Options();}}
namespace Sims3.UI{public class ObjectPicker{public class RowInfo{public object Item;public RowInfo(object item){Item=item;}}}public static class TwoButtonDialog{public static bool Answer=true;public static int Calls;public static bool Show(string a,string b,string c){Calls++;return Answer;}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{
 public class FittingBooth:Sims3.Gameplay.Abstracts.GameObject{public void Recover(){}}public class CustomerBag:Sims3.Gameplay.Abstracts.GameObject{public List<Elanvr.OpenForBusiness.BasketItem> Items=new List<Elanvr.OpenForBusiness.BasketItem>();}
}
namespace Elanvr.OpenForBusiness{
 public static class BusinessUI{public static string Choice;public static int PickCalls;public static Action DuringPick;public static Sims3.UI.ObjectPicker.RowInfo Row(object item,string label,string description){return new Sims3.UI.ObjectPicker.RowInfo(item);}public static object Pick(string title,List<Sims3.UI.ObjectPicker.RowInfo> rows){PickCalls++;if(DuringPick!=null)DuringPick();return Choice;}}
 public class BusinessData{public int World;}public class StockData{public bool Pets;public bool Removed;public int World;}public class BasketItem{public bool Returned;}
 public class DisplayFoodHold{public int World;}public static class DisplayFood{public static int Releases;public static void ReleaseForRemoval(){Releases++;}}public static class BusinessCatalogCollection{public static int Removals;public static void RemoveEntries(){Removals++;}}public class PetPurchaseData{public int World;}public class SaveData{public List<PetPurchaseData> PetPurchases=new List<PetPurchaseData>();public List<DisplayFoodHold> DisplayFood=new List<DisplayFoodHold>();public List<BusinessData> Businesses=new List<BusinessData>();public List<StockData> Stock=new List<StockData>();public List<BasketItem> PendingReturns=new List<BasketItem>();public List<object> ClothingCollections=new List<object>();}
 public static class Registry{public static SaveData Backing;public static int Creations;public static SaveData Data{get{if(Backing==null){Backing=new SaveData();Creations++;}return Backing;}}public static void Clear(){Backing=null;}public static BusinessData At(object lot){return null;}public static Sims3.Gameplay.CAS.Household Household(BusinessData b){return null;}}
 public class VisitData{public List<BasketItem> BasketItems=new List<BasketItem>();}public class BusinessSession{public BusinessData Business;public List<VisitData> Customers=new List<VisitData>();}
 public static class Market{public static List<BusinessSession> Sessions=new List<BusinessSession>();public static bool ReturnWorks=true;public static int Unregistered;public static bool RestoreForRemoval(BasketItem b){if(!ReturnWorks)return false;b.Returned=true;return true;}public static void Unregister(BusinessData b){Registry.Data.Businesses.Remove(b);Unregistered++;}public static void Stop(){Sessions.Clear();}}
 public static class Bootstrap{public static bool Ready=true,Retired;public static int Generation=1;public static List<Sims3.Gameplay.Function> Deferred=new List<Sims3.Gameplay.Function>();public static List<string> Reports=new List<string>(),Errors=new List<string>(),Notices=new List<string>();public static void Notify(Sims3.Gameplay.Actors.Sim s,string text,bool err){Notices.Add(text);}public static void RuntimeReport(string s){Reports.Add(s);}public static void Error(string s,Exception e){Errors.Add(e.Message);}public static void Defer(Sims3.Gameplay.Function f){Deferred.Add(f);}public static void RetireForRemoval(){Ready=false;Retired=true;Generation++;}}
 public static class SaleTool{public static void Stop(){}}public static class BusinessBuildTools{public static void Shutdown(){}}public static class ClothingFittingJourney{public static void RecoverOrphans(){}}public static class ClothingTrial{public static void RestoreForRemoval(){}}
 public static class ClothingAccess{public static int Restored;public static void Restore(){Restored++;}public static void RefreshAll(){}}
 public static class EmployeeMarkers{public static void Start(){}public static void Stop(){}}public static class CustomerIndicators{public static void Stop(){}}public static class BusinessHud{public static void Start(){}public static void Stop(){}}public static class TalentBadges{public static void Start(){}public static void Stop(){}}
 public static class CustomerBasket{public static int Exits;public static void ExitCarry(Sims3.Gameplay.Actors.Sim s,Sims3.Gameplay.Abstracts.GameObject b){Exits++;}}
}
