using System;using System.IO;using Elanvr.OpenForBusiness;
class WorkbenchMunchieRules0350Tests
{
 static int Checks;
 static void Check(bool value,string label){Checks++;if(!value)throw new Exception("FAIL: "+label);}
 static int I(string s){return Int32.Parse(s,System.Globalization.CultureInfo.InvariantCulture);}
 static void Main(string[] args){try{
  foreach(string line in File.ReadAllLines(args[0])){
   string[] p=line.Split('\t');
   if(p[0]=="H")Check(WorkbenchMunchieRules.Hungry(I(p[1])!=0,I(p[2]))==(I(p[3])!=0),line);
   else if(p[0]=="F")Check(WorkbenchMunchieRules.OrdinaryFood(I(p[1]),I(p[2])!=0,I(p[3])!=0)==I(p[4]),line);
   else if(p[0]=="T")Check(WorkbenchMunchieRules.TakeoutFood(I(p[1])!=0,I(p[2]))==I(p[3]),line);
   else if(p[0]=="N")Check(WorkbenchMunchieRules.NeedsFood(I(p[1]),I(p[2]))==(I(p[3])!=0),line);
   else if(p[0]=="C")Check(WorkbenchMunchieRules.Chinese(I(p[1])!=0,I(p[2]))==(I(p[3])!=0),line);
   else if(p[0]=="P")Check(WorkbenchMunchieRules.CanAfford(I(p[1]))==(I(p[2])!=0),line);
   else if(p[0]=="L"){
    int hungry=0,food=0;
    foreach(string person in p[1].Split(';')){if(person=="")continue;string[] v=person.Split(',');if(WorkbenchMunchieRules.Hungry(I(v[0])!=0,I(v[1])))hungry++;}
    foreach(string obj in p[2].Split(';')){if(obj=="")continue;string[] v=obj.Split(',');if(v[0]=="0")food+=WorkbenchMunchieRules.OrdinaryFood(I(v[1]),I(v[2])!=0,I(v[3])!=0);else food+=WorkbenchMunchieRules.TakeoutFood(I(v[2])!=0,I(v[1]));}
    Check(WorkbenchMunchieRules.NeedsFood(hungry,food)==(I(p[3])!=0),line);
   }else throw new Exception("FAIL: Unknown fixture "+line);
  }
  Check(WorkbenchMunchieRules.DeliveryPrice==I(args[1]),"Source delivery price");Check(WorkbenchMunchieRules.MaximumAttempts==I(args[2]),"Source retry cap");Check(WorkbenchMunchieRules.RetryTicks==I(args[3]),"Source retry idle");
  foreach(int sample in new int[]{-1,1000}){bool rejected=false;try{WorkbenchMunchieRules.Chinese(true,sample);}catch(ArgumentOutOfRangeException){rejected=true;}Check(rejected,"Out of range random");}
  Check(!WorkbenchMunchieRules.Hungry(true,Single.NaN),"Invalid hunger");
  Console.WriteLine("PASS: "+Checks+" MunchieBot source decisions");
 }catch(Exception ex){Console.Error.WriteLine(ex.Message);Environment.Exit(1);}}
}
