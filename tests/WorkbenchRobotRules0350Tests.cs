using System;
using System.IO;
using Elanvr.OpenForBusiness;
static class RobotRulesTests
{
 static int Count;static void Check(bool v,string msg){Count++;if(!v)throw new Exception("FAIL: "+msg);}
 static void Main(string[] args){try{
  foreach(string line in File.ReadAllLines(args[0])){
   string[] c=line.Split('\t');if(c[0]=="B"){
    int recipe=int.Parse(c[1]),wear=WorkbenchRobotRules.AfterWork(int.Parse(c[2]));bool result=WorkbenchRobotRules.Breaks(recipe,ref wear,int.Parse(c[3]),int.Parse(c[4]),c[5]=="1",c[6]=="1",c[7]=="1");Check(result==(c[8]=="1")&&wear==int.Parse(c[9]),"original BHAV break outcome/state "+line);
   }else Check(WorkbenchRobotRules.RepairStep(int.Parse(c[1]))==int.Parse(c[2]),"original repair tracker decrement "+line);
  }
  int w=50;bool bad=false;try{WorkbenchRobotRules.Breaks(14,ref w,0,0,false,false,false);}catch(ArgumentOutOfRangeException){bad=true;}Check(bad,"zero is rerolled by caller, never a break sample");
  Check(WorkbenchRobotRules.RepairPoints==1000&&WorkbenchRobotRules.RepairIntervalTicks==200,"native repair budget/clock");
  Check(WorkbenchRobotRules.RepairStep(-1)==150&&WorkbenchRobotRules.RepairStep(1001)==320,"TS3 score conversion stays in native range");
  Console.WriteLine("Robot wear/repair rules PASS: "+Count+" original differential checks");
 }catch(Exception ex){Console.WriteLine("FAIL: "+ex.Message);Environment.Exit(1);}}
}
