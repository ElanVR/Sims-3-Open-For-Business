using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.Metadata;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
namespace Elanvr.OpenForBusiness
{
 public static class WorkbenchService
 {
  public static Sim Sim(ulong id){SimDescription description=SimDescription.Find(id);return description==null?null:description.CreatedSim;}
  public static bool Eligible(Sim actor,OFBWorkbench station)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&actor!=null&&!actor.HasBeenDestroyed&&actor.SimDescription!=null&&actor.SimDescription.IsHuman&&actor.SimDescription.TeenOrAbove&&station!=null&&!station.HasBeenDestroyed&&station.InWorld&&!station.IsOnHandTool&&actor.LotCurrent==station.LotCurrent;}
  public static int Badge(Sim sim,OFBWorkbench station){return Registry.Talents(sim.SimDescription.SimDescriptionId).Badge(WorkbenchCatalog.Badge(station.Kind));}
  public static bool OutputPresent(OFBWorkbench station)
  {
   if(station.Output==null)return false;if(station.Output.HasBeenDestroyed||station.Output.Parent!=station){station.Output=null;if(station.Order!=null&&station.Order.Finished)station.Order=null;return false;}return true;
  }
  public static void Bind(OFBWorkbench station)
  {
   if(station==null||station.HasBeenDestroyed)return;OutputPresent(station);
   if(station.Order!=null&&station.Order.Receipt!=null&&station.Order.Receipt.Completed)station.Order.Paid=true;
   WorkbenchInteraction.Bind(station);
   if(Bootstrap.Ready&&station.AssignedEmployeeId!=0){BusinessData business=Registry.At(station.LotCurrent);StaffData employee=business==null?null:business.Employee(station.AssignedEmployeeId);if(employee==null||employee.Quit){station.AssignedEmployeeId=0;station.AssignedRecipeId=0;station.AssignedPreset=0;station.AssignedName=station.AssignedDescription=null;}}
  }
  public static void Release(OFBWorkbench station)
  {
   if(station==null)return;Sim actor=station.Worker;station.Worker=null;
   if(actor!=null&&!actor.HasBeenDestroyed&&actor.CurrentInteraction is WorkbenchInteraction)actor.AddExitReason(ExitReason.ObjectStateChanged);
  }
  internal static Household Payer(Sim actor,OFBWorkbench station)
  {
   BusinessData b=Registry.At(station.LotCurrent);StaffData e=b==null?null:b.Employee(actor.SimDescription.SimDescriptionId);
   return b!=null&&(Registry.Owns(actor,b)||e!=null)?Registry.Household(b):actor.Household;
  }
  public static bool Request(Sim actor,BusinessData business)
  {
   if(actor==null||business==null||actor.LotCurrent!=Registry.Lot(business))return false;
   foreach(OFBWorkbench station in actor.LotCurrent.GetObjects<OFBWorkbench>()){
    if(station.AssignedEmployeeId!=actor.SimDescription.SimDescriptionId||station.Worker!=null||station.InUse)continue;WorkbenchRecipeData data=WorkbenchCatalog.Find(station.AssignedRecipeId);
    if(data==null||data.Kind!=station.Kind||!data.CanMake(Badge(actor,station)))continue;
    WorkbenchInteraction.Definition definition=new WorkbenchInteraction.Definition(WorkbenchInteraction.Command.Many,data.Id);if(!definition.Available(actor,station))continue;
    return actor.InteractionQueue.Add(definition.CreateInstance(station,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));
   }return false;
  }
  public static bool HasAssignment(Sim actor,BusinessData business)
  {
   if(actor==null||business==null||actor.LotCurrent!=Registry.Lot(business))return false;
   foreach(OFBWorkbench station in actor.LotCurrent.GetObjects<OFBWorkbench>())if(!station.HasBeenDestroyed&&station.InWorld&&station.AssignedEmployeeId==actor.SimDescription.SimDescriptionId&&(station.Worker==null||station.Worker==actor)){
    WorkbenchRecipeData recipe=WorkbenchCatalog.Find(station.AssignedRecipeId);if(recipe!=null&&recipe.Kind==station.Kind&&recipe.CanMake(Badge(actor,station)))return true;
   }return false;
  }
  public static bool ApplyPreset(GameObject obj,int index)
  {
   if(obj==null||obj.HasBeenDestroyed||index<0)return false;BuildBuyProduct product=obj.Product;if(product==null||(uint)index>=product.NumPresets)return false;
   BuildBuyPreset selected=product.PresetAtIndex((uint)index);if(selected==null)return false;string xml=UserToolUtils.GetPresetString(selected.KeyForThumbnail);if(string.IsNullOrEmpty(xml))return false;
   Dictionary<string,Complate> parsed=new Dictionary<string,Complate>();string root=Complate.ProcessPreset(xml,parsed);if(string.IsNullOrEmpty(root)||!parsed.ContainsKey(root))return false;SortedList<string,Complate> patterns=new SortedList<string,Complate>();foreach(KeyValuePair<string,Complate> pair in parsed)if(pair.Key!=root)patterns.Add(pair.Key,pair.Value);
   using(DesignModeSwap swap=new DesignModeSwap()){if(!swap.SetSourceObject(obj.ObjectId)||!Complate.SetupDesignSwap(swap,patterns,xml,false,null))return false;swap.ApplyToObject();}
   return true;
  }
  internal static bool Begin(Sim actor,OFBWorkbench station,WorkbenchRecipeData recipe,WorkbenchOrder choice)
  {
   int generation=Bootstrap.Generation;
   if(!Eligible(actor,station)||station.Order!=null||OutputPresent(station)||recipe==null||choice==null||choice.RecipeId!=recipe.Id||recipe.Kind!=station.Kind||!WorkbenchCatalog.Available(recipe)||!recipe.CanMake(Badge(actor,station)))return false;
   Household payer=Payer(actor,station);if(payer==null||payer.FamilyFunds<recipe.Cost)return false;
   WorkbenchArtifact product=GlobalFunctions.CreateObjectOutOfWorld("OFB_"+recipe.Product,ProductVersion.BaseGame)as WorkbenchArtifact;
   if(product==null)return false;bool committed=false;
   try{
    if(!Eligible(actor,station)||station.Order!=null||OutputPresent(station))return false;
    product.InProgress=true;product.CraftedBy=actor.SimDescription.SimDescriptionId;product.CraftedName=choice.Name;product.CraftedDescription=choice.Description;product.ColorPreset=choice.Preset;
    if(!ApplyPreset(product,choice.Preset))return false;
    choice.PayerHouseholdId=payer.HouseholdId;choice.CrafterId=actor.SimDescription.SimDescriptionId;BusinessData business=Registry.At(station.LotCurrent);choice.OutputOwnerId=business!=null&&Registry.Household(business)==payer?business.OwnerSimId:choice.CrafterId;choice.Receipt=new Receipt();
    if(!Transaction.Execute(choice.Receipt,new Materials(actor,station,recipe,choice,product,payer,generation)))return false;
    choice.Paid=true;station.Order=choice;station.Output=product;committed=true;
    BusinessData b=Registry.At(station.LotCurrent);if(b!=null&&Registry.Household(b)==payer){b.StockExpenses+=recipe.Cost;b.Record(Bootstrap.Now,new LedgerText("Fabricación"),-recipe.Cost);}
    Bootstrap.Trace("CRAFT_START; station="+station.ObjectId+"; sim="+actor.SimDescription.SimDescriptionId+"; recipe="+recipe.Id+"; cost="+recipe.Cost+"; payer="+payer.HouseholdId+"; preset="+choice.Preset);return true;
   }finally{if(!committed&&!product.HasBeenDestroyed)product.Destroy();}
  }
  private sealed class Materials:ITrade
  {
   private readonly Sim Actor;private readonly OFBWorkbench Station;private readonly WorkbenchRecipeData Recipe;private readonly WorkbenchOrder Order;private readonly WorkbenchArtifact Product;private readonly Household Household;private readonly int Generation;
   public Materials(Sim actor,OFBWorkbench station,WorkbenchRecipeData recipe,WorkbenchOrder order,WorkbenchArtifact product,Household household,int generation){Actor=actor;Station=station;Recipe=recipe;Order=order;Product=product;Household=household;Generation=generation;}
   public int Price{get{return Recipe.Cost;}}
   public bool Validate(){return Generation==Bootstrap.Generation&&Eligible(Actor,Station)&&Station.Worker==Actor&&Station.Order==null&&!OutputPresent(Station)&&Payer(Actor,Station)==Household&&Household.FamilyFunds>=Price&&Recipe.CanMake(Badge(Actor,Station));}
   public bool MoveItem(){if(!Product.ParentToSlot(Station,Slot.ContainmentSlot_0))return false;Product.AddToWorld();Product.SetHiddenFlags(HiddenFlags.Model);return true;}
   public void UndoItemMove(){if(Product.Parent!=null)Product.UnParent();Product.RemoveFromWorld();}
   public void ChangeBuyerFunds(int amount){Household.ModifyFamilyFunds(amount);}
   public void ChangeSellerFunds(int amount){} // Materials are a sink, never a second household sale.
  }
  internal static bool Complete(Sim actor,OFBWorkbench station,WorkbenchRecipeData recipe)
  {
   if(station==null)return false;int generation=Bootstrap.Generation;WorkbenchOrder order=station.Order;if(!Eligible(actor,station)||station.Worker!=actor||order==null||recipe==null||order.RecipeId!=recipe.Id||recipe.Kind!=station.Kind||!order.Paid||order.Progress<100||order.Finished||!OutputPresent(station))return false;
   int mood=actor.MoodManager==null?0:actor.MoodManager.MoodValue;if(!order.OutcomeRolled){order.Defective=RandomUtil.GetInt(0,99)<recipe.FailureChance(Badge(actor,station),mood);order.OutcomeRolled=true;}
   WorkbenchArtifact original=station.Output;
   WorkbenchArtifact product=order.Defective?WorkbenchProducts.DefectiveResult(original,station,order,generation):original;
   if(product==null||generation!=Bootstrap.Generation||!Eligible(actor,station)||station.Worker!=actor
      ||station.Order!=order||station.Output!=original||product.HasBeenDestroyed||product.Parent!=station)return false;

   station.Output=product;bool finalized=false;
   try{
    if(!WorkbenchProducts.BenchPose(product)||generation!=Bootstrap.Generation||!Eligible(actor,station)
      ||station.Worker!=actor||station.Order!=order||station.Output!=product||product.HasBeenDestroyed||product.Parent!=station)return false;
    product.Defective=order.Defective;product.InProgress=false;order.Finished=true;product.SetHiddenFlags(HiddenFlags.Nothing);
    finalized=true;
   }finally{
    if(!finalized&&product!=original){
     bool restore=generation==Bootstrap.Generation&&!station.HasBeenDestroyed&&station.Order==order&&station.Output==product;
     if(restore)station.Output=original;
     if(restore||station.Output!=product){
      WorkbenchProducts.ReleasePose(product);if(!product.HasBeenDestroyed)product.Destroy();
      if(restore&&!original.HasBeenDestroyed&&original.Parent==null)original.ParentToSlot(station,Slot.ContainmentSlot_0);
     }
    }
   }
   if(product!=original&&!original.HasBeenDestroyed)original.Destroy();
   WorkbenchProducts.Bind(product);
   Bootstrap.Trace("CRAFT_COMPLETE; station="+station.ObjectId+"; recipe="+recipe.Id+"; product="+product.ObjectId+"; defective="+order.Defective+"; mood="+mood);return true;
  }
  internal static bool StoreOutput(Sim actor,OFBWorkbench station)
  {
   WorkbenchOrder order=station.Order;if(order==null||!order.Finished||!OutputPresent(station))return false;
   Household destination=Household.Find(order.PayerHouseholdId);if(destination==null)return false;Sim owner=Sim(order.OutputOwnerId==0?order.CrafterId:order.OutputOwnerId);Inventory inventory=owner!=null&&owner.Household==destination?owner.Inventory:null;
   // Approved open-world adaptation: family inventory is a fallback only
   // when the owner's personal inventory is not loaded/available. Failure
   // to insert into an available personal inventory never redirects output.
   if(inventory==null&&destination.SharedFamilyInventory!=null)inventory=destination.SharedFamilyInventory.Inventory;if(inventory==null)return false;WorkbenchArtifact product=station.Output;WorkbenchProducts.ReleasePose(product);WorkbenchRobots.Suspend(product);product.UnParent();
   // Original Make Many uses the maker's inventory. Employee output belongs
   // to the registered owner, not to the unrelated employee household.
   bool stored=inventory.TryToMove(product);
   if(!stored){product.ParentToSlot(station,Slot.ContainmentSlot_0);product.AddToWorld();WorkbenchProducts.Bind(product);return false;}
   station.Output=null;station.Order=null;Bootstrap.Trace("CRAFT_STORED; product="+product.ObjectId+"; household="+destination.HouseholdId+"; personal="+(owner!=null&&inventory==owner.Inventory));return true;
  }
 }
}
