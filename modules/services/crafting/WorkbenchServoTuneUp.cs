using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // 0.40.10 (user, TS2 difference 12): "Social - Flirt - Servo - Tune Up" 7FA3EF61, the flirt with the screwdriver.
 // Adults only and never relatives, as every romance of TS3.
 public sealed class WorkbenchServoTuneUp:OriginalBusinessSocial
 {
  [Persistable(false)]private GameObject Tool;
  [DoesntRequireTuning]public new sealed class Definition:SocialInteractionA.Definition
  {
   public Definition():base("Chat",new string[0],null,false){}
   protected override string GetInteractionName(Sim actor,Sim target,InteractionObjectPair pair){return OFBLocalization.Text("Poner a punto");}
   protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){WorkbenchServoTuneUp action=new WorkbenchServoTuneUp();action.Init(ref p);return action;}
   protected override bool Test(Sim actor,Sim target,bool autonomous,ref GreyedOutTooltipCallback tip){return !autonomous&&Eligible(actor,target);}
  }
  public static bool Eligible(Sim actor,Sim servo)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||actor==null||servo==null||actor==servo||actor.HasBeenDestroyed||servo.HasBeenDestroyed||actor.LotCurrent!=servo.LotCurrent)return false;
   WorkbenchServoState state=WorkbenchServoNeeds.Find(servo);if(state==null||state.Broken||state.PoweredDown||servo.IsSleeping)return false;
   if(!actor.SimDescription.IsHuman||!actor.SimDescription.YoungAdultOrAbove||!servo.SimDescription.YoungAdultOrAbove)return false;
   return actor.Genealogy==null||servo.Genealogy==null||!actor.Genealogy.IsSufficientlyRelatedToRuleOutRomance(servo.Genealogy);
  }
  private void Show(bool show)
  {
   if(Tool==null||Tool.HasBeenDestroyed)return;
   if(show&&Tool.Parent!=Actor&&(Actor.GetContainedObject(Sim.ContainmentSlots.RightHand)!=null||!Tool.ParentToSlot(Actor,Sim.ContainmentSlots.RightHand)))return;
   Tool.SetHiddenFlags(show?HiddenFlags.Nothing:HiddenFlags.Everything);if(!show&&Tool.Parent==Actor)Tool.UnParent();
  }
  protected override bool OriginalProps(StateMachineClient driver)
  {
   Tool=GlobalFunctions.CreateObjectOutOfWorld("OFB_WorkbenchScrewdriver",ProductVersion.BaseGame)as GameObject;if(Tool==null)return false;
   Tool.SetHiddenFlags(HiddenFlags.Everything);Tool.SetPosition(Actor.Position);Tool.AddToWorld();driver.SetActor("tool",Tool);
   driver.AddPersistentSynchronousScriptEventHandler(101,delegate(StateMachineClient sm,IEvent ev){Show(true);});
   driver.AddPersistentSynchronousScriptEventHandler(102,delegate(StateMachineClient sm,IEvent ev){Show(false);});return true;
  }
  private void Release(){GameObject tool=Tool;Tool=null;if(tool==null||tool.HasBeenDestroyed)return;if(tool.Parent!=null)tool.UnParent();tool.Destroy();}
  protected override bool Run()
  {
   int generation=Bootstrap.Generation;
   try{
    if(!Eligible(Actor,Target))return false;bool accepted=false;
    if(!OriginalScene(delegate{
     if(!Eligible(Actor,Target))return null;Relationship met=Relationship.Get(Target,Actor,true);double liking=met==null||met.LTR==null?0:met.LTR.Liking;
     if(met!=null&&met.STC!=null&&met.STC.InNegativeContext)liking=Math.Min(liking,-30);
     accepted=WorkbenchServoRules.TuneUpAccepted(liking,Target.MoodManager.MoodValue);return "TuneUp"+(accepted?"Accept":"Reject");
    },null)||generation!=Bootstrap.Generation||!Bootstrap.Ready)return false;
    Relationship relation=Relationship.Get(Actor,Target,true);if(relation!=null&&relation.LTR!=null)relation.LTR.UpdateLiking(WorkbenchServoRules.TuneUpRelationship(accepted));
    Bootstrap.Trace("SERVO_TUNE_UP; actor="+Actor.SimDescription.SimDescriptionId+"; servo="+Target.SimDescription.SimDescriptionId+"; accepted="+accepted);return true;
   }finally{Release();}
  }
  public override void Cleanup(){try{Release();}finally{base.Cleanup();}}
 }
}
