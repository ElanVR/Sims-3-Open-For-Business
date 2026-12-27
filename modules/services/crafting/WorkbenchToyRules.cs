using System;
using System.Collections.Generic;
namespace Elanvr.OpenForBusiness
{
 // Original 7FC9CFF0:1000 BCON and BHAV 1006/1007. Keep the original
 // low-energy condition: it is Energy, not the aggregate TS3 mood score.
 public static class WorkbenchToyRules
 {
  // 0.40.10: faulty Clown-in-a-Box, TS2 7FF15457:1005 with BCON 1001 items 7, 11 and 12. Only Sims nice enough get scared.
  public const int ScareFun=-25,ScareBladder=-75;
  public static bool Scares(int nice){return nice>=350;}
  // What a watcher does when the clown jumps out: TS2 7F074107:1002 cheers; 7FF15457:1002 is startled or shocked,
  // or laughs at the victim when not nice. The counts of loops are those of the original reactions 3 and 10.
  public static string[] WatchPhases(bool defective,int nice,int[] rolls)
  {
   if(defective&&Scares(nice))return new string[]{Math.Abs(rolls[0])%2==0?"Shocked":"Startle"};
   string set=defective?"Laugh":"Cheer";string[] loops=defective?new string[]{"Giggle","Guffaw","Hilarity"}:new string[]{"Breathe","Clap","WooHoo"};
   List<string> all=new List<string>();all.Add(set+"Start");for(int n=0;n<(defective?3:4);n++)all.Add(set+loops[Math.Abs(rolls[n])%3]);all.Add(set+"Stop");return all.ToArray();
  }
  // 0.40.10: toddlers sit on the floor; they laugh at the good clown and cry at the faulty one, or at any clown once scared (7FE1FE8A:2005).
  public static string[] ToddlerWatchPhases(bool cry){return cry?new string[]{"CryStart","CryBreath","CryBawl","CryStop"}:new string[]{"Giggle","Giggle"};}
  // 7FE1FE8A:2002, BCON 7F074107:1001 item 0; the crank turns 5 to 11 times, items 5 and 6.
  public const float AttractDistance=4f;
  public static int CrankTurns(int roll){return 5+Math.Abs(roll)%7;}
  // Fun per hour and the level where the game stops, TS2 differences 31: brick, clown, fire truck, kite, sprinkler and toy robot.
  public static float FunPerHour(int recipe){switch(recipe){case 1:return 50;case 2:return 100;case 3:return 40;case 5:return 50;case 6:return 100;case 13:return 55;default:throw new ArgumentOutOfRangeException("recipe");}}
  public static float FunCap(int recipe){switch(recipe){case 1:case 2:case 6:return 100;case 3:return 85;case 5:return 75;case 13:return 90;default:throw new ArgumentOutOfRangeException("recipe");}}
  public static float FunGain(int recipe,double minutes,float current)
  {float room=FunCap(recipe)-current;return room<=0||!(minutes>0)?0:Math.Min(room,(float)(minutes*FunPerHour(recipe)/60));}
  // Faulty kite, BCON 7FB1A3CB:1000 item 3: 20 % per turn, never a child.
  public const int ShockDamage=-36;
  public static bool Struck(bool defective,bool teenOrAbove,int roll){return defective&&teenOrAbove&&Math.Abs(roll)%100<20;}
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
