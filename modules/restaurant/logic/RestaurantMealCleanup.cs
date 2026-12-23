using System.Collections.Generic;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Interactions;

namespace Elanvr.OpenForBusiness
{
 // EatHeldFood privately pushes cleanup even when Autonomous is false.
 // Remove only its new, still queued continuations before the outer meal
 // returns to the scheduler. Never cancel the running meal or preexisting
 // player commands, and never change global food/trait tuning.
 public static class RestaurantMealCleanup
 {
  public static int Remove(InteractionInstance owner,InteractionInstance eater,List<InteractionInstance> before,InteractionDefinition cleanup)
  {
   int removed=0;var queue=owner.InstanceActor.InteractionQueue;
   foreach(InteractionInstance item in new List<InteractionInstance>(queue.InteractionList)){
    if(before.Contains(item)||item==owner||item==eater||!item.PushedAsContinuation||item.Target!=eater.Target||item.GroupId!=owner.GroupId&&item.GroupId!=eater.GroupId||queue.IsRunning(item,true))continue;
    if(item.InteractionDefinition!=cleanup&&item.InteractionDefinition!=CarrySystem.PutDownHeldObject.Singleton)continue;
    queue.RemoveInteractionByRef(item);removed++;
   }return removed;
  }
 }
}
