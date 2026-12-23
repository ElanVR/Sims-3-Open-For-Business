// Executes production eligibility and registration against controlled catalog objects.
using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;
using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.SimIFace;
class MerchandiseEligibilityTests {
 static int checks;static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
 static void Main(){
  var business=new BusinessData();var shelf=new Table();var decor=new Decoration{ItemComp=null,Parent=shelf};
  shelf.Child=decor;Check(Market.CanMark(decor),"decoration on a shelf need not have personal inventory component");
  var stock=Market.Mark(business,decor);Check(stock!=null&&stock.Parent==shelf&&stock.ParentSlot==Slot.A&&stock.Display==decor,"registration retains original shelf and exact slot");
  Check(stock.Template!=null&&stock.Template!=decor&&!stock.Template.InWorld,"shelf decoration gets its own restock template");
  foreach(GameObject obj in new GameObject[]{new Table(),new Door(),new Windows(),new Computer(),new Phone(),new Trashcan(),new FireAlarm()}){
   obj.ItemComp=null;Check(Market.CanMark(obj),"catalog merchandise accepted: "+obj.GetType().Name);
   Check(Market.Mark(business,obj)!=null,"actual registration accepted: "+obj.GetType().Name);
  }
  Check(!Market.CanMark(null)&&!Market.CanMark(new Decoration{HasBeenDestroyed=true}),"invalid objects rejected");
  Check(!Market.CanMark(new Decoration{Product=null}),"uncatalogued engine objects rejected");
  Check(Market.CanMark(new Decoration{Value=0,Cost=25}),"depreciated item with catalog value remains merchandise");
  Check(!Market.CanMark(new Decoration{Inventory=new Inventory{IsEmpty=false}}),"nonempty storage cannot silently transfer its contents");
  Check(Market.Mark(business,new Table{Child=new Decoration()})==null,"occupied display furniture cannot take other merchandise with it");
  Check(Market.Mark(business,new Decoration{UseCount=1})==null,"in-use object cannot be detached by sale tool");
  Check(!Market.CanMark(new Untransferable{ItemComp=null}),"object forbidden from family inventory needs personal transfer support");
  var unique=new UniqueDecoration();stock=Market.Mark(business,unique);Check(stock!=null&&stock.Manufactured&&stock.Template==null&&unique.CloneCalls==0,"unique objects sell their original instead of duplicating");
  var broken=new BrokenCloneDecoration();stock=Market.Mark(business,broken);Check(stock!=null&&stock.Manufactured&&stock.Template==null,"unsupported clone becomes one-off merchandise without breaking tool");
  foreach(GameObject obj in new GameObject[]{new Mailbox(),new Marker(),new Sims3.Gameplay.Objects.Register.ShoppingRegister(),new Sims3.Gameplay.Objects.ElanvrBusiness.CustomerBag(),new Sims3.Gameplay.Objects.ElanvrBusiness.RestockSign()})Check(!Market.CanMark(obj),"business/world infrastructure protected: "+obj.GetType().Name);
  Console.WriteLine(checks+" merchandise assertions passed (production eligibility/registration; native catalog and placement simulated)");
 }
 class Decoration:GameObject{}class UniqueDecoration:Decoration,GameObject.IDoNotDuplicateOnClone{}class BrokenCloneDecoration:Decoration{public override object Clone(){throw new NotSupportedException();}}
 class Table:GameObject{}class Computer:GameObject{}class Phone:GameObject{}class Trashcan:GameObject{}class FireAlarm:GameObject{}class Mailbox:GameObject{}class Marker:GameObject{}class Untransferable:GameObject,ICanNotAddToFamilyInventory{}
}
namespace Sims3.SimIFace{public enum Slot{A}public struct Vector3{}public class ResetException:Exception{}}
namespace Sims3.Gameplay{public interface ICanNotAddToFamilyInventory{}public class Inventory{public bool IsEmpty=true;}}
namespace Sims3.Gameplay.Interfaces{public interface IHasCustomPrice{}}
namespace Sims3.Gameplay.Abstracts{
 public class Product{}public class GameObject{
  public interface IDoNotDuplicateOnClone{}
  public bool InWorld=true,HasBeenDestroyed;public int Value=20,Cost=30,UseCount,CloneCalls;public Product Product=new Product();public object ItemComp=new object(),SculptureComponent;public Inventory Inventory;public GameObject Parent,Child;public object LotCurrent=Registry.WorldLot;public string CatalogName="Catalog item";public Vector3 Position,ForwardVector;
  public Slot[] GetContainmentSlots(){return new[]{Slot.A};}public GameObject GetContainedObject(Slot slot){return Child??(Parent==null?null:this);}
  public List<T> GetContainedObjectList<T>(Slot[] slots)where T:class{var list=new List<T>();if(Child!=null)list.Add(Child as T);return list;}
  public virtual object Clone(){CloneCalls++;return new GameObject();}public void Destroy(){HasBeenDestroyed=true;}public void RemoveFromWorld(){InWorld=false;}
 }
 public class Door:GameObject{}public class Windows:GameObject{}public class FailureObject:GameObject{}
}
namespace Sims3.Gameplay.Actors{public class Sim:GameObject{}}
namespace Sims3.Gameplay.Core{public class Lot:GameObject{}}
namespace Sims3.Gameplay.Objects.RabbitHoles{public class RabbitHole:GameObject{}}
namespace Sims3.Gameplay.Objects.Register{public class ShoppingRegister:GameObject{}public class ConsignmentRegister:GameObject{}}
namespace Sims3.Gameplay.Objects.CookingObjects{public class ServingContainer:GameObject{}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class RestockSign:GameObject{}public class CustomerBag:GameObject{}public class OpenClosedSign:GameObject{}}
namespace Sims3.Gameplay.CAS{public class Household{public static Household GetPersistGroup(){return new Household();}public void AttachObject(GameObject obj){}}}
namespace Elanvr.OpenForBusiness{
 public static class ClothingRetail{public static bool IsFixture(GameObject o){return false;}public static bool IsRack(GameObject o){return false;}public static StockData Mark(BusinessData b,GameObject o){throw new Exception("Non-clothing fixture reached clothing branch");}}
 public class BusinessData{public int World,LotId,PricePercent=100;}
 public class StockData{public bool Pets;public int World,LotId,Value,PricePercent;public GameObject Display,Parent,Template;public Slot ParentSlot;public string Name;public Vector3 Position,Forward;public bool Manufactured;}
 public static class Registry{public static object WorldLot=new object();public static SaveData Data=new SaveData();public static object Lot(BusinessData b){return WorldLot;}public static StockData StockFor(GameObject obj){foreach(var s in Data.Stock)if(s.Display==obj)return s;return null;}}
 public class SaveData{public List<StockData> Stock=new List<StockData>();}
 public static class Bootstrap{public static void Bind(GameObject obj){}public static void Error(string where,Exception ex){}}
 public static class CustomerProductSelection{public static void Describe(StockData s){}}
 public static partial class Market{public static bool IsBusinessSign(GameObject obj){return obj is Sims3.Gameplay.Objects.ElanvrBusiness.OpenClosedSign;}}
}
