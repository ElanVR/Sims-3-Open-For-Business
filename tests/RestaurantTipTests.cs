using System;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;
class RestaurantTipTests{
 static int checks;static void Check(bool b,string why){if(!b)throw new Exception(why);checks++;}
 static void Main(){
  var buyer=new Sim{Household=new Household{FamilyFunds=100},SimDescription=new SimDescription{SimDescriptionId=1}};var waiter=new Sim{Household=new Household{FamilyFunds=20},SimDescription=new SimDescription{SimDescriptionId=2}};
  var p=new RestaurantParty{WaiterId=2,Business=new BusinessData()};var d=new RestaurantDiner{TipHandled=true,TipAmount=25,Sim=buyer};
  Check(RestaurantAccounting.CompleteTip(p,d,waiter),"animation-authorized native tip commits");Check(buyer.FamilyFunds==75&&waiter.FamilyFunds==45,"tip goes to employee household, not business owner");Check(d.TipReceipt.Completed&&d.TipAnimationDone,"persisted receipt marks exact transfer");
  Check(RestaurantAccounting.CompleteTip(p,d,waiter)&&buyer.FamilyFunds==75&&waiter.FamilyFunds==45,"late native completion cannot pay twice");
  Check(buyer.Motives.Social==3&&waiter.Motives.Social==3&&Sims3.Gameplay.Socializing.Relationship.Get(buyer,waiter,false).LTR.Liking==3,"NPC-Tip 1005 success 25: Social +3 both, relationship +3 once");
  d=new RestaurantDiner{TipHandled=true,TipAmount=25,Sim=buyer};p.WaiterId=9;Check(!RestaurantAccounting.CompleteTip(p,d,waiter)&&buyer.FamilyFunds==75,"wrong worker cannot receive reserved tip");p.WaiterId=2;
  p.Live=false;Check(!RestaurantAccounting.CompleteTip(p,d,waiter),"released visit cannot transfer");p.Live=true;
  buyer.Household.FamilyFunds=10;Check(!RestaurantAccounting.CompleteTip(p,d,waiter)&&waiter.FamilyFunds==45&&!d.TipReceipt.Completed,"funds lost during scene do not create employee credit");
  Check(d.TipAnimationDone&&d.TipEffectsApplied&&buyer.Motives.Social==-2&&waiter.Motives.Social==-2&&Sims3.Gameplay.Socializing.Relationship.Get(buyer,waiter,false).LTR.Liking==0,"NPC-Tip 1005 failure: Social -5 both, relationship -3 once");
  buyer.Household.FamilyFunds=100;Check(!RestaurantAccounting.CompleteTip(p,d,waiter)&&buyer.FamilyFunds==100&&waiter.FamilyFunds==45&&buyer.Motives.Social==-2,"failed tip is final: no later transfer, effects not repeated");
  d=new RestaurantDiner{TipHandled=true,TipAmount=25,Sim=buyer};var original=waiter.Household;waiter.Household=buyer.Household;Check(!RestaurantAccounting.CompleteTip(p,d,waiter)&&buyer.FamilyFunds==100,"one household cannot receive money from itself");waiter.Household=original;
  d.TipHandled=false;Check(!RestaurantAccounting.CompleteTip(p,d,waiter),"no new roll at native animation completion");d.TipHandled=true;d.TipAmount=0;Check(!RestaurantAccounting.CompleteTip(p,d,waiter),"zero tip cannot fabricate a transfer");
  d.TipAmount=25;d.TipReceipt.InFlight=true;Check(!RestaurantAccounting.CompleteTip(p,d,waiter)&&waiter.FamilyFunds==45,"transaction protects reentry");
  d.TipReceipt=null;Check(RestaurantAccounting.CompleteTip(p,d,waiter)&&buyer.FamilyFunds==75&&waiter.FamilyFunds==70,"missing receipt after migration initializes safely");Check(p.Business.Records==2,"only committed receipts record tips");
  Console.WriteLine("Restaurant tip production transaction PASS; checks="+checks+"; native_game_executed=false");
 }
}
namespace Sims3.Gameplay.CAS{public class Household{public int FamilyFunds;public void ModifyFamilyFunds(int n){FamilyFunds+=n;}}public class SimDescription{public ulong SimDescriptionId;}}
namespace Sims3.Gameplay.Actors{public class Sim{public Sims3.Gameplay.Autonomy.Motives Motives=new Sims3.Gameplay.Autonomy.Motives();public Household Household;public SimDescription SimDescription;public string FullName="Waiter";public int FamilyFunds{get{return Household.FamilyFunds;}}}}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{Social}public class Motives{public float Social;public float GetValue(CommodityKind k){return Social;}public void SetValue(CommodityKind k,float v){Social=v;}}}namespace Sims3.Gameplay.Socializing{public class LTR{public float Liking;public void UpdateLiking(float d){Liking+=d;}}public class Relationship{public LTR LTR=new LTR();static Relationship shared=new Relationship();public static Relationship Get(Sims3.Gameplay.Actors.Sim a,Sims3.Gameplay.Actors.Sim b,bool create){return shared;}}}namespace Sims3.Gameplay.Core{}
namespace Elanvr.OpenForBusiness{
 public class BusinessData{public int Records;public void Record(double time,string text,int amount){if(amount!=0)throw new Exception("Employee tips must not inflate business revenue");Records++;}}
 public class RestaurantParty{public ulong WaiterId;public BusinessData Business;public bool Live=true;}
 public class RestaurantDiner{public bool TipHandled,TipAnimationDone,TipEffectsApplied;public ulong TipServerId;public int TipAmount;public Receipt TipReceipt=new Receipt();public Sim Sim;}
 public static class Bootstrap{public static double Now;}
 public static class RestaurantFlow{public static bool IsLive(RestaurantParty p){return p.Live;}}
 public static class Registry{public static Household Household(BusinessData b){return null;}}
 public static class RestaurantDiagnostics{public static void Event(RestaurantParty p,string s,RestaurantDiner d){}}
}
