using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Socializing;
namespace Elanvr.OpenForBusiness
{
 // A station assignment is committed only after the employee accepts the
 // original management social. Queueing a conversation is not acceptance.
 public sealed class WorkbenchAssignOrder:OriginalBusinessSocial
 {
  private OFBWorkbench Station;private WorkbenchOrder Choice,ExpectedOrder;private BusinessData Business;private StaffData Staff;
  [DoesntRequireTuning]public new sealed class Definition:SocialInteractionA.Definition
  {
   public string Name;public Definition():base("Chat",new string[0],null,false){}
   protected override string GetInteractionName(Sim actor,Sim target,InteractionObjectPair pair){return Name??OFBLocalization.Text("Asignar");}
   protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){WorkbenchAssignOrder order=new WorkbenchAssignOrder();order.Init(ref p);return order;}
  }
  public static bool Queue(Sim owner,Sim employee,OFBWorkbench station,WorkbenchOrder choice)
  {
   BusinessData business;StaffData staff;WorkbenchRecipeData recipe=choice==null?null:WorkbenchCatalog.Find(choice.RecipeId);
   if(recipe==null||owner==null||owner.InteractionQueue==null||!EmployeeManagement.Context(owner,employee,out business,out staff)||EmployeeManagement.Busy(business,staff)||!WorkbenchService.Eligible(owner,station)||station.Worker!=null||recipe.Kind!=station.Kind||!recipe.CanMake(WorkbenchService.Badge(employee,station)))return false;
   WorkbenchAssignOrder action=new Definition{Name=WorkbenchCatalog.Text(recipe.Assign,recipe.Cost)}.CreateInstance(employee,owner,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true)as WorkbenchAssignOrder;
   if(action==null)return false;action.Station=station;action.Choice=choice;action.ExpectedOrder=station.Order;action.Business=business;action.Staff=staff;return owner.InteractionQueue.Add(action);
  }
  private bool Valid()
  {
   BusinessData business;StaffData staff;WorkbenchRecipeData recipe=Choice==null?null:WorkbenchCatalog.Find(Choice.RecipeId);
   return recipe!=null&&EmployeeManagement.Context(Actor,Target,out business,out staff)&&business==Business&&staff==Staff&&!EmployeeManagement.Busy(business,staff)&&WorkbenchService.Eligible(Actor,Station)&&Station.Worker==null&&Station.Order==ExpectedOrder&&(ExpectedOrder==null||ExpectedOrder.RecipeId==recipe.Id)&&recipe.CanMake(WorkbenchService.Badge(Target,Station));
  }
  protected override bool Run()
  {
   if(!Valid())return false;int generation=Bootstrap.Generation;
   if(!OriginalScene(delegate{return Valid()?"OrderAccept":null;},null)||generation!=Bootstrap.Generation||!Valid())return false;
   if(Staff.Unassigned||Staff.Job!=StaffJob.Craft){var job=new EmployeeManagement.Definition(EmployeeManagement.Command.Assign,StaffJob.Craft);if(!EmployeeManagement.Apply(Actor,Target,job,null))return false;}
   // No yield between the accepted job and the recipe assignment. Keep an
   // interrupted item's saved progress and charge; it resumes on this bench.
   ulong id=Target.SimDescription.SimDescriptionId;BusinessUI.ReleasePosts(Business,id,Station);
   Station.AssignedEmployeeId=id;Station.AssignedRecipeId=Choice.RecipeId;Station.AssignedPreset=Choice.Preset;Station.AssignedName=Choice.Name;Station.AssignedDescription=Choice.Description;
   Bootstrap.Trace("CRAFT_ASSIGN; station="+Station.ObjectId+"; employee="+id+"; recipe="+Choice.RecipeId);return true;
  }
 }
}
