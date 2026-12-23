using System;using System.Collections;using System.Collections.Generic;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.SimIFace.CAS;using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // Original booth 2020/2023 choose existing household clothes. They do not
 // create free new merchandise or run the purchase CAS editor.
 public sealed class ClothingWardrobe:Interaction<Sim,FittingBooth>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,FittingBooth,ClothingWardrobe>
  {
   public bool Plan;public ClothingCategory? Category;public Definition(){}public Definition(bool plan){Plan=plan;}public Definition(bool plan,ClothingCategory category){Plan=plan;Category=category;}
   public override string[] GetPath(bool female){return Category.HasValue?new[]{Plan?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Planificar atuendo..."):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambiarse de ropa...")}:new string[0];}
   protected override void AddInteractions(InteractionObjectPair pair,Sim actor,FittingBooth target,List<InteractionObjectPair> results){if(Category.HasValue){results.Add(pair);return;}foreach(ClothingCategory category in ClothingCategoryMenu.Categories(actor.SimDescription))results.Add(new InteractionObjectPair(new Definition(Plan,category),target));}
   protected override string GetInteractionName(Sim actor,FittingBooth target,InteractionObjectPair pair){return Category.HasValue?ClothingCategoryMenu.Label(Category.Value):Plan?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Planificar atuendo..."):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambiarse de ropa...");}
   protected override bool Test(Sim actor,FittingBooth target,bool autonomous,ref GreyedOutTooltipCallback tip){return !autonomous&&Bootstrap.Ready&&actor!=null&&target!=null&&!target.HasBeenDestroyed&&actor.IsSelectable&&actor.SimDescription.IsHuman&&actor.SimDescription.ChildOrAbove&&!target.Busy&&(!Category.HasValue||ClothingCategoryMenu.Allowed(actor.SimDescription,Category.Value))&&actor.GetObjectInLeftHand()==null&&actor.GetObjectInRightHand()==null&&!actor.BuffManager.DisallowClothesChange()&&!actor.OccultManager.DisallowClothesChange()&&(!Plan||ClothingCollection.Enabled||HasSpare(actor));}
   private static bool HasSpare(Sim actor){foreach(OutfitCategories category in new[]{OutfitCategories.Everyday,OutfitCategories.Formalwear,OutfitCategories.Sleepwear,OutfitCategories.Swimwear,OutfitCategories.Athletic,OutfitCategories.Outerwear})if(actor.SimDescription.GetOutfitCount(category)>1)return true;return false;}
  }
  public static void Bind(FittingBooth booth){if(booth.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(booth.Interactions))if(pair!=null&&pair.InteractionDefinition is Definition)booth.RemoveInteractionByType(new Definition());booth.AddInteraction(new Definition(true));booth.AddInteraction(new Definition(false));}
  private ClothingOutfitLine mAcquired;
  private string mStage="activation";
  private void Stage(string stage){mStage=stage;ClothingDiagnostics.Record("wardrobe",stage,Actor,Target);}
  protected override bool Run()
  {
   if(!Bootstrap.Ready||!Target.Claim(Actor,null))return false;bool entered=false,done=false;int generation=Bootstrap.Generation;
   ClothingDiagnostics.Begin("wardrobe",Actor,Target);
   try{
    ClothingCategory? choice=ClothingCategoryMenu.Resolve(((Definition)InteractionDefinition).Category,Actor.SimDescription);Stage("category from interaction; category="+choice.Value);if(!ClothingCategoryMenu.Allowed(Actor.SimDescription,choice.Value))return false;OutfitCategories category=ClothingOutfits.NativeCategory(choice.Value);ArrayList outfits=Actor.SimDescription.GetOutfits(category);
    ResourceKey key;bool plan=((Definition)InteractionDefinition).Plan;
    if(!plan){int index=ClothingAccess.DefaultIndex(Actor.SimDescription,choice.Value);if(index<0)return false;key=Actor.SimDescription.GetOutfit(category,index).Key;}
    else if(ClothingCollection.Enabled){mAcquired=ClothingCollectionDialog.Choose(Actor,Actor.SimDescription,choice.Value,false);if(mAcquired==null||mAcquired.Outfit==null)return false;key=mAcquired.Outfit.Key;}
    else{
     Stage("category chosen; category="+category+"; count="+(outfits==null?0:outfits.Count));if(outfits==null||outfits.Count<1)return false;
     List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();for(int index=0;index<outfits.Count;index++){SimOutfit outfit=outfits[index]as SimOutfit;if(outfit!=null&&outfit.IsValid)rows.Add(BusinessUI.Row(index,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Atuendo {0}",(index+1)),index==0?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Predeterminado"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Guardado en tu armario")));}
     object picked=BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Elegir un atuendo del armario"),rows);if(!(picked is int))return false;SimOutfit chosen=outfits[(int)picked]as SimOutfit;if(chosen==null||!chosen.IsValid)return false;key=chosen.Key;
    }
    Stage("route booth");if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!ClothingBoothRouting.Front(Actor,Target,null))return false;
    StandardEntry();BeginCommodityUpdates();entered=true;Target.Occupant=Actor;
    using(ClothingAnimationSession motion=ClothingAnimationSession.Booth(Actor,Target,null)){
     Stage(plan?"plan default outfit":"enter booth");if(!plan){if(!motion.Phase("GetIn",true))return false;Target.HideActor(Actor);}
     Stage("change outfit");
     if(!motion.Change(delegate{if(mAcquired!=null&&ClothingAccess.Install(Actor,mAcquired,plan)<0)throw new InvalidOperationException("El conjunto no pertenece al armario adquirido.");ArrayList current=Actor.SimDescription.GetOutfits(category);int actual=-1;if(current!=null)for(int n=0;n<current.Count;n++)if(((SimOutfit)current[n]).Key==key){actual=n;break;}if(actual<0)throw new InvalidOperationException("El atuendo elegido ya no está disponible.");if(plan&&actual!=0&&(mAcquired==null||mAcquired.CollectionCategory!=(int)ClothingCategory.Underwear)){object old=current[0];current[0]=current[actual];current[actual]=old;actual=0;}if(!Actor.SwitchToOutfitWithoutSpin(category,actual))throw new InvalidOperationException("No se pudo cambiar el atuendo.");Actor.MarkUserDirectedClothingChange();}))return false;
     if(!plan){Stage("leave booth");if(!motion.LeaveBooth("GetOut",Actor))return false;}motion.Stop();
    }done=true;Bootstrap.Trace("CLOTHING_WARDROBE; actor="+Actor.SimDescription.SimDescriptionId+"; plan="+plan+"; category="+category);return true;
   }catch(ResetException){throw;}catch(Exception ex){ClothingDiagnostics.Record("wardrobe","exception; last="+mStage+"; detail="+ex,Actor,Target);Bootstrap.Error("Clothing wardrobe",ex);return false;}
   finally{ClothingOutfits.Release(mAcquired);mAcquired=null;ClothingDiagnostics.Record("wardrobe","end; success="+done+"; last="+mStage,Actor,Target);Target.ShowActor(Actor);Target.Release(Actor);if(entered){EndCommodityUpdates(done);StandardExit();}}
  }
 }
}
