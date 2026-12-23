using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public sealed class WorkbenchServoInitialize:Interaction<Sim,CraftServo>
 {
  public override void Init(ref InteractionInstanceParameters parameters){base.Init(ref parameters);PosturePreconditions=WorkbenchServoCommand.Standing();}
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,CraftServo,WorkbenchServoInitialize>
  {
   public bool Female;public Definition(){}public Definition(bool female){Female=female;}
   public override string[] GetPath(bool female){return new[]{WorkbenchUseCatalog.Text(WorkbenchUseCatalog.InitializePath)};}
   protected override string GetInteractionName(Sim actor,CraftServo target,InteractionObjectPair pair){return WorkbenchUseCatalog.Text(Female?WorkbenchUseCatalog.Female:WorkbenchUseCatalog.Male);}
   protected override bool Test(Sim actor,CraftServo target,bool auto,ref GreyedOutTooltipCallback tip){if(auto||!WorkbenchServoCreation.Available(actor,target))return false;if(GameUtils.IsUniversityWorld()){tip=delegate{return WorkbenchUseCatalog.Text(WorkbenchUseCatalog.UniversityHousing);};return false;}if(!actor.Household.CanAddSpeciesToHousehold(Sims3.SimIFace.CAS.CASAgeGenderFlags.Human)){tip=delegate{return WorkbenchUseCatalog.Text(WorkbenchUseCatalog.FullHousehold);};return false;}return true;}
  }
  public static void Bind(CraftServo target)
  {if(target.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions))if(pair.InteractionDefinition is Definition)target.RemoveInteractionByType(new Definition());if(target.ServoCreatedId==0){target.AddInteraction(new Definition(false));target.AddInteraction(new Definition(true));}}
  protected override bool Run()
  {
   if(!WorkbenchServoCreation.Available(Actor,Target)||GameUtils.IsUniversityWorld()||Target.Activator!=null)return false;bool entered=false;int generation=Bootstrap.Generation;Target.Activator=Actor;
   try{
    if(!Actor.RouteToObjectRadialRange(Target,1,1.8f)||generation!=Bootstrap.Generation||!WorkbenchServoCreation.Available(Actor,Target))return false;StandardEntry();entered=true;Actor.RouteTurnToFace(Target.Position);
    string initial=WorkbenchCatalog.Text(WorkbenchCatalog.Find(18).TitleKey);string name=StringInputDialog.Show(initial,WorkbenchUseCatalog.Text(WorkbenchUseCatalog.NamePrompt),initial,64,StringInputDialog.Validation.None);
    if(name==null||generation!=Bootstrap.Generation||!WorkbenchServoCreation.Available(Actor,Target)||Actor.HasExitReason(ExitReason.Default))return false;name=name.Trim();if(name.Length==0)name=initial;
    Sim servo=WorkbenchServoCreation.Create(Actor,Target,((Definition)InteractionDefinition).Female,name);return servo!=null;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Servo.InitializeInteraction",ex);return false;}
   finally{if(Target!=null&&!Target.HasBeenDestroyed&&Target.Activator==Actor)Target.Activator=null;if(entered)StandardExit();}
  }
 }
}
