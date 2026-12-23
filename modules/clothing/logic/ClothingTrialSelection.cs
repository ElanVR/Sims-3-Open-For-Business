using System;using System.Collections.Generic;
using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.SimIFace.CAS;
namespace Elanvr.OpenForBusiness
{
 public static class ClothingTrialSelection
 {
  // TS2 skips the actual outfit editor for autonomous trials (2041/2018).
  // TS3 still needs a different, temporary visual outfit for the fitting
  // journey. Nothing here stages ownership, payment or a permanent outfit.
  public static ClothingOutfitLine Automatic(Sim actor)
  {
   if(actor==null||!ClothingOutfits.EligibleRecipient(actor.SimDescription))return null;
   ClothingCategory category=ClothingCategory.Everyday;SimDescription sim=actor.SimDescription;
   SimOutfit current=sim.GetOutfit(actor.CurrentOutfitCategory,actor.CurrentOutfitIndex);
   List<ClothingGarment> worn=ClothingCollection.Extract(sim,current,category);
   List<ClothingGarment> full=ClothingCollection.Catalog(sim.AgeGenderSpecies,category,BodyTypes.FullBody);
   ClothingGarment chosen=Different(full,worn);List<ClothingGarment> look=new List<ClothingGarment>();
   if(chosen!=null)look.Add(chosen);
   else{
    ClothingGarment top=Different(ClothingCollection.Catalog(sim.AgeGenderSpecies,category,BodyTypes.UpperBody),worn),bottom=Different(ClothingCollection.Catalog(sim.AgeGenderSpecies,category,BodyTypes.LowerBody),worn);
    if(top==null||bottom==null)return null;look.Add(top);look.Add(bottom);
   }
   SimOutfit outfit=ClothingCollection.Compose(sim,category,look);if(outfit==null)return null;
   ClothingDiagnostics.Record("try-on","temporary autonomous choice; garments="+look.Count,actor,null);
   return new ClothingOutfitLine{RecipientId=sim.SimDescriptionId,Category=ClothingOutfits.NativeCategory(category),CollectionCategory=(int)category,Garments=look,Outfit=outfit,Units=look.Count,Wear=false};
  }
  private static ClothingGarment Different(List<ClothingGarment> candidates,List<ClothingGarment> worn)
  {
   if(candidates.Count==0)return null;int start=RandomUtil.GetInt(0,candidates.Count-1);
   // Prefer another mesh; this scan reads keys only, not thousands of designs.
   for(int n=0;n<candidates.Count;n++){ClothingGarment item=candidates[(start+n)%candidates.Count];bool samePart=false;foreach(ClothingGarment old in worn)if(item.Part==old.Part){samePart=true;break;}if(!samePart){ClothingCollection.LoadDesign(item);return item;}}
   // A catalog containing a single mesh can still offer another recolour.
   // Bound native preset reads in that fallback, independent of CC count.
   for(int n=0;n<Math.Min(12,candidates.Count);n++){ClothingGarment item=candidates[(start+n)%candidates.Count];ClothingCollection.LoadDesign(item);bool same=false;foreach(ClothingGarment old in worn)if(item.SameDesign(old)){same=true;break;}if(!same)return item;}
   return null;
  }
 }
}
