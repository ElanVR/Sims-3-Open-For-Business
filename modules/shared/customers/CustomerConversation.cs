using System;using System.Collections.Generic;
using Sims3.Gameplay;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;
using Sims3.Gameplay.EventSystem;using Sims3.Gameplay.Socializing;
namespace Elanvr.OpenForBusiness
{
 // 0.38.41: TS2 global BHAV 7FD46CD0:023F «Soc&Rel: Adjust - Special Cases» runs after every relationship adjust.
 // When the other Sim carries the shopping-customer token it runs Lua STRtoBuyBar on the daily relationship change
 // and adds the result to the customer's buy bar (0217 «Business - Modify Buy Bar»), for ordinary socials too.
 // TS3: the native social updates the LTR liking (Conversation.UpdateSimAfterInteraction) before it sends
 // kSocialInteraction, once per participant. The change of one social is the liking now minus the liking the
 // pair had before; the baseline is a snapshot of the customer's relationships taken when the visit is tracked
 // (a pair without a relationship then starts at 0). Gains follow CustomerRules.SocialFromRelationship
 // (TS2 STRtoBuyBar) and only move a buy bar that exists (Interest >= 0), clamped 0..99 like TS2.
 // Approved adaptation (0.38.42): a native TS3 «Chat» moves liking +1.67, under the 2-point first step of the TS2 table,
 // so the TS3 liking change is scaled x1.2 to the TS2 STR scale (a Chat then gives +2, like a friendly TS2 talk).
 public static class CustomerConversation
 {
  public const double LikingToStr=1.2;
  // Rounded to 3 decimals: 5/3 * 1.2 must land on 2, not on 1.9999999.
  public static int Points(float change){return CustomerRules.SocialFromRelationship(System.Math.Round(change*LikingToStr,3));}
  private static readonly List<EventListener> Listeners=new List<EventListener>();
  // Last measured social of a customer (diagnostics: liking before/after and buy bar before/after).
  public static ulong LastCustomer;public static float LastBefore,LastAfter;public static double LastInterestBefore,LastInterestAfter;public static int LastPoints,Measured;
  private static readonly Dictionary<VisitData,Dictionary<ulong,float>> Baselines=new Dictionary<VisitData,Dictionary<ulong,float>>();
  public static void Start(){Stop();Listeners.Add(EventTracker.AddListener(EventTypeId.kSocialInteraction,Social));}
  public static void Stop(){foreach(EventListener listener in Listeners)EventTracker.RemoveListener(listener);Listeners.Clear();Baselines.Clear();}
  public static void Track(VisitData visit)
  {
   if(visit==null||visit.Completed||Baselines.ContainsKey(visit))return;Sim sim=visit.Sim;if(sim==null||sim.SimDescription==null)return;
   foreach(VisitData old in new List<VisitData>(Baselines.Keys))if(old.Completed)Baselines.Remove(old);
   Dictionary<ulong,float> snapshot=new Dictionary<ulong,float>();
   Relationship[] all=Relationship.GetRelationships(sim.SimDescription);
   if(all!=null)foreach(Relationship r in all){if(r==null)continue;SimDescription other=r.GetOtherSimDescription(sim.SimDescription);if(other!=null)snapshot[other.SimDescriptionId]=r.CurrentLTRLiking;}
   Baselines[visit]=snapshot;
  }
  private static ListenerAction Social(Event e)
  {
   try
   {
    SocialEvent social=e as SocialEvent;if(social==null)return ListenerAction.Keep;
    Sim customer=social.Actor as Sim;SimDescription other=social.TargetSimDescription as SimDescription;
    if(customer==null||customer.SimDescription==null||other==null)return ListenerAction.Keep;
    VisitData visit=Market.Visit(customer);if(visit==null||visit.Completed||visit.Shopping==null)return ListenerAction.Keep;
    Dictionary<ulong,float> snapshot;if(!Baselines.TryGetValue(visit,out snapshot)){Track(visit);return ListenerAction.Keep;}
    Relationship r=Relationship.Get(customer.SimDescription,other,false);float now=r==null?0f:r.CurrentLTRLiking;
    float before;if(!snapshot.TryGetValue(other.SimDescriptionId,out before))before=0f;snapshot[other.SimDescriptionId]=now;
    int points=Points(now-before);CustomerBrain brain=visit.Shopping;
    LastCustomer=customer.SimDescription.SimDescriptionId;LastBefore=before;LastAfter=now;LastPoints=points;LastInterestBefore=brain.Interest;LastInterestAfter=brain.Interest;Measured++;
    if(points!=0&&brain.Interest>=0)
    {
     double was=brain.Interest;brain.Interest=CustomerRules.ClampSocialInterest(brain.Interest+points);LastInterestAfter=brain.Interest;
     Bootstrap.Trace("CONVERSATION; customer="+customer.SimDescription.SimDescriptionId+"; other="+other.SimDescriptionId+"; liking="+before+"->"+now+"; buybar="+was+"->"+brain.Interest);
    }
   }
   catch(Exception ex){Bootstrap.Error("CustomerConversation",ex);}
   return ListenerAction.Keep;
  }
 }
}
