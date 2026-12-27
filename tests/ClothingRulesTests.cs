using System;
using System.IO;
using Elanvr.OpenForBusiness;
class ClothingRulesTests
{
    static int checks;
    static void Equal(long value,long expected,string label)
    { if(value!=expected)throw new Exception(label+": "+value+" != "+expected);checks++; }
    static void Check(bool value,string label)
    { if(!value)throw new Exception(label);checks++; }
    static void Main(string[] args)
    {
        // Independent tariff fixture extracted from the installed EP9 BCON
        // and BHAV category branches by research_clothing_logic.py.
        foreach(string line in File.ReadAllLines(args[0]))
        {
            string[] row=line.Split('\t');
            ClothingCategory category=(ClothingCategory)Enum.Parse(typeof(ClothingCategory),row[0]);
            Equal(ClothingRules.OriginalCategoryId(category),int.Parse(row[1]),"original category "+row[0]);
            Equal(ClothingRules.CommunityCategoryPrice(category),int.Parse(row[2]),"unowned rack tariff "+row[0]);
        }
        Equal(ClothingRules.MaxStock(false),10,"value rack capacity");
        Equal(ClothingRules.MaxStock(true),15,"expensive rack capacity");
        Equal(ClothingRules.BaseStockUnitValue,200,"owned rack unit value is independent of category");
        Equal(ClothingRules.ClampPurchaseQuantity(10,3),3,"player purchase of three outfits");
        Equal(ClothingRules.ClampPurchaseQuantity(1,3),1,"cannot oversell last unit");
        Equal(ClothingRules.ClampPurchaseQuantity(0,1),0,"empty rack forbids purchase");
        Equal(ClothingRules.ClampPurchaseQuantity(5,0),0,"cancel does not consume stock");
        Equal(ClothingRules.ClampPurchaseQuantity(5,-1),0,"cancel sentinel does not consume stock");
        for(int badge=0;badge<=3;badge++)
        {
            Equal(ClothingRules.RestockQuantity(0,10,badge),10,"empty value rack refill");
            Equal(ClothingRules.RestockQuantity(13,15,badge),2,"partial refill exact missing amount");
            Equal(ClothingRules.RestockQuantity(15,15,badge),0,"full rack does not charge");
        }
        Equal(ClothingRules.RestockQuantity(5,125,0),50,"original no-badge loop quantity");
        Equal(ClothingRules.RestockQuantity(5,125,1),100,"bronze loop multiplier");
        Equal(ClothingRules.RestockQuantity(5,125,3),120,"gold refill capped to missing stock");
        Equal(ClothingRules.RestockQuantity(-1,10,0),10,"legacy negative stock does not create extra refill");
        Equal(ClothingRules.AffordableRestockQuantity(10,180,179),0,"insufficient funds for one unit");
        Equal(ClothingRules.AffordableRestockQuantity(10,180,180),1,"can fund exactly one unit");
        Equal(ClothingRules.AffordableRestockQuantity(10,180,899),4,"partial funded restock");
        Equal(ClothingRules.AffordableRestockQuantity(10,180,1800),10,"can fund exact complete restock");
        Equal(ClothingRules.AffordableRestockQuantity(10,180,long.MaxValue),10,"large funds retain rack capacity");
        // Executed EP3/EP9 0506 -> Calculate Restock From Value Lua oracle,
        // research/clothing/audit_0_18_0_restock.json. Not the general discount.
        int[] costs={200,196,190,182,172,160};
        int[] discount={10,12,15,19,24,30};
        for(int n=0;n<costs.Length;n++)Equal(ClothingRules.WholesaleUnitCost(1-discount[n]/100d),costs[n],"original wholesale reward "+n);
        Check(!ClothingRules.UsesRealOutfitToken(false,false),"ordinary townie purchase uses fake token");
        Check(ClothingRules.UsesRealOutfitToken(true,false),"selectable customer owns actual clothes");
        Check(ClothingRules.UsesRealOutfitToken(false,true),"suggested NPC outfit owns actual clothes");
        Check(!ClothingRules.ChangesOutfitWhileTrying(true,false),"autonomous try-on leaves outfit unchanged");
        Check(!ClothingRules.ChangesOutfitWhileTrying(false,true),"Servo does not acquire a human outfit");
        Check(ClothingRules.ChangesOutfitWhileTrying(false,false),"manual try-on previews selected outfit");
        foreach(ClothingCategory category in Enum.GetValues(typeof(ClothingCategory)))Check(ClothingRules.CanTryCategory(category,false,false),"ordinary adult category "+category);
        Check(!ClothingRules.CanTryCategory(ClothingCategory.Athletic,true,false)&&ClothingRules.CanTryCategory(ClothingCategory.Underwear,true,false),"original child TEST omits gym clothes, not undies");
        foreach(ClothingCategory category in new[]{ClothingCategory.Sleep,ClothingCategory.Swim,ClothingCategory.Athletic})Check(ClothingRules.CanTryCategory(category,false,true),"pregnancy keeps original allowed category "+category);
        foreach(ClothingCategory category in new[]{ClothingCategory.Everyday,ClothingCategory.Formal,ClothingCategory.Underwear})Check(!ClothingRules.CanTryCategory(category,false,true),"showing pregnancy excludes category "+category);
        Console.WriteLine(checks+" clothing rule assertions passed (original numeric fixture and purchase/refill boundaries; no game simulation)");
    }
}
