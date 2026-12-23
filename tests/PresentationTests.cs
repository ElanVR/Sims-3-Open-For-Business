using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
class PresentationTests
{
    static int checks;
    static void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
    static void Main(){
        Check(BusinessPresentation.PageCount(0,6)==1,"empty page");Check(BusinessPresentation.PageCount(6,6)==1,"full page");Check(BusinessPresentation.PageCount(7,6)==2,"extra customer");Check(BusinessPresentation.PageCount(12,6)==2,"two full pages");Check(BusinessPresentation.PageCount(13,6)==3,"last page");Check(BusinessPresentation.PageCount(-5,0)==1,"invalid empty input");
        Check(BusinessPresentation.StarsToNextRank(0)==3,"rank zero");Check(BusinessPresentation.StarsToNextRank(3)==4,"rank one");Check(BusinessPresentation.StarsToNextRank(-10)==10,"negative rank recovery");Check(BusinessPresentation.StarsToNextRank(125)==0,"maximum rank");
        Check(BusinessPresentation.Stars(0)=="☆☆☆☆☆","no loyalty");Check(BusinessPresentation.Stars(3)=="★★★☆☆","loyal customer");Check(BusinessPresentation.Stars(-2)=="−★★☆☆☆","negative loyalty");
        List<LedgerEntry> entries=new List<LedgerEntry>();entries.Add(new LedgerEntry(0,"Old",500));entries.Add(new LedgerEntry(1440*3,"Sale",80));entries.Add(new LedgerEntry(1440*3+3,"Stock",-50));entries.Add(new LedgerEntry(1440*9-1,"Previous day",20));entries.Add(new LedgerEntry(1440*9,"New day",99));entries.Add(new LedgerEntry(1440*10,"Future",999));
        long[] days=BusinessPresentation.DailyCash(entries,1440*9+10,7);Check(days.Length==7,"week");Check(days[0]==30,"net amount six days ago");Check(days[5]==20,"midnight boundary");Check(days[6]==99,"current day and future exclusion");Check(days[1]==0,"no invented income");
        Check(BusinessPresentation.CanHire(0,7),"eighth hire allowed");Check(BusinessPresentation.CanHire(0,8),"no pending cap");Check(BusinessPresentation.CanHire(7,1),"ninth hire allowed");Check(BusinessPresentation.CanHire(8,0),"no full roster");Check(BusinessPresentation.CanHire(40,12),"large roster");Check(!BusinessPresentation.CanHire(-1,0),"invalid roster");Check(!BusinessPresentation.CanHire(0,-1),"invalid pending");Check(BusinessPresentation.CanHire(int.MaxValue,int.MaxValue),"no overflow");
        Check(BusinessPresentation.CanCompleteCheckout(true,true,VisitPhase.WaitingForCheckout),"open checkout");Check(BusinessPresentation.CanCompleteCheckout(false,true,VisitPhase.WaitingForCheckout),"queue drains after sign closes");Check(!BusinessPresentation.CanCompleteCheckout(false,false,VisitPhase.WaitingForCheckout),"dismissed shift cannot charge");Check(!BusinessPresentation.CanCompleteCheckout(false,true,VisitPhase.Browsing),"closed shop rejects new basket");Check(!BusinessPresentation.CanCompleteCheckout(true,true,VisitPhase.Served),"served visit cannot be charged again");
        int[] original={50,80,105,115,125,150,200};for(int n=0;n<7;n++){Check(BusinessPresentation.PriceBands[n]==original[n],"original price tier");Check(BusinessPresentation.BandPercent(n,0)==original[n],"no discount");Check(BusinessPresentation.NearestBand(BusinessPresentation.BandPercent(n,30),30)==n,"tier roundtrip");}
        Check(BusinessPresentation.BandPercent(3,10)==104,"normal wholesale conversion");Check(BusinessPresentation.BandPercent(-1,10)==45,"lower bound");Check(BusinessPresentation.BandPercent(99,10)==180,"upper bound");
        Check(BusinessPresentation.SessionCash(entries,1440*9)==1098,"session boundary includes current movements");Check(BusinessPresentation.SessionCash(entries,1440*11)==0,"no cash from future session");
        Check(BusinessPresentation.CompactMoney(-2000).Contains("2k"),"compact negative label");Check(BusinessPresentation.CompactMoney(long.MinValue).Contains("M"),"safe minimum money");
        BusinessData publicShop=new BusinessData();publicShop.Record(100,"Apertura",0);publicShop.Record(101,"Venta",50);publicShop.Record(102,"Cierre",0);publicShop.Record(104,"Apertura",0);publicShop.Record(105,"Venta",80);publicShop.EnsureCashHistory(106,false);long[] cash=publicShop.CashBars();Check(cash[4]==50&&cash[5]==80,"community cash bars split sessions on the same day");
        publicShop.Record(107,"Venta tardía",20);Check(publicShop.CashBars()[5]==100,"late checkout remains in current session");
        publicShop.Record(108,"Apertura",0);Check(publicShop.CashBars()[4]==100&&publicShop.CashBars()[5]==0,"next opening archives exactly one session");
        for(int n=0;n<200;n++)publicShop.Record(109+n,"Venta",1);Check(publicShop.Ledger.Count==120&&publicShop.CashBars()[5]==200,"cash history survives bounded diagnostic ledger");
        for(int n=0;n<8;n++){publicShop.Record(400+n*2,"Apertura",0);publicShop.Record(401+n*2,"Venta",n+1);}cash=publicShop.CashBars();Check(publicShop.CashSessions.Count==5&&cash[0]==3&&cash[4]==7&&cash[5]==8,"five previous sessions plus current, oldest clipped");
        BusinessData homeShop=new BusinessData();homeShop.Record(10,"Apertura",0);homeShop.Record(20,"Venta",10);homeShop.Record(30,"Apertura",0);homeShop.Record(40,"Venta",15);homeShop.EnsureCashHistory(50,true);Check(homeShop.CashBars()[5]==25&&homeShop.CashSessions.Count==0,"home reopening does not split same calendar day");
        homeShop.Record(1440,"Venta",3);cash=homeShop.CashBars();Check(cash[4]==25&&cash[5]==3,"home cash rolls at midnight");homeShop.EnsureCashHistory(1440*3,true);cash=homeShop.CashBars();Check(cash[3]==3&&cash[4]==0&&cash[5]==0,"empty home days preserve original history spacing");homeShop.EnsureCashHistory(1440*50000,true);Check(homeShop.CashSessions.Count==5&&homeShop.CashBars()[5]==0,"large time jump is bounded");
        Check(BusinessPresentation.RankName(-5)=="Chiringuito en bancarrota"&&BusinessPresentation.RankName(10)=="Proyecto comercial visionario","original Spanish TS2 rank monikers");
        Check(BusinessPresentation.BusinessValue(false,42500,3)==72500,"community includes furnished lot plus 10000 per rank");
        Check(BusinessPresentation.BusinessValue(true,42500,3)==30000,"home excludes furnished house value");
        Check(BusinessPresentation.BusinessValue(true,999999,0)==0&&BusinessPresentation.BusinessValue(false,999999,0)==999999,"rank zero distinguishes home goodwill and community lot");
        Check(BusinessPresentation.BusinessValue(false,int.MaxValue,10)==2147583647L,"business value does not overflow native integer lot price");
        Check(BusinessPresentation.BusinessValue(true,12345,-2)==-20000,"literal rank formula remains signed for negative ranks");
        Console.WriteLine(checks+" presentation assertions passed");
    }
}
