#if GAME
using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.Hud;
namespace Elanvr.OpenForBusiness
{
 // 0.40.19 (user 28/12/2026): the produce stands and the freezers keep their goods in an inventory like the one of the
 // refrigerator instead of on their shelves. "Ver contenido" opens the game's own object inventory window; whatever is
 // inside makes the stand look full; "Poner contenido a la venta" turns it into stock (StockData.Stored), which is sold,
 // returned and restocked by the same rules as before.
 [Persistable]public sealed class StorageModel:InventoryModel,IInventory
 {
  public StorageModel(){}
  public StorageModel(Inventory inventory):base(inventory){}
  // The window shows its "not allowed" cursor for anything that is not food.
  private static bool Takes(ObjectGuid id){return ShopStorage.Accepts(GameObject.GetObject(id));}
  bool IInventory.CanAddObjectToInventory(ObjectGuid id){return Takes(id)&&base.CanAddObjectToInventory(id);}
  bool IInventory.CanAddStackToInventory(IInventoryItemStack stack){return stack!=null&&Takes(stack.TopObject)&&base.CanAddStackToInventory(stack);}
  bool IInventory.CanAddNewStackToInventory(List<ObjectGuid> ids){if(ids==null)return false;foreach(ObjectGuid id in ids)if(!Takes(id))return false;return base.CanAddNewStackToInventory(ids);}
 }
 public static class ShopStorage
 {
  public delegate string LookPicker();
  public const int Capacity=50;
  // During OnStartup only: the engine takes no static component on an object that is already running.
  public static void Prepare(ShopDisplay bin)
  {
   if(ShopFixtures.PileLabel(bin.GetResourceKey().InstanceId)==null)return;
   if(bin.InventoryComp==null)bin.AddComponent<InventoryComponent>(new object[]{Capacity,false});
   InventoryComponent store=bin.InventoryComp;if(store==null||store.Inventory==null){Bootstrap.Trace("STORAGE_FAIL; display="+bin.ObjectId);return;}
   store.Inventory.IgnoreInventoryValidation=true;store.Inventory.mMaxInventoryCapacity=Capacity;
   if(!(store.InventoryUIModel is StorageModel))store.InventoryUIModel=new StorageModel(store.Inventory);
   store.Inventory.EventCallback-=Changed;store.Inventory.EventCallback+=Changed;
  }
  // Reordering takes an article out and puts it back: what happened is read later, once it is over.
  private static void Changed(uint stack,InventoryEvent what,IGameObject obj){if(what==InventoryEvent.kStackInUseChanged)return;ShopFixtures.Schedule();DisplayFood.Schedule();}
  public static Inventory Of(GameObject obj){ShopDisplay bin=obj as ShopDisplay;return bin==null||bin.HasBeenDestroyed||bin.InventoryComp==null?null:bin.InventoryComp.Inventory;}
  public static bool Holds(GameObject bin,GameObject obj){Inventory inside=Of(bin);return inside!=null&&bin.InWorld&&obj!=null&&!obj.HasBeenDestroyed&&obj.ItemComp!=null&&obj.ItemComp.InventoryParent==inside;}
  public static List<GameObject> Items(GameObject bin){Inventory inside=Of(bin);return inside==null?new List<GameObject>():inside.FindAll<GameObject>(false);}
  public static int Room(GameObject bin){Inventory inside=Of(bin);return inside==null?0:Math.Max(0,Capacity-inside.FindAll<GameObject>(false).Count);}
  private static bool Food(GameObject obj){return obj is Ingredient||obj is PreparedFood;}
  public static bool Accepts(GameObject obj)
  {if(!Food(obj)||obj.HasBeenDestroyed||obj.ItemComp==null)return false;PreparedFood dish=obj as PreparedFood;return (dish==null||!dish.IsSpoiled)&&Market.CanMark(obj);}
  private static bool Put(GameObject bin,GameObject obj)
  {Inventory inside=Of(bin);if(inside==null||Room(bin)==0)return false;if(obj.Parent!=null&&!obj.UnParent())return false;return inside.TryToAdd(obj);}
  // A unit that is out of the display but not lost to it yet: in a basket, or being given back.
  public static bool Away(StockData s){return ShopFixtures.InBasket(s)||PublicRetail.Pending(s);}
  public static List<StockData> Stock(GameObject bin)
  {List<StockData> list=new List<StockData>();if(bin!=null&&Registry.Data!=null)foreach(StockData s in Registry.Data.Stock)if(s.Stored&&!s.Removed&&s.Parent==bin)list.Add(s);return list;}
  public static bool OnSale(GameObject bin){if(!(bin is ShopDisplay))return false;foreach(StockData s in Stock(bin))if(s.Available)return true;return false;}
  private static bool Same(StockData s,GameObject obj)
  {if(s.Name!=obj.CatalogName)return false;ServingContainer dish=obj as ServingContainer;return dish==null||dish.CookingProcess==null||dish.CookingProcess.Recipe==null||s.FoodRecipeKey==dish.CookingProcess.Recipe.Key;}
  private static void Fill(StockData s,GameObject obj,GameObject bin)
  {s.Display=obj;s.Sign=null;s.SoldOut=false;s.Parent=bin;s.Position=bin.Position;s.Forward=bin.ForwardVector;s.Value=Math.Max(1,obj.Value);s.PublicRestockAt=0;FoodRestock.Capture(s,obj);}
  private static StockData Sell(ShopDisplay bin,BusinessData b,GameObject obj,bool town)
  {
   StockData price=null,s=null;foreach(StockData old in Stock(bin))if(Same(old,obj)){price=old;if(s==null&&old.SoldOut&&!Away(old))s=old;}
   if(s==null)
   {
    s=new StockData();s.World=b.World;s.LotId=b.LotId;s.Name=obj.CatalogName;s.Manufactured=true;s.BulkProduce=true;s.Stored=true;s.PricePercent=b.PricePercent;
    if(price!=null){s.PricePercent=price.PricePercent;s.CustomPrice=price.CustomPrice;}Registry.Data.Stock.Add(s);
   }
   s.TownStock=town;Fill(s,obj,bin);CustomerProductSelection.Describe(s);return s;
  }
  public static bool Unsold(ShopDisplay bin){foreach(GameObject obj in Items(bin))if(Registry.StockFor(obj)==null&&Accepts(obj))return true;return false;}
  // "Poner contenido a la venta".
  public static int MarkAll(ShopDisplay bin,BusinessData b)
  {
   if(b==null||bin.LotCurrent!=Registry.Lot(b))return 0;int count=0;
   foreach(GameObject obj in Items(bin))if(Registry.StockFor(obj)==null&&Accepts(obj)){Sell(bin,b,obj,false);count++;}
   ShopFixtures.Refresh(bin);Bootstrap.Trace("STORAGE_MARK; bin="+bin.ObjectId+"; units="+count);return count;
  }
  public static int UnmarkAll(ShopDisplay bin)
  {int count=0;foreach(StockData s in Stock(bin))if(!Away(s)){Market.RemoveStock(s);count++;}ShopFixtures.Refresh(bin);Bootstrap.Trace("STORAGE_UNMARK; bin="+bin.ObjectId+"; units="+count);return count;}
  // "Abastecer ingredientes...": bought wholesale into the inventory, not on sale yet.
  public static int Buy(ShopDisplay bin,BusinessData b,Dictionary<IngredientData,int> order)
  {
   Household owner=Registry.Household(b);if(owner==null)return 0;int total=0;
   foreach(KeyValuePair<IngredientData,int> line in order)
   {
    int count=0;for(;count<line.Value&&owner.FamilyFunds>=line.Key.Price;count++){Ingredient food=Ingredient.Create(line.Key);if(food==null)break;if(!Put(bin,food)){food.Destroy();break;}owner.ModifyFamilyFunds(-line.Key.Price);b.StockExpenses+=line.Key.Price;}
    if(count>0)b.Record(Bootstrap.Now,new LedgerText("Abastecer: {0}",line.Key.Name),-count*line.Key.Price);total+=count;
    Bootstrap.Trace("STORAGE_SUPPLY; bin="+bin.ObjectId+"; ingredient="+line.Key.Key+"; asked="+line.Value+"; units="+count);
   }
   ShopFixtures.Refresh(bin);return total;
  }
  // "Reponer", one trip: every sold unit nobody carries any more. Ingredients are bought again wholesale; a dish is replaced
  // by another of the same recipe that the worker, the family or the lot has (FoodRestock).
  public static bool Restockable(StockData s,Sim worker,out bool shortOfFunds)
  {
   shortOfFunds=false;if(s==null||!s.Stored||s.Removed||!s.SoldOut||Away(s)||Room(s.Parent)==0)return false;IngredientData data=ShopFixtures.IngredientNamed(s.Name);
   if(worker==null?FoodRestock.AnySupply(s)||HarvestRestock.AnySupply(s):FoodRestock.Find(s,worker)!=null||HarvestRestock.Find(s,worker)!=null)return true;if(data==null)return false;
   Household owner=Registry.Household(Registry.ForStock(s));shortOfFunds=owner!=null&&owner.FamilyFunds<data.Price;return owner!=null&&!shortOfFunds;
  }
  public static int Restock(ShopDisplay bin,Sim worker)
  {
   int count=0,sold=0;Dictionary<string,int> spent=new Dictionary<string,int>();BusinessData b=null;
   foreach(StockData s in Stock(bin))
   {
    if(!s.SoldOut)continue;sold++;bool lacking;if(!Restockable(s,worker,out lacking))continue;b=Registry.ForStock(s);
    if(!Registry.Owns(worker,b)&&b.Employee(worker.SimDescription.SimDescriptionId)==null||!Market.OwnsBusinessProperty(b))continue;
    IngredientData data=ShopFixtures.IngredientNamed(s.Name);
    GameObject dish=FoodRestock.Find(s,worker)??HarvestRestock.Find(s,worker);
    if(dish==null&&data!=null)
    {
     Ingredient food=Ingredient.Create(data);if(food==null)continue;if(!Put(bin,food)){food.Destroy();continue;}
     Registry.Household(b).ModifyFamilyFunds(-data.Price);b.StockExpenses+=data.Price;Fill(s,food,bin);s.BoughtWholesale=true;s.WholesalePurchaseCost=data.Price;
     int before;spent.TryGetValue(data.Name,out before);spent[data.Name]=before+data.Price;count++;continue;
    }
    Inventory prior=dish==null?null:Inventory.ParentInventory(dish);if(dish==null||prior!=null&&!prior.TryToRemove(dish))continue;
    if(Put(bin,dish)){Fill(s,dish,bin);s.BoughtWholesale=false;s.WholesalePurchaseCost=0;count++;}else if(!Registry.Household(b).SharedFamilyInventory.Inventory.TryToAdd(dish))Bootstrap.Trace("STORAGE_RESTOCK_LOST; dish="+dish.ObjectId);
   }
   foreach(KeyValuePair<string,int> line in spent)b.Record(Bootstrap.Now,new LedgerText("Reposición: {0}",line.Key),-line.Value);
   if(count>0&&worker!=null)TalentBadges.Completed(worker,BadgeKind.Restock);
   ShopFixtures.Refresh(bin);Bootstrap.Trace("STORAGE_RESTOCK; bin="+bin.ObjectId+"; units="+count+"; sold="+sold);return count;
  }
  // The unit leaves for a basket (Market.TakeForBasket) or comes back from one.
  public static bool Take(StockData s){Inventory inside=Of(s.Parent);return inside!=null&&s.Display!=null&&inside.TryToRemove(s.Display);}
  public static bool Return(StockData s,GameObject obj){return s.Parent!=null&&!s.Parent.HasBeenDestroyed&&Put(s.Parent,obj);}
  // Records whose article is no longer inside, or whose display is gone.
  private static void Reconcile(ShopDisplay bin)
  {
   foreach(StockData s in Stock(bin))if(!s.SoldOut&&!s.Available){Bootstrap.Trace("STORAGE_TAKEN_OUT; bin="+bin.ObjectId+"; product="+s.Name);Market.RemoveStock(s);}
   Sim active=Sim.ActiveActor;bool refused=false;
   foreach(GameObject obj in Items(bin))if(!Food(obj)&&active!=null&&active.Inventory!=null&&active.Inventory.TryToMove(obj))refused=true;
   if(refused)Bootstrap.Notify(active,OFBLocalization.Text("Aquí solo se pueden guardar ingredientes y comida preparada."),true);
  }
  public static void Forget()
  {foreach(StockData s in new List<StockData>(Registry.Data.Stock)){if(!s.Stored||s.Removed||s.World!=(int)GameUtils.GetCurrentWorld())continue;if(s.Parent==null||s.Parent.HasBeenDestroyed||s.Parent.InWorld&&(s.Parent.LotCurrent==null||s.Parent.LotCurrent.LotId!=s.LotId))Market.RemoveStock(s);}}
  // What earlier versions kept on the shelves goes into the inventory, still on sale (or still waiting to be restocked).
  // On an unowned lot what somebody placed by hand stays where it is: the town sells and replaces it there.
  private static void Migrate(ShopDisplay bin)
  {
   List<GameObject> shelf=bin.GetContainedObjectList<GameObject>(bin.GetContainmentSlots());bool any=shelf.Count>0;
   if(!any)foreach(StockData s in Registry.Data.Stock)if(s.BulkProduce&&!s.Stored&&!s.Removed&&s.Parent==bin){any=true;break;}
   if(!any||bin.AnimationUser!=0)return;bool town=ClothingCommunity.Unowned(bin.LotCurrent);int moved=0;
   foreach(StockData s in new List<StockData>(Registry.Data.Stock))
   {
    if(s.Removed||s.Stored||s.Clothing||s.Pets||s.Parent!=bin&&(s.Display==null||s.Display.Parent!=bin))continue;
    if(!s.BulkProduce&&(town||!(s.SoldOut?ShopFixtures.IngredientNamed(s.Name)!=null||!String.IsNullOrEmpty(s.FoodRecipeKey):Accepts(s.Display))))continue;
    if(s.SoldOut)
    {
     if(s.Sign!=null&&!s.Sign.HasBeenDestroyed){if(s.Sign.UseCount>0)continue;if(s.Sign.Parent!=null)s.Sign.UnParent();s.Sign.Destroy();}s.Sign=null;
    }
    else
    {
     GameObject obj=s.Display;if(obj==null||obj.HasBeenDestroyed||obj.UseCount>0)continue;ShopFixtures.Show(obj);if(!Put(bin,obj))continue;obj.RemoveInteractionByType(Browse.Singleton);obj.RemoveInteractionByType(StockControl.Singleton);obj.RemoveInteractionByType(StockControl.PriceSingleton);
    }
    s.Parent=bin;s.BulkProduce=true;s.Stored=true;s.Manufactured=true;s.TownStock=town;s.Position=bin.Position;s.Forward=bin.ForwardVector;moved++;
   }
   ShopFixtures.DropHidden(bin);
   if(!town)foreach(GameObject obj in bin.GetContainedObjectList<GameObject>(bin.GetContainmentSlots()))if(Registry.StockFor(obj)==null&&obj.UseCount==0&&Accepts(obj)&&Put(bin,obj))moved++;
   if(moved>0)Bootstrap.Trace("STORAGE_MIGRATED; bin="+bin.ObjectId+"; units="+moved+"; town="+town);
  }
  public static void Refresh(ShopDisplay bin)
  {if(Of(bin)==null||!bin.InWorld)return;Migrate(bin);Reconcile(bin);bin.ProduceLook=Look(bin);}
  // The assortment most of the content belongs to; null when there is nothing inside (0.39.3 looks).
  private static string Look(ShopDisplay bin)
  {
   Dictionary<string,int> votes=new Dictionary<string,int>();string best=null;int most=0;
   foreach(GameObject obj in Items(bin)){Ingredient food=obj as Ingredient;string look=food!=null&&food.Data!=null?ShopFixtures.Look(bin,food.Data):ShopFixtures.Cold(bin)?"contenta":"broccoli";int n;votes.TryGetValue(look,out n);votes[look]=n+1;}
   foreach(KeyValuePair<string,int> vote in votes)if(vote.Value>most||vote.Value==most&&vote.Key==bin.ProduceLook){most=vote.Value;best=vote.Key;}return best;
  }
  // ---- Unowned lots: the town fills a stand nobody has put anything in, and replaces what has been paid.
  public static bool Supply(ShopDisplay bin,int target,Converter<string,List<IngredientData>> range,LookPicker newLook,out bool starved)
  {
   starved=false;Migrate(bin);List<StockData> stock=Stock(bin);if(stock.Count==0&&(Items(bin).Count>0||bin.GetContainedObjectList<GameObject>(bin.GetContainmentSlots()).Count>0))return false;
   int here=0,away=0;List<StockData> sold=new List<StockData>();foreach(StockData s in stock)if(s.Available)here++;else if(s.SoldOut){if(Away(s))away++;else sold.Add(s);}
   int need=Math.Min(target-here-away,Room(bin));if(need<=0)return false;BusinessData b=ClothingCommunity.EnsureRetail(bin.LotCurrent);if(b==null)return false;
   string look=here>0&&!String.IsNullOrEmpty(bin.ProduceLook)?bin.ProduceLook:newLook();List<IngredientData> kinds=look==null?new List<IngredientData>():range(look);if(kinds.Count==0){starved=true;return false;}
   foreach(StockData s in sold)Market.RemoveStock(s);
   int[] have=new int[kinds.Count];foreach(StockData s in stock)if(!s.Removed)for(int i=0;i<kinds.Count;i++)if(kinds[i].Name==s.Name)have[i]++;
   int count=0;for(;count<need;count++){int least=0;for(int i=1;i<have.Length;i++)if(have[i]<have[least])least=i;Ingredient food=Ingredient.Create(kinds[least]);if(food==null)break;if(!Put(bin,food)){food.Destroy();break;}Sell(bin,b,food,true);have[least]++;}
   starved=count<need;ShopFixtures.Refresh(bin);Bootstrap.Trace("PRODUCE_PUBLIC_FILL; lot="+b.LotId+"; bin="+bin.ObjectId+"; look="+bin.ProduceLook+"; kinds="+kinds.Count+"; units="+count+"; sold="+sold.Count+"; away="+away);return count>0;
  }
  public static int DropTown(ShopDisplay bin)
  {int gone=0;foreach(StockData s in Stock(bin)){if(!s.TownStock||Away(s))continue;GameObject food=s.Available?s.Display:null;Market.RemoveStock(s);if(food!=null&&Of(bin).TryToRemove(food))food.Destroy();gone++;}return gone;}
  // The display is being sold or deleted while furnishing: its goods go to the family inventory instead of disappearing.
  public static void Rescue(ShopDisplay bin)
  {
   Inventory inside=Of(bin);if(inside==null||inside.IsEmpty||!LotManager.sIsBuildBuyModeOn)return;Lot lot=bin.LotCurrent;Household owner=Household.ActiveHousehold;
   if(owner==null||owner.SharedFamilyInventory==null)return;if(lot!=null&&!lot.IsWorldLot&&ClothingCommunity.Unowned(lot))return;
   int count=inside.FindAll<GameObject>(false).Count;inside.EventCallback-=Changed;inside.MoveObjectsTo(owner.SharedFamilyInventory.Inventory);Bootstrap.Trace("STORAGE_RESCUED; bin="+bin.ObjectId+"; units="+count);
  }
  // ---- Menus
  public static void Bind(ShopDisplay bin)
  {foreach(StorageControl.Command command in new[]{StorageControl.Command.Open,StorageControl.Command.Buy,StorageControl.Command.Price,StorageControl.Command.Unmark})bin.AddInteraction(new StorageControl.Definition(command));}
  // One line per product and price, with the units that are left.
  public static List<List<StockData>> Products(ShopDisplay bin)
  {List<List<StockData>> groups=new List<List<StockData>>();foreach(StockData s in Stock(bin)){if(!s.Available)continue;List<StockData> group=groups.Find(delegate(List<StockData> g){return g[0].Name==s.Name&&g[0].FoodRecipeKey==s.FoodRecipeKey&&g[0].Price==s.Price;});if(group==null){group=new List<StockData>();groups.Add(group);}group.Add(s);}return groups;}
  public static bool OpenPurchase(ShopDisplay bin,Sim buyer)
  {
   BusinessData b=Registry.At(bin.LotCurrent);VisitData visit=b==null?null:Market.Visit(buyer,b);BusinessSession session=Market.Session(b,false);List<IShoppingUIItem> rows=new List<IShoppingUIItem>();
   foreach(List<StockData> group in Products(bin))
   {
    List<StockData> free=group.FindAll(delegate(StockData s){return session==null||!session.IsReserved(s,visit);});if(free.Count==0)continue;
    rows.Add(new StorageOffer(free[0].Name,visit==null?free[0].Price:CustomerBehaviour.OfferedPrice(visit,free[0]),free[0].Display.GetThumbnailKey(),free));
   }
   if(rows.Count==0)return false;int funds=buyer.FamilyFunds;if(visit!=null)funds=CustomerBehaviour.Budget(visit);
   return StorageShopModel.Open(buyer,bin.CatalogName,funds,500,rows,delegate(Dictionary<IShopItem,int> cart)
   {
    List<StockData> order=new List<StockData>();foreach(KeyValuePair<IShopItem,int> line in cart){StorageOffer offer=(StorageOffer)line.Key;for(int i=0;i<line.Value&&i<offer.Units.Count;i++)order.Add(offer.Units[i]);}
    Bootstrap.Trace("STORAGE_ORDER; bin="+bin.ObjectId+"; units="+order.Count);if(order.Count==0||bin.HasBeenDestroyed||buyer.HasBeenDestroyed)return;
    buyer.InteractionQueue.Add(new Browse.Definition(order[0]){Order=order}.CreateInstance(bin,buyer,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));
   });
  }
  public delegate void Supplied(Dictionary<IngredientData,int> order);
  public static bool OpenSupply(ShopDisplay display,Sim actor,Household owner,int room,List<IngredientData> goods,Supplied done)
  {
   if(room<=0||goods.Count==0||owner==null)return false;List<IShoppingUIItem> rows=new List<IShoppingUIItem>();foreach(IngredientData data in goods)rows.Add(new StorageSupply(data));
   return StorageShopModel.Open(actor,display.CatalogName,owner.FamilyFunds,room,rows,delegate(Dictionary<IShopItem,int> cart)
   {Dictionary<IngredientData,int> order=new Dictionary<IngredientData,int>();foreach(KeyValuePair<IShopItem,int> line in cart)order[((StorageSupply)line.Key).Data]=line.Value;if(order.Count>0&&!display.HasBeenDestroyed)done(order);});
  }
  public static bool IsOpen(ShopDisplay bin){HudModel hud=Sims3.UI.Responder.Instance.HudModel as HudModel;return hud!=null&&hud.SecondaryInventory!=null&&bin.InventoryComp!=null&&hud.SecondaryInventory==bin.InventoryComp.InventoryUIModel;}
  public static bool MayOpen(Sim actor,ShopDisplay bin){BusinessData b=Registry.At(bin.LotCurrent);return b!=null?Registry.Owns(actor,b):actor!=null&&bin.LotCurrent!=null&&!ClothingCommunity.Unowned(bin.LotCurrent)&&(bin.LotCurrent==actor.LotHome||Market.OwnsLot(actor,bin.LotCurrent));}
 }
 public sealed class StorageControl:ImmediateInteraction<Sim,GameObject>
 {
  public enum Command{Open,Buy,Price,Unmark}
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,StorageControl>
  {
   public Command Action;public Definition(){}public Definition(Command action){Action=action;}
   protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){return OFBLocalization.Text(Action==Command.Open?"Ver contenido":Action==Command.Buy?"Comprar":Action==Command.Price?"Cambiar precio":"Retirar de la venta");}
   protected override bool Test(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip){if(auto||a==null||!Bootstrap.Ready||ShopStorage.Of(t)==null)return false;using(BusinessTravel.Assume(a,t,auto))return TestHere(a,(ShopDisplay)t,ref tip);}
   private bool TestHere(Sim a,ShopDisplay bin,ref GreyedOutTooltipCallback tip)
   {
    if(Action==Command.Open)return ShopStorage.MayOpen(a,bin)&&!ShopStorage.IsOpen(bin);
    BusinessData b=Registry.At(bin.LotCurrent);if(b==null)return false;
    if(Action==Command.Buy)return b.Open&&!Registry.Owns(a,b)&&a.IsSelectable&&ShopStorage.OnSale(bin)&&!MixedBusiness.Busy(a,b,true,ref tip);
    if(!Registry.Owns(a,b))return false;List<StockData> stock=ShopStorage.Stock(bin);if(Action==Command.Price)return ShopStorage.OnSale(bin);
    return stock.Exists(delegate(StockData s){return !ShopStorage.Away(s);});
   }
  }
  protected override bool Run()
  {
   if(BusinessTravel.Defer(Actor,Target,InteractionDefinition,Autonomous))return true;
   Definition d=InteractionDefinition as Definition;ShopDisplay bin=Target as ShopDisplay;if(d==null||ShopStorage.Of(bin)==null)return false;
   try
   {
    if(d.Action==Command.Open){if(!ShopStorage.MayOpen(Actor,bin))return false;HudModel.OpenObjectInventoryForOwner(bin);return true;}
    if(d.Action==Command.Buy)return ShopStorage.OpenPurchase(bin,Actor);
    BusinessData b=Registry.At(bin.LotCurrent);if(!Registry.Owns(Actor,b))return false;
    if(d.Action==Command.Unmark)return ShopStorage.UnmarkAll(bin)>0;
    List<List<StockData>> groups=ShopStorage.Products(bin);if(groups.Count==0)return false;List<StockData> chosen=groups[0];
    if(groups.Count>1){List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(List<StockData> group in groups)rows.Add(BusinessUI.ObjectRow(group,group[0].Display,group[0].Name,"§"+group[0].Price));chosen=BusinessUI.Pick(OFBLocalization.Text("Cambiar precio"),rows)as List<StockData>;}
    if(chosen==null||!chosen[0].Available||!PetPriceDialog.ShowStored(Actor,b,bin,chosen[0]))return false;
    foreach(StockData s in ShopStorage.Stock(bin))if(s.Name==chosen[0].Name&&s.FoodRecipeKey==chosen[0].FoodRecipeKey){s.CustomPrice=chosen[0].CustomPrice;s.PricePercent=chosen[0].PricePercent;}return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("StorageControl",ex);return false;}
  }
 }
 // ---- The game's own grocery window (list with pictures and prices, cart with an editable quantity per product).
 public abstract class StorageRow:IShoppingUIItem,IShopItem
 {
  private readonly string mName;private readonly int mPrice;private readonly ThumbnailKey mPicture;
  protected StorageRow(string name,int price,ThumbnailKey picture){mName=name;mPrice=price;mPicture=picture;}
  public bool HasCoupon{get{return false;}}public string DisplayName{get{return mName;}}public abstract string StoreUIItemID{get;}
  public int OrigPrice{get{return mPrice;}}public int ActualPrice{get{return mPrice;}}public ThumbnailKey Thumbnail{get{return mPicture;}}
 }
 public sealed class StorageOffer:StorageRow,ILimitedQuantityShopUIItem
 {
  public readonly List<StockData> Units;public StorageOffer(string name,int price,ThumbnailKey picture,List<StockData> units):base(name,price,picture){Units=units;}
  public override string StoreUIItemID{get{return DisplayName+"/"+Units[0].FoodRecipeKey+"/";}}public int Quantity{get{return Units.Count;}}public bool HideQuantity{get{return false;}}
 }
 public sealed class StorageSupply:StorageRow
 {
  public readonly IngredientData Data;public StorageSupply(IngredientData data):base(data.Name,data.Price,data.GetThumbnailKey()){Data=data;}
  public override string StoreUIItemID{get{return Data.Key;}}
 }
 // Stands in for the model of the grocery window while it is ours: "Comprar" only hands over the cart.
 public sealed class StorageShopModel:ShoppingModel,IShoppingModel
 {
  public delegate void Finished(Dictionary<IShopItem,int> cart);
  private static readonly FieldInfo Slot=typeof(Sims3.Gameplay.UI.Responder).GetField("mShoppingModel",BindingFlags.Instance|BindingFlags.NonPublic);
  private string mTitle;private int mFunds,mLimit;private ShoppingModel mPrevious;private Finished mDone;private Dictionary<IShopItem,int> mCart;
  public static bool Open(Sim sim,string title,int funds,int limit,List<IShoppingUIItem> rows,Finished done)
  {
   Sims3.Gameplay.UI.Responder responder=Sims3.Gameplay.UI.Responder.Instance;if(Slot==null||responder==null||!GameStates.IsLiveState){Bootstrap.Trace("STORAGE_WINDOW_REFUSED");return false;}
   ShoppingModel current=responder.ShoppingModel as ShoppingModel;StorageShopModel stale=current as StorageShopModel;if(stale!=null)current=stale.mPrevious;
   StorageShopModel model=new StorageShopModel{mTitle=title,mFunds=funds,mPrevious=current,mDone=done,mLimit=ShoppingController.kMaxBuyableItems};
   rows.Sort(delegate(IShoppingUIItem a,IShoppingUIItem b){return String.Compare(a.DisplayName,b.DisplayName,StringComparison.CurrentCulture);});
   Dictionary<string,List<IShoppingUIItem>> goods=new Dictionary<string,List<IShoppingUIItem>>();goods.Add("All",rows);
   Slot.SetValue(responder,model);ShoppingController.kMaxBuyableItems=limit;bool shown=false;
   try{GameStates.TransitionToShoppingMode(goods,null,delegate(Sim customer,bool bought){},delegate(Sim customer){return new List<ISellableUIItem>();},sim,sim.Inventory,null,new List<string>(),null,true);shown=true;IShoppingModel used=Sims3.UI.Responder.Instance.ShoppingModel;Bootstrap.Trace("STORAGE_WINDOW; rows="+goods["All"].Count+"; limit="+limit+"; model="+used.GetType().Name+"; same="+(used==model)+"; store="+used.StoreName+"; hideSell="+used.HideSellTab+"; funds="+used.TotalFunds);return true;}
   finally{if(!shown)model.Restore();}
  }
  private void Restore(){if(Sims3.Gameplay.UI.Responder.Instance.ShoppingModel==this)Slot.SetValue(Sims3.Gameplay.UI.Responder.Instance,mPrevious);ShoppingController.kMaxBuyableItems=mLimit;}
  // Written out as explicit implementations: the window only knows the interface, and these replace the members of the native model.
  int IShoppingModel.TotalFunds{get{return mFunds;}}string IShoppingModel.StoreName{get{return mTitle;}}bool IShoppingModel.HideSellTab{get{return true;}}bool IShoppingModel.SaleActive{get{return false;}}bool IShoppingModel.IsConsignment{get{return false;}}
  List<ISellableUIItem> IShoppingModel.CreateSellableObjectsList(){return new List<ISellableUIItem>();}
  BuyResult IShoppingModel.BuyMultipleItems(Dictionary<IShopItem,int> cart){mCart=new Dictionary<IShopItem,int>(cart);BuyingItems=BuyResult.Successfull;BuyingRecipes=BuyResult.Successfull;return BuyResult.Successfull;}
  void IShoppingModel.SellItems(List<ISellableUIItem> items){}void IShoppingModel.SaveCart(List<IShopItem> cart){}
  void IShoppingModel.ExitShoppingMode()
  {
   Restore();GameStates.TransitionToLiveMode();Dictionary<IShopItem,int> cart=mCart;mCart=null;if(cart==null)return;
   Bootstrap.Defer(delegate{mDone(cart);});
  }
 }
}
#endif
