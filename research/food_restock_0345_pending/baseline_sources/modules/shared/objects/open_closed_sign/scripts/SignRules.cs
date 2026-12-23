using System;
namespace Elanvr.OpenForBusiness
{
 // TS2 globals 0x015F (wage percentages), 0x016B (480 minutes and
 // seven wage modifiers), and BHAV 0x0526. TS3 supplies its own mood value.
 public static class SignRules
 {
  private static readonly int[] WagePercent={25,50,75,100,125,150,175};
  private static readonly int[] RestAdjustment={60,30,15,0,-15,-30,-60};
  public static int WageLevel(int wage,int fair)
  {if(fair<=0)return 3;for(int i=6;i>=0;i--)if(wage>=(int)Math.Floor(fair*WagePercent[i]/100.0+.5))return i;return 0;}
  public static int RestMinutes(float mood,int wage,int fair)
  {if(float.IsNaN(mood)||float.IsInfinity(mood))mood=0;int value=(int)Math.Max(-100,Math.Min(100,mood));int deficitPercent=(100-value)*100/200;return Math.Max(0,(100-deficitPercent)*480/100+RestAdjustment[WageLevel(wage,fair)]);}
  public static double RemainingRest(StaffData staff,double now)
  {if(staff==null||!staff.RestRecorded||double.IsNaN(now)||double.IsInfinity(now))return 0;if(now<staff.LastSentHomeMinutes)return Math.Max(0,staff.RestDurationMinutes);return Math.Max(0,staff.LastSentHomeMinutes+staff.RestDurationMinutes-now);}
  public static bool CanOperate(bool ownerFamily,bool manager,bool teenOrOlder,bool validLot)
  {return validLot&&teenOrOlder&&(ownerFamily||manager);}
  public static bool CanSummon(BusinessData b)
  {if(b==null)return false;foreach(StaffData staff in b.Employees)if(!staff.Quit&&(staff.SentHome||!b.StaffOnDuty))return true;return false;}
  public static bool CanDismiss(BusinessData b)
  {if(b==null||!b.StaffOnDuty)return false;foreach(StaffData staff in b.Employees)if(!staff.Quit&&!staff.SentHome)return true;return false;}
 }
}
