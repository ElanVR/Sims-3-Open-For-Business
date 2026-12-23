using System;
namespace Elanvr.OpenForBusiness
{
 // Original 7FC9CFF0:1000 BCON and BHAV 1006/1007. Keep the original
 // low-energy condition: it is Energy, not the aggregate TS3 mood score.
 public static class WorkbenchToyRules
 {
  public static bool CanSpin(bool child,bool toddler){return child||toddler;}
  public static float SpinFunPerHour(int speed){if(speed<0||speed>2)throw new ArgumentOutOfRangeException("speed");return speed==0?45:speed==1?60:75;}
  public static bool Dizzy(int speed,float energy,int roll)
  {
   if(speed<0||speed>2)throw new ArgumentOutOfRangeException("speed");if(energy>=0||float.IsNaN(energy))return false;
   // The shipped slow-speed branch has both exits True. Preserve that
   // original behavior instead of silently replacing it with a 20% roll.
   return speed==0||Math.Max(0,roll)%101<(speed==1?40:60);
  }
  public static string SpinLoop(int speed,int cycle){return speed==0?(cycle%2==0?"Slow":"Slow2"):speed==1?(cycle%2==0?"Medium1":"Medium2"):(cycle%2==0?"Fast1":"Fast2");}
 }
}
