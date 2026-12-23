using System;
namespace Elanvr.OpenForBusiness
{
 public static class TicketAdmissionRules
 {
  public const double Period=60;
  // Shop2Tuning.MotiveDeltaTuning and HighMotiveTuning from installed EP9 Lua.
  // TS3 has no Comfort motive: its current mood supplies that one dimension.
  private static readonly double[] Weights={.7000000000000001,.5,.2,.5,1.5,1.5,.5,0,0};
  public static double Experience(double[] before,double[] now)
  {if(before==null||now==null||before.Length<7||now.Length<7)return 0;double points=0;for(int n=0;n<Math.Min(now.Length,Weights.Length);n++){double previous=n<before.Length?before[n]:0;points+=(now[n]-previous)*Weights[n]*(n==8?-1:1);if(n!=8&&now[n]>75)points+=20;}return points;}
  public static bool Renews(double[] before,double[] now,int rank){return rank==10||Experience(before,now)>=(rank<=-5?1001:rank<0?50:30);}
  public static bool Due(double now,double paidUntil){return !Double.IsNaN(now)&&!Double.IsNaN(paidUntil)&&now>=paidUntil;}
  public static int VenueValue(double[] sums,int[] counts){double[][] curves={OriginalCustomerTuning.ratingHygiene,OriginalCustomerTuning.ratingComfort,OriginalCustomerTuning.ratingBladder,OriginalCustomerTuning.ratingEnergy,OriginalCustomerTuning.ratingRoom,OriginalCustomerTuning.ratingHunger,OriginalCustomerTuning.ratingFun};double value=0;for(int n=0;n<curves.Length;n++)if(counts[n]>0){int average=Math.Max(1,Math.Min(10,(int)(sums[n]/counts[n])));value+=curves[n][average-1]*counts[n];}return Math.Max(1,Math.Min(999999,(int)value));}
  public static double ShoppingAfterPurchase(double current,int price,int value){double profit=value>0?(price/(double)value-1)*100:0;int index=0;for(int n=0;n<OriginalCustomerTuning.MotiveProfitPercentages.Length;n++)if(profit<OriginalCustomerTuning.MotiveProfitPercentages[n]){index=Math.Max(0,n-1);break;}return Math.Min(100,current+OriginalCustomerTuning.ShoppingMotiveTuningOnPurchase[index]);}
 }
}
