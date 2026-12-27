using System;
namespace Elanvr.OpenForBusiness
{
    // Owned TS2 EP3 Chair - Salon, group 7FD73C8F. See the versioned
    // original_contract.json for exact BHAV nodes and source hashes.
    public static class SalonRules
    {
        public const int BaseValue=50;
        public const int DefaultPricePercent=115;
        public const int DefaultPrice=58;
        public const int CustomerWaitTicks=2700;
        public const int WaitLoyalty=-50;
        private static readonly int[] Counters={4,3,2,1};
        private static readonly int[] FailureThresholds={35,25,10,5};
        private static readonly int[] PracticePoints={30,10,5,0};
        private static int Level(int badge){return Math.Max(0,Math.Min(3,badge));}
        private static int Roll(int draw){return Math.Max(0,Math.Min(99,draw));}
        public static int OriginalLoopCounter(int badge){return Counters[Level(badge)];}
        // Maker 1005 plays one loop before the counter-controlled loops.
        public static int Loops(int badge){return 1+OriginalLoopCounter(badge);}
        // This is the original comparison threshold, not a rounded probability.
        // BHAV 1003 succeeds only when the integer draw is strictly greater.
        public static int FailureChance(int badge){return FailureThresholds[Level(badge)];}
        public static bool Failed(int badge,int draw){return Roll(draw)<=FailureChance(badge);}
        public static int TrainingPoints(int badge){return PracticePoints[Level(badge)];}
        // Free offers use the same reaction and loyalty branches as paid service.
        public static int Loyalty(bool failed,bool free){return failed?-80:50;}
        public static int Price(int percent)
        {return (int)Math.Round(BaseValue*Math.Max(0,percent)/100.0,MidpointRounding.AwayFromZero);}
        // Makee Pay 1014 gates payment on completed Makee, not on its outcome.
        public static int Charge(int price,bool free,bool completed)
        {return free||!completed?0:Math.Max(0,price);}
        public static bool ShowAppearanceUI(bool failed,bool customerSelectable,bool stylistSelected)
        {return !failed&&(customerSelectable||stylistSelected);}
        // Original 101A: loyalty >=500 and draw >=50. No independent outcome test.
        public static bool TipEligible(int loyalty,int draw){return loyalty>=500&&Roll(draw)>=50;}
        // Social-NPC-Tip 7F46B637:1004/1007:10 + RandomNumber(bound40).
        public const float TipLiking=3f;
        public static int TipAmount(int draw){return 10+Math.Max(0,Math.Min(39,draw));}
    }
}
