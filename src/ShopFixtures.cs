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
  public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);Bootstrap.Defer(delegate{if(!HasBeenDestroyed)ShopFixtures.Bind(this);});}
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
  public static bool AllowPlacement(ShopDisplay display,GameObject obj,Slot slot,AdditionalSlotPlacementCheckResults checks){bool allowed=!(Produce(display)&&Bulk(display).Count>0)&&Fits(display,obj,slot);checks.CacheResult=false;if(allowed){checks.IgnoreSlotPlacementFlags=true;checks.IgnoreIntersectionCheck=true;}return allowed;}
  public static void Diagnose(Sims3.Gameplay.Core.Lot lot,System.Text.StringBuilder text){foreach(ShopDisplay display in lot.GetObjects<ShopDisplay>()){Slot[] slots=display.GetContainmentSlots();text.AppendLine("DISPLAY; id="+display.ObjectId+"; product="+(display.Product==null?"null":display.Product.ObjectInstanceName)+"; key="+(display.Product==null?"null":display.Product.ProductResourceKey.InstanceId.ToString("X16"))+"; name="+display.GetLocalizedName()+"; nativeSlots="+slots.Length);foreach(Slot slot in slots){Vector3 p;float capacity;bool known=FixtureCatalog.TrySlot(display,slot,out p,out capacity);Vector3 world=display.GetSlotPosition(slot);text.AppendLine("DISPLAY_SLOT; id="+display.ObjectId+"; slot="+((uint)slot).ToString("X8")+"; known="+known+"; capacity="+capacity+"; local="+p+"; world="+world+"; occupied="+(display.GetContainedObject(slot)!=null));}}}
  public static void Bind(GameObject obj){StockData bound=obj is ShopDisplay?null:Registry.StockFor(obj);if(bound!=null&&bound.BulkProduce&&!bound.Removed){if(obj is RestockSign||obj.Parent is ShopDisplay)Hide(obj);else Show(obj);Schedule();}if(!(obj is ShopDisplay))return;if(Produce(obj))Schedule();if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is DisplayControl.Definition)obj.RemoveInteractionByType(new DisplayControl.Definition());obj.AddInteraction(new DisplayControl.Definition(false));obj.AddInteraction(new DisplayControl.Definition(true));if(Produce(obj))obj.AddInteraction(new DisplayControl.Definition(false,true));}
  // ---- 0.39.3 produce bins (GazeEase = TS2 foodDisplayProduce, VeggiStuf = foodDisplayProduceCenter), two modes ----
  // Manual: 21 small containment slots, each item placed by hand is its own stock (Poner contenido a la venta).
  // Bulk: "Abastecer ingredientes..." on an EMPTY bin fills every slot with one fruit/vegetable; the units stay real
  // stock objects (purchase, basket, sold-out sign, restock and accounting unchanged) but are hidden, and the bin
  // shows the TS2 full model through a ProducePile object placed over it. Manual placement is closed while any bulk
  // stock exists; when the last unit is sold the bin is released (empty model, Abastecer and manual slots again).
  public const ulong GazeEase=0xD5776B613C30B617UL,VeggiStuf=0x13993FB9F77B9468UL;
  public static bool Produce(GameObject obj){ShopDisplay display=obj as ShopDisplay;if(display==null||display.Product==null)return false;ulong key=display.Product.ProductResourceKey.InstanceId;return key==GazeEase||key==VeggiStuf;}
  private static ShopDisplay Bin(StockData s){if(s==null||s.Removed||!s.BulkProduce)return null;if(s.Available&&s.Display.Parent is ShopDisplay)return (ShopDisplay)s.Display.Parent;return s.Parent as ShopDisplay;}
  public static List<StockData> Bulk(ShopDisplay display){List<StockData> list=new List<StockData>();if(display!=null&&Registry.Data!=null)foreach(StockData s in Registry.Data.Stock)if(Bin(s)==display)list.Add(s);return list;}
  public static bool Manual(ShopDisplay display){foreach(GameObject obj in display.GetContainedObjectList<GameObject>(display.GetContainmentSlots())){StockData s=Registry.StockFor(obj);if(s==null||!s.BulkProduce)return true;}return false;}
  // A unit leaving the bin (customer basket, inventory) must be visible again.
  private static void Show(GameObject obj){if(obj!=null&&!obj.HasBeenDestroyed&&(obj.GetHiddenFlags()&HiddenFlags.Model)!=0)obj.SetHiddenFlags(obj.GetHiddenFlags()&~HiddenFlags.Model);}
  private static void Hide(GameObject obj){if(obj!=null&&!obj.HasBeenDestroyed&&obj.InWorld&&(obj.GetHiddenFlags()&HiddenFlags.Model)==0)obj.SetHiddenFlags(obj.GetHiddenFlags()|HiddenFlags.Model);}
  internal static bool InBasket(StockData s){foreach(BusinessSession session in Market.Sessions)foreach(VisitData v in session.Customers)if(v.Basket!=null&&v.Basket.Contains(s))return true;return false;}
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
   if(pile==null){string name="ElanvrOFBProducePile"+(display.Product.ProductResourceKey.InstanceId==GazeEase?"GazeEase":"VeggiStuf")+char.ToUpperInvariant(look[0])+look.Substring(1);if(sMissing.Contains(name))return;pile=CreatePile(name.Substring(9));
    if(pile==null){sMissing.Add(name);Bootstrap.Trace("PRODUCE_PILE_FAIL; bin="+display.ObjectId+"; name="+name);return;}pile.Owner=display;pile.Look=look;display.Pile=pile;sPiles.Add(pile);Bootstrap.Trace("PRODUCE_PILE; bin="+display.ObjectId+"; look="+look+"; pile="+pile.ObjectId);}
   if(!pile.InWorld||(pile.Position-display.Position).LengthSqr()>1e-6f||(pile.ForwardVector-display.ForwardVector).LengthSqr()>1e-6f){pile.SetPosition(display.Position);pile.SetForward(display.ForwardVector);if(!pile.InWorld)pile.AddToWorld();}}
  // By OBJD key (Elanvr.OpenForBusiness.Commercial.<label>.OBJD), like the bins themselves.
  public static ProducePile CreatePile(string label)
  {object o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(ResourceUtils.HashString64("Elanvr.OpenForBusiness.Commercial."+label+".OBJD"),0x319E4F1D,0));}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Trace("PRODUCE_PILE_CREATE; label="+label+"; error="+ex.Message);}
   ProducePile pile=o as ProducePile;if(pile==null){Bootstrap.Trace("PRODUCE_PILE_CREATE; label="+label+"; got="+(o==null?"null":o.GetType().FullName));GameObject g=o as GameObject;if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}return pile;}
  private static bool sPending;
  public static void Schedule(){if(sPending||!Bootstrap.Ready)return;sPending=true;BusinessBuildTools.Defer(delegate{sPending=false;Tick();});}
  public static void Tick(){if(!Bootstrap.Ready||Registry.Data==null)return;foreach(ProducePile pile in new List<ProducePile>(sPiles)){ShopDisplay owner=pile.Owner;if(owner==null||owner.HasBeenDestroyed||!owner.InWorld||owner.Pile!=pile){if(owner!=null&&owner.Pile==pile)owner.Pile=null;DropPile(pile);}}List<ShopDisplay> bins=new List<ShopDisplay>();foreach(StockData s in Registry.Data.Stock){ShopDisplay bin=Bin(s);if(bin!=null&&!bins.Contains(bin))bins.Add(bin);}foreach(ShopDisplay bin in bins)Refresh(bin);}
  public static void Refresh(ShopDisplay display)
  {if(display==null||display.HasBeenDestroyed||!Produce(display))return;List<StockData> bulk=Bulk(display);int available=0;foreach(StockData s in bulk)if(s.Available)available++;
   if(bulk.Count>0&&available==0){int released=0;foreach(StockData s in bulk)if(!InBasket(s)){Market.RemoveStock(s);released++;}if(released>0)Bootstrap.Trace("PRODUCE_BULK_RELEASED; bin="+display.ObjectId+"; released="+released);}
   foreach(StockData s in bulk)if(!s.Removed){Hide(s.Display);Hide(s.Sign);}
   foreach(BusinessSession session in Market.Sessions)foreach(VisitData v in session.Customers)if(v.BasketItems!=null)foreach(BasketItem unit in v.BasketItems)if(unit!=null&&unit.Stock!=null&&unit.Stock.BulkProduce)Show(unit.Object);
   // The hidden units cannot be clicked: the bin itself offers "Comprar" for its next available unit.
   StockData next=null;foreach(StockData s in bulk)if(s.Available&&!s.Removed){next=s;break;}
   Browse.Definition offered=null;if(display.Interactions!=null)foreach(InteractionObjectPair pair in display.Interactions){Browse.Definition d=pair.InteractionDefinition as Browse.Definition;if(d!=null)offered=d;}
   if(offered==null||offered.Stock!=next){display.RemoveInteractionByType(Browse.Singleton);if(next!=null)display.AddInteraction(new Browse.Definition(next));}
   SyncPile(display,available>0&&display.InWorld?display.ProduceLook:null);}
  public static int Fill(ShopDisplay display,BusinessData b,IngredientData selected)
  {Household owner=Registry.Household(b);if(owner==null)return 0;int count=0,cost=0;
   foreach(StockData old in Bulk(display))if(!InBasket(old))Market.RemoveStock(old);
   count=FillSlots(display,b,selected,new List<Slot>(),ref cost);
   if(count>0){display.ProduceLook=Look(selected);b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Abastecer: {0}",selected.Name),-cost);}
   Refresh(display);Bootstrap.Trace("PRODUCE_BULK_FILL; bin="+display.ObjectId+"; ingredient="+selected.Key+"; look="+display.ProduceLook+"; units="+count+"; cost="+cost);return count;}
  // Buys one unit of the ingredient for each free slot (the wholesale purchase of "Abastecer"); slots in skip stay free.
  private static int FillSlots(ShopDisplay display,BusinessData b,IngredientData selected,List<Slot> skip,ref int cost)
  {Household owner=Registry.Household(b);if(owner==null)return 0;int count=0;
   foreach(Slot slot in display.GetContainmentSlots()){if(owner.FamilyFunds<selected.Price)break;if(display.GetContainedObject(slot)!=null||skip.Contains(slot))continue;Vector3 position;float capacity;if(!FixtureCatalog.TrySlot(display,slot,out position,out capacity)||capacity>1f)continue;
    Ingredient food=Ingredient.Create(selected);if(food==null)break;StockData stock=null;
    try{if(Math.Max(food.Dimensions.x,food.Dimensions.z)>capacity+.02f||!food.ParentToSlot(display,slot))continue;food.AddToWorld();stock=Market.Mark(b,food);if(stock==null)continue;
     stock.BulkProduce=true;stock.Parent=display;stock.ParentSlot=slot;owner.ModifyFamilyFunds(-selected.Price);b.StockExpenses+=selected.Price;stock.BoughtWholesale=true;stock.WholesalePurchaseCost=selected.Price;cost+=selected.Price;count++;Hide(food);Bootstrap.Bind(food);}
    finally{if(stock==null&&!food.HasBeenDestroyed)food.Destroy();}}
   return count;}
  // "Reponer" on a bin loaded through "Abastecer": ingredients count as crafted objects in TS3, so the generic restock
  // would look for that exact ingredient in the worker's inventory. The bin instead buys the same ingredient again,
  // wholesale, for every sold unit no longer in a customer's basket.
  // "Reponer" on a hand-placed ingredient (mode 1): buys the same ingredient wholesale, like "Abastecer", and puts it back
  // through the normal restock (the new unit passes through the worker's inventory, where Market.Restock takes crafted
  // products from). False when the product is not an ingredient: the caller keeps the generic restock.
  public static bool IsIngredient(StockData s){return IngredientOf(s)!=null;}
  private static IngredientData IngredientOf(StockData s){return s==null||!s.Manufactured||s.BulkProduce?null:IngredientNamed(s.Name);}
  private static IngredientData IngredientNamed(string name){if(String.IsNullOrEmpty(name))return null;foreach(IngredientData d in IngredientData.NameToDataMap.Values)if(d!=null&&d.Name==name)return d;return null;}
  // 0.39.4: a sold ingredient (bulk bin unit no longer in a basket, or hand-placed) that the owner can buy again now.
  // Staff, the manager and automatic restock use it: before, they only restocked ingredients found in an inventory.
  public static bool Wholesale(StockData s)
  {if(s==null||s.Removed||!s.SoldOut||!s.Manufactured||s.Sign==null||s.Sign.HasBeenDestroyed)return false;IngredientData d=s.BulkProduce?IngredientNamed(s.Name):IngredientOf(s);if(d==null||s.BulkProduce&&InBasket(s))return false;
   BusinessData b=Registry.ForStock(s);Household owner=b==null?null:Registry.Household(b);return owner!=null&&owner.FamilyFunds>=d.Price;}
  // 0.39.7: "Reponer" greys out ("Fondos insuficientes.") when the owner cannot pay the wholesale price of a sold
  // ingredient: a hand-placed one, or the ingredient a produce bin is loaded with.
  public static bool ShortOfFunds(StockData s)
  {IngredientData d=s==null?null:s.BulkProduce?IngredientNamed(s.Name):IngredientOf(s);if(d==null)return false;BusinessData b=Registry.ForStock(s);Household owner=b==null?null:Registry.Household(b);return owner!=null&&owner.FamilyFunds<d.Price;}
  public static bool ShortOfFunds(ShopDisplay bin)
  {foreach(StockData s in Bulk(bin)){Ingredient food=s.Display as Ingredient;if(food!=null&&!food.HasBeenDestroyed){BusinessData b=Registry.ForStock(s);Household owner=b==null?null:Registry.Household(b);return owner!=null&&owner.FamilyFunds<food.Data.Price;}}
   foreach(StockData s in Bulk(bin))if(s.SoldOut)return ShortOfFunds(s);return false;}
  public static bool RestockIngredient(StockData s,Sim worker)
  {IngredientData data=IngredientOf(s);BusinessData b=Registry.ForStock(s);Household owner=b==null?null:Registry.Household(b);
   if(data==null||owner==null||worker==null||s.Removed||!s.SoldOut||owner.FamilyFunds<data.Price||!Registry.Owns(worker,b)&&b.Employee(worker.SimDescription.SimDescriptionId)==null||!Market.OwnsBusinessProperty(b))return false;
   Sims3.Gameplay.Objects.FoodObjects.Ingredient food=Sims3.Gameplay.Objects.FoodObjects.Ingredient.Create(data);if(food==null)return false;bool done=false;string why="";
   // 0.39.4: the new unit goes straight from the wholesaler to its place. Passing it through the worker's inventory
   // (Market.Restock) worked for the owner but an employee's restock always failed there.
   try{if(Market.PlaceStock(s,food)){if(s.Sign!=null&&!s.Sign.HasBeenDestroyed)s.Sign.Destroy();s.Sign=null;s.Display=food;s.SoldOut=false;done=true;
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
  public static int RestockBulk(ShopDisplay display,Sim worker)
  {BusinessData b=display==null?null:Registry.ForStock(Bulk(display).Count==0?null:Bulk(display)[0]);if(b==null)return 0;
   IngredientData selected=null;List<StockData> sold=new List<StockData>();List<Slot> held=new List<Slot>();
   foreach(StockData s in Bulk(display)){Ingredient food=s.Display as Ingredient;if(selected==null&&food!=null&&!food.HasBeenDestroyed)selected=food.Data;if(!s.SoldOut)continue;if(InBasket(s))held.Add(s.ParentSlot);else sold.Add(s);}
   if(selected==null&&sold.Count>0)selected=IngredientNamed(sold[0].Name);
   Household payer=Registry.Household(b);if(selected!=null&&(payer==null||payer.FamilyFunds<selected.Price)){Bootstrap.Trace("PRODUCE_BULK_RESTOCK; bin="+display.ObjectId+"; units=0; funds=short");return 0;}
   if(selected==null||sold.Count==0){Bootstrap.Trace("PRODUCE_BULK_RESTOCK; bin="+display.ObjectId+"; units=0; sold="+sold.Count+"; ingredient="+(selected==null?"none":selected.Key));return 0;}
   foreach(StockData s in sold){if(s.Sign!=null&&!s.Sign.HasBeenDestroyed){s.Sign.UnParent();s.Sign.RemoveFromWorld();}Market.RemoveStock(s);}
   int cost=0,count=FillSlots(display,b,selected,held,ref cost);
   if(count>0){b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Reposición: {0}",selected.Name),-cost);if(worker!=null)TalentBadges.Completed(worker,BadgeKind.Restock);}
   Refresh(display);Bootstrap.Trace("PRODUCE_BULK_RESTOCK; bin="+display.ObjectId+"; units="+count+"; sold="+sold.Count+"; held="+held.Count+"; cost="+cost);return count;}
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
   protected override bool Test(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(a,t,auto))return TestHere(a,t,auto,ref tip);}private bool TestHere(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip){BusinessData b=Registry.At(t.LotCurrent);if(auto||a==null||b==null)return false;ShopDisplay bin=t as ShopDisplay;
    if(Restock){if(!ShopFixtures.Produce(bin)||(!Registry.Owns(a,b)&&b.Employee(a.SimDescription.SimDescriptionId)==null))return false;foreach(StockData s in ShopFixtures.Bulk(bin))if(s.SoldOut&&s.Sign!=null&&!s.Sign.HasBeenDestroyed&&!ShopFixtures.InBasket(s)){if(ShopFixtures.ShortOfFunds(bin)){tip=delegate{return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fondos insuficientes.");};return false;}return true;}return false;}
    if(!Registry.Owns(a,b))return false;if(!Mark&&ShopFixtures.Produce(bin))return ShopFixtures.Bulk(bin).Count==0&&!ShopFixtures.Manual(bin);if(Mark&&ShopFixtures.Produce(bin))return ShopFixtures.Bulk(bin).Count==0;return true;}
  }
  protected override bool Run()
  {if(BusinessTravel.Defer(Actor,Target,InteractionDefinition,Autonomous))return true;
   Definition def=InteractionDefinition as Definition;ShopDisplay display=Target as ShopDisplay;BusinessData b=Registry.At(Target.LotCurrent);if(def==null||display==null||b==null)return false;
   if(def.Restock){foreach(StockData s in ShopFixtures.Bulk(display))if(s.SoldOut&&s.Sign!=null&&!s.Sign.HasBeenDestroyed&&!ShopFixtures.InBasket(s)){Actor.InteractionQueue.Add(new RestockItem.Definition(s).CreateInstance(s.Sign,Actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));return true;}return false;}
   if(!Registry.Owns(Actor,b))return false;bool produce=ShopFixtures.Produce(display);
   if(def.Mark){foreach(GameObject obj in Target.GetContainedObjectList<GameObject>(Target.GetContainmentSlots()))if(!ShopFixtures.Fixture(obj)&&Registry.StockFor(obj)==null)Market.Mark(b,obj);DisplayFood.Schedule();return true;}
   List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(IngredientData data in IngredientData.IngredientDataList)if(!data.IsAbstract&&data.CanBuyFromStore&&GameUtils.IsInstalled(data.RequiredCodeVersion)&&(!produce||ItemTypes.IsOfType(data.Key,"Fruit")||ItemTypes.IsOfType(data.Key,"Vegetable")))rows.Add(new ObjectPicker.RowInfo(data,new List<ObjectPicker.ColumnInfo>{new ObjectPicker.TextColumn(data.Name),new ObjectPicker.TextColumn("§"+data.Price)}));
   IngredientData selected=BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Abastecer un ingrediente"),rows)as IngredientData;if(selected==null||!Bootstrap.Ready||!Registry.Owns(Actor,b)||display.HasBeenDestroyed)return false;
   Household owner=Registry.Household(b);if(owner==null||owner.FamilyFunds<selected.Price)return false;if(produce)return ShopFixtures.Bulk(display).Count==0&&!ShopFixtures.Manual(display)&&ShopFixtures.Fill(display,b,selected)>0;Ingredient food=Ingredient.Create(selected);if(food==null)return false;bool placed=false;
   try{foreach(Slot slot in display.GetContainmentSlots())if(display.GetContainedObject(slot)==null&&ShopFixtures.Fits(display,food,slot)&&food.ParentToSlot(display,slot)){food.AddToWorld();placed=true;break;}if(!placed)return false;StockData stock=Market.Mark(b,food);if(stock==null)return false;owner.ModifyFamilyFunds(-selected.Price);b.StockExpenses+=selected.Price;stock.BoughtWholesale=true;stock.WholesalePurchaseCost=selected.Price;b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Abastecer: {0}",selected.Name),-selected.Price);Bootstrap.Bind(food);return true;}finally{if(Registry.StockFor(food)==null&&!food.HasBeenDestroyed)food.Destroy();}
  }
 }
}
