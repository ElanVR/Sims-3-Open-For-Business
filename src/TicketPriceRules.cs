using System;
namespace Elanvr.OpenForBusiness
{
 // Dialog draft only. The business and existing subscriptions are untouched
 // until the modal confirms successfully in its original world/lot.
 public sealed class TicketPriceChoice
 {
  public const int Minimum=1,Maximum=999999;
  public readonly int BaseRate;private readonly int[] ExactAmounts;
  public int Rate{get;private set;}public int Band{get;private set;}
  public bool Custom{get;private set;}public string Draft{get;private set;}
  public bool Valid{get{int value;return Parse(Draft,out value);}}
  public int Mode{get{return Custom?8:Band+1;}}
  public TicketPriceChoice(int baseRate,int rate,int mode):this(baseRate,rate,mode,null){}
  public TicketPriceChoice(int baseRate,int rate,int mode,int[] exactAmounts)
  {
   if(exactAmounts!=null){if(exactAmounts.Length!=7)throw new ArgumentException("Seven price bands required");ExactAmounts=(int[])exactAmounts.Clone();}
   BaseRate=Math.Max(Minimum,Math.Min(Maximum,baseRate));Rate=Math.Max(Minimum,Math.Min(Maximum,rate));Band=Closest(Rate);
   Custom=mode==8; // An untagged legacy tariff is classified by its nearest band, not made custom.
   if(mode>=1&&mode<=7)Band=mode-1;Draft=Rate.ToString();
  }
  public int Amount(int band){if(ExactAmounts!=null)return Math.Max(Minimum,Math.Min(Maximum,ExactAmounts[Math.Max(0,Math.Min(6,band))]));return (int)Math.Max(Minimum,Math.Min(Maximum,((long)BaseRate*BusinessPresentation.PriceBands[Math.Max(0,Math.Min(6,band))]+50)/100));}
  private int Closest(int rate){int best=3;for(int n=0;n<7;n++)if(Math.Abs((long)Amount(n)-rate)<Math.Abs((long)Amount(best)-rate))best=n;return best;}
  public void Select(int band){Band=Math.Max(0,Math.Min(6,band));Custom=false;Rate=Amount(Band);Draft=Rate.ToString();}
  public void Toggle(){if(Custom)Select(Closest(Rate));else{Custom=true;Draft=Rate.ToString();}}
  public void Edit(string value){Draft=value??String.Empty;int parsed;if(Parse(Draft,out parsed))Rate=parsed;}
  public void Step(int delta){Rate=(int)Math.Max(Minimum,Math.Min(Maximum,(long)Rate+delta));Custom=true;Draft=Rate.ToString();}
  public static bool Parse(string text,out int value){value=0;if(String.IsNullOrEmpty(text)||text.Length>6)return false;foreach(char c in text)if(c<'0'||c>'9')return false;return Int32.TryParse(text,out value)&&value>=Minimum&&value<=Maximum;}
 }
}
