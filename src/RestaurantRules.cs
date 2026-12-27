using System;
using System.Collections.Generic;
namespace Elanvr.OpenForBusiness
{
    // Numeric rules reconstructed from installed TS2 EP9 BHAV/BCON/Lua.
    // Native routing, graph events, reservations and transactions belong to RestaurantRuntime.
    public sealed class RestaurantTableCandidate
    {
        public ulong Id;
        public int SeatCount;
        public bool Free;
        public RestaurantTableCandidate() { Free = true; }
        public RestaurantTableCandidate(ulong id, int seats, bool free)
        { Id = id; SeatCount = seats; Free = free; }
    }
    public struct RestaurantTableSelection
    {
        public int FirstIndex, SecondIndex;
        public bool Found { get { return FirstIndex >= 0; } }
        public RestaurantTableSelection(int first, int second) { FirstIndex = first; SecondIndex = second; }
    }
    public sealed class RestaurantOriginalFood
    {
        public readonly uint Guid;
        public readonly string Name;
        public readonly int RequiredSkill, BaseWholesale, PublicPrice;
        public RestaurantOriginalFood(uint guid, string name, int skill, int wholesale, int publicPrice)
        { Guid=guid;Name=name;RequiredSkill=skill;BaseWholesale=wholesale;PublicPrice=publicPrice; }
    }
    public static class RestaurantRules
    {
        // 7F4178FD:1001 and the same copied state constants in host/server resources.
        public const int InitialState=0, SeatingState=1, WaitingOrderState=2,
            WaitingFoodState=3, EatingState=4, FinalState=5, CancelledState=99;
        // 7FDFFE55:2000, :2002, :207C; 7FC2FFB7:1003.
        public const int DefaultPricePercent=100, BadValuePercent=200,
            AutonomousHungerMaximum=75, OrderWaitThreshold=45, FoodWaitThreshold=90,
            WaitPenaltyInterval=20, FastServiceMaximum=10, FastServiceReward=50,
            SeatWaitThreshold=90, SeatWaitPenalty=-20, FastSeatReward=30, NoTablePenalty=-50, NoTableLockMinutes=90,
            OrderWaitPenalty=-30, FoodWaitPenalty=-20, BurntFoodPenalty=-50,
            GoodFoodReward=30, BadValuePenalty=-20, DineAndDashMinutes=45,
            DineAndDashCaughtPenalty=200, MaximumAutoGroupSize=4, GroupLiking=5, MenuRejectLeavePercent=65, HostIdleMinutes=4;
  // 0.40.10 (user, TS2 difference 44): 7F1F9E13 BCON 1006 and 1007, 7F57A034 BCON 1004. An unowned restaurant comes first, then the Sales badge.
  static readonly int[] HostPhone={40,40,30,20,10},HostScan={60,60,50,40,30},HostCalls={1,4,3,2,1},HostSale={2,10,20,30};
  static int HostRow(bool owned,int badge){return owned?1+Math.Max(0,Math.Min(3,badge)):0;}
  // 0 stands still for a while, 1 looks around, 2 answers the telephone.
  public static int HostIdle(bool owned,int badge,int roll){int row=HostRow(owned,badge);return roll<HostPhone[row]?2:roll<HostScan[row]?1:0;}
  // roll: from 0 to the limit, both included; a call has one exchange at least.
  public static int HostCallLimit(bool owned,int badge){return HostCalls[HostRow(owned,badge)];}
  public static int HostExchanges(int roll){return Math.Max(1,roll);}
  public static int HostSaleChance(int badge){return HostSale[Math.Max(0,Math.Min(3,badge))];}
        public const int GoodFoodRequiredSkill=5, TipRequiredLoyalty=250, TipComfortRollMaximum=40;
        // Show To Table handshake with a child: the TS3 child arm is fully
        // stretched at 1 m (palms 16 cm apart); at 0.85 m the c2a contact
        // matches the adult pair (palms ~7 cm, same height). Adults keep 1 m.
        public const float GreetingSeparation=1f, GreetingChildSeparation=.85f;
        // Host 7F57A034:1003 and server 7FE2EAAA:1002 offer Pay Bill / Give Up
        // Seat, Use Coupon and Skip Out on Bill only in the controller's final
        // states 5/99; while ordering is pending, food is awaited or eaten they
        // show none of them. The podium object keeps its own unrestricted tests.
        public static bool StaffSettlementMenu(int ts2State){return ts2State==FinalState||ts2State==CancelledState;}
        public static float GreetSeparation(bool childReceiver){return childReceiver?GreetingChildSeparation:GreetingSeparation;}
        // 7FDFFE55:2001, 7FE2EAAA:1008. Use copied snapshots so callers cannot mutate tuning.
        private static readonly int[] sCookFailure={20,15,13,11,9,7,5,4,3,2,1};
        private static readonly int[] sServerDrop={85,88,90,93,95,98,100,100,100,100,100};
        // 7F6D549B:1001 Initial Foods; each menu's private 1001 Tuning [4] and [18].
        // Wholesale is floor(Tuning[18]*100/120), proven by food semi-global 207F.
        public static readonly RestaurantOriginalFood[] OriginalMenu={
            new RestaurantOriginalFood(0x0F713F70,"Filet Mignon",10,71,25),
            new RestaurantOriginalFood(0xEF714C63,"Fried Chicken",10,59,18),
            new RestaurantOriginalFood(0x4F71440F,"Lime Seared Prawns",10,52,19),
            new RestaurantOriginalFood(0x0C85C05F,"Ribs",7,40,18),
            new RestaurantOriginalFood(0x4C8D9E5C,"Lobster Thermador",10,62,35),
            new RestaurantOriginalFood(0x2C85C0B7,"Pork Chop",5,49,23),
            new RestaurantOriginalFood(0xCC326EAE,"Salmon",6,50,21),
            new RestaurantOriginalFood(0x6C103221,"Hamburger",3,55,17),
            new RestaurantOriginalFood(0xAC85C0F1,"Chili Con Carne",4,44,15),
            new RestaurantOriginalFood(0x2C32A068,"Chef Salad",3,22,16),
            new RestaurantOriginalFood(0xAF71439C,"Nectarine Tartlette",10,62,12),
            new RestaurantOriginalFood(0x6F97E8BF,"Crepe Suzette",4,44,13),
            new RestaurantOriginalFood(0x4C85D430,"Layer Cake",6,39,8),
            new RestaurantOriginalFood(0x4C342851,"Baked Alaska",8,44,10),
            new RestaurantOriginalFood(0xCC033F16,"Omelette",4,39,11),
            new RestaurantOriginalFood(0x6C85C27D,"Mac & Cheese",0,24,9),
            new RestaurantOriginalFood(0x8C85BFD8,"Spaghetti",1,37,9)
        };
        // Remaining installed EP9 food menus after invalidDiningFoods/TV-dinner validation.
        // PublicPrice=-1 means absent from the fixed17-item public podium tariff.
        public static readonly RestaurantOriginalFood[] AvailableFoods={
            new RestaurantOriginalFood(0x6C32DB05,"Cereal",0,12,-1),
            new RestaurantOriginalFood(0x2C32A068,"Chef Salad",3,22,16),
            new RestaurantOriginalFood(0xAC85C0F1,"Chili Con Carne",4,44,15),
            new RestaurantOriginalFood(0x6E9E1EFE,"Cup O Ramen",0,15,-1),
            new RestaurantOriginalFood(0x4C342851,"Baked Alaska",8,44,10),
            new RestaurantOriginalFood(0xB06CEBC3,"Cheesecake",7,47,-1),
            new RestaurantOriginalFood(0x6F97E8BF,"Crepe Suzette",4,44,13),
            new RestaurantOriginalFood(0xEC8D6E44,"Gelatin",0,12,-1),
            new RestaurantOriginalFood(0x4C85D430,"Layer Cake",6,39,8),
            new RestaurantOriginalFood(0x10775938,"Pie",5,39,-1),
            new RestaurantOriginalFood(0x0F713F70,"Filet Mignon",10,71,25),
            new RestaurantOriginalFood(0xEF714C63,"Fried Chicken",10,59,18),
            new RestaurantOriginalFood(0x4F71440F,"Lime Seared Prawns",10,52,19),
            new RestaurantOriginalFood(0xAF71439C,"Nectarine Tartlette",10,62,12),
            new RestaurantOriginalFood(0xB407E6CB,"Family Comfort Soup",0,44,-1),
            new RestaurantOriginalFood(0xD24A678D,"Fish - Bass",0,41,-1),
            new RestaurantOriginalFood(0x724B680D,"Fish - Catfish",2,47,-1),
            new RestaurantOriginalFood(0x5251FF08,"Fish - Golden Trout",6,82,-1),
            new RestaurantOriginalFood(0x324B74D5,"Fish - Rainbow Trout",4,60,-1),
            new RestaurantOriginalFood(0xB3683958,"Food Stand Charbroiled Catfish",0,15,-1),
            new RestaurantOriginalFood(0x936834FC,"Food Stand Chicken Pot Pie",0,15,-1),
            new RestaurantOriginalFood(0x336832DC,"Food Stand Chirashi",0,15,-1),
            new RestaurantOriginalFood(0x536839FD,"Food Stand Flapjacks",0,15,-1),
            new RestaurantOriginalFood(0xF51B52D9,"Food Stand Gyro",0,15,-1),
            new RestaurantOriginalFood(0x53685206,"Food Stand Mahi-Mahi",0,15,-1),
            new RestaurantOriginalFood(0xD36855F5,"Food Stand Pineapple Surprise",0,15,-1),
            new RestaurantOriginalFood(0xB3476AC0,"Food Stand Ramen",0,15,-1),
            new RestaurantOriginalFood(0xB36856ED,"Food Stand Rice Bowl",0,15,-1),
            new RestaurantOriginalFood(0x93685675,"Food Stand Tropical Ribs",0,15,-1),
            new RestaurantOriginalFood(0x6C103221,"Hamburger",3,55,17),
            new RestaurantOriginalFood(0x0C15DF0D,"Hotdog",0,25,-1),
            new RestaurantOriginalFood(0x0C85C05F,"Ribs",7,40,18),
            new RestaurantOriginalFood(0x4C8D9E5C,"Lobster Thermador",10,62,35),
            new RestaurantOriginalFood(0x6C85C27D,"Mac & Cheese",0,24,9),
            new RestaurantOriginalFood(0xCC033F16,"Omelette",4,39,11),
            new RestaurantOriginalFood(0x8C85C155,"Pancakes",3,40,-1),
            new RestaurantOriginalFood(0x2C85C0B7,"Pork Chop",5,49,23),
            new RestaurantOriginalFood(0xCC326EAE,"Salmon",6,50,21),
            new RestaurantOriginalFood(0x4C315735,"Grilled Cheese",2,26,-1),
            new RestaurantOriginalFood(0xAC8D6CAE,"Lunch Meat",0,20,-1),
            new RestaurantOriginalFood(0x8C85BFD8,"Spaghetti",1,37,9),
            new RestaurantOriginalFood(0x0C15CAF1,"Toaster Pastry",0,11,-1),
            new RestaurantOriginalFood(0xCC342B12,"Turkey",6,51,-1),
            new RestaurantOriginalFood(0xB4EEE654,"Vending Machine - Blue Drink",0,7,-1),
            new RestaurantOriginalFood(0x14E4519E,"Vending Machine - Candy",0,7,-1),
            new RestaurantOriginalFood(0x34DECAAA,"Vending Machine - Chips",0,7,-1),
            new RestaurantOriginalFood(0xB4DEF2F1,"Vending Machine - Cookies",0,7,-1),
            new RestaurantOriginalFood(0xF4EEF292,"Vending Machine - Green Drink",0,7,-1),
            new RestaurantOriginalFood(0x34E451E2,"Vending Machine - Nuts",0,7,-1),
            new RestaurantOriginalFood(0x74EEF2DD,"Vending Machine - Pink Drink",0,7,-1),
            new RestaurantOriginalFood(0xD4EEF2F9,"Vending Machine - Yellow Drink",0,7,-1)
        };
        private static int Skill(int level) { return Math.Max(0,Math.Min(10,level)); }
        private static void Roll(int roll) { if(roll<0 || roll>=100) throw new ArgumentOutOfRangeException("roll"); }
        // 7FDFFE55:200D. First sufficient free table in source enumeration order.
        // Fallback: largest free table (earliest tie), then first different free table sufficient together.
        public static RestaurantTableSelection SelectTables(IList<RestaurantTableCandidate> tables,int partySize)
        {
            if(tables==null || partySize<=0)return new RestaurantTableSelection(-1,-1);
            int largest=-1;
            for(int i=0;i<tables.Count;i++) {
                RestaurantTableCandidate t=tables[i];if(t==null || !t.Free || t.SeatCount<=0)continue;
                if(t.SeatCount>=partySize)return new RestaurantTableSelection(i,-1);
                if(largest<0 || t.SeatCount>tables[largest].SeatCount)largest=i;
            }
            if(largest<0)return new RestaurantTableSelection(-1,-1);
            for(int i=0;i<tables.Count;i++) {
                RestaurantTableCandidate t=tables[i];
                if(i!=largest && t!=null && t.Free && t.SeatCount>0 &&
                   (long)t.SeatCount+tables[largest].SeatCount>=partySize)
                    return new RestaurantTableSelection(i,largest);
            }
            return new RestaurantTableSelection(-1,-1);
        }
        // 7FDFFE55:204F counts available island seats independently of table selection.
        public static int[] SelectIslandSeats(IList<RestaurantTableCandidate> seats,int partySize)
        {
            List<int> result=new List<int>();if(seats==null || partySize<=0)return result.ToArray();
            for(int i=0;i<seats.Count;i++)if(seats[i]!=null && seats[i].Free) {
                result.Add(i);if(result.Count>=partySize)return result.ToArray();
            }
            return new int[0];
        }
        // ShoppingGetValueByPercent Lua: math.round(base * percent / 100 + 1e-6).
        public static int PercentPrice(int baseWholesale,int percent)
        {
            if(baseWholesale<0 || percent<0)throw new ArgumentOutOfRangeException();
            double value=(double)baseWholesale*percent/100d;
            if(value>Int32.MaxValue)throw new OverflowException();
            return (int)Math.Floor(value+0.500001d);
        }
        // 208E passes a 20/10000 fractional amount into WholesaleDiscountValue.
        // It is not an extra 20-percent discount. Reward multiplier is supplied by BusinessInfo.
        public static int IngredientCost(int wholesaleTotal,double rewardMultiplier)
        {
            if(wholesaleTotal<0 || Double.IsNaN(rewardMultiplier) || rewardMultiplier<0 || Double.IsInfinity(rewardMultiplier))
                throw new ArgumentOutOfRangeException();
            double value=(wholesaleTotal+0.002d)*rewardMultiplier;
            if(value>Int32.MaxValue)throw new OverflowException();
            return (int)Math.Floor(value);
        }
        public static int CookFailurePercent(int skillLevel) { return sCookFailure[Skill(skillLevel)]; }
        // Serve This Table 2020 nodes 71 and 88: random failure OR requisit skill not met.
        public static bool IsCookBurnt(int skillLevel,int requiredSkillLevel,int roll)
        { Roll(roll);return roll<CookFailurePercent(skillLevel) || requiredSkillLevel>Skill(skillLevel); }
        public static bool DropsTray(int bodyLevel,int relationship,int roll,bool owned)
        { Roll(roll);if(relationship<=-10)roll+=20;return roll>=(owned?sServerDrop[Skill(bodyLevel)]:94); }
        // Controller 2046 uses private tuning, while global 0484 applies global comp at payment.
        public static int CompPercent(int relationship,int roll,bool globalPayment)
        {
            Roll(roll);
            int[] thresholds=globalPayment?new int[]{50,70,90}:new int[]{20,40,65};
            int[] chances=globalPayment?new int[]{50,70,90}:new int[]{5,30,75};
            for(int i=2;i>=0;i--)if(relationship>=thresholds[i])return roll<=chances[i]?(i+1)*10:0;
            return 0;
        }
        // The serving path truncates each plate's comp, then payment applies its own group comp.
        public static int AdjustedBill(int total,int compPercent,int extraPenalty)
        {
            if(total<0 || compPercent<0 || compPercent>100 || extraPenalty<0)throw new ArgumentOutOfRangeException();
            long value=(long)total*(100-compPercent)/100+extraPenalty;
            if(value>Int32.MaxValue)throw new OverflowException();return (int)value;
        }
        public static bool EligibleToDine(bool open,bool autonomous,bool ownerFamily,bool selectableGroup,int hunger)
        { return open && (!autonomous || (!ownerFamily && !selectableGroup && hunger<=AutonomousHungerMaximum)); }
        // The original loyalty token keeps one penalty-unit counter across both wait stages.
        // Do not reset previousPenaltyUnits when transitioning from state 2 to state 3.
        public static int WaitLoyaltyDelta(int ts2State,int elapsed,int previousPenaltyUnits,out int newPenaltyUnits)
        {
            if(previousPenaltyUnits<0)throw new ArgumentOutOfRangeException("previousPenaltyUnits");
            newPenaltyUnits=previousPenaltyUnits;
            int threshold,penalty;
            if(ts2State==WaitingOrderState){threshold=OrderWaitThreshold;penalty=OrderWaitPenalty;}
            else if(ts2State==WaitingFoodState){threshold=FoodWaitThreshold;penalty=FoodWaitPenalty;}
            else if(ts2State==SeatingState){threshold=SeatWaitThreshold;penalty=SeatWaitPenalty;}
            else return 0;
            if(elapsed<threshold)return 0;
            int required=1+(elapsed-threshold)/WaitPenaltyInterval;
            if(required<=previousPenaltyUnits)return 0;
            newPenaltyUnits=required;return (required-previousPenaltyUnits)*penalty;
        }
        public static int FastServiceLoyaltyDelta(int elapsed)
        { return elapsed>=0 && elapsed<=FastServiceMaximum?FastServiceReward:0; }
        public static int FastSeatLoyaltyDelta(int elapsed)
        { return elapsed>=0 && elapsed<=FastServiceMaximum?FastSeatReward:0; }
        public static int BadValueLoyaltyDelta(int pricePercent,int currentLoyalty,int entryLoyalty)
        { return pricePercent>=BadValuePercent && currentLoyalty>entryLoyalty?BadValuePenalty:0; }
        public static int GoodFoodLoyaltyDelta(int requiredSkill)
        { return requiredSkill>=GoodFoodRequiredSkill?GoodFoodReward:0; }
        public static bool ShouldTip(int loyalty,int comfort,int roll)
        {
            if(roll<0 || roll>=TipComfortRollMaximum)throw new ArgumentOutOfRangeException("roll");
            return loyalty>=TipRequiredLoyalty && comfort>roll;
        }
        // 7F2B8FB4:1000 "EP3 Chef - Loop Count"; 1007/1015 index it by
        // Person[000A] (Cooking 0..1000) / 333. TS2 stores 100 points per level.
        private static readonly int[] sChefLoops={10,7,3,1};
        public static int ChefLoopCount(int cookingLevel)
        {
            int points=Math.Max(0,Math.Min(10,cookingLevel))*100;
            return sChefLoops[Math.Min(sChefLoops.Length-1,points/333)];
        }
        // 7FDFFE55:2037 plays its loop before Local1++<random%4: 1,1,2,3.
        public static int MenuReadLoops(int random)
        {
            int value=random%4;if(value<0)value+=4;return Math.Max(1,value);
        }
        // 7FDFFE55:1003[1]: Person[0019]++ < 4 after the forced first read.
        public const int MaximumMenuReads=3;
        public enum SmallLoopAction{Menu,Conversation,Water}
        // 7FDFFE55:206C. The first loop forces a read; later rolls 0..45 talk,
        // 46..90 drink, 91..99 read only while the per-Dining counter allows.
        public static SmallLoopAction SmallLoop(ref int menuReads,int roll)
        {
            if(roll<0||roll>99)throw new ArgumentOutOfRangeException("roll");
            if(menuReads<1){menuReads=1;return SmallLoopAction.Menu;}
            if(roll<=45)return SmallLoopAction.Conversation;
            if(roll<=90)return SmallLoopAction.Water;
            menuReads++;return menuReads<=MaximumMenuReads?SmallLoopAction.Menu:SmallLoopAction.Water;
        }
        // 7FDFFE55:2057: coin -> breathe (1), else coin -> loop01 (2), else loop02 (3).
        public static int GlassVariant(bool firstCoin,bool secondCoin)
        { return firstCoin?1:secondCoin?2:3; }
    }
}
