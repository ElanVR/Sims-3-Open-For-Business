using System;
namespace Elanvr.OpenForBusiness
{
    // Owned EP3/EP9: cashRegister 2016, BCON 2004; restockObject 1002/100A.
    public static class BadgeServiceRules
    {
        private static readonly int[] Budgets={500,350,200,100},LoopTicks={145,250,50,50},RestockCycles={4,3,2,1};
        private static int Level(int level){return Math.Max(0,Math.Min(3,level));}
        public static int CashierBudgetTicks(int level){return Budgets[Level(level)];}
        public static int CashierVariant(int level,int draw)
        {int n=Math.Max(0,draw);return level<1?n%2:level<2?n%4:2+n%2;}
        // Tick counter includes Start, then at least one complete synchronized loop.
        public const int CashierStartTicks=25;
        public static int CashierLoopTicks(int variant){return LoopTicks[Math.Max(0,Math.Min(3,variant))];}
        // Alternate finite state aliases so repeated random variants re-enter SACS.
        public static string LoopState(int variant,int iteration){return "Loop"+variant+(iteration%2==0?"":"Repeat");}
        public static int RestockLoops(int level){return RestockCycles[Level(level)];}
        public static int RestockVariant(int draw){return Math.Max(0,draw)%3+1;}
        // Shopping 2052: quantity per loop is stock increment * (badge + 1).
        public static int ClothingRestockLoops(int quantity,int baseIncrement,int level)
        {if(quantity<=0)return 0;int increment=Math.Max(1,baseIncrement)*(Level(level)+1);return (int)(((long)quantity+increment-1)/increment);}
    }
}
