using System;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Objects.ElanvrBusiness;
// 0.40.10: TS2 differences 27, 28 and 30 to 35, over the production rules.
static class ToyRulesTests0410{
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static int Main(){try{
  // 27: one draw per hour, also when minutes are skipped or the clock goes back.
  int draws=0;long last=WorkbenchServoRules.FaultHour(0);for(int minute=1;minute<=2880;minute+=minute%7==0?3:1){long hour=WorkbenchServoRules.FaultHour(minute);if(hour!=last)draws++;last=hour;}Check(draws==48,"hourly draws "+draws);
  Check(WorkbenchServoRules.FaultHour(59.9)==0&&WorkbenchServoRules.FaultHour(60)==1,"hour edge");
  // 28
  int struck=0;for(int r=0;r<100;r++){if(WorkbenchToyRules.Struck(true,true,r))struck++;Check(!WorkbenchToyRules.Struck(false,true,r)&&!WorkbenchToyRules.Struck(true,false,r),"good kite or child "+r);}Check(struck==20,"20 % "+struck);
  // 31
  int[] ids={1,2,3,5,6,13};float[] rate={50,100,40,50,100,55},cap={100,100,85,75,100,90};
  for(int n=0;n<ids.Length;n++){Check(WorkbenchToyRules.FunPerHour(ids[n])==rate[n]&&WorkbenchToyRules.FunCap(ids[n])==cap[n],"toy "+ids[n]);
   Check(Math.Abs(WorkbenchToyRules.FunGain(ids[n],60,-100)-rate[n])<.001,"an hour");Check(Math.Abs(WorkbenchToyRules.FunGain(ids[n],60,cap[n]-3)-3)<.001,"never over the cap");
   foreach(float now in new float[]{cap[n],cap[n]+5})Check(WorkbenchToyRules.FunGain(ids[n],60,now)==0,"full");foreach(double t in new double[]{0,-5,double.NaN})Check(WorkbenchToyRules.FunGain(ids[n],t,0)==0,"no time");}
  // 32: base 3, 35 per turn, protected and dormitory toys wear but do not break.
  int wear=0,odds=0;for(int turn=1;turn<=30;turn++){wear=WorkbenchRobotRules.AfterPlay(wear);Check(wear==turn*35,"wear");int broken=0;for(int s=1;s<200;s++){int w=wear;if(WorkbenchRobotRules.Breaks(13,ref w,0,s,false,false,false))broken++;Check(!WorkbenchRobotRules.Breaks(13,ref w,1,s,false,false,false)&&!WorkbenchRobotRules.Breaks(13,ref w,0,s,true,false,false),"protected");}
   Check(broken==2+wear/100,"odds "+turn+" "+broken);Check(broken>=odds,"never safer");odds=broken;}
  // 33
  for(int r=0;r<7;r++)Check(WorkbenchToyRules.CrankTurns(r)==5+r,"crank turns");Check(string.Join(",",WorkbenchToyRules.ToddlerWatchPhases(false))=="Giggle,Giggle"&&string.Join(",",WorkbenchToyRules.ToddlerWatchPhases(true))=="CryStart,CryBreath,CryBawl,CryStop","toddler reactions");
  // 34
  Check(WorkbenchCatalog.SaleValue(75,false)==75&&WorkbenchCatalog.SaleValue(75,true)==37&&WorkbenchCatalog.SaleValue(6000,true)==3000,"half price");
  // 35
  Check(LemonadeRules.RebuyMinutes==180&&!LemonadeRules.Rested(100,280)&&!LemonadeRules.Rested(279,280)&&LemonadeRules.Rested(280,280)&&LemonadeRules.Rested(500,280),"three hours");Check(LemonadeRules.Rested(10,5000),"clock of another save");
  Console.WriteLine("Toy, Servo, sale and lemonade rules PASS; checks="+checks+"; native_game_executed=false");return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
