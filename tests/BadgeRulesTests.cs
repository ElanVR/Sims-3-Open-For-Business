using System;using System.IO;using Elanvr.OpenForBusiness;
class BadgeRulesTests
{
 static int checks;static void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;}
 static void Main(string[] args)
 {
  foreach(string line in File.ReadAllLines(args[0])){string[] p=line.Split('\t');int level=int.Parse(p[1]);
   if(p[0]=="P"){int rate=int.Parse(p[2]),skill=int.Parse(p[3]);Check(BadgeRules.Speed(rate,skill)==int.Parse(p[4]),"Original speed expression");Check(BadgeRules.TickCost(level,rate,skill)==int.Parse(p[5]),"Original tick integer remainder");}
   else if(p[0]=="S")Check(BadgeRules.SalesPoints(int.Parse(p[2]),level,p[3]=="1",int.Parse(p[4]))==int.Parse(p[5]),"Original sale rank, outcome and Charisma lookup");
   else Check((p[0]=="C"?BadgeRules.CashierPoints(level):BadgeRules.RestockPoints(level))==int.Parse(p[2]),"Original completion award");
  }
  foreach(float points in new float[]{0,332,333,665,666,998,999,1000})Check(BusinessRules.BadgeLevel(points)==Math.Min(3,(int)(points/333)),"Original rank thresholds");
  foreach(float old in new float[]{0,1,179,180,419,420,719,720,1800}){
   TalentData t=new TalentData();t.Experience[0]=old;int expected=old>=720?3:old>=420?2:old>=180?1:0;Check(t.Badge(BadgeKind.Sales)==expected,"Migration preserves acquired level");float after=t.Experience[0];t.EnsureBadges();Check(t.Experience[0]==after&&t.BadgeSchema==1,"Migration idempotent");
  }
  TalentData nulls=new TalentData();nulls.Experience=null;nulls.BadgeTicks=null;nulls.EnsureBadges();Check(nulls.Experience.Length==7&&nulls.BadgeTicks.Length==7,"Old arrays recovered");
  TalentData malformed=new TalentData();malformed.Experience=new float[]{float.NaN,-4,float.PositiveInfinity};malformed.EnsureBadges();Check(malformed.Experience[0]==0&&malformed.Experience[1]==0&&malformed.Experience[2]==1000,"Malformed save bounded");
  TalentData whole=new TalentData(),split=new TalentData();whole.Practice(BadgeKind.Sales,50000,100,5);for(int i=0;i<100;i++)split.Practice(BadgeKind.Sales,500,100,5);Check(whole.Experience[0]==split.Experience[0]&&whole.BadgeTicks[0]==split.BadgeTicks[0],"Polling does not change XP or truncate partial time");
  TalentData t2=new TalentData();t2.EnsureBadges();t2.Experience[0]=332;t2.Practice(BadgeKind.Sales,64,100,0);Check(t2.Experience[0]==333,"Cross bronze during active practice");t2.Practice(BadgeKind.Sales,127,100,0);Check(t2.Experience[0]==333,"New level uses next interval");t2.Practice(BadgeKind.Sales,1,100,0);Check(t2.Experience[0]==334,"Remainder retained while activity runs");
  t2.Experience[0]=999;t2.Practice(BadgeKind.Sales,1,100,0);Check(t2.Experience[0]==1000,"Final gold point native zero interval terminates");t2.Practice(BadgeKind.Sales,double.MaxValue,100,0);Check(t2.Experience[0]==1000,"Max badge stops work without huge loop");
  t2.AddPoints(BadgeKind.Sales,int.MaxValue);Check(t2.Experience[0]==1000,"Award cannot overflow");
  Console.WriteLine(checks+" badge assertions and original Lua/BHAV comparisons passed");
 }
}
