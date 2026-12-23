using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public sealed class BusinessPriceAction:Interaction<Sim,GameObject>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,GameObject,BusinessPriceAction>
  {
   protected override string GetInteractionName(Sim actor,GameObject target,InteractionObjectPair pair){return OFBLocalization.Text("Ajustar precio a todo");}
   protected override bool Test(Sim actor,GameObject target,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(actor,target,auto))return TestHere(actor,target,auto,ref tip);}private bool TestHere(Sim actor,GameObject target,bool auto,ref GreyedOutTooltipCallback tip){return !auto&&target!=null&&BusinessUI.Valid(actor,Registry.At(target.LotCurrent));}
  }
  public static bool Queue(Sim actor,GameObject target){return actor.InteractionQueue.Add(new Definition().CreateInstance(target,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));}
  protected override bool Run()
  {if(!BusinessTravel.Arrive(Actor,Target,Autonomous))return false;
   BusinessData business=Registry.At(Target.LotCurrent);int generation=Bootstrap.Generation;if(!BusinessUI.Valid(Actor,business)||!Actor.RouteToObjectRadius(Target,1f))return false;
   StandardEntry();try{
    int? band=BusinessDialog.Price(Actor,business,true);if(!band.HasValue||!Bootstrap.Ready||generation!=Bootstrap.Generation||!BusinessUI.Valid(Actor,business))return false;
    if(!BusinessSoloScene.Play(this,Actor,"Scope"))return false;
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||Actor.HasExitReason(ExitReason.Default)||!BusinessUI.Valid(Actor,business))return false;
    Market.SetPriceBand(business,band.Value,true);return true;
   }finally{StandardExit();}
  }
 }
}
