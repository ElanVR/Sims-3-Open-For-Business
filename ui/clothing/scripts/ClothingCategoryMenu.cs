using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 public static class ClothingCategoryMenu
 {
  public static string Label(ClothingCategory category)
  {switch(category){case ClothingCategory.Formal:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ropa formal");case ClothingCategory.Sleep:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pijama");case ClothingCategory.Swim:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Bañador");case ClothingCategory.Athletic:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ropa deportiva");case ClothingCategory.Outerwear:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ropa de exterior");case ClothingCategory.Underwear:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ropa interior");default:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ropa de diario");}}
  public static bool Allowed(SimDescription recipient,ClothingCategory category)
  {return (int)category>=0&&(int)category<=6&&(category!=ClothingCategory.Outerwear||GameUtils.IsInstalled(ProductVersion.EP8))&&(recipient==null||ClothingRules.CanTryCategory(category,recipient.Child,recipient.IsUsingMaternityOutfits));}
  public static List<ClothingCategory> Categories(SimDescription recipient)
  {List<ClothingCategory> result=new List<ClothingCategory>();for(int n=0;n<7;n++)if(Allowed(recipient,(ClothingCategory)n))result.Add((ClothingCategory)n);return result;}
  // Saved actions and autonomous purchases have no pie-menu leaf. Keep their
  // compatible everyday default without opening a second category dialog.
  public static ClothingCategory Resolve(ClothingCategory? selected,SimDescription recipient)
  {if(selected.HasValue)return selected.Value;if(Allowed(recipient,ClothingCategory.Everyday))return ClothingCategory.Everyday;foreach(ClothingCategory category in Categories(recipient))return category;return ClothingCategory.Everyday;}
 }
}
