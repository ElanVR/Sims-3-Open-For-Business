using System;
using System.Collections.Generic;
#if GAME
using Sims3.SimIFace;
#endif
namespace Elanvr.OpenForBusiness
{
    public enum ShoppingChoice { LookForBetter, AskForHelp, BrowseRandom, Idle }
#if GAME
    [Persistable]
#endif
    public sealed class SalesHistory
    {
        public ulong Seller, Product;
        public int Action, Count;
    }
#if GAME
    [Persistable]
#endif
    public sealed class CustomerBrain
    {
        // TS2 motive 0 is Shopping, not Hunger. TS3 has no corresponding motive.
        public int Schema=1;
        public double Shopping, Interest=-1, BrowseMinutes, HelpStarted;
        public int BrowseCycles, EmptyCycles, ForceGoodDeal, InterestPrice, InterestValue, BargainPrice;
        public bool NeedsHelp, WantsToLeave, Initialized, DecisionRecorded;
        public bool Abandoning;
        public bool Reporter, ReviewPublished;
        public int ReviewPoints, InitialStars;
        public bool ReviewActivity;
        public int ReviewBefore;
        public double QueuePatience=50, QueueNext, LastQueueAdvance;
        public int QueueStage, RouteFailures;
        public ulong QueueRegister, FailedRegister;
        public double RetryRegisterAfter, HelpSignalAt;
        public List<SalesHistory> Sales=new List<SalesHistory>();
        public List<ulong> Viewed=new List<ulong>();
        public ulong ProductKey,DesiredProduct;
        public int RecordSale(ulong seller,ulong product,int action)
        {
            if(Sales==null)Sales=new List<SalesHistory>();
            foreach(SalesHistory h in Sales)if(h.Seller==seller&&h.Product==product&&h.Action==action)return ++h.Count;
            SalesHistory added=new SalesHistory{Seller=seller,Product=product,Action=action,Count=1};Sales.Add(added);return 1;
        }
        public void NewProduct(int price,int value)
        {Interest=-1;InterestPrice=price;InterestValue=value;BargainPrice=0;BrowseCycles=0;EmptyCycles=0;BrowseMinutes=0;ForceGoodDeal=0;DecisionRecorded=false;ProductKey=0;}
    }
    // Direct translations of EP9 CustomerInterestLevel, STRtoBuyBar,
    // GetLoyaltyGainFromProfit and the visitor/register BHAV branches.
    // Random inputs are explicit so the original Lua can be used as a test oracle.
    public static class CustomerRules
    {
        private static double At(double value,double[] bounds,double[] values)
        {
            for(int n=0;n<bounds.Length-1;n++)if(value>=bounds[n]&&value<bounds[n+1])return values[n];
            return 0; // original Lua leaves its accumulator zero outside the sentinel ranges
        }
        public static int Bucket(double value,double[] bounds)
        {for(int n=0;n<bounds.Length-1;n++)if(value>=bounds[n]&&value<bounds[n+1])return n;return -1;}
        public static double Profit(double price,double value){return (price/Math.Max(1,value)-1)*100;}
        public static double ClampInterest(double value){return value>=100?99:Math.Max(0,value);}
        public static double ClampSocialInterest(double value){return Math.Max(0,Math.Min(99,value));}
        public static double Advertisement(int price,int value,double advertised)
        {return Math.Min(100,advertised*At(Profit(price,value),OriginalCustomerTuning.ProfitPercentages,OriginalCustomerTuning.PercentAdModifier)*At(price,OriginalCustomerTuning.SaleAmount,OriginalCustomerTuning.PriceAdModifier));}
        public static int BagGrade(long total){return total>2000?2:total>650?1:0;}
        public static double InitialInterest(int price,int value,double shopping,double hunger,int loyalty,int crap,bool dining,bool award,int randomMagnitude,bool addRandom)
        {
            double profit=Profit(price,value);
            double interest=At(profit,OriginalCustomerTuning.ProfitPercentages,OriginalCustomerTuning.BaseInterests);
            interest+=At(price,OriginalCustomerTuning.SaleAmount,OriginalCustomerTuning.InterestModify);
            interest+=At(loyalty,OriginalCustomerTuning.CustomerLoyalty,OriginalCustomerTuning.CustomerLoyaltyBonus);
            interest+=At(crap,OriginalCustomerTuning.CurrentCrapScore,OriginalCustomerTuning.CurrentCrapScoreBonus);
            double motive=At(shopping,OriginalCustomerTuning.ShoppingMotive,OriginalCustomerTuning.ShoppingMotiveBonus);
            if(dining)motive=(motive+At(hunger,OriginalCustomerTuning.HungerMotive,OriginalCustomerTuning.HungerMotiveBonus))/2;
            interest+=motive+(award?OriginalCustomerTuning.BestOfBestOfBest:0);
            return ClampInterest(interest+(addRandom?randomMagnitude:-randomMagnitude));
        }
        public static double AdvanceInterest(double current,int price,int value,double minutes,double shopping,double hunger,int loyalty,int crap,bool dining,int forceGoodDeal)
        {
            if(current==-50)return -50;
            int band=Bucket(Profit(price,value),OriginalCustomerTuning.ProfitPercentages);
            double change=band<0?0:OriginalCustomerTuning.InterestMod[Math.Max(0,band-Math.Max(0,forceGoodDeal))];
            change+=At(minutes,OriginalCustomerTuning.TimeSpent,OriginalCustomerTuning.TimeModifier);
            change+=At(crap,OriginalCustomerTuning.CurrentCrapScore,OriginalCustomerTuning.CurrentCrapScoreMod);
            double motive=At(shopping,OriginalCustomerTuning.ShoppingMotive,OriginalCustomerTuning.ShoppingMotiveMod);
            if(dining)motive=(motive+At(hunger,OriginalCustomerTuning.HungerMotive,OriginalCustomerTuning.HungerMotiveMod))/2;
            change+=motive+At(loyalty,OriginalCustomerTuning.CustomerLoyalty,OriginalCustomerTuning.CustomerLoyaltyMod);
            return ClampInterest(current+change);
        }
        public static int LoyaltyForProfit(int price,int value)
        {return (int)At(Profit(price,value),OriginalCustomerTuning.ProfitPercentForLoyalty,OriginalCustomerTuning.ProfitPercentLoyaltyGain);}
        public static double ShoppingAfterBrowse(double current,bool bought){return Math.Min(100,current+(bought?35:25));}
        public static double ShoppingAfterPayment(double current,int total)
        {return Math.Min(100,current+At(total,OriginalCustomerTuning.FullSaleAmount,OriginalCustomerTuning.ShoppingFulfilled));}
        public static ShoppingChoice Choose(int roll){return roll<20?ShoppingChoice.LookForBetter:roll<35?ShoppingChoice.AskForHelp:roll<60?ShoppingChoice.BrowseRandom:ShoppingChoice.Idle;}
        public static ShoppingChoice ReporterChoice(int roll){return roll<33?ShoppingChoice.AskForHelp:roll<66?ShoppingChoice.BrowseRandom:ShoppingChoice.Idle;}
        public static bool LeavesAfterPayment(int roll){return roll<=75;}
        public static bool Returns(int stars,int roll)
        {int[] chances={15,25,35,45,65,75,80,85,90,95,100};return roll<chances[Math.Max(0,Math.Min(10,stars+5))];}
        public static int SocialFromRelationship(double change){return (int)At(change,OriginalCustomerTuning.SocialSTRGains,OriginalCustomerTuning.SocialBuyBarGains);}
        public static int Diminish(int points,int occurrence)
        {if(occurrence<=1)return points;int result=points*(occurrence==2?50:10)/100;return result==0?Math.Sign(points):result;}
        public static int SocialInterest(int points,int price,int occurrences)
        {double adjusted=points*At(price,OriginalCustomerTuning.SaleAmount,OriginalCustomerTuning.SocialModifier)/100;return Diminish((int)adjusted,occurrences);}
        public static int QueueStage(double patience){return patience<=10?3:patience<=20?2:patience<=30?1:0;}
        public static int QueuePenalty(int stage){return stage==1?-10:stage==2?-25:stage==3?-50:0;}
        public static bool BrowseFailed(CustomerBrain brain)
        {return brain.EmptyCycles>=5||brain.BrowseCycles>=15||brain.Interest==-50;}
        public static int HourlyCap(int hour,int roll,bool coin,int rangeRoll)
        {
            if(hour<=4)return roll>95?1:7;
            if(hour<=5)return roll>70?0:3;
            if(hour<=6)return roll>50?rangeRoll%4:4;
            if(hour<=8)return coin?rangeRoll%5:5;
            if(hour<=11)return 6;
            if(hour<=16)return 8;
            if(hour<=21)return coin?rangeRoll%8:8;
            return roll>60?rangeRoll%8:0;
        }
        public static int TargetPopulation(int rank,int review)
        {
            // Visitor controller BCON 100E indexes negative ranks at rank+19.
            int target=rank<0?0:BusinessRules.CustomerCaps[Math.Min(10,rank)];
            return Math.Max(0,target+(review>0?2:review<0?-2:0));
        }
    }
}
