using System;using System.Collections.Generic;
using Sims3.Gameplay.Autonomy;using Sims3.Gameplay;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Socializing;using Sims3.Gameplay.Utilities;using Sims3.SimIFace;using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public sealed class BusinessPerkLesson:OriginalBusinessSocial
 {
  [Persistable(false)]private AlarmHandle mEnd=AlarmHandle.kInvalidHandle;
  [Persistable(false)]private SocialInteractionB mReceiver;
  public static bool Eligible(Sim teacher,Sim learner)
  {
   if(!Bootstrap.Ready||teacher==null||learner==null||teacher==learner||teacher.HasBeenDestroyed||learner.HasBeenDestroyed||teacher.LotCurrent==null||teacher.LotCurrent!=learner.LotCurrent||!teacher.SimDescription.IsHuman||!learner.SimDescription.IsHuman||!teacher.SimDescription.YoungAdultOrAbove||!learner.SimDescription.YoungAdultOrAbove)return false;
   if(teacher.Household!=null&&teacher.Household==learner.Household)return true;
   BusinessData business=Registry.At(teacher.LotCurrent);return business!=null&&Registry.Owns(teacher,business)&&BusinessManagers.IsManager(business.Employee(learner.SimDescription.SimDescriptionId));
  }
  public static bool Accepts(Sim teacher,Sim learner)
  {Relationship relation=Relationship.Get(teacher,learner,false);return relation!=null&&relation.LTR.Liking>25;}
  private static readonly string[] NewLabels={"","Recompensas por conexiones","Recompensas por percepción","Recompensas por motivación","Recompensas por venta al por mayor"};
  private static readonly string[] ResumeLabels={"","Continuar conexiones","Continuar percepción","Continuar motivación","Continuar venta al por mayor"};
  [DoesntRequireTuning]public new sealed class Definition:SocialInteractionA.Definition
  {
   public PerkTrack Track;private bool Bound;
   public Definition():base("Chat",new string[0],null,false){}
   public Definition(PerkTrack track):this(){Track=track;Bound=true;}
   protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){BusinessPerkLesson lesson=new BusinessPerkLesson();lesson.Init(ref p);return lesson;}
   public override string[] GetPath(bool female){return new[]{OFBLocalization.Text("Transmitir...")};}
   protected override string GetInteractionName(Sim a,Sim t,InteractionObjectPair p){if(!Bound)return OFBLocalization.Text("Transmitir...");PerkStudyData study=PerkStudyRules.Find(Registry.Talents(t.SimDescription.SimDescriptionId),a.SimDescription.SimDescriptionId,Track,false);return OFBLocalization.Text(study!=null&&study.CompletedExchanges>0?ResumeLabels[(int)Track]:NewLabels[(int)Track]);}
   protected override bool Test(Sim a,Sim t,bool auto,ref GreyedOutTooltipCallback tip)
   {
    if(auto||!Eligible(a,t))return false;
    if(!Bound){foreach(PerkTrack track in Enum.GetValues(typeof(PerkTrack)))if(PerkStudyRules.CanLearn(Registry.Talents(a.SimDescription.SimDescriptionId),Registry.Talents(t.SimDescription.SimDescriptionId),track))return true;return false;}
    return PerkStudyRules.CanLearn(Registry.Talents(a.SimDescription.SimDescriptionId),Registry.Talents(t.SimDescription.SimDescriptionId),Track);
   }
   protected override void AddInteractions(InteractionObjectPair pair,Sim a,Sim t,List<InteractionObjectPair> rows){if(Bound){rows.Add(pair);return;}foreach(PerkTrack track in Enum.GetValues(typeof(PerkTrack))){Definition d=new Definition(track);GreyedOutTooltipCallback tip=null;if(d.Test(a,t,false,ref tip))rows.Add(new InteractionObjectPair(d,t));}}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override SocialInteractionB CreateSocialB(InteractionDefinition definition)
  {SocialInteractionB.Definition native=definition as SocialInteractionB.Definition;mReceiver=native==null?base.CreateSocialB(definition):base.CreateSocialB(new BusinessSocialReceiver.Definition(native.Key,GetInteractionName(),native.AllowCarryChild));return mReceiver;}
  protected override bool OnBeginSocialInteractionDone()
  {
   if(!base.OnBeginSocialInteractionDone()||Actor.HasExitReason(ExitReason.Default)||Target.HasExitReason(ExitReason.Default)||mReceiver==null||Target.CurrentInteraction!=mReceiver)return false;
   Definition d=InteractionDefinition as Definition;if(d==null)return false;PerkStudyData study=PerkStudyRules.Find(Registry.Talents(Target.SimDescription.SimDescriptionId),Actor.SimDescription.SimDescriptionId,d.Track,false);float value=(study==null?0:study.CompletedExchanges)/(float)PerkStudyRules.ExchangesPerLevel;
   Show(Actor,value);Show(Target,value);
   return true;
  }
  private void Show(Sim sim,float value){if(sim.ProgressMeter!=null)return;ProgressMeter.ShowProgressMeterBase(sim,value,ProgressMeter.GlowType.None,"Sims3.Gameplay.Core.ElanvrBusinessLessonMeter");Sims3.Gameplay.Core.ElanvrBusinessLessonMeter meter=sim.ProgressMeter as Sims3.Gameplay.Core.ElanvrBusinessLessonMeter;if(meter!=null)meter.Owner=this;}
  private void Hide(Sim sim){Sims3.Gameplay.Core.ElanvrBusinessLessonMeter meter=sim==null?null:sim.ProgressMeter as Sims3.Gameplay.Core.ElanvrBusinessLessonMeter;if(meter!=null&&meter.Owner==this)ProgressMeter.HideProgressMeter(sim,false);}
  private bool mFollowing;
  protected override bool Run()
  {
   try{
    Definition definition=InteractionDefinition as Definition;if(definition==null||!Eligible(Actor,Target))return false;
    TalentData teacher=Registry.Talents(Actor.SimDescription.SimDescriptionId),learner=Registry.Talents(Target.SimDescription.SimDescriptionId);PerkTrack track=definition.Track;
    if(!PerkStudyRules.CanLearn(teacher,learner,track))return false;int generation=Bootstrap.Generation,level=learner.Perks[(int)track];bool accepted=Accepts(Actor,Target);
    if(!OriginalScene(accepted?"Knowledge":"OrderReject")||!Bootstrap.Ready||generation!=Bootstrap.Generation||!Eligible(Actor,Target)||!PerkStudyRules.CanLearn(teacher,learner,track)||learner.Perks[(int)track]!=level)return false;
    // TS2 repeats the lesson inside one talk, so the relationship changes once per talk, not per exchange.
    if(!accepted||!mFollowing)EmployeeFeelings.Bond(Actor,Target,OriginalPerkRules.TalkRelationship(false,accepted),OriginalPerkRules.LessonSocial(accepted));
    if(!accepted){Bootstrap.Trace("PERK_LESSON_REJECTED; teacher="+teacher.SimId+"; learner="+learner.SimId);Bootstrap.Notify(Actor,OFBLocalization.Text("{0} ha rechazado la sugerencia.",Target.FullName),false);return false;}
    if(Actor.HasExitReason(ExitReason.Canceled|ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.InterruptionRequested)||Target.HasExitReason(ExitReason.Canceled|ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.InterruptionRequested))return false;
    bool gained=PerkStudyRules.Complete(teacher,learner,track,level);PerkStudyData progress=PerkStudyRules.Find(learner,teacher.SimId,track,false);
    Bootstrap.Trace("PERK_LESSON; teacher="+teacher.SimId+"; learner="+learner.SimId+"; track="+track+"; level="+learner.Perks[(int)track]+"; exchanges="+(progress==null?0:progress.CompletedExchanges)+"; gained="+gained);
    if(gained){BusinessPerkRuntime.Acquired(Target.SimDescription);return true;}
    InteractionInstance next=new Definition(track).CreateInstance(Target,Actor,GetPriority(),false,true);BusinessPerkLesson following=next as BusinessPerkLesson;if(following!=null)following.mFollowing=true;
    return Actor.InteractionQueue.PushAsContinuation(next,true);
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("BusinessPerkLesson",ex);return false;}
   finally{if(mEnd!=AlarmHandle.kInvalidHandle){AlarmManager.Global.RemoveAlarm(mEnd);mEnd=AlarmHandle.kInvalidHandle;}Hide(Actor);Hide(Target);}
  }
 }
}
namespace Sims3.Gameplay.Core
{
 public sealed class ElanvrBusinessLessonMeter:ProgressMeter
 { [Persistable(false)]public Elanvr.OpenForBusiness.BusinessPerkLesson Owner; }
}
