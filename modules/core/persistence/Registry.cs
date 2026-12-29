using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    [Persistable]
    public sealed class StockData
    {
        public int World;
        public ulong LotId;
        public GameObject Display, Template, Sign;
        public Vector3 Position, Forward;
        public GameObject Parent;
        public Slot ParentSlot;
        public int Value, PricePercent=100, CustomPrice;
        public int Crapness;
        public ulong CatalogKey;
        public string UpgradeCategory;
        public string Name;
        public string SignVariant;
        public bool SoldOut, Manufactured, Removed;
        public double PublicRestockAt;
        public bool Clothing,Pets;
#if GAME
        public SmallPetSale SmallPet;
        public string FoodRecipeKey,FoodContainerType;
        public int CraftRecipeId,CraftPreset;public bool CraftDefective;
#endif

        public bool SaleVehicleOwnerSaved;public Lot SaleVehicleOwner,SaleVehicleHome;
        public bool BoughtWholesale;public int WholesalePurchaseCost;
        public bool BulkProduce; // 0.39.3: unit of a bulk-stocked produce bin (hidden, bin shows the TS2 full model)
#if GAME
        public bool Stored; // 0.40.19: unit inside the inventory of a produce stand or freezer (Parent); it has no sign of its own
#endif
        public bool TownStock; // 0.40.15: food the town itself put in an empty fridge of an unowned lot
        public bool TemplatePreviewActive;
        public Vector3 TemplatePreviewPosition,TemplatePreviewForward;
        public List<uint> TemplatePreviewFootprints=new List<uint>();
        public StockData() { }
#if GAME
        public GameObject ClickTarget { get { return Stored?Parent:SoldOut?Sign:Display; } }
        // What stands in the shop: the article itself, or the display whose inventory holds it.
        public GameObject Shown { get { return Stored?Parent:Display; } }
        public bool Available { get { return !Removed && !SoldOut && Display!=null && !Display.HasBeenDestroyed && (Stored?ShopStorage.Holds(Parent,Display):Display.InWorld); } }
#else
        public GameObject ClickTarget { get { return SoldOut?Sign:Display; } }
        public GameObject Shown { get { return Display; } }
        public bool Available { get { return !Removed && !SoldOut && Display!=null && !Display.HasBeenDestroyed && Display.InWorld; } }
#endif
        public int Price { get { return CustomPrice>0?CustomPrice:BusinessRules.Price(Value,PricePercent); } }
    }
    [Persistable]
    public sealed class SaveData
    {
        public int Schema=1;
        public List<DisplayFoodHold> DisplayFood=new List<DisplayFoodHold>();
        public ulong BusinessCollectionId;
        public int BusinessCollectionPresetSchema;
        public List<BusinessData> Businesses=new List<BusinessData>();
        public List<StockData> Stock=new List<StockData>();
        public List<TalentData> Talents=new List<TalentData>();
#if GAME
        public List<RestaurantCouponReward> RestaurantCouponRewards=new List<RestaurantCouponReward>();
        public List<InfluenceOrderState> InfluenceOrders=new List<InfluenceOrderState>();
        public List<WorkbenchServoState> Servos=new List<WorkbenchServoState>();
#endif
        public List<HiringPoolData> HiringPools=new List<HiringPoolData>();
        public List<BasketItem> PendingReturns=new List<BasketItem>();
        public List<PetPurchaseData> PetPurchases=new List<PetPurchaseData>();
        public int ClothingSystemChoice;
        public ulong ClothingOutfitSerial;
        public List<HouseholdClothing> ClothingCollections=new List<HouseholdClothing>();
        public List<ClothingBoothMemory> ClothingMemories=new List<ClothingBoothMemory>();
    }
    public static class Registry
    {
        [PersistableStatic] private static SaveData sData;
        public static SaveData Data { get { if(sData==null)sData=new SaveData();return sData; } }
        public static void Clear(){sData=null;}
        public static BusinessData At(Lot lot)
        { if(lot==null)return null;foreach(BusinessData b in Data.Businesses)if(b.LotId==lot.LotId && b.World==(int)GameUtils.GetCurrentWorld())return b;return null; }
        public static BusinessData ForStock(StockData stock)
        { if(stock==null)return null;foreach(BusinessData b in Data.Businesses)if(b.LotId==stock.LotId&&b.World==stock.World)return b;return null; }
        public static TalentData Talents(ulong id)
        {foreach(TalentData t in Data.Talents)if(t.SimId==id)return t;TalentData result=new TalentData();result.SimId=id;Data.Talents.Add(result);return result;}
        public static StockData StockFor(GameObject obj)
        {if(obj==null)return null;foreach(StockData s in Data.Stock)if(!s.Removed&&(s.Display==obj||s.Sign==obj))return s;return null;}
        public static List<StockData> StockAt(BusinessData b)
        {List<StockData> result=new List<StockData>();if(b!=null)foreach(StockData s in Data.Stock)if(!s.Removed&&s.LotId==b.LotId&&s.World==b.World)result.Add(s);return result;}
        public static bool Owns(Sim actor,BusinessData b)
        {return actor!=null&&actor.Household!=null&&b!=null&&actor.Household.HouseholdId==b.OwnerHouseholdId;}
        public static Sim Owner(BusinessData b)
        {if(b==null)return null;SimDescription d=SimDescription.Find(b.OwnerSimId);return d==null?null:d.CreatedSim;}
        public static Household Household(BusinessData b) {return b==null?null:Sims3.Gameplay.CAS.Household.Find(b.OwnerHouseholdId);}
        public static Lot Lot(BusinessData b) { return b!=null&&b.World==(int)GameUtils.GetCurrentWorld()?LotManager.GetLot(b.LotId):null; }
    }
}
