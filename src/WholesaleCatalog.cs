using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // Native product quotes, purchases, cancellation and undo retain their native
 // path. We change the price scopes BEFORE the controller selects a product.
 public static class WholesaleCatalog
 {
  private const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
  private static bool Captured,Listening,SelectedSale,SelectedBuild;
  private static float BuyScale,BuildScale,ElectronicsScale,Quote;
  private static ResourceKey SelectedKey;
  private static DateTime NextPaint;
  private sealed class Binding{public object Controller;public FieldInfo Field;public IBuildBuyModel Native;public BusinessBuildModelProxy Proxy;}
  private sealed class Cell{public WindowBase Window;public Color Original,Applied;public string Caption;public Text Price;public WindowBase.CreateTooltipCallback OriginalTip,Tip;}
  private sealed class Purchase{public BusinessData Business;public int Generation;public ObjectGuid Id;public int Price,Percent;public bool Placed;public StockData Stock;}
  private static readonly List<Binding> Bindings=new List<Binding>();
  private static readonly Dictionary<WindowBase,Cell> Cells=new Dictionary<WindowBase,Cell>();
  private static readonly Dictionary<ResourceKey,bool> Eligibility=new Dictionary<ResourceKey,bool>();
  private static readonly Dictionary<ObjectGuid,Purchase> Purchases=new Dictionary<ObjectGuid,Purchase>();
  public static void Capture()
  {
   RestorePrices();BuyScale=UserToolUtils.GetBuyModePriceScale();BuildScale=UserToolUtils.GetBuildModePriceScale();ElectronicsScale=UserToolUtils.GetElectronicsPriceScale();Captured=true;NextPaint=DateTime.MinValue;
   if(!Listening){World.OnHandToolPickupCallback+=Pickup;World.OnObjectPlacedInLotEventHandler+=Placed;LotManager.ExitingBuildBuyMode+=Exit;UserToolUtils.BuildBuyGenericEvent+=ToolChanged;Listening=true;}
  }
  public static void RestorePrices()
  {if(!Captured)return;UserToolUtils.SetBuyModePriceScale(BuyScale);UserToolUtils.SetBuildModePriceScale(BuildScale);UserToolUtils.SetElectronicsPriceScale(ElectronicsScale);}
  private static void Apply(bool sale,bool build)
  {
   RestorePrices();if(!sale)return;
   float rate=(100-BusinessRules.WholesaleDiscount[Market.WholesaleLevel(BusinessBuildTools.Business)])/100f;
   UserToolUtils.SetBuyModePriceScale(rate);UserToolUtils.SetElectronicsPriceScale(1);
   if(build)UserToolUtils.SetBuildModePriceScale(rate);
  }
  public static bool Eligible(BuildBuyProduct product)
  {
   if(product==null||string.IsNullOrEmpty(product.ObjectInstanceName))return false;
   bool result;ResourceKey key=product.ProductResourceKey;if(Eligibility.TryGetValue(key,out result))return result;
   // Display fixtures and the service stations excluded by the original OFB
   // catalogue remain equipment; ordinary tables/doors/windows remain goods.
   if((product.BuySubCategoryFlags&(ulong)BuildBuyProduct.eBuySubCategory.kBuySubCategoryDisplays)!=0){Eligibility[key]=false;return false;}
   GameObject sample=null;
   try{sample=GlobalFunctions.CreateObjectOutOfWorld(key)as GameObject;string type=sample==null?"":sample.GetType().FullName;
    result=Market.CanMark(sample)&&!(sample is Sims3.Gameplay.Objects.ElanvrBusiness.RestaurantHostStand)&&!(sample is Sims3.Gameplay.Objects.ElanvrBusiness.RestaurantStove)&&!type.Contains("InventingWorkbench")&&!type.Contains("SculptingStation");
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Trace("WHOLESALE_CLASSIFY_REFUSED; key="+key+"; "+ex.Message);result=false;}
   finally{if(sample!=null&&!sample.HasBeenDestroyed)sample.Destroy();}
   Eligibility[key]=result;return result;
  }
  public static bool Select(BuildBuyProduct product,bool build)
  {
   bool sale=BusinessBuildTools.Wholesale&&BusinessBuildTools.Valid&&Eligible(product);
   SelectedSale=sale;SelectedBuild=build;SelectedKey=product==null?ResourceKey.kInvalidResourceKey:product.ProductResourceKey;
   Apply(sale,build);Quote=product==null?0:product.Price;
   if(sale)Bootstrap.Trace("WHOLESALE_SELECT; lot="+BusinessBuildTools.Business.LotId+"; key="+SelectedKey+"; nativeQuote="+Quote);
   return sale;
  }
  public static bool HideSelected(BuildBuyProduct product)
  {return product!=null&&product.Price>Sims3.Gameplay.UI.Responder.Instance.BuyModel.AvailableFunds;}
  private static float Price(BuildBuyProduct product,bool build,bool sale)
  {Apply(sale,build);try{return product.Price;}finally{Apply(SelectedSale,SelectedBuild);}}
  public static void Update()
  {
   if(!BusinessContext.Editing)return;
   foreach(Binding old in new List<Binding>(Bindings)){WindowBase window=old.Controller as WindowBase;FieldInfo singleton=old.Controller.GetType().GetField("sController",BindingFlags.NonPublic|BindingFlags.Static);if(window!=null&&window.Disposed||singleton!=null&&singleton.GetValue(null)!=old.Controller){if(old.Field.GetValue(old.Controller)==old.Proxy)old.Field.SetValue(old.Controller,old.Native);Bindings.Remove(old);}}
   if(BusinessBuildTools.Wholesale){Bind(typeof(BuyController),"mBuyModel");Bind(typeof(BuildController),"mBuildModel");}
   if(DateTime.UtcNow>=NextPaint){NextPaint=DateTime.UtcNow.AddMilliseconds(300);if(BusinessBuildTools.Wholesale)foreach(Binding binding in Bindings)Paint(binding.Controller);}
   // Complete placement only on a simulator task, after the hand tool callback.
  }
  private static void Bind(Type type,string modelField)
  {
   FieldInfo singleton=type.GetField("sController",BindingFlags.NonPublic|BindingFlags.Static);object controller=singleton==null?null:singleton.GetValue(null);if(controller==null)return;
   foreach(Binding binding in Bindings)if(binding.Controller==controller)return;
   FieldInfo field=type.GetField(modelField,Private);IBuildBuyModel native=field==null?null:field.GetValue(controller)as IBuildBuyModel;
   if(native==null)throw new InvalidOperationException("No se reconoce el contrato nativo del catálogo mayorista.");
   Binding added=new Binding{Controller=controller,Field=field,Native=native,Proxy=new BusinessBuildModelProxy(native)};field.SetValue(controller,added.Proxy);Bindings.Add(added);
  }
  private static WindowBase.CreateTooltipCallback GetTooltip(WindowBase window)
  {PropertyInfo property=typeof(WindowBase).GetProperty("CreateTooltipCallbackFunction",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);return property==null?null:property.GetValue(window,null)as WindowBase.CreateTooltipCallback;}
  private static void Paint(object controller)
  {
   bool build=controller is BuildController;FieldInfo field=controller.GetType().GetField(build?"mCurrentCatalogGrid":"mCatalogGrid",Private);ItemGrid grid=field==null?null:field.GetValue(controller)as ItemGrid;if(grid==null||grid.Disposed)return;
   int classifications=0;foreach(ItemGridCellItem item in grid.Items){
    BuildBuyProduct product=item.mTag as BuildBuyProduct;BuildBuyPreset preset=item.mTag as BuildBuyPreset;if(product==null&&preset!=null)product=preset.Product;
    WindowBase window=item.mWin;if(product==null||window==null||window.Disposed)continue;if(!Eligibility.ContainsKey(product.ProductResourceKey)&&++classifications>8)continue;
    Cell cell;if(!Cells.TryGetValue(window,out cell)){cell=new Cell{Window=window,Original=window.ShadeColor,OriginalTip=GetTooltip(window)};Cells.Add(window,cell);}
    bool sale=Eligible(product);float price=Price(product,build,sale);bool affordable=price<=Sims3.Gameplay.UI.Responder.Instance.BuyModel.AvailableFunds;
    // Preserve native room/content restrictions; don't enable greyed-out objects.
    cell.Applied=new Color(window.Enabled?(sale?(affordable?0xffffee66u:0xffff8877u):0xff9b9b9bu):cell.Original.ARGB);window.ShadeColor=cell.Applied;
    Text caption=window.GetChildByID(95163906,true)as Text;if(caption!=null){if(cell.Price==null){cell.Price=caption;cell.Caption=caption.Caption;}caption.Caption=EAText.GetMoneyString((long)price);}
    BuildBuyProduct tipProduct=product;bool tipBuild=build;
    cell.Tip=delegate(Vector2 mouse,WindowBase parent,ref Vector2 position){
     if(!BusinessBuildTools.Wholesale||!BusinessBuildTools.Valid)return null;
     float value=Price(tipProduct,tipBuild,Eligible(tipProduct));Type tooltip=controller.GetType().GetNestedType(tipBuild?"BuildItemTooltip":"BuyItemTooltip",BindingFlags.Public|BindingFlags.NonPublic);
     ConstructorInfo ctor=tooltip==null?null:tooltip.GetConstructor(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new Type[]{typeof(string),typeof(float),typeof(bool)},null);
     return ctor==null?null:ctor.Invoke(new object[]{tipProduct.CatalogName,value,value<=Sims3.Gameplay.UI.Responder.Instance.BuyModel.AvailableFunds})as Tooltip;
    };
    window.CreateTooltipCallbackFunction=cell.Tip;
   }
  }
  private static void ToolChanged(object sender,UserToolUtils.BuildBuyGenericEventArgs args)
  {
   if(!Captured)return;if(args.FuncID==0){NextPaint=DateTime.MinValue;return;}
   if(args.FuncID==1){SelectedSale=false;RestorePrices();}
   // Native eyedropper/duplicate tools select without the managed catalogue.
   else if(args.FuncID==2&&args.Product!=null&&BusinessBuildTools.Wholesale)Select(args.Product,GameStates.GetInWorldSubState()is BuildModeState);
  }
  private static void Pickup(object sender,World.HandToolEventArgs args)
  {
   World.HandToolPickupEventArgs pickup=args as World.HandToolPickupEventArgs;
   if(!BusinessBuildTools.Wholesale||!BusinessBuildTools.Valid||pickup==null||!SelectedSale||pickup.ProductKey!=SelectedKey||(pickup.PickupType!=ePickupTypeHandTool.kPickupTypeCreated&&pickup.PickupType!=ePickupTypeHandTool.kPickupTypeCreatedDuplicate))return;
   if(!Purchases.ContainsKey(args.ObjectId))Purchases.Add(args.ObjectId,new Purchase{Id=args.ObjectId,Generation=Bootstrap.Generation,Business=BusinessBuildTools.Business,Price=(int)Quote,Percent=BusinessBuildTools.Business.PricePercent});
  }
  private static void Placed(object sender,EventArgs args)
  {
   World.OnObjectPlacedInLotEventArgs placed=args as World.OnObjectPlacedInLotEventArgs;Purchase purchase;
   if(placed==null||!Purchases.TryGetValue(placed.ObjectId,out purchase))return;
   purchase.Placed=true;purchase.Percent=purchase.Business.PricePercent;
   BusinessBuildTools.Defer(delegate{Complete(purchase);});
  }
  private static void Complete(Purchase purchase)
  {
   if(!Bootstrap.Ready||purchase.Generation!=Bootstrap.Generation||!Registry.Data.Businesses.Contains(purchase.Business))return;GameObject obj=GameObject.GetObject(purchase.Id);if(obj==null||obj.HasBeenDestroyed||!obj.InWorld||obj.LotCurrent!=Registry.Lot(purchase.Business)||World.HandToolGetObjectHeld()==purchase.Id)return;
   if(purchase.Stock==null)purchase.Stock=Registry.StockFor(obj)??Market.Mark(purchase.Business,obj);
   if(purchase.Stock!=null){purchase.Stock.PricePercent=purchase.Percent;purchase.Stock.WholesalePurchaseCost=purchase.Price;purchase.Stock.BoughtWholesale=true;}
   Bootstrap.Trace("WHOLESALE_PLACED; lot="+purchase.Business.LotId+"; object="+purchase.Id+"; nativeQuote="+purchase.Price+"; marked="+(purchase.Stock!=null));
  }
  private static void Exit()
  {
   if(!Bootstrap.Ready){Shutdown();return;}
   BusinessData editing=BusinessBuildTools.Business;
   if(editing!=null)foreach(StockData stock in Registry.StockAt(editing))if(stock.Available&&stock.Shown==stock.Display){GameObject display=stock.Display;stock.Position=display.Position;stock.Forward=display.ForwardVector;stock.Parent=display.Parent as GameObject;if(stock.Parent!=null)foreach(Slot slot in stock.Parent.GetContainmentSlots())if(stock.Parent.GetContainedObject(slot)==display){stock.ParentSlot=slot;break;}}

   foreach(Purchase purchase in Purchases.Values){
    if(!purchase.Placed)continue;Complete(purchase);GameObject obj=GameObject.GetObject(purchase.Id);
    if(obj==null||obj.HasBeenDestroyed||!obj.InWorld||obj.LotCurrent!=Registry.Lot(purchase.Business)||purchase.Stock==null||purchase.Stock.Removed)continue;
    purchase.Business.StockExpenses+=purchase.Price;purchase.Business.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Compra mayorista: {0}",purchase.Stock.Name),-purchase.Price);
   }
   Purchases.Clear();Stop();Captured=false;Eligibility.Clear();Unlisten();
  }
  private static void Unlisten()
  {if(!Listening)return;World.OnHandToolPickupCallback-=Pickup;World.OnObjectPlacedInLotEventHandler-=Placed;LotManager.ExitingBuildBuyMode-=Exit;UserToolUtils.BuildBuyGenericEvent-=ToolChanged;Listening=false;}
  public static void Stop()
  {
   foreach(Binding binding in Bindings)if(binding.Field.GetValue(binding.Controller)==binding.Proxy)binding.Field.SetValue(binding.Controller,binding.Native);Bindings.Clear();
   foreach(Cell cell in Cells.Values)if(cell.Window!=null&&!cell.Window.Disposed){if(cell.Window.ShadeColor.ARGB==cell.Applied.ARGB)cell.Window.ShadeColor=cell.Original;if(GetTooltip(cell.Window)==cell.Tip)cell.Window.CreateTooltipCallbackFunction=cell.OriginalTip;if(cell.Price!=null&&!cell.Price.Disposed)cell.Price.Caption=cell.Caption;}Cells.Clear();
   SelectedSale=false;RestorePrices();
  }
  public static void Shutdown(){Stop();Purchases.Clear();Eligibility.Clear();Captured=false;Unlisten();}
 }
}
