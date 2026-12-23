using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public sealed class WorkbenchRobotCommand:Interaction<Sim,WorkbenchRobotDock>
 {
  public override void Init(ref InteractionInstanceParameters parameters){base.Init(ref parameters);PosturePreconditions=WorkbenchServoCommand.Standing();}
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,WorkbenchRobotDock,WorkbenchRobotCommand>
  {
   public bool On;public Definition(){}public Definition(bool on){On=on;}
   protected override string GetInteractionName(Sim actor,WorkbenchRobotDock target,InteractionObjectPair pair){return WorkbenchUseCatalog.Text(On?WorkbenchUseCatalog.RobotOn:WorkbenchUseCatalog.RobotOff);}
   protected override bool Test(Sim actor,WorkbenchRobotDock target,bool auto,ref GreyedOutTooltipCallback tip){return !auto&&Bootstrap.Ready&&!ModRemoval.InProgress&&actor!=null&&!actor.HasBeenDestroyed&&actor.SimDescription.ChildOrAbove&&WorkbenchRobotWorker.Available(target)&&(!target.Broken||!On)&&target.Powered!=On&&target.User==null&&actor.LotCurrent==target.LotCurrent;}
  }
  public static void Bind(WorkbenchRobotDock target){if(target.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions))if(pair.InteractionDefinition is Definition)target.RemoveInteractionByType(pair.InteractionDefinition);target.AddInteraction(new Definition(true));target.AddInteraction(new Definition(false));}
  private bool Live(int generation){return Bootstrap.Ready&&!ModRemoval.InProgress&&generation==Bootstrap.Generation&&Actor!=null&&!Actor.HasBeenDestroyed&&Actor.InWorld&&Actor.CurrentInteraction==this&&!Actor.HasExitReason(ExitReason.Default)&&WorkbenchRobotWorker.Available(Target)&&Target.User==Actor&&Actor.LotCurrent==Target.LotCurrent;}
  private bool BrokenOff(int generation)
  {
   // 200F retries a completed 0529 batch if its twenty events did not
   // switch the robot off. A scene failure/cancellation never retries.
   while(Live(generation)&&Target.Powered)if(!WorkbenchRemotePound.Play(this,Actor,Target))return false;
   return Live(generation)&&!Target.Powered;
  }
  protected override bool Run()
  {
#if GAME
   WorkbenchRobotDiagnostics.Event(Target,"COMMAND_BEGIN","actor="+(Actor==null?"none":Actor.ObjectId.ToString())+"; definition="+InteractionDefinition);
#endif
   Definition definition=InteractionDefinition as Definition;if(definition==null||!Bootstrap.Ready||ModRemoval.InProgress||Actor==null||Actor.HasBeenDestroyed||!Actor.InWorld||Actor.SimDescription==null||!Actor.SimDescription.ChildOrAbove||Actor.CurrentInteraction!=this||!WorkbenchRobotWorker.Available(Target)||Actor.LotCurrent!=Target.LotCurrent||Target.Broken&&definition.On||Target.User!=null||Target.Powered==definition.On)return false;int generation=Bootstrap.Generation;bool entered=false;Target.User=Actor;
   try{
    if(!Actor.RouteToObjectRadialRange(Target.Robot!=null&&Target.Robot.Parent==null?(GameObject)Target.Robot:Target,1,3))return false;
    if(!Live(generation))return false;
    StandardEntry();entered=true;if(!Actor.RouteTurnToFace(Target.Robot!=null&&Target.Robot.Parent==null?Target.Robot.Position:Target.Position)||!Live(generation))return false;
    if(!definition.On&&Target.Broken)return BrokenOff(generation);
    if(!WorkbenchRemoteScene.Play(this,Actor)||!Live(generation))return false;
    if(Target.Powered==definition.On)return true;
    if(!definition.On&&Target.Broken)return BrokenOff(generation);
    return WorkbenchRobotWorker.Request(Target,definition.On);
   }finally{
#if GAME
WorkbenchRobotDiagnostics.Event(Target,"COMMAND_END","requested="+definition.On+"; actorExit="+Actor.ExitReason);
#endif
if(Target.User==Actor)Target.User=null;try{if(entered&&generation==Bootstrap.Generation&&!Actor.HasBeenDestroyed)StandardExit();}finally{if(generation==Bootstrap.Generation&&Bootstrap.Ready&&!ModRemoval.InProgress)WorkbenchRobotWorker.Pulse();}}
  }
 }
}
