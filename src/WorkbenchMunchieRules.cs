using System;
namespace Elanvr.OpenForBusiness
{
 // Original 7F9BFA55:201F and 7FF275F8:1002/1003/1005. These
 // decisions are independent of the native food/container adapters.
 internal static class WorkbenchMunchieRules
 {
  public const int DeliveryPrice=40,HungerThreshold=-10,MaximumAttempts=5,RetryTicks=30;
  public const string ChineseRecipe="DimSum";
  public static bool Hungry(bool selectable,float hunger){return selectable&&hunger<=HungerThreshold;}
  public static int OrdinaryFood(int foodPoints,bool burnt,bool spoiled)
  {return foodPoints>0&&!burnt&&!spoiled?1:0;}
  // Pizza slices and individual takeout boxes are counted separately by
  // their original cleanup test. The takeout tray contributes its box count.
  public static int TakeoutFood(bool canCleanUp,int portions){return canCleanUp?0:portions;}
  public static bool NeedsFood(int hungry,int available){return hungry>0&&available<hungry;}
  public static bool CanAfford(int familyFunds){return familyFunds>=DeliveryPrice;}
  public static bool Chinese(bool universityInstalled,int sample)
  {
   if(!universityInstalled)return false;
   if(sample<0||sample>=1000)throw new ArgumentOutOfRangeException("sample");
   // The original comparison is >500, not >=500 or an even coin flip.
   return sample>500;
  }
 }
}
