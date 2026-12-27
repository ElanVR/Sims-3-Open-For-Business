using System;
namespace Elanvr.OpenForBusiness
{
    public enum ClothingCategory { Everyday, Formal, Sleep, Swim, Athletic, Outerwear, Underwear }

    // EP3/EP9 Shopping semiglobal 7FE10572 and original rack tuning.
    // The category tariff belongs to unowned community racks; an owned
    // business uses its configured rack sale price for every category.
    public static class ClothingRules
    {
        public const int BaseStockUnitValue = 200;
        public const int RestockUnitsPerLoop = 50;

        public static int MaxStock(bool premium) { return premium ? 15 : 10; }
        public static int OriginalCategoryId(ClothingCategory category)
        {
            switch(category)
            {
                case ClothingCategory.Everyday:return 0;
                case ClothingCategory.Formal:return 4;
                case ClothingCategory.Sleep:return 5;
                case ClothingCategory.Swim:return 2;
                case ClothingCategory.Athletic:return 3;
                case ClothingCategory.Outerwear:return 13;
                case ClothingCategory.Underwear:return 11;
                default:throw new ArgumentOutOfRangeException("category");
            }
        }
        // 0.40.10 (user, TS2 difference 37): the original stays about twelve minutes; the user chose eight.
        public const int TryOnMinutes=8;
        public const float RefusalLiking=-5f;
        public static int CommunityCategoryPrice(ClothingCategory category)
        {
            switch(category)
            {
                case ClothingCategory.Everyday:return 200;
                case ClothingCategory.Formal:return 400;
                case ClothingCategory.Sleep:return 75;
                case ClothingCategory.Swim:return 150;
                case ClothingCategory.Athletic:return 100;
                case ClothingCategory.Outerwear:return 300;
                case ClothingCategory.Underwear:return 50;
                default:throw new ArgumentOutOfRangeException("category");
            }
        }
        public static int ClampPurchaseQuantity(int stock, int requested)
        { return stock <= 0 || requested <= 0 ? 0 : Math.Min(stock,requested); }

        public static int RestockQuantity(int stock, int maximum, int badge)
        {
            if(maximum<=0)return 0;
            int missing = maximum - Math.Max(0,Math.Min(stock,maximum));
            int level = Math.Max(0,Math.Min(badge,3));
            return Math.Min(missing,RestockUnitsPerLoop*(level+1));
        }
        public static int AffordableRestockQuantity(int requested, int unitCost, long funds)
        {
            if(requested<=0 || funds<0)return 0;
            if(unitCost<=0)return requested;
            return (int)Math.Min((long)requested,funds/unitCost);
        }
        public static int WholesaleUnitCost(double businessWholesaleMultiplier)
        {
            if(double.IsNaN(businessWholesaleMultiplier) || double.IsInfinity(businessWholesaleMultiplier) || businessWholesaleMultiplier<0)
                throw new ArgumentOutOfRangeException("businessWholesaleMultiplier");
            // 0506 takes the ShoppingGetValue branch. The original Lua adds
            // back the base ten-percent discount for point-of-purchase stock.
            double cost = BaseStockUnitValue*(1+businessWholesaleMultiplier-.90);
            if(cost>int.MaxValue)throw new ArgumentOutOfRangeException("businessWholesaleMultiplier");
            return (int)Math.Floor(cost+0.5);
        }
        public static bool UsesRealOutfitToken(bool selectable, bool suggested)
        { return selectable || suggested; }
        public static bool ChangesOutfitWhileTrying(bool autonomous, bool servo)
        { return !autonomous && !servo; }
        // 0.40.10 (user, TS2 difference 36): 3 is Gym Clothes and 11 Undies, 7FE10572:2012 and 2060 with STR 12E.
        public static bool CanTryCategory(ClothingCategory category,bool child,bool showing)
        {return (!child||category!=ClothingCategory.Athletic)&&(!showing||(category!=ClothingCategory.Everyday&&category!=ClothingCategory.Formal&&category!=ClothingCategory.Underwear));}
    }
}
