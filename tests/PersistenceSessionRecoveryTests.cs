// Executes Market.Recover and its migration helpers from the production source.
// Native deserialization is the boundary: situations arrive restored, statics absent.
using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
class PersistenceSessionRecoveryTests
{
    static int checks;
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);checks++;}
    static void Reset(){Registry.Data=new SaveData();Market.Sessions.Clear();Situation.sAllSituations.Clear();LotManager.Lots.Clear();Household.All.Clear();Household.NpcHousehold=null;Bootstrap.Messages.Clear();}
    static BusinessSession Restored(bool publicBusiness){
        var lot=new Lot{LotId=20,Unowned=publicBusiness};LotManager.Lots.Add(lot);
        var owner=new Household{HouseholdId=10,LotHome=publicBusiness?null:lot};Household.All.Add(owner);if(publicBusiness)Household.NpcHousehold=owner;
        var business=new BusinessData{World=1,LotId=20,OwnerHouseholdId=10,Name="Existing business",PublicClothing=publicBusiness,PublicRestaurant=publicBusiness,PublicSalon=publicBusiness,Open=true,StaffOnDuty=true,Revenue=12345,ServicePrice=87};
        business.Employees.Add(new StaffData{SimId=30,UnpaidWages=43,Uniform="persistent-uniform"});business.Customers.Add(new CustomerData{SimId=40,Stars=4});business.RestaurantDebts.Add(new Receipt{Completed=true,Amount=99});
        var session=new BusinessSession{Business=business,Lot=lot};Situation.sAllSituations.Add(session);return session;
    }
    static StockData Stock(BusinessSession session){return new StockData{World=1,LotId=20,Display=new GameObject{InWorld=true},Template=new GameObject{InWorld=false}};}
    static int Main(){try{
        Reset();var session=Restored(false);var business=session.Business;
        var direct=Stock(session);var basket=Stock(session);var unit=Stock(session);var suggested=Stock(session);var tried=Stock(session);
        var receipt=new Receipt{Completed=true,Amount=321};var item=new BasketItem{Stock=unit,Paid=true,Object=new GameObject(),Receipt=receipt};
        var visit=new VisitData{Business=business,Stock=direct,SuggestedClothingStock=suggested,ClothingTriedStock=tried};visit.Basket.Add(basket);visit.Basket.Add(direct);visit.BasketItems.Add(item);session.Customers.Add(visit);
        Market.Recover();
        Check(Registry.Data.Businesses.Count==1&&Object.ReferenceEquals(Registry.Data.Businesses[0],business),"Adopt the exact private graph retained by the native situation");
        Check(!session.SituationExited&&session.Recoveries==1&&Market.Sessions.Count==1,"Retained private situation resumes instead of cancelling workers");
        Check(business.Name=="Existing business"&&business.Revenue==12345&&business.ServicePrice==87&&business.Open&&business.StaffOnDuty,"Business settings and money survive adoption");
        Check(business.Employees.Count==1&&business.Employees[0].SimId==30&&business.Employees[0].UnpaidWages==43&&business.Employees[0].Uniform=="persistent-uniform","Employee identity, wages and uniforms survive");
        Check(business.Customers[0].Stars==4&&business.RestaurantDebts[0].Completed&&business.RestaurantDebts[0].Amount==99,"Loyalty and settled restaurant receipts survive");
        Check(Registry.Data.Stock.Count==5&&Registry.Data.Stock.Contains(direct)&&Registry.Data.Stock.Contains(basket)&&Registry.Data.Stock.Contains(unit)&&Registry.Data.Stock.Contains(suggested)&&Registry.Data.Stock.Contains(tried),"Only directly retained stocks enter the registry once");
        Check(Object.ReferenceEquals(visit.BasketItems[0],item)&&Object.ReferenceEquals(item.Receipt,receipt)&&item.Paid&&receipt.Amount==321,"Escrow object and paid receipt are preserved without charging again");
        Check(business.LastTick==Bootstrap.Now&&business.Employees[0].UnpaidWages==43,"Recover sets the wage clock without accruing loading-screen wages");
        Market.Recover();Check(Registry.Data.Businesses.Count==1&&Registry.Data.Stock.Count==5&&Market.Sessions.Count==1&&!session.SituationExited,"Recovery is idempotent");
        Check(Bootstrap.Messages.Count==1,"Only the actual adoption is logged");

        Reset();session=Restored(true);Market.Recover();
        Check(Registry.Data.Businesses.Count==1&&!session.SituationExited&&session.Recoveries==1,"Unowned community situation resumes");
        Check(session.Business.PublicClothing&&session.Business.PublicRestaurant&&session.Business.PublicSalon,"Mixed public services retain their full flags");
        Check(session.Business.Employees.Count==1&&session.Business.Employees[0].SimId==30,"Existing NPC identity is retained for reacquisition");

        Reset();session=Restored(false);session.Business.World=2;Market.Recover();Check(Registry.Data.Businesses.Count==0&&session.SituationExited,"Never migrate another world's graph");
        Reset();session=Restored(false);session.Business.LotId=0;Market.Recover();Check(Registry.Data.Businesses.Count==0&&session.SituationExited,"Reject missing lot identity");
        Reset();session=Restored(false);session.Lot=new Lot{LotId=21};Market.Recover();Check(Registry.Data.Businesses.Count==0&&session.SituationExited,"Situation lot must be the original registered lot");
        Reset();session=Restored(false);Household.All.Clear();Market.Recover();Check(Registry.Data.Businesses.Count==0&&session.SituationExited,"Reject a missing owner");
        Reset();session=Restored(false);Household.All[0].LotHome=null;Market.Recover();Check(Registry.Data.Businesses.Count==0&&session.SituationExited,"Do not restore a business after its property was sold");
        Reset();session=Restored(false);Household.All[0].RealEstateManager.Property=new Sims3.Gameplay.RealEstate.PropertyData{World=1,IsFullOwner=true};Household.All[0].LotHome=null;Market.Recover();Check(Registry.Data.Businesses.Count==1&&!session.SituationExited,"Full community property ownership also validates a private business");
        Reset();session=Restored(true);session.Lot.Unowned=false;Market.Recover();Check(Registry.Data.Businesses.Count==0&&session.SituationExited,"Do not adopt a public business on a newly owned lot");
        Reset();session=Restored(true);Household.NpcHousehold=new Household{HouseholdId=999};Market.Recover();Check(Registry.Data.Businesses.Count==0&&session.SituationExited,"A public graph requires its original NPC household");

        Reset();session=Restored(false);var canonical=new BusinessData{World=1,LotId=20,Name="Canonical"};Registry.Data.Businesses.Add(canonical);Market.Recover();
        Check(Registry.Data.Businesses.Count==1&&Object.ReferenceEquals(Registry.Data.Businesses[0],canonical)&&session.SituationExited,"A retained graph cannot overwrite an existing business for the same lot");
        Reset();session=Restored(false);Registry.Data.Businesses.Add(session.Business);Market.Recover();Check(!session.SituationExited&&session.Recoveries==1&&Bootstrap.Messages.Count==0,"Correctly persisted businesses use the established recovery path");
        Reset();session=Restored(false);var duplicate=new BusinessSession{Business=session.Business,Lot=session.Lot};Situation.sAllSituations.Add(duplicate);Market.Recover();Check(!session.SituationExited&&duplicate.SituationExited&&Market.Sessions.Count==1,"Native duplicate situations retain one canonical session");

        Reset();session=Restored(false);visit=new VisitData{Business=session.Business};session.Customers.Add(visit);
        direct=Stock(session);var foreign=Stock(session);foreign.World=2;var otherLot=Stock(session);otherLot.LotId=21;var removed=Stock(session);removed.Removed=true;var existing=Stock(session);existing.Display=direct.Display;
        Registry.Data.Stock.Add(existing);visit.Stock=direct;visit.Basket.Add(null);visit.Basket.Add(foreign);visit.Basket.Add(otherLot);visit.Basket.Add(removed);visit.BasketItems.Add(null);var unrelated=Stock(session);session.Customers.Add(new VisitData{Business=new BusinessData(),Stock=unrelated});Market.Recover();
        Check(Registry.Data.Stock.Count==1&&Object.ReferenceEquals(Registry.Data.Stock[0],existing),"No removed, foreign, unrelated or conflicting stock replaces the registered item");
        Reset();session=Restored(false);Situation.sAllSituations.Add(new BusinessSession{Business=null});session.SituationExited=true;Market.Recover();Check(Registry.Data.Businesses.Count==0,"Exited situations and null business graphs are not resurrected");
        Console.WriteLine("Production Market persistence recovery PASS; checks="+checks+"; native_game_executed=false");return 0;
    }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public object ObjectId;public bool InWorld,HasBeenDestroyed;public void SetPosition(object p){}public void SetForward(object p){}public void EnableFootprint(uint n){}public void RemoveFromWorld(){InWorld=false;}public void Destroy(){HasBeenDestroyed=true;}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class RestockSign:GameObject{}}
namespace Sims3.Gameplay.Core{public class Lot{public ulong LotId;public bool Unowned;}public static class LotManager{public static List<Lot> Lots=new List<Lot>();public static Lot GetLot(ulong id){return Lots.Find(delegate(Lot l){return l.LotId==id;});}}}
namespace Sims3.Gameplay.CAS{public class Household{public ulong HouseholdId;public Lot LotHome;public static List<Household> All=new List<Household>();public static Household NpcHousehold;public Sims3.Gameplay.RealEstate.RealEstateManager RealEstateManager=new Sims3.Gameplay.RealEstate.RealEstateManager();public static Household Find(ulong id){return All.Find(delegate(Household h){return h.HouseholdId==id;});}}}
namespace Sims3.Gameplay.RealEstate{public class PropertyData{public bool IsFullOwner;public int World;}public class RealEstateManager{public PropertyData Property;public PropertyData FindProperty(Lot lot){return Property;}}}
namespace Sims3.Gameplay.Autonomy{public class Situation{public static List<Situation> sAllSituations=new List<Situation>();public bool SituationExited;public void Exit(){SituationExited=true;}}}
namespace Sims3.SimIFace{public static class GameUtils{public static int GetCurrentWorld(){return 1;}}public static class World{public static void ObjectSetColorTint(object o,float a,float b,float c,float d){}public static void ObjectSetOpacity(object o,float a,float b){}}}
namespace Elanvr.OpenForBusiness{
 public class Receipt{public bool Completed;public int Amount;}
 public class BasketItem{public StockData Stock;public bool Paid;public GameObject Object;public Receipt Receipt;}
 public class VisitData{public BusinessData Business;public StockData Stock,SuggestedClothingStock,ClothingTriedStock;public List<StockData> Basket=new List<StockData>();public List<BasketItem> BasketItems=new List<BasketItem>();}
 public class BusinessSession:Situation{public BusinessData Business;public Lot Lot;public int Recoveries;public List<VisitData> Customers=new List<VisitData>();public void RecoverOnLoad(){Recoveries++;}}
 public class BusinessData{public int World,ServicePrice;public ulong LotId,OwnerHouseholdId;public string Name;public long Revenue;public double LastTick;public bool PublicClothing,PublicRestaurant,PublicSalon,Open,StaffOnDuty;public bool PublicCommunity{get{return PublicClothing||PublicRestaurant||PublicSalon;}}public List<StaffData> Employees=new List<StaffData>();public List<CustomerData> Customers=new List<CustomerData>();public List<Receipt> RestaurantDebts=new List<Receipt>();}
 public class StaffData{public ulong SimId;public int UnpaidWages;public string Uniform;public bool OnBreak;public double BreakUntil;}
 public class CustomerData{public ulong SimId;public int Stars;}
 public class StockData{public bool Pets;public int World;public ulong LotId;public bool Removed,Clothing,TemplatePreviewActive,SoldOut;public GameObject Display,Template,Sign;public object TemplatePreviewPosition,TemplatePreviewForward;public List<uint> TemplatePreviewFootprints;public bool Available{get{return !Removed&&!SoldOut&&Display!=null&&!Display.HasBeenDestroyed&&Display.InWorld;}}}
 public class SaveData{public List<BusinessData> Businesses=new List<BusinessData>();public List<StockData> Stock=new List<StockData>();}
 public static class Registry{public static SaveData Data=new SaveData();public static Household Household(BusinessData b){return Sims3.Gameplay.CAS.Household.Find(b.OwnerHouseholdId);}public static Lot Lot(BusinessData b){return b.World==1?LotManager.GetLot(b.LotId):null;}}
 public static class Bootstrap{public static double Now=100;public static List<string> Messages=new List<string>();public static void Trace(string text){Messages.Add(text);}public static void Bind(GameObject obj){}}
 public static class MixedBusinessRules{public static void Migrate(BusinessData b){}}
 public static class ClothingCommunity{public static bool Unowned(Lot lot){return lot!=null&&lot.Unowned;}}
 public static class ClothingRetail{public static void RecoverStock(StockData stock){}}
}
