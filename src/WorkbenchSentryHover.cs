using System;
using System.Globalization;
using System.Text;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Single visible object. A private, unanimated parent bone carries height;
 // the original object clips compensate that same height exactly once.
 internal static class WorkbenchSentryHover
 {
  internal const string Graph="ElanvrOFB03523Sentry";
  internal const ulong Rig=1584779380403907447UL;
  private const ulong OriginalRig=12592106132765383862UL;
  internal static bool Supported(WorkbenchRobotBody body)
  {return body!=null&&!body.HasBeenDestroyed&&body.Home!=null&&!body.Home.HasBeenDestroyed&&body.Home.RecipeId==16&&body.Home.Robot==body;}
  internal static bool Apply(WorkbenchRobotBody body)
  {
   if(!Supported(body))return true;
   body.SetHiddenFlags(HiddenFlags.Model);
   bool result=AnimationUtil.SetRig(body,new ResourceKey(Rig,0x8EAF13DE,0));
   WorkbenchRobotDiagnostics.Event(body.Home,"SENTRY_LIFT_RIG","applied="+result+"; rig="+Rig+"; singleObject=true");return result;
  }
  internal static void Restore(WorkbenchRobotBody body)
  {
   if(!Supported(body))return;
   if(!AnimationUtil.SetRig(body,new ResourceKey(OriginalRig,0x8EAF13DE,0)))Bootstrap.Trace("SENTRY_LIFT_RESTORE_FAILED; body="+body.ObjectId);
   body.SetHiddenFlags(HiddenFlags.Nothing);body.ResetParentVisibilityFlags();
  }
  internal static string Diagnostic(WorkbenchRobotBody body)
  {
   if(!OFBDebug.Enabled||!Supported(body))return "sentryLift=inactive";
   try{
    Vector3 origin=body.Position,probe=body.GetSlotPosition(Slot.ContainmentSlot_0);
    StringBuilder text=new StringBuilder("sentryLift=single-object; bodyFxHeight=");text.Append((probe.y-origin.y).ToString("R",CultureInfo.InvariantCulture));text.Append("; clips=[");
    using(AnimationUtil.ActiveClips clips=AnimationUtil.GetActiveClips(body.ObjectId)){
     int count=Math.Min(clips.Count,12);for(uint i=0;i<count;i++){if(i!=0)text.Append(",");var clip=clips[i];text.Append(clip.mName);text.Append("@");text.Append(clip.mPriority);}
    }
    text.Append("]");return text.ToString();
   }catch(Exception ex){return "sentryLiftDiagnostic="+ex.GetType().Name;}
  }
 }
}
