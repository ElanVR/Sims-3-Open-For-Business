using System;
namespace Elanvr.OpenForBusiness
{
 public enum WorkbenchKind{Toys,Flowers,Robotics}
 public class WorkbenchRecipe
 {
  public readonly int Id,RequiredBadge,Cost;public readonly string Product;
  public readonly WorkbenchKind Kind;public readonly int[] BadgeRates,Failure,DelayTicks,SuccessBonus;
  public WorkbenchRecipe(int id,string product,WorkbenchKind kind,int required,int cost,int[] rates,int[] failure,int[] ticks,int[] bonus){Id=id;Product=product;Kind=kind;RequiredBadge=required;Cost=cost;BadgeRates=rates;Failure=failure;DelayTicks=ticks;SuccessBonus=bonus;}
  public bool CanMake(int badge){return badge>=RequiredBadge&&badge>=0&&badge<4&&DelayTicks[badge]>0;}
  public int FailureChance(int badge,int mood)
  {
   if(!CanMake(badge))return 100;int risk=Failure[badge];if(risk<=0||SuccessBonus==null)return Math.Max(0,Math.Min(100,risk));
   // User-approved TS3 adaptation: six bands of current mood substitute the
   // six reachable aspiration levels (1..6) of CraftingGlobals BHAV201C.
   int aspiration=mood<-60?1:mood<-20?2:mood<20?3:mood<60?4:mood<80?5:6;
   return Math.Max(0,Math.Min(100,risk-SuccessBonus[aspiration]));
  }
 }
 public static class WorkbenchRules
 {
  public const double TicksPerSimMinute=30;public const double ProgressPerStep=2;
  public static int Quality(int badge,int roll)
  {
   if(roll<0||roll>99||badge<0||badge>3)throw new ArgumentOutOfRangeException();
   // CraftingGlobals 2001 nodes36..51; low=0, medium=1, high=2.
   if(badge==3)return roll<70?2:1;if(badge==2)return roll<25?2:roll<75?1:0;if(badge==1)return roll<50?0:1;return roll<75?0:1;
  }
  public static double Advance(double progress,ref double pendingTicks,double minutes,int delay)
  {
   if(double.IsNaN(progress)||double.IsInfinity(progress)||progress<0||progress>100||double.IsNaN(pendingTicks)||double.IsInfinity(pendingTicks)||pendingTicks<0||double.IsNaN(minutes)||double.IsInfinity(minutes)||minutes<=0||delay<=0)return progress;
   double ticks=pendingTicks+minutes*TicksPerSimMinute;double steps=Math.Floor((ticks+1e-9)/delay);double remaining=Math.Ceiling((100-progress)/ProgressPerStep);steps=Math.Min(steps,remaining);pendingTicks=Math.Max(0,ticks-steps*delay);
   double result=Math.Min(100,progress+steps*ProgressPerStep);if(result>=100)pendingTicks=0;return result;
  }
 }
}
