using System;
#if GAME
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.FoodObjects;
#endif
namespace Elanvr.OpenForBusiness
{
    // 0.38.41: TS2 «Crapness Score» (object data 86 of the item for sale) that the Lua CustomerInterestLevel reads.
    // Written by global BHAV 7FD46CD0:0142 «Crapness - update for dirty level» (p0 dirty, p1 broken, p2 dirt threshold):
    //   crap = broken ? p1 : 0;  if dirt >= p2: crap += p0.
    // Callers per object family (EP3 objects.package): shower/bath broken 30 dirty 20; sink broken 30 dirty 10;
    // toilet broken 15 dirty 35; stove (cooking types), food prep, served food/plates and fish tanks dirty 15;
    // urinal 0. Any other merchandise never writes the field (0). Crafted toys/robots «Set Evil Crapness» = 0.
    // TS3 has its own dirt threshold (CleanableComponent visual Dirty state) and broken flag (RepairableComponent);
    // spoiled food (ISpoilable) stands for TS2 dirty food/plates.
    public enum MerchandiseFamily { Other, ShowerOrBath, Sink, Toilet, Cooking, FishTank, Food }
    public static class MerchandiseConditionRules
    {
        public static int Score(MerchandiseFamily family,bool broken,bool dirty)
        {
            int brokenScore=0,dirtyScore=0;
            switch(family)
            {
                case MerchandiseFamily.ShowerOrBath:brokenScore=30;dirtyScore=20;break;
                case MerchandiseFamily.Sink:brokenScore=30;dirtyScore=10;break;
                case MerchandiseFamily.Toilet:brokenScore=15;dirtyScore=35;break;
                case MerchandiseFamily.Cooking:case MerchandiseFamily.FishTank:case MerchandiseFamily.Food:dirtyScore=15;break;
                default:return 0;
            }
            return (broken?brokenScore:0)+(dirty?dirtyScore:0);
        }
    }
#if GAME
    public static class MerchandiseCondition
    {
        public static MerchandiseFamily Family(GameObject item)
        {
            if(item==null)return MerchandiseFamily.Other;
            if(item is Sims3.Gameplay.Objects.Plumbing.Shower||item is Sims3.Gameplay.Objects.Plumbing.Bathtub)return MerchandiseFamily.ShowerOrBath;
            if(item is Sims3.Gameplay.Objects.Plumbing.Sink)return MerchandiseFamily.Sink;
            if(item is Sims3.Gameplay.Objects.Plumbing.Toilet)return MerchandiseFamily.Toilet;
            if(item is Sims3.Gameplay.Objects.Appliances.Stove)return MerchandiseFamily.Cooking;
            if(item is IFishTank)return MerchandiseFamily.FishTank;
            if(item is ISpoilable)return MerchandiseFamily.Food;
            return MerchandiseFamily.Other;
        }
        public static int Score(StockData stock)
        {
            if(stock==null||stock.Clothing||stock.Pets)return 0;
            GameObject item=stock.Display;if(item==null||item.HasBeenDestroyed)return 0;
            try
            {
                MerchandiseFamily family=Family(item);if(family==MerchandiseFamily.Other)return 0;
                bool broken=item.IsRepairable&&item.Repairable!=null&&item.Repairable.Broken;
                bool dirty=family==MerchandiseFamily.Food?((ISpoilable)item).IsSpoiled:item.IsCleanable&&item.Cleanable!=null&&item.Cleanable.NeedsToBeCleaned;
                return MerchandiseConditionRules.Score(family,broken,dirty);
            }
            catch(Exception ex){Bootstrap.Error("MerchandiseCondition",ex);return 0;}
        }
    }
#endif
}
