using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Socializing;
namespace Elanvr.OpenForBusiness
{
 // 0.40.10 (user, TS2 difference 50): a visitor's motives are set once, on arrival. Never on a controlled Sim,
 // a Servo or somebody who was already on the lot.
 public static class ArrivalNeeds
 {
  private static readonly CommodityKind[] Kinds={CommodityKind.Hunger,CommodityKind.Energy,CommodityKind.Bladder,CommodityKind.Hygiene,CommodityKind.Social,CommodityKind.Fun};
  public static bool Comes(Sim sim,Lot lot){return sim==null||sim.LotCurrent!=lot;}
  public static bool Comes(Sim sim,BusinessData b){return Comes(sim,Registry.Lot(b));}
  private static int Personality(Sim sim,int motive)
  {
   if(sim.TraitManager==null)return 500;
   switch(motive){
    case 1:return sim.TraitManager.HasElement(TraitNames.Athletic)?800:500;
    case 3:return sim.TraitManager.HasElement(TraitNames.Neat)?800:500;
    case 4:return CustomerAttention.Personality(sim,false);
    case 5:return sim.TraitManager.HasElement(TraitNames.GoodSenseOfHumor)?800:500;
    default:return 500;
   }
  }
  public static void Set(Sim sim,bool staff)
  {
   if(sim==null||sim.HasBeenDestroyed||sim.IsSelectable||sim.Motives==null||WorkbenchServoNeeds.IsServo(sim))return;
   for(int n=0;n<Kinds.Length;n++)if(sim.Motives.HasMotive(Kinds[n]))sim.Motives.SetValue(Kinds[n],ArrivalNeedsRules.Value(staff,n,RandomUtil.GetInt(0,ArrivalNeedsRules.Range(staff,n)-1),Personality(sim,n)));
   Bootstrap.Trace("ARRIVAL_NEEDS; sim="+sim.SimDescription.SimDescriptionId+"; staff="+staff);
  }
 }
 // 0.40.10 (user, TS2 differences 5 to 7): the orders of the boss change the relationship, a dismissal can be
 // friendly or furious, and an unhappy employee may refuse to come for a day.
 public static class EmployeeFeelings
 {
  private static double Liking(SimDescription a,SimDescription b)
  {Relationship relation=a==null||b==null?null:Relationship.Get(a,b,false);return relation==null||relation.LTR==null?0:relation.LTR.Liking;}
  public static bool TakesItWell(Sim boss,Sim worker,bool fired)
  {return boss!=null&&worker!=null&&TakesItWell(boss.SimDescription,worker.SimDescription,fired);}
  public static bool TakesItWell(SimDescription boss,SimDescription worker,bool fired)
  {
   Sim sim=worker==null?null:worker.CreatedSim;
   return EmployeeRelationRules.TakesItWell(fired,Liking(boss,worker),sim==null||sim.TraitManager==null?500:CustomerAttention.Personality(sim,true));
  }
  // The same change for both Sims: TS3 keeps a single relationship. The Social motive changes in both.
  public static void Bond(Sim a,Sim b,int points,int social)
  {
   if(a==null||b==null||a==b)return;
   Relationship relation=points==0?null:Relationship.Get(a,b,true);if(relation!=null&&relation.LTR!=null)relation.LTR.UpdateLiking(points);
   if(social!=0)foreach(Sim sim in new Sim[]{a,b})if(sim.Motives!=null&&sim.Motives.HasMotive(CommodityKind.Social))sim.Motives.SetValue(CommodityKind.Social,Math.Max(-100,Math.Min(100,sim.Motives.GetValue(CommodityKind.Social)+social)));
   Bootstrap.Trace("SOCIAL_BOND; actor="+a.SimDescription.SimDescriptionId+"; target="+b.SimDescription.SimDescriptionId+"; points="+points+"; social="+social);
  }
  public static WageReaction React(Sim worker,int before,int after)
  {return WageReactionRules.React(before,after,SignRules.WageLevel(after,Market.FairWage(worker.SimDescription)));}
  // Called once, after the scene ended and the order was applied: a cancelled order changes nothing.
  public static void Order(BusinessData b,SimDescription boss,SimDescription worker,string order,bool accepted)
  {
   if(!Bootstrap.Ready||b==null||boss==null||worker==null||boss==worker)return;
   int points=EmployeeRelationRules.Relationship(order,accepted);
   if(points!=0){Relationship relation=Relationship.Get(boss,worker,true);if(relation!=null&&relation.LTR!=null)relation.LTR.UpdateLiking(points);}
   if(order=="Fire")b.Customer(worker.SimDescriptionId).Change(EmployeeRelationRules.FiredLoyalty);
   Bootstrap.Trace("EMPLOYEE_ORDER_FEELING; order="+order+"; employee="+worker.SimDescriptionId+"; accepted="+accepted+"; points="+points);
  }
  // One roll per day. A better wage or relationship brings the employee back the same day.
  public static bool StaysHome(BusinessData b,StaffData e,SimDescription worker)
  {
   Sim owner=b==null||b.PublicCommunity?null:Registry.Owner(b);if(owner==null||e==null||worker==null)return false;
   Relationship relation=Relationship.Get(worker,owner.SimDescription,false);
   double longTerm=relation==null||relation.LTR==null?0:relation.LTR.Liking,shortTerm=relation!=null&&relation.STC!=null&&relation.STC.InNegativeContext?Math.Min(-30,longTerm):longTerm;
   int wage=SignRules.WageLevel(e.HourlyWage,Market.FairWage(worker));if(EmployeeRelationRules.Happy(wage,shortTerm,longTerm))return false;
   int day=(int)Math.Floor(Bootstrap.Now/1440)+1;
   if(e.ContentDay!=day){e.ContentDay=day;e.StaysHome=RandomUtil.GetInt(0,99)<EmployeeRelationRules.StayHomeChance;Bootstrap.Trace("EMPLOYEE_UNHAPPY; lot="+b.LotId+"; employee="+e.SimId+"; wage="+wage+"; liking="+longTerm+"; staysHome="+e.StaysHome);}
   return e.StaysHome;
  }
 }
}
