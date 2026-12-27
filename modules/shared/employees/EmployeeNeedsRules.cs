using System;
namespace Elanvr.OpenForBusiness
{
 // EP3 global 04E6 / BCON 015D. Comfort has no TS3 motive; mood is native TS3 mood.
 // 0.40.10: how the boss's orders change the relationship. TS2 "Soc. & Rel." constants of the boss's side:
 // 7F385B81, 7FCA6DEA, 7F8C0B98, 7F1B6F78, 7F2B78E5, 7FE9F9C4, 7F0716AB, 7F36FAB1 and 7F845BAC.
 // TS3 keeps a single relationship, so each order changes it once. The wage has its own reactions.
 public static class EmployeeRelationRules
 {
  public const int FiredLoyalty=-500; // 7F1B6F78:1001 node 17, whatever the reaction was
  public static int Relationship(string order,bool accepted)
  {
   switch(order){
    case "Promote":return 8;
    case "Demote":return -8;
    case "LayOff":return accepted?8:-10;
    case "Fire":return accepted?-7:-10;
    case "Break":return 1;
    case "Resume":return accepted?-2:-4;
    case "Assign":return 2;
    case "Unassign":return 1;
    case "Uniform":case "RemoveUniform":return 4;
    default:return 0;
   }
  }
  // 7F8C0B98:1002 and 7F1B6F78:1002: never when the relationship is not positive.
  public static bool TakesItWell(bool fired,double liking,int personality)
  {return liking>0&&(liking>(fired?50:35)||personality>(fired?600:500));}
  // 7F028F29:1058, BCON 100D: a pair of short and long term minimums per wage level.
  private static readonly int[] Content={75,75,50,50,30,30,0,0,-10,-10,-20,-20,-50,-50};
  public const int StayHomeChance=50;
  public static bool Happy(int wageLevel,double shortTerm,double longTerm)
  {int n=Math.Max(0,Math.Min(6,wageLevel))*2;return shortTerm>=Content[n]&&longTerm>=Content[n+1];}
 }
 // 0.40.10 (user, TS2 difference 49): 7F1E557F:1005 and its five "Soc. and Rel." constants.
 public enum WageReaction { PositiveElated, PositiveAppreciative, PositiveDisappointed, NegativeDisappointed, NegativeAngry }
 public static class WageReactionRules
 {
  // The level is the one of the new wage: 3 is the fair wage and 6 the best one.
  public static WageReaction React(int before,int after,int level)
  {if(after>=before)return level<3?WageReaction.PositiveDisappointed:level<6?WageReaction.PositiveAppreciative:WageReaction.PositiveElated;return level>=3?WageReaction.NegativeDisappointed:WageReaction.NegativeAngry;}
  public static int Relationship(WageReaction reaction){return new int[]{10,8,-3,-5,-10}[(int)reaction];}
  public static int Social(WageReaction reaction){return new int[]{15,10,-10,-10,-15}[(int)reaction];}
 }
 // 0.40.10 (user, TS2 difference 50): 7FD46CD0:051E, 051F and 0520 with BCON 0165, 0168 and 0169.
 // hunger, energy, bladder, hygiene, social, fun, in that order. Comfort has no TS3 motive.
 public static class ArrivalNeedsRules
 {
  private static readonly int[] StaffFrom={55,70,55,55,15,15},StaffRange={20,20,20,20,35,35};
  private static readonly int[] CustomerFrom={-30,50,0,30,-20,-20},CustomerRange={80,40,80,40,40,40};
  // An active Sim arrives with more energy; a neat, outgoing or playful one needs more of what it likes.
  private static readonly int[] Personality={0,10,0,-20,-30,-30};
  public static int Range(bool staff,int motive){return (staff?StaffRange:CustomerRange)[motive];}
  public static int Value(bool staff,int motive,int roll,int personality)
  {
   int value=(staff?StaffFrom:CustomerFrom)[motive]+Math.Max(0,Math.Min(Range(staff,motive)-1,roll));
   if(personality>500)value+=Personality[motive]*((Math.Min(1000,personality)-500)/5)/100;
   return Math.Max(-100,Math.Min(100,value));
  }
 }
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
