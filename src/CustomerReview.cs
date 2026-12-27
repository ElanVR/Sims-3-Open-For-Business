using System;
namespace Elanvr.OpenForBusiness
{
 public static class CustomerReviewRules
 {
  public static int Note(int before,int after){return after>before?40:after<before?-50:0;}
  public static int Finished(int points){return points>=100?1:points<=-100?-1:0;}
  // 0.40.10, TS2 7F028F29:1054: the review and its effect on customers end together after three days.
  public const double Duration=3*1440;
  public static bool Active(int score,double published,double now){return score!=0&&now-published<Duration;}
  // TS2 7F028F29:105F, BCON 100B {18}: a single roll per day, never while a review is active.
  public static bool SendCritic(bool active,int roll){return !active&&roll<18;}
  public static bool Award(int initialStars,int currentStars){return currentStars>=3&&currentStars>initialStars;}
 }
#if GAME
 public static class CustomerReview
 {
  public static void Start(VisitData visit)
  {
   if(visit==null||visit.Sim==null)return;
   CustomerBrain brain=CustomerBehaviour.Brain(visit);brain.Reporter=true;brain.InitialStars=visit.Business.Customer(visit.SimId).Stars;visit.Business.CriticPending=false;
  }
  public static bool Active(BusinessData business){return CustomerReviewRules.Active(business.ReviewScore,business.LastReview,Bootstrap.Now);}
  // Runs before every arrival, so reviews already expired in older saves are cleared too.
  public static void Daily(BusinessData business,int roll)
  {
   bool active=Active(business);if(!active)business.ReviewScore=0;
   int day=(int)Math.Floor(Bootstrap.Now/1440)+1;if(business.CriticDay==day)return;
   business.CriticDay=day;business.CriticPending=CustomerReviewRules.SendCritic(active,roll);
  }
  public static void Change(VisitData visit,int points)
  {
   visit.Business.Customer(visit.SimId).Change(points);
   Publish(visit);
  }
  public static void BeginActivity(VisitData visit){CustomerBrain brain=CustomerBehaviour.Brain(visit);if(!brain.Reporter||brain.ReviewPublished||brain.ReviewActivity)return;brain.ReviewBefore=visit.Business.Customer(visit.SimId).Loyalty;brain.ReviewActivity=true;}
  public static void EndActivity(VisitData visit){CustomerBrain brain=CustomerBehaviour.Brain(visit);if(!brain.ReviewActivity)return;brain.ReviewActivity=false;if(!brain.ReviewPublished)brain.ReviewPoints+=CustomerReviewRules.Note(brain.ReviewBefore,visit.Business.Customer(visit.SimId).Loyalty);Publish(visit);}
  public static void Publish(VisitData visit)
  {
   CustomerBrain brain=CustomerBehaviour.Brain(visit);int outcome=CustomerReviewRules.Finished(brain.ReviewPoints);
   if(!brain.Reporter||brain.ReviewPublished||outcome==0||visit.BasketCount>0&&!visit.Completed)return;
   brain.ReviewPublished=true;BusinessData business=visit.Business;business.ReviewScore=outcome>0?15:-15;business.LastReview=Bootstrap.Now;
   business.Record(Bootstrap.Now,(outcome>0?new global::Elanvr.OpenForBusiness.LedgerText("El crítico ha publicado una reseña favorable"):new global::Elanvr.OpenForBusiness.LedgerText("El crítico ha publicado una reseña desfavorable")),0);
   Bootstrap.Notify(Registry.Owner(business),global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} ha publicado una reseña {1} de {2} después de visitar el negocio.",(visit.Sim==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("El crítico"):visit.Sim.FullName),(outcome>0?global::Elanvr.OpenForBusiness.OFBLocalization.Text("favorable"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("desfavorable")),business.Name),outcome<0);
   if(outcome>0&&!business.BestOfTheBest&&CustomerReviewRules.Award(brain.InitialStars,business.Customer(visit.SimId).Stars)){
    business.BestOfTheBest=true;business.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Premio Lo mejor de lo mejor"),0);Bootstrap.Notify(Registry.Owner(business),global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} ha obtenido el premio «Lo mejor de lo mejor» por la experiencia del crítico.",business.Name),false);CustomerAward.Deliver(business);BusinessMemories.Award(business);
   }
  }
 }
#endif
}
