using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.ThoughtBalloons;
namespace Elanvr.OpenForBusiness
{
 public static class CustomerIndicators
 {
  private sealed class Indicator
  {
   public VisitData Visit;public Sim Sim;public ElanvrBusinessDecisionMeter Meter;public int Generation;
  }
  private static readonly Dictionary<ulong,Indicator> Owned=new Dictionary<ulong,Indicator>();
  public static void Refresh(VisitData visit)
  {
   if(visit==null)return;
   Sim sim=visit.Sim;
   // TS2 Browse creates a custom interest meter and stops it at the decision.
   // Queue patience has its own rules; it must never reuse this display.
   if(!Bootstrap.Ready||sim==null||sim.HasBeenDestroyed||visit.Completed||visit.Phase==VisitPhase.Leaving||visit.Phase==VisitPhase.WaitingForCheckout||visit.Phase==VisitPhase.Served||Cheats.sHeadlineEffectsHidden){Hide(visit);return;}
   CustomerBrain brain=CustomerBehaviour.Brain(visit);
   bool dining=RestaurantCustomers.Considering(visit)!=null;bool ticket=TicketAdmission.Considering(visit);bool styling=SalonBrowsing.Considering(visit);
   // Restaurant companions can still have the arrival phase while their
   // actual reception/menu decision is running. Use that service state.
   if(brain.Interest<0||brain.DecisionRecorded||(!dining&&!ticket&&!styling&&(!RetailConsideration.Considering(visit)))){Hide(visit);return;}
   Indicator owned;
   if(Owned.TryGetValue(visit.SimId,out owned)&&(owned.Visit!=visit||owned.Sim!=sim||owned.Generation!=Bootstrap.Generation||owned.Meter.HasBeenDestroyed||sim.ProgressMeter!=owned.Meter)){
    Owned.Remove(visit.SimId);Release(owned,false);owned=null;
   }
   // Do not replace or update native skill/celebrity meters owned by TS3.
   if(sim.ProgressMeter!=null&&(owned==null||sim.ProgressMeter!=owned.Meter)){PurchaseInterestDiagnostics.ForeignBlocked++;return;}
   try{
   float value=(float)Math.Max(0,Math.Min(1,brain.Interest/99));
   ProgressMeter.ShowProgressMeterBase(sim,value,brain.NeedsHelp?ProgressMeter.GlowType.Strong:ProgressMeter.GlowType.None,"Sims3.Gameplay.Core.ElanvrBusinessDecisionMeter");
   ElanvrBusinessDecisionMeter meter=sim.ProgressMeter as ElanvrBusinessDecisionMeter;
   if(meter!=null){if(owned==null){owned=new Indicator();owned.Visit=visit;owned.Sim=sim;owned.Meter=meter;owned.Generation=Bootstrap.Generation;Owned[visit.SimId]=owned;PurchaseInterestDiagnostics.Shown++;if(dining)PurchaseInterestDiagnostics.Dining++;}meter.EnsureGlyph();}
   else PurchaseInterestDiagnostics.Failure("meter factory returned "+(sim.ProgressMeter==null?"null":sim.ProgressMeter.GetType().FullName));
   if(brain.NeedsHelp&&visit.Stock!=null&&visit.Stock.Display!=null&&Bootstrap.Now>=brain.HelpSignalAt){brain.HelpSignalAt=Bootstrap.Now+5;sim.ThoughtBalloonManager.ShowBalloon(new ThoughtBalloonManager.BalloonData(visit.Stock.Display.GetThumbnailKey()));}
   else if(dining&&brain.NeedsHelp&&visit.DiningParty.Podium!=null&&Bootstrap.Now>=brain.HelpSignalAt){brain.HelpSignalAt=Bootstrap.Now+5;sim.ThoughtBalloonManager.ShowBalloon(new ThoughtBalloonManager.BalloonData(visit.DiningParty.Podium.GetThumbnailKey()));}
   }catch(Sims3.SimIFace.ResetException){throw;}catch(Exception ex){PurchaseInterestDiagnostics.Failure(ex.Message);Hide(visit);Bootstrap.Error("PurchaseInterest.Display",ex);}
  }
  public static void Hide(VisitData visit)
  {
   if(visit==null)return;Indicator owned;
   // An old interaction's finally must not hide a newer visit of the same Sim.
   if(!Owned.TryGetValue(visit.SimId,out owned)||owned.Visit!=visit)return;
   Owned.Remove(visit.SimId);PurchaseInterestDiagnostics.Hidden++;Release(owned,Bootstrap.Ready&&owned.Generation==Bootstrap.Generation);
  }
  private static void Release(Indicator owned,bool animate)
  {
   try{if(owned.Sim!=null&&owned.Sim.ProgressMeter==owned.Meter){if(animate&&!owned.Sim.HasBeenDestroyed&&!owned.Meter.HasBeenDestroyed)ProgressMeter.HideProgressMeter(owned.Sim,false);else owned.Sim.ProgressMeter=null;}}
   catch(Exception ex){Bootstrap.Error("PurchaseInterest.Hide",ex);}
   finally{if(owned.Sim!=null&&owned.Sim.ProgressMeter==owned.Meter)owned.Sim.ProgressMeter=null;try{if(!owned.Meter.HasBeenDestroyed)owned.Meter.Destroy();}catch(Exception ex){Bootstrap.Error("PurchaseInterest.Destroy",ex);}}
  }
  public static void Stop()
  {
   List<Indicator> all=new List<Indicator>(Owned.Values);Owned.Clear();
   foreach(Indicator owned in all)Release(owned,false);
  }
  public static void Recover()
  {
   Stop();
   // The game can serialize scene objects while a customer is browsing. A
   // newly loaded scene recreates its decision visuals from the saved brain.
   foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())if(sim.ProgressMeter is ElanvrBusinessDecisionMeter)sim.ProgressMeter=null;
   foreach(ElanvrBusinessDecisionMeter meter in Sims3.Gameplay.Queries.GetObjects<ElanvrBusinessDecisionMeter>())if(!meter.HasBeenDestroyed)meter.Destroy();
   foreach(Sims3.Gameplay.Objects.ElanvrBusiness.PurchaseInterestGlyph glyph in Sims3.Gameplay.Queries.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.PurchaseInterestGlyph>())if(!glyph.HasBeenDestroyed)glyph.Destroy();
  }
 }
}
