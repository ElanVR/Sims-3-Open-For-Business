using System;
namespace Elanvr.OpenForBusiness
{
 // Original ServoController 7F79182B:1000/1003/1005/1028. No TS3
 // motive or global tuning is used as a substitute for these constants.
 public static class WorkbenchServoRules
 {
  public static float Clamp(float value){return Single.IsNaN(value)||Single.IsInfinity(value)?0:Math.Max(-100,Math.Min(100,value));}
  public static float Environment(float decoration,float dirtiness){return Clamp(decoration+dirtiness);}
  public static int PowerDelta(bool recharging,bool poweredDown,bool vampire,bool night,bool indoors)
  {return recharging?15:poweredDown?0:!vampire?-1:night?0:indoors?-3:-40;}
  public static float Power(float current,bool recharging,bool poweredDown,bool vampire,bool night,bool indoors)
  {return Clamp(Clamp(current)+PowerDelta(recharging,poweredDown,vampire,night,indoors));}
  public static bool RechargeNeeded(float power){return power< -80;}
  public static bool EmergencyShutdown(float power){return power<= -100;}
  public static long PowerBucket(double minutes){return Double.IsNaN(minutes)||Double.IsInfinity(minutes)||minutes<0?-1:(long)Math.Floor(minutes/10);}
  // 0.40.10: TS2 "Tune Up" 7FA3EF61:1002, BCON 1002 [30,10]: the Servo's relationship with the tuner and its mood.
  public static bool TuneUpAccepted(double liking,double mood){return liking>=30&&mood>=10;}
  public static int TuneUpRelationship(bool accepted){return accepted?4:-6;}
  public const int MalfunctionDrawSize=70,MalfunctionSteps=70,ServoRepairPoints=200;
  public static bool StartsMalfunction(int mood,int draw){return mood<0&&draw>=0&&draw<MalfunctionDrawSize&&draw < -Math.Max(-100,mood);}
  public static int ServoRepairStep(int handiness){return Math.Max(0,Math.Min(1000,handiness))/5;}
  public static long FaultHour(double minutes){return (long)Math.Floor(minutes/60);}
  public static int ServoRepairShock(int handiness,bool standingInPuddle)
  {
   int threshold=(1000-Math.Max(0,Math.Min(1000,handiness)))/10;
   return threshold*(standingInPuddle?5:1)*5/100;
  }
 }
}
