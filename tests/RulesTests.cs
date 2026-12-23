using System;
using Elanvr.OpenForBusiness;
class RulesTests
{
    static int checks;
    static void Check(bool condition,string name){if(!condition)throw new Exception("FAIL: "+name);checks++;}
    static void Main(){
        int[] threshold={100,250,450,700,950};for(int n=0;n<5;n++){Check(BusinessRules.LoyaltyStars(threshold[n]-1)==n,"positive boundary before");Check(BusinessRules.LoyaltyStars(threshold[n])==n+1,"positive boundary");Check(BusinessRules.LoyaltyStars(-threshold[n])==-n-1,"negative boundary");}
        Check(BusinessRules.LoyaltyStars(int.MinValue)==-5,"negative integer bound");
        CustomerData c=new CustomerData();c.Change(int.MaxValue);Check(c.Loyalty==1000,"loyalty maximum");c.Loyalty=-999;c.Change(-100);Check(c.Loyalty==-1000,"loyalty minimum");
        c.Loyalty=900;c.Change(int.MaxValue);Check(c.Loyalty==1000,"positive overflow stays positive");c.Loyalty=-900;c.Change(int.MinValue);Check(c.Loyalty==-1000,"negative overflow stays negative");
        for(int rank=1;rank<11;rank++){int stars=BusinessRules.RankThresholds[rank];Check(BusinessRules.Rank(stars)==rank,"rank entry");Check(BusinessRules.Rank(stars-1)==rank-1,"rank before");}
        Check(BusinessRules.Rank(-4)==0,"loss below negative rank");Check(BusinessRules.Rank(-5)==-1,"negative rank");Check(BusinessRules.Rank(-50)==-5,"negative rank bottom");
        BusinessData b=new BusinessData();TalentData owner=new TalentData();b.Customer(1).Loyalty=450;b.AwardRank(owner);Check(b.Rank==1&&owner.PerkPoints==1,"first rank point");b.Customer(1).Loyalty=-950;b.AwardRank(owner);b.Customer(1).Loyalty=450;b.AwardRank(owner);Check(owner.PerkPoints==1,"no farming regained ranks");
        for(int n=0;n<6;n++)Check(BusinessRules.RestockCost(100,n)==100-BusinessRules.WholesaleDiscount[n],"original wholesale tier");
        for(int n=0;n<5;n++){owner.PerkPoints=1;Check(owner.Spend(PerkTrack.Cash),"spend point");Check(!owner.Spend(PerkTrack.Cash),"no duplicate grant");}owner.PerkPoints=1;Check(!owner.Spend(PerkTrack.Cash)&&owner.PerkPoints==1,"completed branch does not spend");
        StaffData worker=new StaffData();worker.HourlyWage=17;for(int n=0;n<30;n++)worker.Accrue(2);Check(BusinessRules.WageDue(worker.UnpaidWages)==17,"hourly fractions");double previous=worker.UnpaidWages;worker.OnBreak=true;worker.Accrue(20);Check(Math.Abs(worker.UnpaidWages-previous-17*20/60.0)<.00001,"paid breaks preserve original employee wages");previous=worker.UnpaidWages;worker.OnBreak=false;worker.Quit=true;worker.Accrue(20);Check(worker.UnpaidWages==previous,"no wages after dismissal");
        Check(BusinessRules.WageDue(double.NaN)==0,"invalid salary does not invert transfer");Check(BusinessRules.WageDue(-10)==0,"no negative salary");Check(BusinessRules.WageDue(double.PositiveInfinity)==1000000,"salary bound");
        Check(BusinessRules.TickElapsed(100,200)==0,"clock rollback");Check(BusinessRules.TickElapsed(1000,0)==5,"load gap is not charged");Check(BusinessRules.TickElapsed(20,18)==2,"normal tick");
        for(int hour=0;hour<24;hour++){Check(BusinessRules.IsOpenAt(hour,9,18)==(hour>=9&&hour<18),"day schedule");Check(BusinessRules.IsOpenAt(hour,22,6)==(hour>=22||hour<6),"overnight schedule");}
        for(int percent=25;percent<=500;percent+=25){double chance=BusinessRules.PurchaseChance(percent,0,0,0,0,0);Check(chance>=0.03&&chance<=0.98,"probability remains valid");}
        Check(BusinessRules.Price(100,100)==100,"normal price");Check(BusinessRules.Price(100,25)==25,"discounted price");Check(BusinessRules.Price(int.MaxValue,500)==1000000,"price overflow prevention");
        TalentData t=new TalentData();t.AddPoints(BadgeKind.Sales,333);Check(t.Badge(BadgeKind.Sales)==1,"bronze");t.AddPoints(BadgeKind.Sales,333);Check(t.Badge(BadgeKind.Sales)==2,"silver");t.AddPoints(BadgeKind.Sales,333);Check(t.Badge(BadgeKind.Sales)==3,"gold");Check(!t.CanManage,"one gold insufficient for manager");t.AddPoints(BadgeKind.Cashier,666);Check(t.CanManage,"five badge levels enable manager");
        TalentData student=new TalentData();Check(BusinessRules.TeachBadge(t,student,BadgeKind.Sales,10)&&student.Experience[0]==9,"teaching gains real experience");student.Experience[0]=998;Check(BusinessRules.TeachBadge(t,student,BadgeKind.Sales,10)&&student.Experience[0]==999,"student cannot exceed teacher");Check(!BusinessRules.TeachBadge(t,t,BadgeKind.Sales,10),"cannot teach oneself");Check(!BusinessRules.TeachBadge(t,student,BadgeKind.Sales,float.NaN),"invalid teaching interval");
        for(int track=0;track<5;track++){Check(BusinessRules.PerkNames[track].Length==5&&BusinessRules.PerkDescriptions[track].Length==5,"five distinct named advantages");for(int tier=0;tier<5;tier++)Check(!string.IsNullOrEmpty(BusinessRules.PerkNames[track][tier])&&!string.IsNullOrEmpty(BusinessRules.PerkDescriptions[track][tier]),"advantage has a described effect");}
        b.Revenue=1000;b.StockExpenses=400;b.WageExpenses=150;Check(b.Profit==450,"operating profit");for(int n=0;n<200;n++)b.Record(n,"Movement",1);Check(b.Ledger.Count==120&&b.Ledger[0].Minutes==80,"ledger bounded in save");
        Console.WriteLine(checks+" domain assertions passed");
    }
}
