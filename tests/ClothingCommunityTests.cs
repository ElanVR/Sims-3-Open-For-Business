// Production price/selection/property methods; UI and real-estate APIs only
// are replaced. No native checkout animation is simulated by this suite.
using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Core;using Sims3.Gameplay.Objects.ElanvrBusiness;
class ClothingCommunityTests{
 static int checks;static void Check(bool value,string why){if(!value)throw new Exception(why);checks++;}
 static void Reset(){ClothingOutfits.Categories.Clear();ClothingActions.Lines.Clear();ClothingOutfits.Released=0;Sims3.UI.TwoButtonDialog.Again.Clear();Household.sHouseholdList.Clear();}
 static ClothingOutfitLine Line(ClothingCategory category,int units){return new ClothingOutfitLine{CollectionCategory=(int)category,Category=category,Units=units};}
 static int Main(){try{
  Reset();var sim=new Sim();var recipient=new SimDescription();var parcel=new ClothingParcel();ClothingOutfits.Categories.Enqueue(ClothingCategory.Formal);ClothingOutfits.Categories.Enqueue(ClothingCategory.Sleep);ClothingActions.Lines.Enqueue(Line(ClothingCategory.Formal,2));ClothingActions.Lines.Enqueue(Line(ClothingCategory.Formal,1));Sims3.UI.TwoButtonDialog.Again.Enqueue(true);Sims3.UI.TwoButtonDialog.Again.Enqueue(false);
  Check(ClothingCommunity.SelectPurchase(sim,recipient,parcel,1500,ClothingCategory.Formal),"The interaction category is preserved across repeated selections");Check(parcel.Quantity==3&&ClothingCommunity.Price(parcel)==1200,"Public basket uses original per-category rates per garment");
  Reset();parcel=new ClothingParcel();ClothingOutfits.Categories.Enqueue(ClothingCategory.Formal);ClothingActions.Lines.Enqueue(Line(ClothingCategory.Formal,3));Check(!ClothingCommunity.SelectPurchase(sim,recipient,parcel,1000,ClothingCategory.Formal)&&parcel.Quantity==0&&ClothingOutfits.Released==1,"Over-budget choice is released without adding items");
  Reset();parcel=new ClothingParcel();ClothingActions.Lines.Enqueue(null);Check(!ClothingCommunity.SelectPurchase(sim,recipient,parcel,1000,ClothingCategory.Formal)&&parcel.Outfits.Count==0,"Cancelled garment selection cannot create an item");
  Reset();parcel=new ClothingParcel{Fake=true,Quantity=4};Check(ClothingCommunity.Price(parcel)==800,"Ordinary NPC fake token retains everyday tariff without a forced new outfit");parcel.Fake=false;parcel.Outfits.Add(Line(ClothingCategory.Formal,int.MaxValue));Check(ClothingCommunity.Price(parcel)==0,"Overflowing price is rejected, not wrapped");
  Reset();var lot=new Lot();Check(ClothingCommunity.Unowned(lot),"Community lot with no full owner qualifies");lot.IsResidentialLot=true;Check(!ClothingCommunity.Unowned(lot),"Homes cannot become public stores");lot.IsResidentialLot=false;lot.IsWorldLot=true;Check(!ClothingCommunity.Unowned(lot),"World lot excluded");lot.IsWorldLot=false;var h=new Household();Household.sHouseholdList.Add(h);h.RealEstateManager.Property=new Sims3.Gameplay.RealEstate.PropertyData{IsFullOwner=true,World=1};Check(!ClothingCommunity.Unowned(lot),"Any household's full ownership prevents public shop");h.RealEstateManager.Property.World=2;Check(ClothingCommunity.Unowned(lot),"Same lot id from a foreign world is not local ownership");h.RealEstateManager.Property.World=1;h.RealEstateManager.Property.IsFullOwner=false;Check(ClothingCommunity.Unowned(lot),"Partial investment is not full property ownership");
  Console.WriteLine("Production community clothing methods PASS; checks="+checks+"; native_game_executed=false");return 0;
 }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
namespace Sims3.Gameplay.Actors{public class Sim{}}
namespace Sims3.Gameplay.Core{public class Lot{public bool IsResidentialLot,IsWorldLot;}}
namespace Sims3.Gameplay.CAS{public class SimDescription{}public class Household{public static List<Household> sHouseholdList=new List<Household>();public Sims3.Gameplay.RealEstate.RealEstateManager RealEstateManager=new Sims3.Gameplay.RealEstate.RealEstateManager();}}
namespace Sims3.Gameplay.RealEstate{public class PropertyData{public bool IsFullOwner;public int World;}public class RealEstateManager{public PropertyData Property;public PropertyData FindProperty(Sims3.Gameplay.Core.Lot lot){return Property;}}}
namespace Sims3.SimIFace{public static class GameUtils{public static int GetCurrentWorld(){return 1;}}}
namespace Sims3.UI{public static class TwoButtonDialog{public static Queue<bool> Again=new Queue<bool>();public static bool Show(string a,string b,string c){return Again.Count>0&&Again.Dequeue();}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class ClothingParcel{public int Quantity=1;public bool Fake;public List<ClothingOutfitLine> Outfits=new List<ClothingOutfitLine>();}}
namespace Elanvr.OpenForBusiness{
 public class ClothingOutfitLine{public int CollectionCategory=-1,Units=1;public ClothingCategory Category;}
 public static class ClothingCollection{public static bool Enabled=false;public static ClothingCategory FromNative(ClothingCategory c){return c;}}
 public static class ClothingOutfits{public static Queue<ClothingCategory?> Categories=new Queue<ClothingCategory?>();public static int Released;public static ClothingCategory? ChooseCategory(Sim a,SimDescription d){return Categories.Dequeue();}public static void Release(ClothingOutfitLine line){Released++;}}
 public static class ClothingActions{public static Queue<ClothingOutfitLine> Lines=new Queue<ClothingOutfitLine>();public static ClothingOutfitLine Select(Sim a,SimDescription s,ClothingCategory c,bool buy){return Lines.Dequeue();}}
 public static class ClothingCollectionDialog{public static bool ChoosePurchase(Sim a,SimDescription s,ClothingParcel p,int st,int b,int pr,bool pub,ClothingCategory category){throw new Exception("Only the CAS-normal community path belongs to this suite");}}public static class Bootstrap{public static void Notify(Sim a,string s,bool e){}}
}
