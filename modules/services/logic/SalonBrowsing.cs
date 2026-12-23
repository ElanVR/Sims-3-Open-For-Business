using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 // Chair1012 uses shared shopping beside the chair. Only the owning
 // queued interaction advances it and enters LookForMakeover100F at99.
 public static class SalonBrowsing
 {
  public static bool Considering(VisitData visit)
  {return visit!=null&&visit.Activity==CustomerActivity.Styling&&SalonRequest.Considering(visit)&&!visit.Completed&&visit.Shopping!=null&&visit.Shopping.ProductKey!=0&&!visit.Shopping.DecisionRecorded;}
  public static bool Ready(VisitData visit,SalonChair chair){return Ready(visit,chair,1);}
  public static bool Ready(VisitData visit,SalonChair chair,double elapsedMinutes)
  {
   if(visit==null||visit.Sim==null||chair==null)return false;
   if(visit.Sim.IsSelectable)return true;
   CustomerBrain brain=CustomerBehaviour.Brain(visit);int price=chair.OfferFreeMakeovers?0:Math.Max(0,chair.ServicePrice);
   if(brain.ProductKey!=chair.ObjectId.Value||brain.InterestValue!=SalonRules.BaseValue){brain.NewProduct(price,SalonRules.BaseValue);brain.ProductKey=chair.ObjectId.Value;}
   brain.InterestPrice=price;
   if(brain.DecisionRecorded)return brain.Interest>=99;
   if(visit.Sim.Household==null||visit.Sim.FamilyFunds<price){Decline(visit,brain);return false;}
   if(brain.Interest>=99){Decide(visit,brain);return true;}
   int loyalty=visit.Business.Customer(visit.SimId).Loyalty;double hunger=visit.Sim.Motives.GetValue(CommodityKind.Hunger);
   if(brain.Interest<0&&brain.Interest!=-50)brain.Interest=(int)CustomerRules.InitialInterest(price,SalonRules.BaseValue,brain.Shopping,hunger,loyalty,0,false,visit.Business.BestOfTheBest,RandomUtil.GetInt(1,10),RandomUtil.RandomChance(50));
   else if(elapsedMinutes>0){brain.BrowseMinutes+=elapsedMinutes;brain.BrowseCycles++;brain.Interest=(int)CustomerRules.AdvanceInterest(brain.Interest,price,SalonRules.BaseValue,brain.BrowseMinutes,brain.Shopping,hunger,loyalty,0,false,brain.ForceGoodDeal);if(brain.Interest<=0)brain.EmptyCycles++;}
   if(brain.Interest>=99){Decide(visit,brain);return true;}
   if(CustomerRules.BrowseFailed(brain)){Decline(visit,brain);return false;}
   CustomerIndicators.Refresh(visit);return false;
  }
  private static void Decide(VisitData visit,CustomerBrain brain)
  {brain.DecisionRecorded=true;brain.Shopping=CustomerRules.ShoppingAfterBrowse(brain.Shopping,true);CustomerIndicators.Hide(visit);}
  private static void Decline(VisitData visit,CustomerBrain brain)
  {
   brain.DecisionRecorded=true;brain.Shopping=CustomerRules.ShoppingAfterBrowse(brain.Shopping,false);
   visit.CompletedActivities|=CustomerActivity.Styling;visit.Activity=CustomerActivity.None;
   CustomerIndicators.Hide(visit);
  }
 }
}
