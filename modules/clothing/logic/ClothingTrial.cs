using System;using System.Collections;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.SimIFace.CAS;
namespace Elanvr.OpenForBusiness{
 [Persistable(false)]public sealed class ClothingTrial:IDisposable
 {
  private static readonly List<ClothingTrial> Active=new List<ClothingTrial>();
  private readonly Sim mActor;private readonly FittingBooth mBooth;private readonly ClothingOutfitLine mLine;private readonly OutfitCategories mCategory;private readonly int mIndex;private readonly SimOutfit mOriginal;private int mPreviewIndex=-1;private bool mRestored,mDisposed;
  public ClothingTrial(Sim actor,FittingBooth booth,ClothingOutfitLine line){mActor=actor;mBooth=booth;mLine=line;mCategory=actor.CurrentOutfitCategory;mIndex=actor.CurrentOutfitIndex;mOriginal=actor.CurrentOutfit;Active.Add(this);}
  private bool SwapExact(OutfitCategories category,SimOutfit outfit,int index,string stage)
  {
   if(outfit==null||!outfit.IsValid)return false;ResourceKey before=mActor.CurrentOutfit.Key;
   // Supply the outfit object, not a request for the category's default.
   mActor.SwitchToOutfitWithoutSpin(category,outfit,index);ResourceKey actual=mActor.CurrentOutfit.Key;bool matched=actual==outfit.Key;
   ClothingDiagnostics.Record("outfit",stage+"; previous="+before.InstanceId.ToString("X16")+"; expected="+outfit.Key.InstanceId.ToString("X16")+"; actual="+actual.InstanceId.ToString("X16")+"; category="+category+"; index="+index+"; exact="+matched,mActor,mBooth);return matched;
  }
  public bool Apply()
  {
   if(mDisposed||mRestored||mLine==null||mLine.Outfit==null||!mLine.Outfit.IsValid)return false;
   mBooth.PreviewActor=mActor.SimDescription.SimDescriptionId;mBooth.PreviewCategory=mCategory;mBooth.PreviewIndex=mIndex;mBooth.PreviewOriginalKey=mOriginal.Key;mBooth.PreviewKey=mLine.Outfit.Key;
   if(mPreviewIndex<0){mPreviewIndex=mActor.SimDescription.GetOutfitCount(OutfitCategories.Special);mActor.SimDescription.AddOutfit(mLine.Outfit,OutfitCategories.Special);}
   return SwapExact(OutfitCategories.Special,mLine.Outfit,mPreviewIndex,"trial apply");
  }
  public bool EnsureApplied()
  {return !mRestored&&mLine!=null&&mLine.Outfit!=null&&(mActor.CurrentOutfit.Key==mLine.Outfit.Key||SwapExact(OutfitCategories.Special,mLine.Outfit,mPreviewIndex,"trial reapply after animation"));}
  public void Restore()
  {
   if(mRestored)return;
   if(mActor!=null&&!mActor.HasBeenDestroyed&&mActor.SimDescription!=null){if(!SwapExact(mCategory,mOriginal,mIndex,"trial restore"))throw new InvalidOperationException("No se pudo restaurar el atuendo anterior a la prueba.");ArrayList outfits=mActor.SimDescription.GetOutfits(OutfitCategories.Special);if(outfits!=null)for(int i=outfits.Count-1;i>=0;i--)if(((SimOutfit)outfits[i]).Key==mLine.Outfit.Key)mActor.SimDescription.RemoveOutfit(OutfitCategories.Special,i,false);}
   mRestored=true;mBooth.PreviewActor=0;mBooth.PreviewKey=ResourceKey.kInvalidResourceKey;mBooth.PreviewOriginalKey=ResourceKey.kInvalidResourceKey;
  }
  // Abort never changes outfits or yields from a finally. A live restore gets
  // its own simulator task; a world exit retains the booth recovery ledger.
  public void Dispose(){if(mDisposed)return;mDisposed=true;Active.Remove(this);if(mRestored){ClothingOutfits.Release(mLine);return;}if(Bootstrap.Ready)Bootstrap.Defer(delegate{try{Restore();ClothingOutfits.Release(mLine);}catch(Exception ex){Bootstrap.Error("Clothing preview recovery",ex);}});}
  public static void Recover(FittingBooth booth){if(booth.PreviewActor==0)return;Sims3.Gameplay.CAS.SimDescription description=Sims3.Gameplay.CAS.SimDescription.Find(booth.PreviewActor);Sim actor=description==null?null:description.CreatedSim;if(actor==null)return;SimOutfit original=booth.PreviewOriginalKey==ResourceKey.kInvalidResourceKey?description.GetOutfit(booth.PreviewCategory,booth.PreviewIndex):new SimOutfit(booth.PreviewOriginalKey);if(original==null||!original.IsValid)original=description.GetOutfit(booth.PreviewCategory,booth.PreviewIndex);if(original==null||!original.IsValid)return;actor.SwitchToOutfitWithoutSpin(booth.PreviewCategory,original,booth.PreviewIndex);if(actor.CurrentOutfit.Key!=original.Key)return;ArrayList outfits=description.GetOutfits(OutfitCategories.Special);if(outfits!=null)for(int i=outfits.Count-1;i>=0;i--)if(((SimOutfit)outfits[i]).Key==booth.PreviewKey)description.RemoveOutfit(OutfitCategories.Special,i,false);new SimOutfit(booth.PreviewKey).Uncache();booth.PreviewActor=0;booth.PreviewKey=ResourceKey.kInvalidResourceKey;booth.PreviewOriginalKey=ResourceKey.kInvalidResourceKey;}
  public static void Shutdown(){foreach(ClothingTrial trial in new List<ClothingTrial>(Active))trial.Dispose();Active.Clear();}
  public static void RestoreForRemoval(){foreach(ClothingTrial trial in new List<ClothingTrial>(Active)){trial.Restore();trial.Dispose();}Active.Clear();}
 }
}
