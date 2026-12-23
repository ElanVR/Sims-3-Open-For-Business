using System;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Retired0.35.19 presentation: recovery only. Never create a visual child,
 // hide a movement proxy, or switch a robot to the experimental human rig.
 internal static class WorkbenchRobotVisuals
 {
  private static bool Retired(GameObject obj)
  {ulong key=obj.GetResourceKey().InstanceId;return key==14255851276498339886UL||key==2588402185816919896UL;}
  internal static void RecoverAll()
  {foreach(BusinessAnimationProp prop in Sims3.Gameplay.Queries.GetObjects<BusinessAnimationProp>())if(prop!=null&&!prop.HasBeenDestroyed&&Retired(prop)){prop.SetHiddenFlags(HiddenFlags.Everything);if(prop.Parent!=null)prop.UnParent();prop.Destroy();}}
  internal static void Recover(WorkbenchRobotBody body)
  {
   if(body==null||body.HasBeenDestroyed||body.Home==null||body.Home.Robot!=body)return;
   ISlots slots=AppDomain.CurrentDomain.GetData("Slots")as ISlots;
   if(slots!=null){ulong[] children=slots.GetChildren(body.ObjectId,4272843137U);if(children!=null)foreach(ulong id in children){GameObject child=GameObject.GetObject(new ObjectGuid(id));if(child is BusinessAnimationProp&&child.Parent==body&&Retired(child)){child.SetHiddenFlags(HiddenFlags.Everything);child.UnParent();child.Destroy();WorkbenchRobotDiagnostics.Event(body.Home,"RETIRED_VISUAL_REMOVED","visual="+id);}}}
   if(body.Home.RecipeId==16||body.Home.RecipeId==17){ulong original=body.Home.RecipeId==16?12592106132765383862UL:16650866307438779612UL;if(!AnimationUtil.SetRig(body,new ResourceKey(original,0x8EAF13DE,0)))throw new InvalidOperationException("Original robot rig could not be restored");}
   body.ResetParentVisibilityFlags();
  }
 }
}
