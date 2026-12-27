using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
class RestaurantRulesTests
{
    static int count;
    static void Check(bool value,string message) { count++;if(!value)throw new Exception(message); }
static void HostRules0410(){
  int[,] odds={{40,20,1},{40,20,4},{30,20,3},{20,20,2},{10,20,1}};
  for(int row=0;row<5;row++){int phone=0,scan=0;for(int roll=0;roll<100;roll++){int kind=RestaurantRules.HostIdle(row>0,row-1,roll);if(kind==2)phone++;if(kind==1)scan++;}Check(phone==odds[row,0]&&scan==odds[row,1]&&RestaurantRules.HostCallLimit(row>0,row-1)==odds[row,2],"host idle row "+row);}
  Check(RestaurantRules.HostExchanges(0)==1&&RestaurantRules.HostExchanges(4)==4,"a call has one exchange at least");
  Check(RestaurantRules.HostSaleChance(0)==2&&RestaurantRules.HostSaleChance(1)==10&&RestaurantRules.HostSaleChance(2)==20&&RestaurantRules.HostSaleChance(3)==30,"host sale chances");
 }
 static void Main()
    {HostRules0410();
        int[] originalFailure={20,15,13,11,9,7,5,4,3,2,1};
        int[] originalDrop={85,88,90,93,95,98,100,100,100,100,100};
        for(int skill=0;skill<=10;skill++) {
            Check(RestaurantRules.CookFailurePercent(skill)==originalFailure[skill],"source cook failure row "+skill);
            for(int roll=0;roll<100;roll++) {
                Check(RestaurantRules.IsCookBurnt(skill,skill,roll)==(roll<originalFailure[skill]),"failure strict boundary");
                Check(RestaurantRules.IsCookBurnt(skill,skill+1,roll),"insufficient requisit skill burns");
                Check(RestaurantRules.DropsTray(skill,0,roll,true)==(roll>=originalDrop[skill]),"owned body skill drop threshold");
                Check(RestaurantRules.DropsTray(skill,-10,roll,true)==(roll+20>=originalDrop[skill]),"negative STR adds20 even past100");
                Check(RestaurantRules.DropsTray(skill,-9,roll,false)==(roll>=94),"public tray threshold94");
            }
        }
        Check(RestaurantRules.OriginalMenu.Length==17,"source initial menu has17 entries");
        int[] wholesale={71,59,52,40,62,49,50,55,44,22,62,44,39,44,39,24,37};
        int[] publicPrice={25,18,19,18,35,23,21,17,15,16,12,13,8,10,11,9,9};
        int[] required={10,10,10,7,10,5,6,3,4,3,10,4,6,8,4,0,1};
        for(int i=0;i<17;i++) {
            RestaurantOriginalFood f=RestaurantRules.OriginalMenu[i];
            Check(f.BaseWholesale==wholesale[i] && f.RequiredSkill==required[i] && f.PublicPrice==publicPrice[i],"menu extracted row "+i);
            Check(RestaurantRules.PercentPrice(f.BaseWholesale,100)==wholesale[i],"owned default is wholesale not public tariff");
        }
        Check(RestaurantRules.PercentPrice(49,150)==74,"Lua rounds half upward");
        Check(RestaurantRules.PercentPrice(0,200)==0,"water/free value stays zero");
        Check(RestaurantRules.IngredientCost(120,1d)==120,"20 is fraction not20percent");
        Check(RestaurantRules.IngredientCost(120,0.7d)==84,"business wholesale reward applies to sum");
        Check(RestaurantRules.IngredientCost(49,0.7d)==34,"SimAntics integer part truncates after multiplier");
        Check(RestaurantRules.AdjustedBill(49,10,0)==44,"serving comp uses integer division");
        Check(RestaurantRules.AdjustedBill(100,30,200)==270,"caught dash penalty follows comp");
        Check(RestaurantRules.CompPercent(19,0,false)==0,"private comp minimum20");
        Check(RestaurantRules.CompPercent(20,5,false)==10 && RestaurantRules.CompPercent(20,6,false)==0,"private comp inclusive chance5");
        Check(RestaurantRules.CompPercent(40,30,false)==20 && RestaurantRules.CompPercent(40,31,false)==0,"private comp inclusive chance30");
        Check(RestaurantRules.CompPercent(65,75,false)==30 && RestaurantRules.CompPercent(65,76,false)==0,"private high comp inclusive75");
        Check(RestaurantRules.CompPercent(49,0,true)==0 && RestaurantRules.CompPercent(50,50,true)==10,"global comp separate minimum50");
        Check(RestaurantRules.CompPercent(70,70,true)==20 && RestaurantRules.CompPercent(90,90,true)==30,"global payment comp thresholds");
        List<RestaurantTableCandidate> tables=new List<RestaurantTableCandidate>{
            new RestaurantTableCandidate(1,2,true),new RestaurantTableCandidate(2,6,false),
            new RestaurantTableCandidate(3,3,true),new RestaurantTableCandidate(4,4,true),
            new RestaurantTableCandidate(5,4,true)};
        RestaurantTableSelection s=RestaurantRules.SelectTables(tables,3);
        Check(s.FirstIndex==2 && s.SecondIndex==-1,"source enumeration first adequate, not closest or smallest");
        s=RestaurantRules.SelectTables(tables,6);
        Check(s.FirstIndex==0 && s.SecondIndex==3,"largest free plus first complement; locked6 cannot be used");
        s=RestaurantRules.SelectTables(tables,8);
        Check(s.FirstIndex==4 && s.SecondIndex==3,"largest tie retains first, second table distinct");
        Check(!RestaurantRules.SelectTables(tables,9).Found,"never fabricate reservation beyond two tables");
        Check(RestaurantRules.SelectIslandSeats(tables,3).Length==3,"island eligibility handled separately");
        Check(RestaurantRules.SelectIslandSeats(tables,5).Length==0,"not enough island seats refuses whole party");
        int n;
        Check(RestaurantRules.WaitLoyaltyDelta(2,44,0,out n)==0 && n==0,"before order threshold");
        Check(RestaurantRules.WaitLoyaltyDelta(2,45,0,out n)==-30 && n==1,"order threshold inclusive");
        Check(RestaurantRules.WaitLoyaltyDelta(2,64,1,out n)==0 && n==1,"same interval never charges twice");
        Check(RestaurantRules.WaitLoyaltyDelta(2,85,0,out n)==-90 && n==3,"jump catches missed intervals exactly");
        Check(RestaurantRules.WaitLoyaltyDelta(3,90,3,out n)==0 && n==3,"original shared counter is not reset on order");
        Check(RestaurantRules.WaitLoyaltyDelta(3,150,3,out n)==-20 && n==4,"food wait advances same token counter");
        Check(RestaurantRules.WaitLoyaltyDelta(4,900,4,out n)==0 && n==4,"eating produces no new wait loss");
        Check(RestaurantRules.WaitLoyaltyDelta(1,89,0,out n)==0 && RestaurantRules.WaitLoyaltyDelta(1,90,0,out n)==-20 && n==1,"seat wait threshold inclusive");
        Check(RestaurantRules.WaitLoyaltyDelta(1,130,1,out n)==-40 && n==3,"seat wait each twenty minutes");
        Check(RestaurantRules.FastSeatLoyaltyDelta(10)==30 && RestaurantRules.FastSeatLoyaltyDelta(11)==0,"fast seat inclusive10");
        Check(RestaurantRules.FastServiceLoyaltyDelta(10)==50 && RestaurantRules.FastServiceLoyaltyDelta(11)==0,"fast service inclusive10");
        Check(RestaurantRules.BadValueLoyaltyDelta(200,20,10)==-20,"bad value original entry/current gate");
        Check(RestaurantRules.BadValueLoyaltyDelta(200,10,10)==0 && RestaurantRules.BadValueLoyaltyDelta(199,20,10)==0,"bad value exact gates");
        Check(RestaurantRules.GoodFoodLoyaltyDelta(4)==0 && RestaurantRules.GoodFoodLoyaltyDelta(5)==30,"good food requires skill5");
        Check(!RestaurantRules.ShouldTip(249,40,0) && RestaurantRules.ShouldTip(250,40,39),"tip requires loyalty250 and comfort test");
        Check(!RestaurantRules.ShouldTip(250,20,20) && RestaurantRules.ShouldTip(250,20,19),"tip comfort strictgreater");
        Check(RestaurantRules.EligibleToDine(true,false,true,true,100),"manual owner family can dine without hunger cap");
        Check(!RestaurantRules.EligibleToDine(false,false,false,false,0),"closed restaurant disallows seating");
        Check(!RestaurantRules.EligibleToDine(true,true,true,false,0),"owner does not join ambient queue");
        Check(RestaurantRules.EligibleToDine(true,true,false,false,75) && !RestaurantRules.EligibleToDine(true,true,false,false,76),"ambient hunger maximum75");
        Console.WriteLine("RestaurantRulesTests: "+count+" assertions passed");
    }
}
