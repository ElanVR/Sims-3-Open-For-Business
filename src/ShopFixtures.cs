using System;
using Sims3.Gameplay.Interfaces;
using Elanvr.OpenForBusiness;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 // 0.39.3: TS2 full look of a produce bin (see ShopFixtures.SyncPile). Never kept across a load: the bin recreates it.
 // Clicks on the pile open the bin's own menu (Comprar, Reponer...), like a door hands over its velvet rope.
 [Persistable]public sealed class ProducePile:CommercialProp
 {
  [Persistable(false)]public ShopDisplay Owner;[Persistable(false)]public string Look;
  public override void OnStartup(){base.OnStartup();Bootstrap.Defer(delegate{if(!HasBeenDestroyed&&Owner==null)Destroy();});}
  public override List<InteractionObjectPair> GetAllInteractionsForActor(IActor s){return Owner!=null&&!Owner.HasBeenDestroyed?Owner.GetAllInteractionsForActor(s):new List<InteractionObjectPair>();}
 }
 [Persistable]public class ShopDisplay:GameObject,ISurface
 {
  [Persistable(false)]private SurfaceAddOn mSurface;
  [Persistable(false)]public ulong AnimationUser;
  // 0.39.3 produce bins: TS2 look of the last bulk "Abastecer ingredientes..." (oranges/apples/broccoli/carrots).
  public string ProduceLook;
  [Persistable(false)]public ProducePile Pile;
  public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);ShopStorage.Prepare(this);Bootstrap.Defer(delegate{if(!HasBeenDestroyed)ShopFixtures.Bind(this);});}
  public override void Destroy(){try{ShopStorage.Rescue(this);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("ShopDisplay.Destroy",ex);}base.Destroy();}
  public override void Dispose(){try{ShopStorage.Rescue(this);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("ShopDisplay.Dispose",ex);}base.Dispose();}
  public SurfacePair Surface{get{if(mSurface==null){mSurface=new SurfaceAddOn();foreach(Slot slot in GetContainmentSlots()){Vector3 position;float capacity;if(FixtureCatalog.TrySlot(this,slot,out position,out capacity)&&capacity<=1f)mSurface.AddSurface(slot,1.5f,360f,SurfaceType.Normal,SurfaceHeight.Counter,CarrySystemPutDownRule.Default,null);}}return new SurfacePair(mSurface,this);}}
  public SurfaceTypes GetSoundMaterial(uint index){return SurfaceTypes.wood;}
  public void SetSoundMaterial(uint index,SurfaceTypes material){}
  public override bool HandToolAllowPlacementInSlot(IGameObject obj,Slot slot,AdditionalSlotPlacementCheckResults checks){return base.HandToolAllowPlacementInSlot(obj,slot,checks)&&ShopFixtures.AllowPlacement(this,obj as GameObject,slot,checks);}
  public override void OnHandToolChildSlotted(IGameObject obj,Slot slot){base.OnHandToolChildSlotted(obj,slot);DisplayFood.Schedule();ShopFixtures.Schedule();}
  public override void OnHandToolChildUnslotted(IGameObject obj,Slot slot){base.OnHandToolChildUnslotted(obj,slot);DisplayFood.Schedule();}
 }
 [Persistable]public sealed class RefrigeratedDisplay:ShopDisplay{}
 [Persistable]public class ShopCounter:Counter
 {
  public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);}
  protected virtual string RootProduct{get{return "ElanvrOFBClubCounter";}}
  public override string GetSuiteInstanceName(){return RootProduct;}
  public override string GetSectionModelName(Section section){return section==Section.OutsideCorner?null:"ElanvrOFBCommercialCounter";}
  // Commercial counters provide cashier surfaces; they are not kitchen prep stations.
  // Like every TS3 counter, the top is reached from the front working slot
  // (RoutingSlotBase/RoutingSlotCorner, present in the club and loft RSLT). A
  // 1.5 m any-side radius let the cashier stop at an end of the counter, which
  // put the paired checkout spot on the counter itself (0.36.23).
  private static SurfaceAddOn sBaseSurface,sCornerSurface;
  public override SurfacePair Surface{get{bool corner=Section==Section.InsideCorner;SurfaceAddOn surface=corner?sCornerSurface:sBaseSurface;if(surface==null){surface=new SurfaceAddOn();Slot center=corner?Cabinetry.kContainmentSlotCenterCorner:Cabinetry.kContainmentSlotCenterBase;surface.AddSurface(center,new Slot[]{corner?Cabinetry.kRoutingSlotCorner:Cabinetry.kRoutingSlotBase},SurfaceType.Normal,SurfaceHeight.Counter,CarrySystemPutDownRule.Default,null);surface.AddSurface(center,new Slot[]{corner?Cabinetry.kRoutingSlotChildCorner:Cabinetry.kRoutingSlotChildBase},SurfaceType.Normal,SurfaceHeight.Counter,CarrySystemPutDownRule.Default,null,true);if(corner)sCornerSurface=surface;else sBaseSurface=surface;}return new SurfacePair(surface,this);}}
 }
 [Persistable]public sealed class ClubShopCounter:ShopCounter{}
 [Persistable]public sealed class LoftShopCounter:ShopCounter{protected override string RootProduct{get{return "ElanvrOFBLoftCounter";}}}
}
namespace Elanvr.OpenForBusiness
{
 public static class ShopFixtures
 {
  public static bool Fixture(GameObject obj){return obj is ShopDisplay||obj is ShopCounter;}
  public static bool AllowPlacement(ShopDisplay display,GameObject obj,Slot slot,AdditionalSlotPlacementCheckResults checks){bool allowed=!Produce(display)&&Fits(display,obj,slot);checks.CacheResult=false;if(allowed){checks.IgnoreSlotPlacementFlags=true;checks.IgnoreIntersectionCheck=true;}return allowed;}
  public static void Diagnose(Sims3.Gameplay.Core.Lot lot,System.Text.StringBuilder text){foreach(ShopDisplay display in lot.GetObjects<ShopDisplay>()){Slot[] slots=display.GetContainmentSlots();text.AppendLine("DISPLAY; id="+display.ObjectId+"; product="+(display.Product==null?"null":display.Product.ObjectInstanceName)+"; key="+(display.Product==null?"null":display.Product.ProductResourceKey.InstanceId.ToString("X16"))+"; name="+display.GetLocalizedName()+"; nativeSlots="+slots.Length);foreach(Slot slot in slots){Vector3 p;float capacity;bool known=FixtureCatalog.TrySlot(display,slot,out p,out capacity);Vector3 world=display.GetSlotPosition(slot);text.AppendLine("DISPLAY_SLOT; id="+display.ObjectId+"; slot="+((uint)slot).ToString("X8")+"; known="+known+"; capacity="+capacity+"; local="+p+"; world="+world+"; occupied="+(display.GetContainedObject(slot)!=null));}}}
  public static void Bind(GameObject obj){StockData bound=obj is ShopDisplay?null:Registry.StockFor(obj);if(bound!=null&&bound.BulkProduce&&!bound.Removed)Schedule();if(!(obj is ShopDisplay))return;if(Produce(obj))Schedule();if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is DisplayControl.Definition)obj.RemoveInteractionByType(new DisplayControl.Definition());obj.AddInteraction(new DisplayControl.Definition(false));obj.AddInteraction(new DisplayControl.Definition(true));if(Produce(obj))obj.AddInteraction(new DisplayControl.Definition(false,true));
#if GAME
   foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&(pair.InteractionDefinition is StorageControl.Definition||pair.InteractionDefinition is Browse.Definition))obj.RemoveInteractionByType(pair.InteractionDefinition);if(Produce(obj))ShopStorage.Bind((ShopDisplay)obj);
#endif
  }
  // ---- Produce stands and freezers (GazeEase = TS2 foodDisplayProduce, VeggiStuf = foodDisplayProduceCenter...). Since
  // 0.40.19 the goods are kept in the display's own inventory (ShopStorage); the display shows its TS2 full model, through a
  // ProducePile object placed over it, while there is anything inside. Nothing is placed on it by hand any more.
  public const ulong GazeEase=0xD5776B613C30B617UL,VeggiStuf=0x13993FB9F77B9468UL;
  public const ulong PoleAir=0xEF019F9ABC8ECB7CUL,FoodShrine=0x2B7456FF2CF04CDFUL,FoodTemple=0x592B3C14A105E40DUL;
  private static string PileLabel(GameObject obj){ShopDisplay display=obj as ShopDisplay;return display==null||display.Product==null?null:PileLabel(display.Product.ProductResourceKey.InstanceId);}
  public static string PileLabel(ulong product){switch(product){case GazeEase:return "GazeEase";case VeggiStuf:return "VeggiStuf";case PoleAir:return "PoleAir";case FoodShrine:return "FoodShrine";case FoodTemple:return "FoodTemple";}return null;}
  // Displays with a full model and an inventory.
  public static bool Produce(GameObject obj){return PileLabel(obj)!=null;}
  public static bool Cold(GameObject obj){return obj is RefrigeratedDisplay&&Produce(obj);}
  public static List<StockData> Bulk(ShopDisplay display){return ShopStorage.Stock(display);}
  // Units of earlier versions were hidden on the shelves.
  internal static void Show(GameObject obj){if(obj!=null&&!obj.HasBeenDestroyed&&(obj.GetHiddenFlags()&HiddenFlags.Model)!=0)obj.SetHiddenFlags(obj.GetHiddenFlags()&~HiddenFlags.Model);}
  internal static bool InBasket(StockData s){foreach(BusinessSession session in Market.Sessions)foreach(VisitData v in session.Customers)if(v.Basket!=null&&v.Basket.Contains(s))return true;return false;}
  public static string Look(ShopDisplay display,IngredientData data)
  {if(!Cold(display))return Look(data);foreach(string dairy in new[]{"Cheese","Egg","Burger Patty","Honey"})if(string.Equals(data.Key,dairy,StringComparison.OrdinalIgnoreCase))return "contentb";return "contenta";}
  public static string Look(IngredientData data)
  {string key=(data.Key??"").ToLowerInvariant();
   if(ItemTypes.IsOfType(data.Key,"Fruit"))foreach(string warm in new[]{"orange","lemon","peach","mango","pineapple","banana","apricot","tangerine","papaya"})if(key.Contains(warm))return "oranges";
   if(ItemTypes.IsOfType(data.Key,"Fruit"))return "apples";
   foreach(string root in new[]{"carrot","potato","onion","garlic","pumpkin","squash","melon","yam","turnip"})if(key.Contains(root))return "carrots";
   return "broccoli";}
  // TS2 full look: a ProducePile object (TS2 'produce' group of the full model, one per bin and look) placed exactly
  // over the bin while it has bulk stock on sale. The bin model itself is the 0.39.2 one.
  private static readonly List<ProducePile> sPiles=new List<ProducePile>();private static readonly List<string> sMissing=new List<string>();
  private static void DropPile(ProducePile pile){if(pile==null)return;sPiles.Remove(pile);pile.Owner=null;if(!pile.HasBeenDestroyed)pile.Destroy();}
  private static void SyncPile(ShopDisplay display,string look)
  {ProducePile pile=display.Pile;if(pile!=null&&(pile.HasBeenDestroyed||pile.Look!=look)){DropPile(pile);display.Pile=pile=null;Bootstrap.Trace("PRODUCE_PILE; bin="+display.ObjectId+"; look=none");}
   if(string.IsNullOrEmpty(look))return;
   if(pile==null){string name="ElanvrOFBProducePile"+PileLabel(display)+char.ToUpperInvariant(look[0])+look.Substring(1);if(sMissing.Contains(name))return;pile=CreatePile(name.Substring(9));
    if(pile==null){sMissing.Add(name);Bootstrap.Trace("PRODUCE_PILE_FAIL; bin="+display.ObjectId+"; name="+name);return;}pile.Owner=display;pile.Look=look;display.Pile=pile;sPiles.Add(pile);Bootstrap.Trace("PRODUCE_PILE; bin="+display.ObjectId+"; look="+look+"; pile="+pile.ObjectId);}
   if(!pile.InWorld||(pile.Position-display.Position).LengthSqr()>1e-6f||(pile.ForwardVector-display.ForwardVector).LengthSqr()>1e-6f){pile.SetPosition(display.Position);pile.SetForward(display.ForwardVector);if(!pile.InWorld)pile.AddToWorld();}}
  // By OBJD key (Elanvr.OpenForBusiness.Commercial.<label>.OBJD), like the bins themselves.
  public static ProducePile CreatePile(string label)
  {object o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(ResourceUtils.HashString64("Elanvr.OpenForBusiness.Commercial."+label+".OBJD"),0x319E4F1D,0));}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Trace("PRODUCE_PILE_CREATE; label="+label+"; error="+ex.Message);}
   ProducePile pile=o as ProducePile;if(pile==null){Bootstrap.Trace("PRODUCE_PILE_CREATE; label="+label+"; got="+(o==null?"null":o.GetType().FullName));GameObject g=o as GameObject;if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}return pile;}
  private static bool sPending;
  public static void Schedule(){if(sPending||!Bootstrap.Ready)return;sPending=true;BusinessBuildTools.Defer(delegate{sPending=false;Tick();});}
  public static void Tick()
  {
   if(!Bootstrap.Ready||Registry.Data==null||ModRemoval.InProgress)return;
   foreach(ProducePile pile in new List<ProducePile>(sPiles)){ShopDisplay owner=pile.Owner;if(owner==null||owner.HasBeenDestroyed||!owner.InWorld||owner.Pile!=pile){if(owner!=null&&owner.Pile==pile)owner.Pile=null;DropPile(pile);}}
   ShopStorage.Forget();foreach(ShopDisplay bin in Sims3.Gameplay.Queries.GetObjects<ShopDisplay>())Refresh(bin);
  }
  public static void Refresh(ShopDisplay display)
  {if(display==null||display.HasBeenDestroyed||!Produce(display))return;ShopStorage.Refresh(display);SyncPile(display,display.InWorld?display.ProduceLook:null);}
  // ---- 0.40.14 stands of an unowned community lot: always full, nobody has to load them. Each stand gets a look its
  // neighbours do not have yet and up to four products of that look; a sold unit comes back as soon as it is paid.
  // Whatever somebody placed by hand stays as it is (PublicRetail sells and replaces it).
  private const int Variety=4;private static readonly Dictionary<ulong,double> sSupplyWait=new Dictionary<ulong,double>();
  private static readonly string[] Looks={"broccoli","apples","carrots","oranges"},ColdLooks={"contenta","contentb"};
  // Units of a bin whose sale record is gone: invisible, they would only block it.
  public static void DropHidden(ShopDisplay bin)
  {foreach(GameObject obj in bin.GetContainedObjectList<GameObject>(bin.GetContainmentSlots())){Ingredient food=obj as Ingredient;if(food==null||food.HasBeenDestroyed||(food.GetHiddenFlags()&HiddenFlags.Model)==0)continue;StockData s=Registry.StockFor(food);if(s!=null&&!s.Removed)continue;food.UnParent();food.Destroy();}}
  // Everyday produce only: TS3 also files coffee beans, ginseng or licorice under "Vegetable". The first four that are
  // installed, sold in shops and small enough for the bin.
  private static string[] Everyday(ShopDisplay bin,string look)
  {if(Cold(bin))return bin.Product.ProductResourceKey.InstanceId==PoleAir?(look=="contentb"?new[]{"Burger Patty","Hot Dogs","Turkey","Steak"}:new[]{"Steak","Turkey","Hot Dogs","Burger Patty"}):look=="contentb"?new[]{"Cheese","Egg","Burger Patty","Tofu"}:new[]{"Steak","Hot Dogs","Turkey","Tofu"};
   return look=="broccoli"?new[]{"Lettuce","Tomato","Bell Pepper","Basil","Peppermint"}:look=="apples"?new[]{"Apple","Grapes","Cherries","Plum","Lime"}:look=="carrots"?new[]{"Potato","Onion","Garlic","Watermelon","Pumpkin"}:new[]{"Lime","Plantain","Pomelo","Plum","Apple","Grapes"};}
  private static List<IngredientData> Range(ShopDisplay bin,string look)
  {List<IngredientData> found=new List<IngredientData>();float room=0;foreach(Slot slot in bin.GetContainmentSlots()){Vector3 position;float capacity;if(FixtureCatalog.TrySlot(bin,slot,out position,out capacity)&&capacity<=1f&&capacity>room)room=capacity;}
   foreach(string key in Everyday(bin,look))foreach(IngredientData data in IngredientData.IngredientDataList){if(found.Count>=Variety)return found;if(!string.Equals(data.Key,key,StringComparison.OrdinalIgnoreCase)||data.IsAbstract||!data.CanBuyFromStore||!GameUtils.IsInstalled(data.RequiredCodeVersion)||found.Contains(data))continue;
    if(Cold(bin)){found.Add(data);continue;}
    Ingredient sample=Ingredient.Create(data);if(sample==null)continue;if(Math.Max(sample.Dimensions.x,sample.Dimensions.z)<=room+.02f)found.Add(data);sample.Destroy();}
   return found;}
  private static string NewLook(ShopDisplay bin)
  {string best=null;int least=int.MaxValue;foreach(string look in Cold(bin)?ColdLooks:Looks){int used=0;foreach(ShopDisplay other in bin.LotCurrent.GetObjects<ShopDisplay>())if(other!=bin&&other.ProduceLook==look&&Bulk(other).Count>0)used++;if(used<least){least=used;best=look;}}return best;}
  public static bool SupplyPublic(ShopDisplay bin)
  {if(bin is RefrigeratedDisplay&&!Produce(bin))return SupplyFridge((RefrigeratedDisplay)bin);
   if(!Produce(bin)||bin.HasBeenDestroyed||!bin.InWorld||bin.InUse||bin.AnimationUser!=0||!ClothingCommunity.Unowned(bin.LotCurrent))return false;
   BusinessData b=Registry.At(bin.LotCurrent);if(b!=null&&!b.PublicCommunity)return false;
   double wait;if(sSupplyWait.TryGetValue(bin.ObjectId.Value,out wait)&&Bootstrap.Now<wait&&wait-Bootstrap.Now<=60)return false;
   int target=0;foreach(Slot slot in bin.GetContainmentSlots()){Vector3 position;float capacity;if(FixtureCatalog.TrySlot(bin,slot,out position,out capacity)&&capacity<=1f)target++;}
   bool starved;bool done=ShopStorage.Supply(bin,target,delegate(string look){return Range(bin,look);},delegate{return NewLook(bin);},out starved);
   if(starved)sSupplyWait[bin.ObjectId.Value]=Bootstrap.Now+60;else if(done)sSupplyWait.Remove(bin.ObjectId.Value);return done;}
  // ---- 0.40.15 Decra-Chill of an unowned lot: only when nobody has put anything in it. One product per shelf, as ordinary
  // visible articles; PublicRetail replaces them after each sale.
  private static readonly string[] Chilled={"Cheese","Egg","Steak","Hot Dogs","Burger Patty","Tofu","Turkey"};
  // Nothing inside and no article of it waiting to be replaced or in somebody's basket.
  private static bool Empty(ShopDisplay display)
  {foreach(Slot slot in display.GetContainmentSlots())if(display.GetContainedObject(slot)!=null)return false;foreach(StockData s in Registry.Data.Stock)if(!s.Removed&&s.Parent==display)return false;return true;}
  private static bool SupplyFridge(RefrigeratedDisplay display)
  {if(display.HasBeenDestroyed||!display.InWorld||display.Product==null||display.InUse||display.AnimationUser!=0||!ClothingCommunity.Unowned(display.LotCurrent)||!Empty(display))return false;
   BusinessData b=Registry.At(display.LotCurrent);if(b!=null&&!b.PublicCommunity)return false;
   double wait;if(sSupplyWait.TryGetValue(display.ObjectId.Value,out wait)&&Bootstrap.Now<wait&&wait-Bootstrap.Now<=60)return false;
   sSupplyWait[display.ObjectId.Value]=Bootstrap.Now+60;b=ClothingCommunity.EnsureRetail(display.LotCurrent);if(b==null)return false;
   List<IngredientData> foods=new List<IngredientData>();string[] keys=Chilled;int others=0,count=0;
   foreach(RefrigeratedDisplay other in display.LotCurrent.GetObjects<RefrigeratedDisplay>())if(other!=display&&!Empty(other))others++;
   for(int i=0;i<keys.Length;i++){string key=keys[(i+others*3)%keys.Length];foreach(IngredientData data in IngredientData.IngredientDataList)if(string.Equals(data.Key,key,StringComparison.OrdinalIgnoreCase)&&!data.IsAbstract&&data.CanBuyFromStore&&GameUtils.IsInstalled(data.RequiredCodeVersion)){foods.Add(data);break;}}
   if(foods.Count==0)return false;
   List<int> levels=new List<int>(),columns=new List<int>();Vector3 position;float capacity;
   foreach(Slot slot in display.GetContainmentSlots())if(FixtureCatalog.TrySlot(display,slot,out position,out capacity)&&capacity<=.4f){int y=(int)Math.Round(position.y*10),x=(int)Math.Round(position.x*10);if(!levels.Contains(y))levels.Add(y);if(!columns.Contains(x))columns.Add(x);}
   foreach(Slot slot in display.GetContainmentSlots()){if(!FixtureCatalog.TrySlot(display,slot,out position,out capacity)||capacity>.4f)continue;
    int shelf=levels.Count>1?levels.IndexOf((int)Math.Round(position.y*10)):columns.IndexOf((int)Math.Round(position.x*10));
    for(int i=0;i<foods.Count;i++)if(Chill(display,b,slot,foods[(shelf+i)%foods.Count])){count++;break;}}
   Bootstrap.Trace("FRIDGE_PUBLIC_FILL; lot="+b.LotId+"; display="+display.ObjectId+"; product="+display.Product.ObjectInstanceName+"; shelves="+Math.Max(levels.Count>1?levels.Count:0,levels.Count>1?0:columns.Count)+"; units="+count);return count>0;}
  private static bool Chill(ShopDisplay display,BusinessData b,Slot slot,IngredientData data)
  {Ingredient food=Ingredient.Create(data);if(food==null)return false;StockData stock=null;
   try{if(!Fits(display,food,slot)||!food.ParentToSlot(display,slot))return false;food.AddToWorld();stock=Market.Mark(b,food);if(stock==null)return false;stock.TownStock=true;Bootstrap.Bind(food);Market.EnsurePublicTemplate(stock);return true;}
   finally{if(stock==null&&!food.HasBeenDestroyed)food.Destroy();}}
  // The town takes its own food out of a display: the lot changes hands, the mod is removed, or somebody is about to
  // furnish the lot (what they place then stays alone; a display still empty afterwards is filled again).
  public static void DropTown(ShopDisplay display)
  {bool produce=Produce(display);if(!produce&&!(display is RefrigeratedDisplay))return;int gone=0;
   foreach(StockData s in new List<StockData>(Registry.Data.Stock)){if(s.Removed||s.Stored||s.Parent!=display||!(s.TownStock||produce&&s.BulkProduce)||InBasket(s)||PublicRetail.Pending(s))continue;
    GameObject food=s.Available&&s.Display.Parent==display?s.Display:null;Market.RemoveStock(s);if(food!=null&&!food.HasBeenDestroyed){food.UnParent();food.Destroy();}gone++;}
   if(produce){gone+=ShopStorage.DropTown(display);DropHidden(display);Refresh(display);}sSupplyWait.Remove(display.ObjectId.Value);if(gone>0)Bootstrap.Trace("TOWN_FOOD_REMOVED; display="+display.ObjectId+"; units="+gone);}
  private static ulong sEditedLot;
  // Called while Buy/Build mode is open (null when it closes): once per lot, before anything is placed.
  public static void Furnishing(Sims3.Gameplay.Core.Lot lot)
  {ulong id=lot==null?0:lot.LotId;if(id==sEditedLot)return;sEditedLot=id;if(lot==null||Registry.Data==null||ModRemoval.InProgress||!ClothingCommunity.Unowned(lot))return;BusinessData b=Registry.At(lot);if(b==null||!b.PublicCommunity)return;foreach(ShopDisplay display in lot.GetObjects<ShopDisplay>())DropTown(display);}
  // "Reponer" on a hand-placed ingredient (mode 1): buys the same ingredient wholesale, like "Abastecer", and puts it back
  // through the normal restock (the new unit passes through the worker's inventory, where Market.Restock takes crafted
  // products from). False when the product is not an ingredient: the caller keeps the generic restock.
  public static bool IsIngredient(StockData s){return IngredientOf(s)!=null;}
  private static IngredientData IngredientOf(StockData s){return s==null||!s.Manufactured||s.BulkProduce?null:IngredientNamed(s.Name);}
  internal static IngredientData IngredientNamed(string name){if(String.IsNullOrEmpty(name))return null;foreach(IngredientData d in IngredientData.NameToDataMap.Values)if(d!=null&&d.Name==name)return d;return null;}
  // 0.39.4: a sold ingredient (bulk bin unit no longer in a basket, or hand-placed) that the owner can buy again now.
  // Staff, the manager and automatic restock use it: before, they only restocked ingredients found in an inventory.
  public static bool Wholesale(StockData s)
  {if(s==null||s.Removed||!s.SoldOut||!s.Manufactured)return false;if(s.Stored){bool lacking;return IngredientNamed(s.Name)!=null&&ShopStorage.Restockable(s,null,out lacking);}if(s.Sign==null||s.Sign.HasBeenDestroyed)return false;IngredientData d=s.BulkProduce?IngredientNamed(s.Name):IngredientOf(s);if(d==null||s.BulkProduce&&InBasket(s))return false;
   BusinessData b=Registry.ForStock(s);Household owner=b==null?null:Registry.Household(b);return owner!=null&&owner.FamilyFunds>=d.Price;}
  // 0.39.7: "Reponer" greys out ("Fondos insuficientes.") when the owner cannot pay the wholesale price of a sold
  // ingredient: a hand-placed one, or the ingredient a produce bin is loaded with.
  public static bool ShortOfFunds(StockData s)
  {IngredientData d=s==null?null:s.BulkProduce?IngredientNamed(s.Name):IngredientOf(s);if(d==null)return false;BusinessData b=Registry.ForStock(s);Household owner=b==null?null:Registry.Household(b);return owner!=null&&owner.FamilyFunds<d.Price;}
  public static bool RestockIngredient(StockData s,Sim worker)
  {IngredientData data=IngredientOf(s);BusinessData b=Registry.ForStock(s);Household owner=b==null?null:Registry.Household(b);
   if(data==null||owner==null||worker==null||s.Removed||!s.SoldOut||owner.FamilyFunds<data.Price||!Registry.Owns(worker,b)&&b.Employee(worker.SimDescription.SimDescriptionId)==null||!Market.OwnsBusinessProperty(b))return false;
   Sims3.Gameplay.Objects.FoodObjects.Ingredient food=Sims3.Gameplay.Objects.FoodObjects.Ingredient.Create(data);if(food==null)return false;bool done=false;string why="";
   // 0.39.4: the new unit goes straight from the wholesaler to its place. Passing it through the worker's inventory
   // (Market.Restock) worked for the owner but an employee's restock always failed there.
   try{if(Market.PlaceStock(s,food)){if(s.Sign!=null&&!s.Sign.HasBeenDestroyed)s.Sign.Destroy();s.Sign=null;s.Display=food;s.SoldOut=false;s.Value=Math.Max(1,food.Value);done=true;
     owner.ModifyFamilyFunds(-data.Price);b.StockExpenses+=data.Price;s.BoughtWholesale=true;s.WholesalePurchaseCost=data.Price;b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Reposición: {0}",data.Name),-data.Price);
     TalentBadges.Completed(worker,BadgeKind.Restock);Bootstrap.Bind(food);}
    else why=Why(s,worker,food);
   }finally{if(!done&&!food.HasBeenDestroyed)food.Destroy();}
   Bootstrap.Trace("PRODUCE_MANUAL_RESTOCK; product="+s.Name+"; done="+done+"; cost="+(done?data.Price:0)+(done?"":"; why="+why));return done;}
  // Diagnostic only: the first Market.Restock condition a failed ingredient restock did not meet.
  private static string Why(StockData s,Sim worker,GameObject obj)
  {BusinessData b=Registry.ForStock(s);if(b==null)return "business";if(s.Removed)return "removed";if(!s.SoldOut)return "notSoldOut";if(worker==null)return "worker";
   if(!Registry.Owns(worker,b)&&b.Employee(worker.SimDescription.SimDescriptionId)==null)return "notStaff";if(!Market.OwnsBusinessProperty(b))return "property";
   if(FoodRestock.Applies(s))return "foodApplies";if(obj==null||obj.HasBeenDestroyed)return "itemGone";if(!Market.CanMark(obj))return "canMark";if(obj.UseCount>0)return "inUse";if(s.Name!=obj.CatalogName)return "name="+obj.CatalogName;if(Registry.StockFor(obj)!=null)return "marked";
   if(s.Parent==null)return "noParent";if(s.Parent.HasBeenDestroyed)return "parentGone";if(s.Parent.LotCurrent!=Registry.Lot(b))return "parentLot";GameObject held=s.Parent.GetContainedObject(s.ParentSlot) as GameObject;
   return "slot="+(held==null?"free":held==s.Sign?"sign":held.GetType().Name)+"; signIn="+(s.Sign!=null&&s.Sign.InWorld)+"; parent="+s.Parent.GetType().Name+"; workerOnLot="+(worker.LotCurrent==Registry.Lot(b));}
  public static bool Fits(ShopDisplay display,GameObject obj,Slot slot)
  {
   if(obj==null||obj==display)return false;bool cube=obj is ShopDisplay&&obj.Product!=null&&obj.Product.ProductResourceKey.InstanceId==0x869450294DC4E167UL;bool tray=obj is ShopDisplay&&obj.Product!=null&&obj.Product.ProductResourceKey.InstanceId==0xB0AD40D787552ECBUL;if(Fixture(obj)&&!cube&&!tray)return false;
   GameObject occupant=display.GetContainedObject(slot)as GameObject;if(occupant!=null&&occupant!=obj)return false;
   Vector3 position;float capacity;if(!FixtureCatalog.TrySlot(display,slot,out position,out capacity))return false;
   if(cube!=(capacity>1f))return false;Vector3 dimensions=obj.Dimensions;if(Math.Max(dimensions.x,dimensions.z)>capacity+.02f)return false;
   foreach(Slot other in display.GetContainmentSlots()){GameObject content=display.GetContainedObject(other)as GameObject;if(content==null||content==obj)continue;Vector3 otherPosition;float ignored;if(!FixtureCatalog.TrySlot(display,other,out otherPosition,out ignored))continue;float dx=Math.Abs(position.x-otherPosition.x),dz=Math.Abs(position.z-otherPosition.z);if(Math.Abs(position.y-otherPosition.y)<.08f&&dx<(dimensions.x+content.Dimensions.x)*.5f-.01f&&dz<(dimensions.z+content.Dimensions.z)*.5f-.01f)return false;}
   return true;
  }
 }
 public sealed class DisplayControl:ImmediateInteraction<Sim,GameObject>
 {
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,DisplayControl>
  {
   public bool Mark,Restock;public Definition(){}public Definition(bool mark){Mark=mark;}public Definition(bool mark,bool restock){Mark=mark;Restock=restock;}
   protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){return Restock?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Reponer"):Mark?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Poner contenido a la venta"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Abastecer ingredientes...");}
   protected override bool Test(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(a,t,auto))return TestHere(a,t,auto,ref tip);}private bool TestHere(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip){BusinessData b=Registry.At(t.LotCurrent);if(auto||a==null||b==null)return false;ShopDisplay bin=t as ShopDisplay;bool produce=ShopFixtures.Produce(bin);
    if(Restock){if(!produce||(!Registry.Owns(a,b)&&b.Employee(a.SimDescription.SimDescriptionId)==null))return false;bool lacking;if(Next(bin,a,out lacking)!=null)return true;if(lacking)tip=delegate{return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fondos insuficientes.");};return false;}
    if(!Registry.Owns(a,b))return false;if(!produce)return true;if(Mark)return ShopStorage.Unsold(bin);
    if(ShopStorage.Room(bin)>0)return true;tip=delegate{return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está lleno: caben {0} artículos.",ShopStorage.Capacity);};return false;}
  }
  // The first sold unit this Sim can replace now; its trip restocks every other one of the display.
  private static StockData Next(ShopDisplay bin,Sim worker,out bool shortOfFunds)
  {shortOfFunds=false;foreach(StockData s in ShopStorage.Stock(bin)){bool lacking;if(ShopStorage.Restockable(s,worker,out lacking))return s;shortOfFunds|=lacking;}return null;}
  protected override bool Run()
  {if(BusinessTravel.Defer(Actor,Target,InteractionDefinition,Autonomous))return true;
   Definition def=InteractionDefinition as Definition;ShopDisplay display=Target as ShopDisplay;BusinessData b=Registry.At(Target.LotCurrent);if(def==null||display==null||b==null)return false;bool produce=ShopFixtures.Produce(display);
   if(def.Restock){bool lacking;StockData sold=Next(display,Actor,out lacking);return sold!=null&&Actor.InteractionQueue.Add(new RestockItem.Definition(sold).CreateInstance(display,Actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));}
   if(!Registry.Owns(Actor,b))return false;
   if(def.Mark){if(produce)return ShopStorage.MarkAll(display,b)>0;foreach(GameObject obj in Target.GetContainedObjectList<GameObject>(Target.GetContainmentSlots()))if(!ShopFixtures.Fixture(obj)&&Registry.StockFor(obj)==null)Market.Mark(b,obj);DisplayFood.Schedule();return true;}
   List<IngredientData> goods=new List<IngredientData>();foreach(IngredientData data in IngredientData.IngredientDataList)if(!data.IsAbstract&&data.CanBuyFromStore&&GameUtils.IsInstalled(data.RequiredCodeVersion)&&!goods.Contains(data)&&(!produce||ShopFixtures.Cold(display)||ItemTypes.IsOfType(data.Key,"Fruit")||ItemTypes.IsOfType(data.Key,"Vegetable")))goods.Add(data);
   int room=0;if(produce)room=ShopStorage.Room(display);else foreach(Slot slot in display.GetContainmentSlots()){Vector3 position;float capacity;if(display.GetContainedObject(slot)==null&&FixtureCatalog.TrySlot(display,slot,out position,out capacity)&&capacity<=1f)room++;}
   Sim actor=Actor;return ShopStorage.OpenSupply(display,actor,Registry.Household(b),room,goods,delegate(Dictionary<IngredientData,int> order){
    if(!Bootstrap.Ready||!Registry.Owns(actor,b)||display.LotCurrent!=Registry.Lot(b))return;if(produce)ShopStorage.Buy(display,b,order);else foreach(KeyValuePair<IngredientData,int> line in order)for(int n=0;n<line.Value;n++)if(!Shelve(display,b,line.Key))break;});
  }
  // The open shelves keep showing each article in its place, on sale from the start.
  private static bool Shelve(ShopDisplay display,BusinessData b,IngredientData selected)
  {
   Household owner=Registry.Household(b);if(owner==null||owner.FamilyFunds<selected.Price)return false;Ingredient food=Ingredient.Create(selected);if(food==null)return false;bool placed=false;
   try{foreach(Slot slot in display.GetContainmentSlots())if(display.GetContainedObject(slot)==null&&ShopFixtures.Fits(display,food,slot)&&food.ParentToSlot(display,slot)){food.AddToWorld();placed=true;break;}if(!placed)return false;StockData stock=Market.Mark(b,food);if(stock==null)return false;owner.ModifyFamilyFunds(-selected.Price);b.StockExpenses+=selected.Price;stock.BoughtWholesale=true;stock.WholesalePurchaseCost=selected.Price;b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Abastecer: {0}",selected.Name),-selected.Price);Bootstrap.Bind(food);return true;}finally{if(Registry.StockFor(food)==null&&!food.HasBeenDestroyed)food.Destroy();}
  }
 }
}
