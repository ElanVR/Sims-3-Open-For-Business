using System;
using System.Collections;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
namespace Elanvr.OpenForBusiness
{
 public static class WorkbenchServoCreation
 {
  private static readonly OutfitCategories[] Categories={OutfitCategories.Everyday,OutfitCategories.Formalwear,OutfitCategories.Sleepwear,OutfitCategories.Swimwear,OutfitCategories.Athletic,OutfitCategories.Naked,OutfitCategories.Outerwear};
  public static bool Available(Sim actor,CraftServo product)
  {OFBWorkbench station=product==null?null:product.Parent as OFBWorkbench;return Bootstrap.Ready&&!ModRemoval.InProgress&&actor!=null&&!actor.HasBeenDestroyed&&actor.IsSelectable&&actor.SimDescription.TeenOrAbove&&actor.Household!=null&&!actor.Household.IsSpecialHousehold&&product!=null&&!product.HasBeenDestroyed&&!product.InProgress&&product.ServoCreatedId==0&&product.InWorld&&!product.InInventory&&actor.LotCurrent==product.LotCurrent&&product.LotCurrent!=null&&product.LotCurrent.IsResidentialLot&&Registry.StockFor(product)==null&&(station==null||station.Worker==null)&&(product.Activator==null||product.Activator==actor);}
  private static bool Live(Sim actor,CraftServo product,Household household,int generation,int world)
  {return generation==Bootstrap.Generation&&world==(int)GameUtils.GetCurrentWorld()&&Available(actor,product)&&product.Activator==actor&&actor.Household==household&&household.CanAddSpeciesToHousehold(CASAgeGenderFlags.Human)&&!actor.HasExitReason(ExitReason.Default);}
  private static bool Clear(Vector3 point)
  {foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())if(sim!=null&&!sim.HasBeenDestroyed&&sim.InWorld&&Math.Abs(sim.Position.y-point.y)<1.5f&&(sim.Position-point).LengthSqr()<1.21f)return false;return true;}
  private static bool Placement(Sim actor,CraftServo product,out Vector3 result)
  {
   result=product.Position;
   return !product.HasBeenDestroyed&&product.InWorld&&!product.InInventory&&product.Parent==null
    &&LotManager.GetLotAtPoint(result)==actor.LotCurrent;
  }
  public static Sim Create(Sim actor,CraftServo product,bool female,string name)
  {
   if(!Available(actor,product)||product.Activator!=actor)return null;int generation=Bootstrap.Generation,world=(int)GameUtils.GetCurrentWorld();Household household=actor.Household;SimDescription description=null;WorkbenchServoState state=null;SimOutfit unowned=null;bool committed=false,bootQueued=false;
   try{
    if(!Live(actor,product,household,generation,world))return null;Vector3 point;if(!Placement(actor,product,out point))return null;
    // Native human description supplies a package-independent retirement
    // outfit map. It is never instantiated or exposed in that appearance.
    SimUtils.SimCreationSpec spec=new SimUtils.SimCreationSpec();spec.Normalize();spec.Age=CASAgeGenderFlags.Adult;spec.Gender=female?CASAgeGenderFlags.Female:CASAgeGenderFlags.Male;spec.FamilyName=actor.SimDescription.LastName;spec.GivenName=name;
    description=spec.Instantiate(actor.SimDescription.HomeWorld,uint.MaxValue);if(description==null||description.Household!=null||description.CreatedSim!=null||description.GetOutfitCount(OutfitCategories.Special)!=0||!Live(actor,product,household,generation,world))return null;
    state=new WorkbenchServoState{SimId=description.SimDescriptionId,CreatorId=actor.SimDescription.SimDescriptionId,HouseholdId=household.HouseholdId,World=world,OriginalAgingEnabled=description.AgingEnabled,AppearanceRevision=WorkbenchServoAppearance.CurrentRevision,RetirementOutfits=description.Outfits,Source=product};
    description.Outfits=new OutfitCategoryMap();description.ClearSpecialOutfitIndices();foreach(OutfitCategories category in Categories){if(category==OutfitCategories.Outerwear&&!GameUtils.IsInstalled(ProductVersion.EP8))continue;unowned=WorkbenchServoAppearance.Build(female);if(unowned==null||!Live(actor,product,household,generation,world))return null;description.AddOutfit(unowned,category,0);unowned=null;}
    // Register native fallback outfits with the Sim's own exported Special
    // map as well. A reference in our save data alone does not establish that
    // the native CAS resource exporter will retain each cached outfit.
    foreach(OutfitCategories category in state.RetirementOutfits.Keys){ArrayList originals=state.RetirementOutfits[category]as ArrayList;if(originals!=null)for(int n=0;n<originals.Count;n++){SimOutfit original=originals[n]as SimOutfit;if(original!=null&&original.IsValid)description.AddSpecialOutfit(original,"ElanvrOFBServoRetirement_"+description.SimDescriptionId+"_"+category+"_"+n);}}
    description.UpdateFromOutfit(OutfitCategories.Everyday);description.ForceSetBodyShape(0,0,0,0);
    description.AgingEnabled=false;description.HomeWorld=actor.SimDescription.HomeWorld;description.FirstName=name;WorkbenchServoInheritance.Apply(description,actor.SimDescription);
    if(!Live(actor,product,household,generation,world)||!Placement(actor,product,out point))return null;
    WorkbenchServoNeeds.States.Add(state);household.Add(description);
    if(description.Household!=household||generation!=Bootstrap.Generation||!Bootstrap.Ready)return null;
    Vector3 shellForward=product.ForwardVector;uint[] shellFootprints=product.GetFootprintNameHashes();Sim sim;
    foreach(uint footprint in shellFootprints)product.DisableFootprint(footprint);
    try{sim=InstantiateHidden(description,point,shellForward);if(sim!=null&&!sim.HasBeenDestroyed){sim.SetHiddenFlags(HiddenFlags.Model);sim.SetPosition(point);sim.SetForward(shellForward);}}
    finally{if(!product.HasBeenDestroyed)foreach(uint footprint in shellFootprints)product.EnableFootprint(footprint);}if(sim==null||sim.HasBeenDestroyed||description.Household!=household||generation!=Bootstrap.Generation||!Bootstrap.Ready||actor.HasExitReason(ExitReason.Default)||product.HasBeenDestroyed)return null;
    // Identity is persisted before consuming the shell. Startup can finish
    // that consumption if a save/exception interrupts the final handoff.
    state.Committed=true;state.BootPending=true;committed=true;product.ServoCreatedId=description.SimDescriptionId;sim.SetHiddenFlags(HiddenFlags.Model);sim.Motives.SetValue(Sims3.Gameplay.Autonomy.CommodityKind.Fun,100);sim.Motives.SetValue(Sims3.Gameplay.Autonomy.CommodityKind.Social,100);WorkbenchServoNeeds.Bind(sim);WorkbenchServoCommand.Bind(sim);
    bootQueued=WorkbenchServoCommand.Queue(sim,WorkbenchServoCommand.Command.Boot);if(!bootQueued){state.BootPending=false;Consume(state);BusinessAnimationHandoff.Idle(sim,generation);sim.SetHiddenFlags(HiddenFlags.Nothing);}
    sim.OnBecameSelectable();Bootstrap.Trace("SERVO_INITIALIZED; sim="+state.SimId+"; creator="+state.CreatorId+"; household="+state.HouseholdId+"; female="+female);return sim;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Servo.Initialize",ex);return committed&&description!=null?description.CreatedSim:null;}
   finally{
    if(committed&&generation==Bootstrap.Generation&&world==(int)GameUtils.GetCurrentWorld()&&Bootstrap.Ready&&description.CreatedSim!=null&&!description.CreatedSim.HasBeenDestroyed){if(!bootQueued){state.BootPending=false;description.CreatedSim.SetHiddenFlags(HiddenFlags.Nothing);}}
    // AddOutfit may insert its key before a native callback throws. In that
    // case DiscardPending owns the key already; releasing "unowned" as well
    // would uncache it twice. Always finish resident rollback even if the
    // separate, unattached outfit cleanup itself fails.
    try{if(unowned!=null&&!Contains(description==null?null:description.Outfits,unowned.Key))SimDescription.SafeUncacheOutfit(unowned);}
    finally{if(!committed&&description!=null){if((generation==Bootstrap.Generation||description.Household==null&&description.CreatedSim==null)&&(description.Household==null||description.Household==household)){if(description.Household==household)household.RemoveSimKeepHousehold(description);DiscardPending(description,state);if(state!=null)WorkbenchServoNeeds.States.Remove(state);}else Bootstrap.Trace("SERVO_PENDING_RECOVERY; sim="+description.SimDescriptionId+"; world="+world);}}
   }
  }
  // Fresh adult human Servo only. Use the same native GameSim factory and
  // initialization steps as SimDescription.Instantiate, supplying visibility
  // before creation; hiding its return value is too late when creation yields.
  private static Sim InstantiateHidden(SimDescription description,Vector3 point,Vector3 forward)
  {
   SimOutfit outfit=description.GetOutfit(OutfitCategories.Everyday,0);
   if(outfit==null||!outfit.IsValid)return null;
   Hashtable overrides=new Hashtable();
   overrides["simOutfitKey"]=outfit.Key;
   overrides["rigKey"]=CASUtils.GetRigKeyForAgeGenderSpecies(description.Age|description.Gender|description.Species);
   SimInitParameters init=new SimInitParameters(description);init.HiddenFlags=HiddenFlags.Model;init.AddToObjectManager=true;
   Sim sim=GlobalFunctions.CreateObjectWithOverrides("GameSim",ProductVersion.BaseGame,point,0,forward,overrides,init) as Sim;
   if(sim==null)return null;
   sim.SimRoutingComponent.EnableDynamicFootprint();sim.SimRoutingComponent.ForceUpdateDynamicFootprint();
   sim.AddInitialObjects(!sim.IsSelectable);description.PushAgingEnabledToAgingManager();
   description.OccultManager.SetupForInstantiatedSim();
   if(GameUtils.IsFutureWorld())Sims3.Gameplay.TimeTravel.CauseEffectService.ApplyCauseAndEffectModsToSim(sim);
   Sims3.Gameplay.EventSystem.EventTracker.SendEvent(Sims3.Gameplay.EventSystem.EventTypeId.kSimInstantiated,null,sim);
   if(description.HealthManager!=null)description.HealthManager.Startup();
   return sim;
  }
  private static bool Contains(OutfitCategoryMap map,ResourceKey key)
  {if(map==null)return false;foreach(OutfitCategories category in map.Keys){ArrayList list=map[category]as ArrayList;if(list!=null)foreach(SimOutfit outfit in list)if(outfit!=null&&outfit.Key.Equals(key))return true;}return false;}
  public static void DiscardPending(SimDescription description,WorkbenchServoState state)
  {
   if(description==null||state!=null&&state.Committed)return;if(description.CreatedSim!=null&&!description.CreatedSim.HasBeenDestroyed)description.CreatedSim.Destroy();
   OutfitCategoryMap current=description.Outfits;description.Outfits=new OutfitCategoryMap();description.ClearSpecialOutfitIndices();
   // The same native fallback keys appear in our state and in Special. Do
   // not uncache them twice, and preserve any other native resident's use.
   List<ResourceKey> seen=new List<ResourceKey>();foreach(OutfitCategoryMap map in new[]{current,state==null?null:state.RetirementOutfits})if(map!=null){foreach(OutfitCategories category in map.Keys){ArrayList list=map[category]as ArrayList;if(list!=null)foreach(SimOutfit outfit in list)if(outfit!=null&&!seen.Contains(outfit.Key)){seen.Add(outfit.Key);SimDescription.SafeUncacheOutfit(outfit);}}map.Clear();}description.Dispose();
  }
  public static void Consume(WorkbenchServoState state){Consume(state,false);}
  public static void Consume(WorkbenchServoState state,bool poseReady)
  {
   if(!state.Committed||state.BootPending&&!poseReady||state.World!=(int)GameUtils.GetCurrentWorld())return;CraftServo source=state.Source;if(source==null||source.HasBeenDestroyed){state.Source=null;return;}if(!source.InWorld||source.ServoCreatedId!=state.SimId)return;OFBWorkbench station=source.Parent as OFBWorkbench;
   try{source.Destroy();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Servo.ConsumeShell",ex);}
   finally{if(source.HasBeenDestroyed){if(station!=null&&station.Output==source){station.Output=null;station.Order=null;}state.Source=null;}}
  }
 }
}
