using System;using System.IO;using Elanvr.OpenForBusiness;
class BadgeServiceRulesTests
{
 static int checks;static void Check(bool v,string m){if(!v)throw new Exception(m);checks++;}
 static void Main(string[] args){
  foreach(string line in File.ReadAllLines(args[0])){
   string[] r=line.Split('\t');int level=int.Parse(r[1]);
   if(r[0]=="C")Check(BadgeServiceRules.CashierVariant(level,int.Parse(r[2]))==int.Parse(r[3]),"Original cashier random branch");
   else if(r[0]=="A")Check((int)CustomerSalesRules.Automatic(level,int.Parse(r[2]))==int.Parse(r[3]),"Original autonomous salesman selector");
   else if(r[0]=="T")Check((level==-1?BadgeServiceRules.CashierStartTicks:BadgeServiceRules.CashierLoopTicks(level))==int.Parse(r[2]),"Tick adapter derives from original ANIM clocks");
   else if(r[0]=="B")Check(BadgeServiceRules.CashierBudgetTicks(level)==int.Parse(r[2]),"Original register tick budget");
   else if(r[0]=="R")Check(BadgeServiceRules.RestockLoops(level)==int.Parse(r[2]),"Original generic restock cycle count");
   else if(r[0]=="V")Check(BadgeServiceRules.RestockVariant(int.Parse(r[2]))==int.Parse(r[3]),"Original restock random variant");
   else if(r[0]=="L"){SalesTechnique t=(SalesTechnique)level;Check(CustomerSalesRules.Loyalty(t,true)==int.Parse(r[2])&&CustomerSalesRules.Loyalty(t,false)==int.Parse(r[3]),"Original sales loyalty constants");}
   else if(r[0]=="I"){SalesTechnique t=(SalesTechnique)level;Check(CustomerSalesRules.BuyBar(t,true)==int.Parse(r[2])&&CustomerSalesRules.BuyBar(t,false)==int.Parse(r[3]),"Original sales interest constants");}
   else throw new Exception("Unknown oracle record");
  }
  for(int level=0;level<4;level++){
   for(int roll=0;roll<4;roll++){
    int ticks=BadgeServiceRules.CashierStartTicks,loops=0;
    do{int v=BadgeServiceRules.CashierVariant(level,roll);ticks+=BadgeServiceRules.CashierLoopTicks(v);Check(BadgeServiceRules.LoopState(v+1,loops)!=BadgeServiceRules.LoopState(v+1,loops+1),"Consecutive identical choices re-enter a distinct finite state");loops++;}while(ticks<BadgeServiceRules.CashierBudgetTicks(level));
    Check(loops>=1&&loops<=10,"Native tick budget terminates within bounded finite clips");
   }
   Check(BadgeServiceRules.ClothingRestockLoops(15,50,level)==1,"Original rack stock fits in one batch at all badge levels");
   Check(BadgeServiceRules.ClothingRestockLoops(400,50,level)==(8+level)/(level+1),"Larger rack honors original stock increment times level");
  }
  Check(BadgeServiceRules.RestockLoops(-1)==4&&BadgeServiceRules.RestockLoops(99)==1,"Clamped migrated levels");
  Check(CustomerSalesRules.Accept(SalesTechnique.Basic,3,10,10,500,false)&&!CustomerSalesRules.Accept(SalesTechnique.Basic,0,10,10,500,false),"Higher sales badge changes acceptance with same customer inputs");
  Check(CustomerSalesRules.Loyalty(SalesTechnique.Dazzle,false)==-150,"Failed high-level sale can lose loyalty");
  Console.WriteLine(checks+" original badge service assertions PASS; original SimAntics operands and BCON fixtures; native game not executed");
 }
}
