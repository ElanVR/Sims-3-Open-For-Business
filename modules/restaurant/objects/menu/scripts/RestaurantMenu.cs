using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 public sealed class RestaurantMenuEntry
 {
  public uint Guid;public string Name,RecipeKey;public Recipe Recipe;
  public int RequiredSkill,BaseWholesale;public bool Original;
 }
 public static class RestaurantMenu
 {
  // Food objects use installed TS3 equivalents, as requested. Their original
  // TS2 price/skill identity stays separate from the target recipe key.
  private static readonly string[][] Equivalents={
   new string[]{"TriTipSteak","Steak","Cheesesteak"},new string[]{"FriedChicken","StuffedTurkey"},
   new string[]{"ShrimpCocktail","LimeSearedPrawns","FishAndChips"},new string[]{"Ribs","TriTipSteak","Hamburger"},
   new string[]{"LobsterThermidor"},new string[]{"PorkChops","PorkChop","TriTipSteak"},new string[]{"GrilledSalmon","Salmon"},
   new string[]{"Hamburger"},new string[]{"ChiliConCarne","Chili","VegetarianChili"},new string[]{"ChefSalad","AutumnSalad"},
   new string[]{"FruitParfait","Cobbler","KeyLimePie"},new string[]{"Crepes","CrepeSuzette"},
   new string[]{"LayerCake","AngelFoodCake","Cookies"},new string[]{"BakedAlaska","AngelFoodCake"},
   new string[]{"Omelette","Omelets"},new string[]{"MacAndCheese","MacaroniAndCheese"},new string[]{"Spaghetti"}
  };
  private static List<RestaurantMenuEntry> sCache;private static int sGeneration=-1,sRecipeCount=-1;
  private static string[] OtherAliases(string name)
  {
   switch(name){
    case "Chef Salad":return new string[]{"ChefSalad","AutumnSalad"};
    case "Chili Con Carne":return new string[]{"ChiliConCarne","Chili","VegetarianChili"};
    case "Cup O Ramen":case "Food Stand Ramen":return new string[]{"Ramen","DimSum"};
    case "Cheesecake":return new string[]{"Cheesecake","PumpkinPie","KeyLimePie"};
    case "Gelatin":return new string[]{"Gelatin","FruitParfait"};
    case "Pie":return new string[]{"KeyLimePie","PumpkinPie","Cobbler"};
    case "Family Comfort Soup":return new string[]{"Soup","Bouillabaisse"};
    case "Fish - Bass":case "Fish - Catfish":case "Food Stand Charbroiled Catfish":return new string[]{"FishAndChips","GrilledSalmon"};
    case "Fish - Golden Trout":case "Fish - Rainbow Trout":case "Food Stand Mahi-Mahi":return new string[]{"TroutMeuniere","GrilledSalmon"};
    case "Food Stand Chirashi":case "Food Stand Rice Bowl":return new string[]{"Sushi","DimSum"};
    case "Food Stand Flapjacks":return new string[]{"Pancakes"};
    case "Food Stand Gyro":return new string[]{"Cheesesteak"};
    case "Food Stand Chicken Pot Pie":return new string[]{"ChickenPotPie","StuffedTurkey"};
    case "Food Stand Pineapple Surprise":return new string[]{"FruitParfait"};
    case "Food Stand Tropical Ribs":return new string[]{"Ribs","TriTipSteak"};
    case "Hotdog":return new string[]{"HotDogs","Hotdog"};
    case "Grilled Cheese":return new string[]{"GrilledCheese"};
    case "Lunch Meat":return new string[]{"PeanutButterAndJelly","PeanutButterAndJellySandwich"};
    case "Toaster Pastry":return new string[]{"ToasterPastry","Cookies"};
    case "Turkey":return new string[]{"StuffedTurkey"};
    default:return new string[]{name};
   }
  }
  private static string Normalize(string value){System.Text.StringBuilder result=new System.Text.StringBuilder();foreach(char c in value)if(Char.IsLetterOrDigit(c))result.Append(Char.ToLowerInvariant(c));return result.ToString();}
  private static Recipe Match(params string[] names)
  {foreach(string name in names)foreach(Recipe r in Recipe.NameToRecipeHash.Values)if(Normalize(r.Key)==Normalize(name))return r;return null;}
  public static List<RestaurantMenuEntry> Available()
  {
   if(sCache!=null&&sGeneration==Bootstrap.Generation&&sRecipeCount==Recipe.NameToRecipeHash.Count)return new List<RestaurantMenuEntry>(sCache);
   List<RestaurantMenuEntry> entries=new List<RestaurantMenuEntry>();List<string> mapped=new List<string>();
   for(int n=0;n<RestaurantRules.OriginalMenu.Length;n++){
    RestaurantOriginalFood source=RestaurantRules.OriginalMenu[n];Recipe recipe=Match(Equivalents[n]);if(recipe==null||!recipe.CanMakeSingleServing)continue;
    entries.Add(new RestaurantMenuEntry{Guid=source.Guid,Name=global::Elanvr.OpenForBusiness.OFBLocalization.Text(source.Name),RecipeKey=recipe.Key,Recipe=recipe,RequiredSkill=source.RequiredSkill,BaseWholesale=source.BaseWholesale,Original=true});mapped.Add(recipe.Key);
   }
   foreach(RestaurantOriginalFood source in RestaurantRules.AvailableFoods){
    bool exists=false;foreach(RestaurantMenuEntry e in entries)if(e.Guid==source.Guid)exists=true;if(exists)continue;
    Recipe recipe=Match(OtherAliases(source.Name));if(recipe==null||!recipe.CanMakeSingleServing)continue;
    entries.Add(new RestaurantMenuEntry{Guid=source.Guid,Name=global::Elanvr.OpenForBusiness.OFBLocalization.Text(source.Name),RecipeKey=recipe.Key,Recipe=recipe,RequiredSkill=source.RequiredSkill,BaseWholesale=source.BaseWholesale,Original=true});if(!mapped.Contains(recipe.Key))mapped.Add(recipe.Key);
   }
   // Additional installed TS3 foods use EA's own bistro valuation. These are
   // available extensions; they do not overwrite the seventeen TS2 defaults.
   foreach(Recipe recipe in Recipe.NameToRecipeHash.Values){if(!recipe.CanMakeSingleServing||!recipe.Learnable||recipe.IsSnack||mapped.Contains(recipe.Key))continue;
    int value=recipe.RegisterValue;if(value<=0)value=recipe.CalculateCost(new List<Ingredient>(),new List<Ingredient>());if(value<=0)continue;
    uint key=(uint)ResourceUtils.HashString64("Elanvr.OFB.Restaurant.Food."+recipe.Key);
    entries.Add(new RestaurantMenuEntry{Guid=key,Name=recipe.GenericName,RecipeKey=recipe.Key,Recipe=recipe,RequiredSkill=recipe.CookingSkillLevelRequired,BaseWholesale=value,Original=false});
   }
   sCache=entries;sGeneration=Bootstrap.Generation;sRecipeCount=Recipe.NameToRecipeHash.Count;return new List<RestaurantMenuEntry>(entries);
  }
  public static void Initialize(BusinessData business)
  {
   if(business.RestaurantMenuGuids==null)business.RestaurantMenuGuids=new List<uint>();
   if(business.RestaurantSettingsVersion!=0)return;
   business.RestaurantPricePercent=RestaurantRules.DefaultPricePercent;
   List<RestaurantMenuEntry> entries=Available();
   foreach(RestaurantMenuEntry entry in entries)if(business.Menu!=null&&business.Menu.Contains(entry.RecipeKey)&&!business.RestaurantMenuGuids.Contains(entry.Guid))business.RestaurantMenuGuids.Add(entry.Guid);
   if(business.RestaurantMenuGuids.Count==0)foreach(RestaurantOriginalFood source in RestaurantRules.OriginalMenu)foreach(RestaurantMenuEntry entry in entries)if(entry.Guid==source.Guid)business.RestaurantMenuGuids.Add(entry.Guid);
   if(business.NextRestaurantPartyId<1)business.NextRestaurantPartyId=1;business.RestaurantSettingsVersion=1;
  }
  public static List<RestaurantMenuEntry> Included(BusinessData b)
  {Initialize(b);List<RestaurantMenuEntry> result=new List<RestaurantMenuEntry>();foreach(RestaurantMenuEntry e in Available())if(b.RestaurantMenuGuids.Contains(e.Guid))result.Add(e);return result;}
  public static RestaurantMenuEntry Find(uint guid){foreach(RestaurantMenuEntry entry in Available())if(entry.Guid==guid)return entry;return null;}
  public static int Price(BusinessData business,RestaurantMenuEntry entry,int percent)
  {
   if(business==null||entry==null)return 0;
   // The unowned public podium uses BCON1004's fixed seventeen tariffs.
   // Owned lots use the percentage captured by their dining controller.
   if(business.PublicCommunity)foreach(RestaurantOriginalFood original in RestaurantRules.OriginalMenu)if(original.Guid==entry.Guid&&original.PublicPrice>=0)return original.PublicPrice;
   return RestaurantRules.PercentPrice(entry.BaseWholesale,percent);
  }
  public static int Price(RestaurantParty party,RestaurantDiner diner,RestaurantMenuEntry entry)
  {return party==null?0:Price(party.Business,entry,diner!=null&&diner.MenuDecision==2?diner.MenuPricePercent:party.MenuPricePercent);}
  private static void CountChef(RestaurantParty party,ulong id,List<ulong> seen,ref int total,ref int count)
  {
   if(seen.Contains(id)||!RestaurantFlow.AssignedTo(party.Business,id,StaffJob.Chef))return;
   SimDescription description=SimDescription.Find(id);Sim chef=description==null?null:description.CreatedSim;
   if(chef==null||chef.HasBeenDestroyed||chef.LotCurrent!=Registry.Lot(party.Business)||chef.SkillManager==null)return;
   seen.Add(id);total+=Math.Max(0,Math.Min(10,chef.SkillManager.GetSkillLevel(SkillNames.Cooking)));count++;
  }
  public static bool CanChoose(RestaurantParty party,RestaurantMenuEntry entry)
  {
   if(party==null||party.Business==null||entry==null)return false;if(party.Business.PublicCommunity)return true;
   int total=0,count=0;List<ulong> seen=new List<ulong>();
   foreach(StaffData staff in party.Business.Employees)if(staff.Job==StaffJob.Chef)CountChef(party,staff.SimId,seen,ref total,ref count);
   BusinessSession session=Market.Session(party.Business,false);if(session!=null)foreach(RestaurantOwnerDuty duty in session.DiningDuties)if(duty.Active&&duty.Job==StaffJob.Chef)CountChef(party,duty.SimId,seen,ref total,ref count);
   return entry.RequiredSkill<=(count==0?0:total/count);
  }
  public static bool Quote(RestaurantParty party,RestaurantDiner diner,uint guid)
  {
   if(!RestaurantFlow.IsLive(party)||diner.Ordered||diner.Removed)return false;
   RestaurantMenuEntry entry=Find(guid);if(entry==null||!party.Business.RestaurantMenuGuids.Contains(guid)||!CanChoose(party,entry))return false;
   diner.WaterRequested=false;diner.FoodGuid=guid;diner.RecipeKey=entry.RecipeKey;diner.RequiredSkill=entry.RequiredSkill;diner.BaseWholesale=entry.BaseWholesale;
   diner.Price=Price(party,diner,entry);return true;
  }
  public static bool QuoteWater(RestaurantParty party,RestaurantDiner diner)
  {
   if(!RestaurantFlow.IsLive(party)||diner==null||diner.Ordered||diner.Removed||!RestaurantService.Handles(party))return false;
   diner.WaterRequested=true;diner.FoodGuid=1000;diner.RecipeKey=null;diner.Price=diner.RequiredSkill=diner.BaseWholesale=0;return true;
  }
#if GAME
  public static void ShowPreference(RestaurantParty p,RestaurantDiner d){
   if(p==null||!p.VisitorFlow||d==null||d.Sim==null||d.Sim.ThoughtBalloonManager==null)return;
   string favorite=Normalize(d.Sim.SimDescription.FavoriteFood.ToString());foreach(RestaurantMenuEntry entry in Included(p.Business))if(Normalize(entry.RecipeKey)==favorite){d.Sim.ThoughtBalloonManager.ShowBalloon(new Sims3.Gameplay.ThoughtBalloons.ThoughtBalloonManager.BalloonData(entry.Recipe.GetThumbnailKey(Sims3.SimIFace.ThumbnailSize.Large)));return;}
  }
#endif
  public static bool ChooseAutomatic(RestaurantParty party,RestaurantDiner diner,int chefSkill)
  {
   if(diner.FoodGuid!=0)return true;List<RestaurantMenuEntry> menu=new List<RestaurantMenuEntry>();foreach(RestaurantMenuEntry entry in Included(party.Business))if(CanChoose(party,entry))menu.Add(entry);if(menu.Count==0)return false;
   string favorite=diner.Sim==null?"":diner.Sim.SimDescription.FavoriteFood.ToString();
   foreach(RestaurantMenuEntry entry in menu)if(Normalize(entry.RecipeKey)==Normalize(favorite))return Quote(party,diner,entry.Guid);
   int start=RandomUtil.GetInt(0,menu.Count-1);
   return Quote(party,diner,menu[start].Guid);
  }
 }
}
