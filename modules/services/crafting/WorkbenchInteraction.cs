using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public sealed class WorkbenchInteraction:Interaction<Sim,OFBWorkbench>
 {
  public enum Command{One,Many,Resume,Scrap,Store,Sell,Assign}
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,OFBWorkbench,WorkbenchInteraction>
  {
   public WorkbenchArtifact ExpectedOutput;public bool Bound;public Command Action;public int RecipeId;public ulong EmployeeId;public string EmployeeName;
   public Definition(){}public Definition(Command action,int recipe){Action=action;RecipeId=recipe;Bound=true;}
   public override string[] GetPath(bool female){WorkbenchRecipeData r=WorkbenchCatalog.Find(RecipeId);if(r==null)return new string[0];if(Action==Command.Assign)return new[]{WorkbenchCatalog.Text(WorkbenchCatalog.AssignPath),EmployeeName??string.Empty};return Action==Command.One?new[]{WorkbenchCatalog.Text(r.OnePath)}:Action==Command.Many?new[]{WorkbenchCatalog.Text(r.ManyPath)}:new string[0];}
   protected override string GetInteractionName(Sim a,OFBWorkbench t,InteractionObjectPair pair)
   {
    if(Bound&&Action==Command.Assign)return BusinessUI.WorkbenchAssign(t.Kind);
    WorkbenchRecipeData r=WorkbenchCatalog.Find(RecipeId);if(!Bound||r==null)return OFBLocalization.Text("Fabricar para el negocio");
    if(Action==Command.Store)return WorkbenchCatalog.Text(WorkbenchCatalog.StoreLabel);if(Action==Command.Scrap)return WorkbenchCatalog.Text(r.Scrap);if(Action==Command.Resume)return WorkbenchCatalog.Text(r.Resume);if(Action==Command.Sell)return WorkbenchCatalog.Text(WorkbenchCatalog.SellLabel,t.Output==null?r.Value:WorkbenchCatalog.SaleValue(t.Output.Value,t.Output.Defective));return WorkbenchCatalog.Text(Action==Command.Assign?r.Assign:Action==Command.Many?r.Many:r.One,r.Cost);
   }
   protected override void AddInteractions(InteractionObjectPair pair,Sim actor,OFBWorkbench station,List<InteractionObjectPair> results)
   {
    if(Bound){results.Add(pair);return;}if(!WorkbenchService.Eligible(actor,station))return;
    WorkbenchOrder order=station.Order;bool occupied=WorkbenchService.OutputPresent(station);int badge=WorkbenchService.Badge(actor,station);
    if(order!=null&&occupied){if(!order.Finished){results.Add(new InteractionObjectPair(new Definition(Command.Resume,order.RecipeId),station));results.Add(new InteractionObjectPair(new Definition(Command.Scrap,order.RecipeId),station));}else{results.Add(new InteractionObjectPair(new Definition(Command.Store,order.RecipeId),station));results.Add(new InteractionObjectPair(new Definition(Command.Sell,order.RecipeId),station));}}
    if(order==null&&!occupied)foreach(WorkbenchRecipeData recipe in WorkbenchCatalog.Recipes)if(recipe.Kind==station.Kind&&WorkbenchCatalog.Available(recipe)&&recipe.CanMake(badge)){results.Add(new InteractionObjectPair(new Definition(Command.One,recipe.Id),station));results.Add(new InteractionObjectPair(new Definition(Command.Many,recipe.Id),station));}
    // 0.38.29: the 'Assign <post>' entry is the immediate WorkbenchAssign interaction (Bind).
   }
   public bool Available(Sim actor,OFBWorkbench target){GreyedOutTooltipCallback tooltip=null;return Test(actor,target,false,ref tooltip);}
   protected override bool Test(Sim a,OFBWorkbench t,bool auto,ref GreyedOutTooltipCallback tooltip)
   {
    if(Bound&&Action==Command.Assign){BusinessData owned=Registry.At(t.LotCurrent);return !auto&&ExpectedOutput==null&&WorkbenchService.Eligible(a,t)&&owned!=null&&Registry.Owns(a,owned);}
    if(auto||!WorkbenchService.Eligible(a,t)||t.Worker!=null&&t.Worker!=a)return false;
    if(ExpectedOutput!=null&&(ExpectedOutput.HasBeenDestroyed||ExpectedOutput.InProgress||t.Output!=ExpectedOutput||ExpectedOutput.Parent!=t))return false;
    if(!Bound)return true;
    WorkbenchRecipeData r=WorkbenchCatalog.Find(RecipeId);if(r==null||r.Kind!=t.Kind||!WorkbenchCatalog.Available(r))return false;CraftServo used=t.Output as CraftServo;if(used!=null&&used.ServoCreatedId!=0)return false;bool present=WorkbenchService.OutputPresent(t);WorkbenchOrder order=t.Order;
    if(Action==Command.Store||Action==Command.Sell)return order!=null&&order.Finished&&present&&Household.Find(order.PayerHouseholdId)==WorkbenchService.Payer(a,t);
    if(Action==Command.Scrap)return order!=null&&!order.Finished&&present&&Household.Find(order.PayerHouseholdId)==WorkbenchService.Payer(a,t);
    if(!r.CanMake(WorkbenchService.Badge(a,t)))return false;
    if(order!=null)return order.RecipeId==RecipeId&&order.Paid&&present&&(Action==Command.Resume||Action==Command.Many);
    Household payer=WorkbenchService.Payer(a,t);return !present&&Action!=Command.Resume&&payer!=null&&payer.FamilyFunds>=r.Cost;
   }
  }
  public static void Bind(OFBWorkbench target)
  {if(target.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions))if(pair!=null&&pair.InteractionDefinition is Definition)target.RemoveInteractionByType(new Definition());target.AddInteraction(new Definition());target.RemoveInteractionByType(WorkbenchAssign.Singleton);target.AddInteraction(WorkbenchAssign.Singleton);}
  protected override bool Run()
  {
   Definition d=InteractionDefinition as Definition;if(d==null||!d.Available(Actor,Target))return false;
   if(d.Action==Command.Assign)return Assign(Actor,Target);
   WorkbenchRecipeData recipe=WorkbenchCatalog.Find(d.RecipeId);if(recipe==null)return false;
   bool entered=false,completed=false;int generation=Bootstrap.Generation;WorkbenchAnimation animation=null;WorkbenchPractice practice=null;
   try{
    bool result=RunWork(d,recipe,generation,ref entered,ref completed,ref animation,ref practice);
    // SACS requests yield. Finish scenes in the interaction body, never in
    // finally, which runs in a non-yielding simulator context.
    if(animation!=null)animation.Stop();
    return result;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Workbench.Interaction",ex);return false;}
   finally{
    if(practice!=null)practice.Dispose();if(animation!=null)animation.Dispose();
    if(Target!=null&&!Target.HasBeenDestroyed&&Target.Worker==Actor){Target.Worker=null;WorkbenchService.Bind(Target);}if(entered){StandardExit();}
   }
  }
  private bool RunWork(Definition d,WorkbenchRecipeData recipe,int generation,ref bool entered,ref bool completed,ref WorkbenchAnimation animation,ref WorkbenchPractice practice)
  {
    bool collecting=d.Action==Command.Store||d.Action==Command.Sell;
    Bootstrap.Trace("CRAFT_ACCESS_BEGIN; station="+Target.ObjectId+"; sim="+Actor.SimDescription.SimDescriptionId+"; command="+d.Action+"; collecting="+collecting);
    bool reached=WorkbenchAccess.Route(Actor,Target,collecting);
    Bootstrap.Trace("CRAFT_ACCESS_END; station="+Target.ObjectId+"; command="+d.Action+"; reached="+reached+"; exit="+Actor.ExitReason);
    if(!reached||!WorkbenchService.Eligible(Actor,Target)||generation!=Bootstrap.Generation||Target.Worker!=null||!d.Available(Actor,Target))return false;
    Target.Worker=Actor;StandardEntry();entered=true;
    if(d.Action==Command.Scrap){WorkbenchArtifact obsolete=Target.Output;Target.Order=null;Target.Output=null;if(obsolete!=null&&!obsolete.HasBeenDestroyed)obsolete.Destroy();completed=true;return true;}
    if(d.Action==Command.Store)return completed=WorkbenchService.StoreOutput(Actor,Target);
    if(d.Action==Command.Sell){WorkbenchOrder order=Target.Order;Household payer=order==null?null:Household.Find(order.PayerHouseholdId);if(payer==null||!order.Finished||!WorkbenchService.OutputPresent(Target))return false;WorkbenchArtifact product=Target.Output;int value=WorkbenchCatalog.SaleValue(product.Value,product.Defective);product.Destroy();payer.ModifyFamilyFunds(value);Target.Output=null;Target.Order=null;completed=true;return true;}
    bool many=d.Action==Command.Many;WorkbenchOrder choice;
    if(Target.Order!=null)choice=Copy(Target.Order);
    else if(Target.AssignedEmployeeId==Actor.SimDescription.SimDescriptionId&&many)choice=new WorkbenchOrder{RecipeId=recipe.Id,Preset=Target.AssignedPreset,Name=Target.AssignedName,Description=Target.AssignedDescription};
    else{choice=WorkbenchCustomizeDialog.Choose(Actor,Target,recipe);if(choice==null)return false;}
    if(!Live(generation))return false;
    while(Live(generation)){
     if(Target.Order!=null&&Target.Order.Finished){if(!many)return true;if(!WorkbenchService.StoreOutput(Actor,Target))return false;}
     bool resume=Target.Order!=null;if(!resume&&!WorkbenchService.Begin(Actor,Target,recipe,Copy(choice)))return false;if(!Live(generation)||!WorkbenchProducts.BenchPose(Target.Output))return false;
     practice=new WorkbenchPractice(Actor,Target,this,recipe);
     if(animation==null){animation=new WorkbenchAnimation(this,Actor,Target);animation.Start(resume);if(!animation.Phase(resume?"Resume":"Start"))return false;}
     if(!resume&&!animation.Phase("Supply")||!Live(generation))return false;practice.BeginWork();
     bool alternating=false;
     while(Live(generation)&&Target.Order.Progress<100){int quality=WorkbenchRules.Quality(WorkbenchService.Badge(Actor,Target),RandomUtil.GetInt(0,99));string phase=new[]{"Low","Medium","High"}[quality];if(alternating)phase+="2";alternating=!alternating;
      if(!animation.Phase(phase))return false;practice.Poll();if(!Live(generation))return false;WorkbenchProducts.ShowConstruction(Target,recipe);
     }
     practice.EndWork();if(!Live(generation)||!animation.Phase("LoopStop")||!WorkbenchService.Complete(Actor,Target,recipe))return false;
     animation.CompleteProduct();if(!animation.Phase(Target.Order.Defective?"Failure":"Success"))return false;
     completed=true;if(!many){if(!animation.Phase("ReadyStop")||!animation.Phase("Leave"))return false;animation.Stop();animation.Dispose();animation=null;return true;}
     practice.Dispose();practice=null;if(!WorkbenchService.StoreOutput(Actor,Target)||!Live(generation))return false;
     if(Reassigned()){Bootstrap.Trace("CRAFT_HANDOFF; station="+Target.ObjectId+"; sim="+Actor.SimDescription.SimDescriptionId);return completed;}
    }return completed;
  }
  // A new duty given to an employee takes effect between pieces: the piece in hand is
  // finished and stored, then the bench loop ends instead of starting another one.
  private bool Reassigned(){BusinessData b=Registry.At(Target.LotCurrent);StaffData e=b==null?null:b.Employee(Actor.SimDescription.SimDescriptionId);return e!=null&&(e.Unassigned||e.Job!=StaffJob.Craft);}
  private bool Live(int generation){return generation==Bootstrap.Generation&&WorkbenchService.Eligible(Actor,Target)&&Target.Worker==Actor&&!Actor.HasExitReason(ExitReason.Default);}
  private static WorkbenchOrder Copy(WorkbenchOrder order){return new WorkbenchOrder{RecipeId=order.RecipeId,Preset=order.Preset,Name=order.Name,Description=order.Description};}
  // Shared staff picker (0.38.27) -> product -> design. The choice is the bench's fixed post (user, 10/12/2026:
  // «Puesto fijo como en la caja»): Crafting.RequestCraft sends that employee here on every shift. An employee
  // on the lot with the bench free still gets the original order social (WorkbenchAssignOrder); otherwise the
  // post is written directly, as the register does.
  internal static bool Assign(Sim actor,OFBWorkbench station)
  {
   BusinessData b=Registry.At(station.LotCurrent);if(b==null||!Registry.Owns(actor,b))return false;
   object picked=BusinessUI.AssignStaff(actor,BusinessUI.WorkbenchAssign(station.Kind),b,delegate(SimDescription s){return s.IsHuman&&s.TeenOrAbove;},delegate(ulong sim){return sim==station.AssignedEmployeeId;},OFBLocalization.Text("Quitar asignación"),null,false);
   if(picked==null||station.HasBeenDestroyed||!station.InWorld||Registry.At(station.LotCurrent)!=b||!Registry.Owns(actor,b))return false;
   if(picked==BusinessUI.ClearAssignment){Bootstrap.Trace("CRAFT_UNASSIGN; station="+station.ObjectId+"; was="+station.AssignedEmployeeId);station.AssignedEmployeeId=0;station.AssignedRecipeId=0;station.AssignedPreset=0;station.AssignedName=station.AssignedDescription=null;return true;}
   ulong id=(ulong)picked;StaffData staff=b.Employee(id);SimDescription who=SimDescription.Find(id);if(staff==null||staff.Quit||who==null)return false;
   int level=Registry.Talents(id).Badge(WorkbenchCatalog.Badge(station.Kind));WorkbenchOrder order=station.Order;List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();WorkbenchRecipeData only=null;
   foreach(WorkbenchRecipeData r in WorkbenchCatalog.Recipes)if(r.Kind==station.Kind&&WorkbenchCatalog.Available(r)&&r.CanMake(level)&&(order==null||order.RecipeId==r.Id)){only=r;rows.Add(BusinessUI.Row(r.Id,WorkbenchCatalog.Text(r.TitleKey),WorkbenchCatalog.Text(r.Assign,r.Cost)));}
   if(rows.Count==0){Bootstrap.Notify(actor,WorkbenchCatalog.Text(WorkbenchCatalog.NoChoices),true);return false;}
   // 0.38.30 (user: the toy and flower benches must show the product menu too): the menu opens even with one product.
   WorkbenchRecipeData recipe=null;{object r=BusinessUI.Pick(who.FullName,rows);if(!(r is int))return false;recipe=WorkbenchCatalog.Find((int)r);}
   if(recipe==null||station.HasBeenDestroyed)return false;
   WorkbenchOrder choice=WorkbenchCustomizeDialog.Choose(actor,station,recipe);if(choice==null||station.HasBeenDestroyed||!Registry.Owns(actor,b)||staff.Quit)return false;
   Sim employee=WorkbenchService.Sim(id);
   if(staff.Unassigned||staff.Job!=StaffJob.Craft){staff.Job=StaffJob.Craft;staff.Unassigned=false;}
   BusinessUI.ReleasePosts(b,id,station);
   station.AssignedEmployeeId=id;station.AssignedRecipeId=choice.RecipeId;station.AssignedPreset=choice.Preset;station.AssignedName=choice.Name;station.AssignedDescription=choice.Description;
   // 0.38.29 (user, 10/12/2026: immediate like the salon chair and the host podium): no order social; an
   // employee on duty on the lot leaves what he was doing and goes to the bench now, as the massage table does.
   bool present=employee!=null&&employee.LotCurrent==station.LotCurrent,sent=false;
   if(present&&station.Worker==null&&(b.Open||b.StaffOnDuty)&&!staff.SentHome&&!staff.OnBreak&&!EmployeeManagement.Busy(b,staff)&&!(employee.CurrentInteraction is WorkbenchInteraction)){
    if(employee!=actor&&!employee.IsSelectable&&employee.InteractionQueue!=null)employee.InteractionQueue.CancelAllInteractions();sent=WorkbenchService.Request(employee,b);}
   Bootstrap.Trace("CRAFT_ASSIGN_POST; station="+station.ObjectId+"; employee="+id+"; recipe="+choice.RecipeId+"; present="+present+"; sent="+sent);return true;
  }

 // 0.38.29: 'Assign <post>' is an immediate interaction (no route to the bench first), like AssignRegister.
 public sealed class WorkbenchAssign:ImmediateInteraction<Sim,OFBWorkbench>
 {
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,OFBWorkbench,WorkbenchAssign>
  {
   public override string[] GetPath(bool female){return new string[0];}
   protected override string GetInteractionName(Sim a,OFBWorkbench t,InteractionObjectPair pair){return BusinessUI.WorkbenchAssign(t.Kind);}
   protected override bool Test(Sim a,OFBWorkbench t,bool auto,ref GreyedOutTooltipCallback tooltip){BusinessData owned=t==null?null:Registry.At(t.LotCurrent);return !auto&&WorkbenchService.Eligible(a,t)&&owned!=null&&Registry.Owns(a,owned);}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run()
  {try{return WorkbenchInteraction.Assign(Actor,Target);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("WorkbenchAssign",ex);return false;}}
 }
 }
}
