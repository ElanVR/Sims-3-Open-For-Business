using System;
using System.Collections;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
namespace Elanvr.OpenForBusiness
{
 // Original Servo geometry in private CAS parts. No native occult, global
 // CAS resource or creator outfit is changed by preparing this appearance.
 public static class WorkbenchServoAppearance
 {
  public const ulong MaleBody=0x8201AA8F8117DA50UL,MaleHead=0x2855CA78EBF3AF5EUL,FemaleBody=0xA3589FB5059DDE9FUL,FemaleHead=0x0FB28D4CF5336F2DUL;
  public const int CurrentRevision=5;

  internal static bool Recover(Sim sim,WorkbenchServoState state)
  {
   if(sim==null||sim.HasBeenDestroyed||sim.SimDescription==null||!Bootstrap.Ready||ModRemoval.InProgress)return false;
   SimDescription description=sim.SimDescription;
   if(state.AppearanceRevision>=CurrentRevision&&Matches(description))return true;
   int generation=Bootstrap.Generation;
   OutfitCategoryMap previous=description.Outfits;
   CASAgeGenderFlags oldAge=description.Age;
   OutfitCategoryMap replacement=new OutfitCategoryMap();
   List<SimOutfit> owned=new List<SimOutfit>();
   bool installed=false,committed=false;
   try{
    foreach(OutfitCategories category in new[]{OutfitCategories.Everyday,OutfitCategories.Formalwear,OutfitCategories.Sleepwear,
      OutfitCategories.Swimwear,OutfitCategories.Athletic,OutfitCategories.Naked,OutfitCategories.Outerwear}){
     if(category==OutfitCategories.Outerwear&&!GameUtils.IsInstalled(ProductVersion.EP8))continue;
     SimOutfit outfit=Build(description.IsFemale);
     if(outfit==null)return false;
     owned.Add(outfit);
     replacement[category]=new ArrayList{outfit};
     if(generation!=Bootstrap.Generation||!Bootstrap.Ready||ModRemoval.InProgress||sim.HasBeenDestroyed)return false;
    }
    if(previous!=null&&previous.ContainsKey(OutfitCategories.Special))replacement[OutfitCategories.Special]=previous[OutfitCategories.Special];
    description.Age=CASAgeGenderFlags.Adult;
    description.Outfits=replacement;installed=true;
    description.UpdateFromOutfit(OutfitCategories.Everyday);
    if(!sim.SwitchToOutfitWithoutSpin(OutfitCategories.Everyday,0)||generation!=Bootstrap.Generation||!Bootstrap.Ready
      ||ModRemoval.InProgress||sim.HasBeenDestroyed||!Matches(description))return false;
    state.AppearanceRevision=CurrentRevision;committed=true;
    // Refresh a portrait cached with the previous CAS geometry/material revision.
    // A thumbnail failure must not discard the successfully rebuilt outfit.
    try{description.SetBodyShapeInGameObject(sim.ObjectId,true);}
    catch(ResetException){throw;}catch(Exception thumbnail){Bootstrap.Error("Servo.AppearanceThumbnail",thumbnail);}
    Bootstrap.Trace("SERVO_ORIGINAL_APPEARANCE_RESTORED; sim="+state.SimId);
    return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Servo.AppearanceRecovery",ex);return false;}
   finally{
    if(!committed){
     if(installed&&description.Outfits==replacement){
      description.Outfits=previous;description.Age=oldAge;
      if(generation==Bootstrap.Generation&&!sim.HasBeenDestroyed&&previous!=null){
       try{description.UpdateFromOutfit(OutfitCategories.Everyday);sim.SwitchToOutfitWithoutSpin(OutfitCategories.Everyday);}
       catch(ResetException){throw;}catch(Exception rollback){Bootstrap.Error("Servo.AppearanceRollback",rollback);}
      }
     }
     foreach(SimOutfit outfit in owned)outfit.Uncache();
    }
   }
  }

  private static int Serial;
  public static bool Matches(SimDescription description)
  {if(description==null)return false;SimOutfit outfit=description.GetOutfit(OutfitCategories.Everyday,0);if(outfit==null||!outfit.IsValid||outfit.Parts==null)return false;bool body=false,head=false;foreach(CASPart part in outfit.Parts){ulong id=part.Key.InstanceId;body|=id==MaleBody||id==FemaleBody;head|=id==MaleHead||id==FemaleHead;}return body&&head;}
  private static bool Add(SimBuilder builder,ulong id)
  {
   ResourceKey key=new ResourceKey(id,0x034aeecb,0);CASPart part=new CASPart(key);if(!builder.AddPart(part)||CASUtils.PartDataNumPresets(key)==0)return false;
   string preset=CASUtils.PartDataGetPreset(key,0);if(string.IsNullOrEmpty(preset)||!CASUtils.ApplyPresetToPart(builder,part,preset))return false;builder.SetPartPreset(key,null,preset);return true;
  }
  // The caller owns the returned cached outfit, including Uncache on every
  // uncommitted creation path. A completed SimDescription must own its copy.
  public static SimOutfit Build(bool female)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress)return null;int generation=Bootstrap.Generation;SimOutfit result=null;bool retained=false;
   try{
    using(SimBuilder builder=new SimBuilder()){
     builder.Age=CASAgeGenderFlags.Adult;builder.Gender=female?CASAgeGenderFlags.Female:CASAgeGenderFlags.Male;builder.Species=CASAgeGenderFlags.Human;builder.UseCompression=true;builder.TextureSize=2048;
     // Start with no human parts/skin, as the native complete robot uniform
     // does. AddMissingParts would silently introduce a human face or shoes.
     builder.MorphFat=builder.MorphFit=builder.MorphThin=builder.MorphSpecial=0;builder.ClearBlends();
     if(!Add(builder,female?FemaleBody:MaleBody)||!Add(builder,female?FemaleHead:MaleHead))return null;
     ResourceKey key=builder.CacheOutfit("ElanvrOFBServo_r"+CurrentRevision+"_"+generation+"_"+(++Serial)+"_"+Simulator.TicksElapsed());if(key==ResourceKey.kInvalidResourceKey||key.InstanceId==0)return null;result=new SimOutfit(key);
    }
    if(!result.IsValid||!Bootstrap.Ready||generation!=Bootstrap.Generation||ModRemoval.InProgress||result.Parts==null||result.Parts.Length!=2)return null;
    retained=true;return result;
   }finally{if(!retained&&result!=null)result.Uncache();}
  }
 }
}
