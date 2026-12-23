using System;
namespace Elanvr.OpenForBusiness
{
 // EP3 global 04E6 / BCON 015D. Comfort has no TS3 motive; mood is native TS3 mood.
 public static class EmployeeNeedsRules
 {
  private static readonly int[] Wage={65,40,20,10,-10,-20,-30};
  private static readonly int[] Badge={0,-10,-20,-10};
  private static readonly int[] Base={-75,-80,-70,-60,-60,-80,-60};
  public static int Modifier(int wageLevel,int badgeLevel,bool ownerPresent,double pressureRemaining)
  {int value=Wage[Math.Max(0,Math.Min(6,wageLevel))]+Badge[Math.Max(0,Math.Min(3,badgeLevel))];if(!ownerPresent)value-=20;if(pressureRemaining>0)value-=((int)(Math.Min(540,pressureRemaining)/180)+1)*10;return value;}
  // hunger, energy, bladder, hygiene, social, fun, mood, in that order.
  public static bool MustStop(float[] motives,int modifier)
  {if(motives==null||motives.Length!=7)return false;if(motives[0]<=-95||motives[1]<=-98)return true;for(int n=0;n<7;n++)if(motives[n]<=Base[n]+modifier)return true;return false;}
  public static double Deficit(float[] motives,int modifier)
  {if(motives==null||motives.Length!=7)return double.NaN;double score=0;for(int n=0;n<7;n++){if(float.IsNaN(motives[n])||float.IsInfinity(motives[n]))return double.NaN;if(motives[n]<=Base[n]+modifier)score=Math.Max(score,1+Base[n]+modifier-motives[n]);}if(motives[0]<=-95)score=Math.Max(score,1-95-motives[0]);if(motives[1]<=-98)score=Math.Max(score,1-98-motives[1]);return score;}
  // Original Employee - Quit Chance Lua, controller BCON 1000.
  public static double QuitChance(double mood,double shortTerm,double longTerm,int wageLevel,bool unpaid)
  {return -shortTerm/100*10-longTerm/100*10-mood/100*2-(wageLevel-3)/3.0*25+(unpaid?25:0);}
  public static double Pressure(double remaining){return Math.Min(540,Math.Max(0,remaining)+180);}
  public static int MoodPercent(float mood){if(float.IsNaN(mood)||float.IsInfinity(mood))return 50;return (int)Math.Max(0,Math.Min(100,(mood+100)/2));}
 }
}
