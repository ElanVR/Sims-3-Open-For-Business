using System;
using System.Collections;
using System.Collections.Generic;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
namespace Elanvr.OpenForBusiness
{
 public static class WorkbenchServoRemoval
 {
  public static int Count
  {get{int count=0,world=(int)GameUtils.GetCurrentWorld();foreach(WorkbenchServoState state in WorkbenchServoNeeds.States)if(state.Committed&&state.World==world)count++;return count;}}
  public static void ForeignWorlds(List<int> result)
  {int current=(int)GameUtils.GetCurrentWorld();foreach(WorkbenchServoState state in WorkbenchServoNeeds.States)if(state.World!=current&&!result.Contains(state.World))result.Add(state.World);}
  public static void Retire()
  {
   // The in-game removal confirmation explicitly describes conversion. The
   // normal game flow never applies these package-independent outfits.
   int world=(int)GameUtils.GetCurrentWorld();foreach(WorkbenchServoState state in new List<WorkbenchServoState>(WorkbenchServoNeeds.States)){
    if(state.World!=world)continue;if(!state.Committed)throw Failure();
    SimDescription description=SimDescription.Find(state.SimId);if(description==null){WorkbenchServoNeeds.States.Remove(state);continue;}
    OutfitCategoryMap fallback=state.RetirementOutfits;ArrayList everyday=fallback==null?null:fallback[OutfitCategories.Everyday]as ArrayList;SimOutfit native=everyday==null||everyday.Count==0?null:everyday[0]as SimOutfit;
    if(native==null||!native.IsValid)throw Failure();
    WorkbenchServoNeeds.Release(description.CreatedSim);OutfitCategoryMap privateOutfits=description.Outfits;SimOutfit previous=description.GetOutfit(OutfitCategories.Everyday,0);bool aging=description.AgingEnabled;Sim sim=description.CreatedSim;
    try{
     // Preserve the private Special indices until every yielding appearance
     // operation succeeds. On a failed swap, the original map AND its index
     // table remain intact; rebuilding indices would append duplicate outfits.
     description.Outfits=fallback;description.UpdateFromOutfit(OutfitCategories.Everyday);description.ForceSetBodyShape(native.MorphWeightA,native.MorphWeightB,native.MorphWeightC,native.MorphWeightD);
     if(sim!=null&&!sim.HasBeenDestroyed)sim.SwitchToOutfitWithoutSpin(OutfitCategories.Everyday);
     description.AgingEnabled=state.OriginalAgingEnabled;
    }catch(Exception ex){
     description.Outfits=privateOutfits;description.AgingEnabled=aging;try{description.UpdateFromOutfit(OutfitCategories.Everyday);if(previous!=null)description.ForceSetBodyShape(previous.MorphWeightA,previous.MorphWeightB,previous.MorphWeightC,previous.MorphWeightD);if(sim!=null&&!sim.HasBeenDestroyed)sim.SwitchToOutfitWithoutSpin(OutfitCategories.Everyday);}catch(ResetException){throw;}catch(Exception rollback){Bootstrap.Error("Servo.RetireRollback",rollback);}
     WorkbenchServoNeeds.Bind(sim);Bootstrap.Error("Servo.Retire",ex);if(ex is ResetException)throw;throw Failure();
    }
    description.ClearSpecialOutfitIndices();
    state.RetirementOutfits=null;WorkbenchServoNeeds.States.Remove(state);WorkbenchServoOccultMotives.Detach(description);if(description.CreatedSim!=null&&!description.CreatedSim.HasBeenDestroyed)WorkbenchServoCommand.Bind(description.CreatedSim);Bootstrap.Trace("SERVO_RETIRED_TO_NATIVE_SIM; sim="+state.SimId);
    // Private cached outfits have unique keys per Servo. SafeUncache also
    // checks native references; never uncaches another resident's outfit.
    if(privateOutfits!=null&&privateOutfits!=fallback){List<ResourceKey> kept=new List<ResourceKey>(),seen=new List<ResourceKey>();foreach(OutfitCategories category in fallback.Keys){ArrayList list=fallback[category]as ArrayList;if(list!=null)foreach(SimOutfit outfit in list)if(outfit!=null&&!kept.Contains(outfit.Key))kept.Add(outfit.Key);}foreach(OutfitCategories category in privateOutfits.Keys){ArrayList list=privateOutfits[category]as ArrayList;if(list!=null)foreach(SimOutfit outfit in list)if(outfit!=null&&!kept.Contains(outfit.Key)&&!seen.Contains(outfit.Key)){seen.Add(outfit.Key);try{SimDescription.SafeUncacheOutfit(outfit);}catch(ResetException){throw;}catch(Exception cache){Bootstrap.Error("Servo.RetireCache",cache);}}}privateOutfits.Clear();}
   }
  }
  private static InvalidOperationException Failure(){return new InvalidOperationException(WorkbenchUseCatalog.Text(WorkbenchUseCatalog.RemoveServoFailure));}
 }
}
