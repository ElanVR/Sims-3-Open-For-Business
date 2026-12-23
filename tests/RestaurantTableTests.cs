using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Interfaces;using Sims3.Gameplay.ObjectComponents;using Sims3.SimIFace;
class RestaurantTableTests{
 static int count;static void Check(bool value,string text){if(!value)throw new Exception(text);count++;}
 static LotFake fixture;
 static EatingTable Table(int seats){var t=new EatingTable();t.FoodSlotPairs=new SlotPair[seats];for(int i=0;i<seats;i++){var chair=new NativeDiningChair();chair.Parts.PartDataList.Add(i,new SitData());t.FoodSlotPairs[i]=new SlotPair{ChairSlot=(Slot)(10+i),FoodSlot=(Slot)(20+i)};t.Content.Add((Slot)(10+i),chair);}fixture.Objects.Add(t);return t;}
 static void Reset(){fixture=new LotFake();OFBDebug.Enabled=true;Bootstrap.Logs.Clear();RestaurantTableDiagnostics.Clear();}
 static void Main(){
  Reset();var t=Table(4);Check(((GameObject)t.Content[(Slot)10]).Sittable==null,"Native direct interface fixture has no SittableComponent");var found=RestaurantNative.FindTables(fixture);Check(found.Count==1&&found[0].Seats.Count==4,"Native dining chairs with direct ISittable are accepted");Check(!found[0].Island&&!found[0].Occupied,"Ordinary dining table classification");Check(found[0].Seats[0].Chair==t.Content[(Slot)10]&&found[0].Seats[0].FoodSlot==(Slot)20,"Keep exact native chair/food pairing");
  Reset();t=Table(1);t.Content.Remove((Slot)10);fixture.Objects.Add(new NativeDiningChair());Check(RestaurantNative.FindTables(fixture,true).Count==0,"Nearby unattached chair is not a seat");
  Reset();t=Table(1);t.Content[(Slot)10]=new GameObject();Check(RestaurantNative.FindTables(fixture,true).Count==0,"Decorative chair without sitting interface rejected");
  Reset();t=Table(1);var fallback=new GameObject{Sittable=new SeatComponent()};fallback.Sittable.PartComponent.PartDataList.Add(0,new SitData());t.Content[(Slot)10]=fallback;Check(RestaurantNative.FindTables(fixture).Count==1,"Native helper component fallback supported");
  Reset();t=Table(1);t.Content[(Slot)20]=new GenericProp();Check(RestaurantNative.FindTables(fixture).Count==0,"Any object blocks food slot, including non-GameObject");Check(RestaurantNative.FindTables(fixture,true).Count==1,"Blocked plate slot does not erase structural equipment");
  Reset();t=Table(2);((SitData)((NativeDiningChair)t.Content[(Slot)10]).Parts.PartDataList[0]).ContainedSim=new object();found=RestaurantNative.FindTables(fixture);Check(found.Count==1&&found[0].Seats.Count==1&&found[0].Occupied,"Occupied ordinary seat marks whole table busy");Check(RestaurantNative.FindTables(fixture,true)[0].Seats.Count==2,"Setup retains occupied furniture");
  Reset();t=Table(1);var bar=new Sims3.Gameplay.Objects.Counters.Counter();bar.FoodSlotPairs=t.FoodSlotPairs;bar.Content=t.Content;fixture.Objects.Clear();fixture.Objects.Add(bar);found=RestaurantNative.FindTables(fixture);Check(found.Count==1&&found[0].Island,"Counter island with attached stool detected");
  Reset();t=Table(1);((GameObject)t.Content[(Slot)10]).InWorld=false;Check(RestaurantNative.FindTables(fixture,true).Count==0,"Chair outside world rejected");
  Reset();t=Table(1);t.HasBeenDestroyed=true;Check(RestaurantNative.FindTables(fixture,true).Count==0,"Destroyed table rejected");
  Reset();t=Table(1);t.InWorld=false;Check(RestaurantNative.FindTables(fixture,true).Count==0,"Table outside world rejected");
  Reset();t=Table(1);((NativeDiningChair)t.Content[(Slot)10]).Parts=null;Check(RestaurantNative.FindTables(fixture,true).Count==0,"Uninitialized seat parts rejected without throwing");
  Reset();t=Table(1);((NativeDiningChair)t.Content[(Slot)10]).Parts.PartDataList.Clear();Check(RestaurantNative.FindTables(fixture,true).Count==0,"No SitData is not usable furniture");
  Reset();t=Table(1);t.FoodSlotPairs=null;Check(RestaurantNative.FindTables(fixture).Count==0,"Uninitialized surface ignored");
  Reset();t=Table(1);t.FoodSlotPairs=new SlotPair[]{null,t.FoodSlotPairs[0]};Check(RestaurantNative.FindTables(fixture).Count==1,"Null pair cannot invalidate remaining real pair");Check(RestaurantNative.FindTables(null).Count==0,"Missing lot empty scan");
  Reset();t=Table(1);t.Content[(Slot)20]=new GenericProp();var logs=new List<string>();RestaurantNative.FindTables(fixture,true,logs);Check(logs.Exists(delegate(string s){return s.Contains("food_slot_blocked");})&&logs.Exists(delegate(string s){return s.Contains("attachedSeats=1; freeSeats=0");}),"Diagnostic identifies occupied plate slot");
  Reset();t=Table(1);t.Content.Remove((Slot)10);logs.Clear();RestaurantNative.FindTables(fixture,true,logs);Check(logs.Exists(delegate(string s){return s.Contains("no_attached_chair");}),"Diagnostic identifies unattached chair");
  Reset();var complete=new List<string>();for(int i=0;i<300;i++)complete.Add("table detail "+i);RestaurantTableDiagnostics.Record(fixture,complete);Check(RestaurantTableDiagnostics.Capture(fixture).Count==300&&Bootstrap.Logs.Count==1&&Bootstrap.Logs[0].Contains("table detail 0\n")&&Bootstrap.Logs[0].Contains("table detail 299"),"Full table scan passes to central sink without 200-line truncation");
  complete[0]="changed by caller";Check(RestaurantTableDiagnostics.Capture(fixture)[0]=="table detail 0","Stored scan remains independent of caller mutations");
  OFBDebug.Enabled=false;RestaurantTableDiagnostics.Record(fixture,new List<string>{"OFF_SCAN"});Check(Bootstrap.Logs.Count==1&&!Bootstrap.Logs[0].Contains("OFF_SCAN")&&RestaurantTableDiagnostics.Capture(fixture).Count==300,"Off suppresses both table trace and new retained scan");
  OFBDebug.Enabled=true;RestaurantTableDiagnostics.Record(null,complete);RestaurantTableDiagnostics.Record(fixture,null);Check(Bootstrap.Logs.Count==1,"Missing lot or diagnostic list is safely ignored");
  RestaurantTableDiagnostics.Clear();Check(RestaurantTableDiagnostics.Capture(fixture)[0].Contains("not_observed_yet"),"World cleanup releases cached scan");
  Console.WriteLine(count+" table detection checks PASS (production scanner, native interface/slot doubles; no TS3 executed)");
 }
}
class LotFake:Sims3.Gameplay.Core.Lot{}
namespace Sims3.SimIFace{public enum Slot{None=0}}
namespace Sims3.Gameplay.Interfaces{
 public interface IGameObject{int ObjectId{get;}}
 public interface IEatingSurface{SlotPair[] FoodSlotPairs{get;}}
 public interface ISittable{PartComponent PartComponent{get;}}
 public class SlotPair{public Slot ChairSlot,FoodSlot;}
}
namespace Sims3.Gameplay.ObjectComponents{public class PartData{}public class SitData:PartData{public object ContainedSim;}public class PartComponent{public Dictionary<int,PartData> PartDataList=new Dictionary<int,PartData>();}}
namespace Sims3.Gameplay.Abstracts{
 public class SeatComponent:ISittable{public PartComponent PartComponent{get;set;}public SeatComponent(){PartComponent=new PartComponent();}}
 public class GameObject:IGameObject{static int next;public int ObjectId{get;set;}public bool InWorld=true,HasBeenDestroyed;public SeatComponent Sittable;public GameObject(){ObjectId=++next;}public string GetLocalizedName(){return GetType().Name;}public virtual IGameObject GetContainedObject(Slot s){return null;}}
 public class EatingTable:GameObject,IEatingSurface{public SlotPair[] FoodSlotPairs{get;set;}public Dictionary<Slot,IGameObject> Content=new Dictionary<Slot,IGameObject>();public override IGameObject GetContainedObject(Slot s){IGameObject item;Content.TryGetValue(s,out item);return item;}}
 public class NativeDiningChair:GameObject,ISittable{public PartComponent Parts=new PartComponent();public PartComponent PartComponent{get{return Parts;}}}
 public class GenericProp:IGameObject{public int ObjectId{get{return 999;}}}
}
namespace Sims3.Gameplay.Objects.Counters{public class Counter:EatingTable{}}
namespace Sims3.Gameplay.Core{public class Lot{public ulong LotId=10;public List<GameObject> Objects=new List<GameObject>();public List<T> GetObjects<T>()where T:class{var result=new List<T>();foreach(var o in Objects)if(o is T)result.Add(o as T);return result;}}}
namespace Sims3.Gameplay.ActorSystems{public static class SittingHelpers{public static ISittable CastToSittable(GameObject obj){return obj as ISittable??obj.Sittable;}}}
namespace Elanvr.OpenForBusiness{public class RestaurantSeatInfo{public GameObject Chair;public Slot FoodSlot;}public class RestaurantTableInfo{public GameObject Table;public bool Island,Occupied;public List<RestaurantSeatInfo> Seats=new List<RestaurantSeatInfo>();}}

namespace Elanvr.OpenForBusiness{public static class OFBDebug{public static bool Enabled;}public static class Bootstrap{public static List<string> Logs=new List<string>();public static void Trace(string line){Logs.Add(line);}}}
