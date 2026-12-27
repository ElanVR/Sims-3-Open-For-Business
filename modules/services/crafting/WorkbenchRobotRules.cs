using System;
namespace Elanvr.OpenForBusiness
{
 internal static class WorkbenchRobotRules
 {
  public const int RepairPoints=1000,RepairIntervalTicks=200;
  public static int BaseBreakThreshold(int recipe)
  // 13 is the toy robot, 7F15FF26:1001 (0.40.10).
  {switch(recipe){case 13:return 3;case 14:return 1;case 15:return 2;case 16:return 5;case 17:return 4;default:throw new ArgumentOutOfRangeException("recipe");}}
  // The original SO[000E] is signed SimAntics data, incremented by fifty
  // after a completed job. Its overflow is handled by the generic check.
  public static int AfterWork(int wear){return unchecked((short)(wear+50));}
  public static int AfterPlay(int wear){return unchecked((short)(wear+35));}
  public static bool Breaks(int recipe,ref int wear,int protection,int sample,bool dormitory,bool neverBreak,bool forceBreak)
  {
   if(dormitory||neverBreak)return false;
   if(forceBreak)return true;
   if(protection>0)return false;
   if(sample<1||sample>=200)throw new ArgumentOutOfRangeException("sample");
   // 026B rerolls zero. A uniform sample in [1,199] is the same distribution;
   // zero must not be treated as a successful break or replaced by one.
   // The BHAV copies the counter to Local[1] before checking overflow. It
   // repairs the stored counter, but this draw still uses that original copy.
   int testedWear=wear;if(wear<0)wear=30000;
   return sample<BaseBreakThreshold(recipe)+testedWear/100;
  }
  public static int RepairStep(int mechanicalScore)
  {
   int skill=Math.Max(0,Math.Min(1000,mechanicalScore));
   // Tracker 7F1E64D3:1004 divides (325-150) by ten BEFORE multiplying
   // by skill. Keeping the original integer truncation matters at each level.
   int amount=(325-150)/10;amount=amount*skill/100;return amount+150;
  }
 }
}
