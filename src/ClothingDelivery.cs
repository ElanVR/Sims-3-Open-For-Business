using System;using System.Collections;using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace.CAS;
namespace Elanvr.OpenForBusiness
{
 // Called only inside the existing atomic basket transaction. No routing,
 // state-machine request, dialog or outfit spin may run in these methods.
 public static class ClothingDelivery
 {
  public static bool Validate(GameObject obj,Sim buyer)
  {
   ClothingParcel parcel=obj as ClothingParcel;if(parcel==null)return true;
   if(buyer==null||parcel.Paid||parcel.BuyerId!=buyer.SimDescription.SimDescriptionId||parcel.Quantity<1)return false;
   if(parcel.Fake)return parcel.Outfits==null||parcel.Outfits.Count==0;
   if(parcel.Outfits==null||parcel.Outfits.Count==0)return false;long units=0;
   foreach(ClothingOutfitLine line in parcel.Outfits){SimDescription recipient=line==null?null:SimDescription.Find(line.RecipientId);
    if(!ClothingOutfits.EligibleRecipient(recipient)||recipient.Household!=buyer.Household||line.Delivered)return false;units+=Math.Max(1,line.Units);
    if(line.CollectionOnly){if(!ClothingCollection.Enabled||line.Garments==null||line.Garments.Count!=line.Units||line.CollectionCategory<0||line.CollectionCategory>6)return false;foreach(ClothingGarment garment in line.Garments)if(!ClothingCollection.Ownable(garment,(ClothingCategory)line.CollectionCategory))return false;continue;}
    if(line.Outfit==null||!line.Outfit.IsValid)return false;
    CASAgeGenderFlags identity=CASAgeGenderFlags.AgeMask|CASAgeGenderFlags.GenderMask|CASAgeGenderFlags.SpeciesMask;if((line.Outfit.AgeGenderSpecies&identity)!=(recipient.AgeGenderSpecies&identity))return false;
   }return units==parcel.Quantity;
  }
  public static bool Stage(List<GameObject> objects,Sim buyer)
  {
   foreach(GameObject obj in objects)if(!Validate(obj,buyer))return false;
   foreach(GameObject obj in objects){ClothingParcel parcel=obj as ClothingParcel;if(parcel==null||parcel.Fake)continue;
    foreach(ClothingOutfitLine line in parcel.Outfits){SimDescription recipient=SimDescription.Find(line.RecipientId);
     ClothingCollection.Stage(line,recipient);if(line.CollectionOnly){line.Delivered=true;continue;}
     ArrayList before=recipient.GetOutfits(line.Category);if(before!=null)foreach(SimOutfit outfit in before)if(outfit.Key==line.Outfit.Key)return false;
     // Native AddOutfit can call back into gameplay. Record observed ownership
     // even when such a callback throws after the wardrobe insertion.
     try{recipient.AddOutfit(line.Outfit,line.Category);}finally{line.Delivered=Contains(recipient,line);}
     if(!line.Delivered)return false;
    }
   }return true;
  }
  private static bool Contains(SimDescription recipient,ClothingOutfitLine line)
  {ArrayList outfits=recipient.GetOutfits(line.Category);if(outfits!=null)foreach(SimOutfit outfit in outfits)if(outfit.Key==line.Outfit.Key)return true;return false;}
  public static void Rollback(List<GameObject> objects)
  {
   Exception failure=null;
   foreach(GameObject obj in objects){ClothingParcel parcel=obj as ClothingParcel;if(parcel==null||parcel.Outfits==null)continue;
    foreach(ClothingOutfitLine line in parcel.Outfits)try{
     ClothingCollection.Rollback(line);if(!line.Delivered)continue;
     SimDescription recipient=SimDescription.Find(line.RecipientId);ArrayList outfits=recipient==null?null:recipient.GetOutfits(line.Category);
     if(!line.CollectionOnly&&outfits!=null)for(int i=outfits.Count-1;i>=0;i--)if(((SimOutfit)outfits[i]).Key==line.Outfit.Key)recipient.RemoveOutfit(line.Category,i,false);
     line.Delivered=false;
    }catch(Exception ex){failure=ex;}
   }if(failure!=null)throw failure;
  }
  public static void Commit(List<BasketItem> items)
  {
   foreach(BasketItem item in items){ClothingParcel parcel=item.Object as ClothingParcel;if(parcel==null)continue;parcel.Paid=true;
    if(parcel.Outfits!=null)foreach(ClothingOutfitLine line in parcel.Outfits)if(line.Delivered&&line.Wear&&!line.CollectionOnly){int generation=Bootstrap.Generation;ulong recipientId=line.RecipientId;OutfitCategories category=line.Category;Sims3.SimIFace.ResourceKey key=line.Outfit.Key;
     Bootstrap.Defer(delegate{if(!Bootstrap.Ready||generation!=Bootstrap.Generation)return;SimDescription recipient=SimDescription.Find(recipientId);Sim sim=recipient==null?null:recipient.CreatedSim;if(sim==null||sim.HasBeenDestroyed)return;ArrayList outfits=recipient.GetOutfits(category);if(outfits==null)return;for(int i=0;i<outfits.Count;i++)if(((SimOutfit)outfits[i]).Key==key){sim.SwitchToOutfitWithSpin(category,i);return;}});
    }
    // TS2's NPC fake token performs no outfit update. Real clothes have been
    // added to the recipient's wardrobe; neither token is a household object.
    try{parcel.Destroy();}catch(Exception ex){Bootstrap.Error("Paid clothing token cleanup",ex);}
   }
  }
 }
}
