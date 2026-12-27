using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // 0.40.10: TS2 "Sell At Wholesale Cost" (7FD46CD0:0511/0512, 7F4A60B2:103F). At home, never on a business lot, a Sim
 // walks to a finished crafted object, waits a moment and the object fades out for its wholesale value. A product
 // still on its workbench keeps the station's own "Sell for".
 public sealed class WorkbenchWholesale:Interaction<Sim,WorkbenchArtifact>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,WorkbenchArtifact,WorkbenchWholesale>
  {
   protected override string GetInteractionName(Sim a,WorkbenchArtifact t,InteractionObjectPair p){return OFBLocalization.Text("Vender a precio de coste")+" ("+UIUtils.FormatMoney(Value(t))+")";}
   protected override bool Test(Sim a,WorkbenchArtifact t,bool auto,ref GreyedOutTooltipCallback tip){return !auto&&Available(a,t);}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  internal static int Value(WorkbenchArtifact t){return WorkbenchCatalog.SaleValue(t.Value,t.Defective);}
  internal static bool Available(Sim a,WorkbenchArtifact t)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||a==null||a.HasBeenDestroyed||t==null||t.HasBeenDestroyed||!t.InWorld||t.IsOnHandTool||t.InProgress||t.User!=null||t.HiddenForPlay||t.Parent is OFBWorkbench)return false;
   if(!a.SimDescription.TeenOrAbove||a.LotHome==null||t.LotCurrent!=a.LotHome||t.LotCurrent.IsCommunityLot||Registry.At(t.LotCurrent)!=null)return false;
   CraftServo servo=t as CraftServo;if(servo!=null&&servo.ServoCreatedId!=0)return false;
   return !(t is WorkbenchRobotDock)||WorkbenchRobots.Packaged(t);
  }
  internal static void Append(Sim actor,WorkbenchArtifact product,List<InteractionObjectPair> results)
  {if(results!=null&&Available(actor,product))results.Add(new InteractionObjectPair(Singleton,product));}
  protected override bool Run()
  {
   bool entered=false,reserved=false,sold=false;int generation=Bootstrap.Generation;
   try{
    if(!Actor.RouteToObjectRadius(Target,1f)||generation!=Bootstrap.Generation||!Available(Actor,Target))return false;
    Target.User=Actor;reserved=true;StandardEntry();entered=true;Actor.LoopIdle();
    DateAndTime started=SimClock.CurrentTime();
    while(SimClock.ElapsedTime(TimeUnit.Minutes,started)<1f){if(Actor.HasExitReason(ExitReason.Default))return false;Simulator.Sleep(5u);}
    if(generation!=Bootstrap.Generation||Target.HasBeenDestroyed||Target.InProgress||Registry.At(Target.LotCurrent)!=null)return false;
    int value=Value(Target);sold=true;Actor.ModifyFunds(value);
    Bootstrap.Trace("CRAFT_WHOLESALE; recipe="+Target.RecipeId+"; defective="+Target.Defective+"; value="+value);
    Target.FadeOut(true,true);return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Workbench.Wholesale",ex);return false;}
   finally{
    if(entered)StandardExit();
    if(reserved&&Target!=null&&!Target.HasBeenDestroyed){if(sold)Target.Destroy();else if(Target.User==Actor)Target.User=null;}
   }
  }
 }
}
