using System;
namespace Elanvr.OpenForBusiness
{
 public static class CustomerLoyaltyRules
 {
  // 7F8FA832:1003 tests negative environment against the lockout.
  // Positive environment bypasses it. Both 1003 and 1004 call global 04CF,
  // which resets the SAME relationship variable 0 to 60.
  public static int Environment(double score,bool locked){int change=(int)(score/11);return change<0&&locked?0:change;}
  public static int Decay(bool locked){return locked?0:-2;}
  public static long Poll(double now){return (long)Math.Floor(now/20);}
 }
#if GAME
 public static class CustomerLoyalty
 {
  public static void Tick(BusinessData business,Sims3.Gameplay.Core.Lot lot,double now)
  {
   double poll=CustomerLoyaltyRules.Poll(now);if(business.LastLoyaltyPoll<0){business.LastLoyaltyPoll=poll;return;}if(business.LastLoyaltyPoll==poll)return;business.LastLoyaltyPoll=poll;
   foreach(Sims3.Gameplay.Actors.Sim sim in lot.GetSims()){
    if(sim==null||sim.HasBeenDestroyed||!sim.SimDescription.IsHuman||Registry.Owns(sim,business))continue;
    CustomerData customer=business.Customer(sim.SimDescription.SimDescriptionId);
    // Native TS3 environment contributions include dirt, damage and traits.
    // TS3 has no Environment motive; preserve the TS2 /11 and branch logic
    // using the native current-room score as its engine adapter input.
    double environment=0;foreach(Sims3.Gameplay.Abstracts.GameObject obj in lot.GetObjectsInRoom<Sims3.Gameplay.Abstracts.GameObject>(sim.RoomId))if(obj.InWorld&&!obj.HasBeenDestroyed)environment+=obj.GetEnvironmentScore(sim);
    int delta=CustomerLoyaltyRules.Environment(Math.Max(-100,Math.Min(100,environment)),now<customer.LoyaltyLockUntil);
    VisitData visit=Market.Visit(sim,business);
    if(delta!=0){if(visit!=null&&visit.Business==business)CustomerReview.Change(visit,delta);else customer.ChangeAt(delta,now);}
    delta=CustomerLoyaltyRules.Decay(now<customer.LoyaltyLockUntil);
    if(delta!=0){if(visit!=null&&visit.Business==business)CustomerReview.Change(visit,delta);else customer.ChangeAt(delta,now);}
   }
  }
 }
#endif
}
