using System.Reflection;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.Plumbing;
using Sims3.Gameplay.Objects.Environment;
using Sims3.Gameplay.Pools;
namespace Elanvr.OpenForBusiness
{
 // Read actual occupancy, never the target of a queued bath or a rain buff.
 // Bathtub keeps this native occupant in a protected field with no accessor.
 internal static class WorkbenchServoWater
 {
  private static readonly FieldInfo Bather=typeof(Bathtub).GetField("mSimInBath",BindingFlags.Instance|BindingFlags.NonPublic);
  internal static string Exposure(Sim sim)
  {
   if(sim==null||sim.HasBeenDestroyed||!sim.InWorld)return null;
   if(sim.Posture is SwimmingInPool)return "swimming";
   if(sim.Posture is HotTubPosture)return "hot-tub";
   Ocean.PondAndOceanRoutingPosture ocean=sim.Posture as Ocean.PondAndOceanRoutingPosture;
   if(ocean!=null&&ocean.WalkStyleToUse==Sim.WalkStyle.Wade)return "wading";
   InteractionInstance action=sim.CurrentInteraction;
   if(action==null||!action.StandardEntryCalled||action.StandardExitCalled)return null;
   WorkbenchPlay original=action as WorkbenchPlay;if(original!=null&&original.WaterActive)return "water-wiggler";
   IShowerable shower=action.Target as IShowerable;
   if(shower!=null){
    if(shower.SimInShower==sim)return "shower";
    // TS2 also wets a Servo physically inside a shower stall for service,
    // but not while cleaning a bath or a combined shower/bath from outside.
    if(!shower.IsShowerTub&&action.mCurrentStateMachine!=null&&(action is Shower.CleanShower||action is Shower.RepairShower))return "shower-service";
   }
   Bathtub tub=action.Target as Bathtub;
   if(tub!=null&&Bather!=null&&Bather.GetValue(tub)==sim)return "bath";
   string name=action.GetType().FullName;
   if(action.mCurrentStateMachine!=null&&(action is Terrain.PlayInPuddle||name=="Sims3.Gameplay.Actors.Sim+AutonomousSplashInPuddle"||name=="Sims3.Gameplay.Objects.Environment.Sprinkler+PlayWithSprinkler"))return "splashing";
   return null;
  }
 }
}
