using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // Extend native cells and queries, without assigning a fictitious installed EP
 // or changing any product's resource group, dependency or preset identity.
 public static class BusinessCatalogIdentity
 {
  private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  private static Window Main;private static DateTime Next;private static CatalogToolProxy Proxy;
  private static bool Enabled,Busy;
  private sealed class FilterLease
  {
   public WindowBase Controller,Cell;public CatalogProductFilter Filter;public ItemGrid Grid;public IList Cells;
   public object NativeCell;public VoidEventHandler Changed;public bool Faulted;
  }
  private sealed class BadgeLease {public CustomContentIcon Native;public WindowBase[] Parents=new WindowBase[3];public WindowBase[] Images=new WindowBase[3];public bool Applied;}
  private sealed class GridLease
  {public ItemGrid Grid;public WindowBase Controller;public bool Dirty=true,WasVisible;public ItemGrid.ItemGridItemRowsChangedCallback Rows;public ItemGrid.ItemGridVisibleSizeChangedCallback Size;public UIEventHandler<UIValueChangedEventArgs> Scroll;}
  private static readonly Dictionary<ItemGrid,GridLease> CatalogGrids=new Dictionary<ItemGrid,GridLease>();
  private static readonly Dictionary<Type,FieldInfo[]> GridFields=new Dictionary<Type,FieldInfo[]>();
  private static DateTime NextGridDiscovery;
  private static long GridRefreshes,CellsRead;
  private static readonly List<FilterLease> Filters=new List<FilterLease>();
  private static readonly Dictionary<CustomContentIcon,BadgeLease> Badges=new Dictionary<CustomContentIcon,BadgeLease>();
  public static readonly ResourceKey Icon=ResourceKey.CreatePNGKey("Elanvr.OpenForBusiness.Catalog.Icon64",0);
  public static string DisplayName {get {return OFBLocalization.Text("Los Sims 3\u2122 Abren Negocios");}}
  private static FieldInfo Field(Type type,string name){return type.GetField(name,Private);}
  private static object Get(object owner,string name){return Field(owner.GetType(),name).GetValue(owner);}
  private static void Set(object owner,string name,object value){Field(owner.GetType(),name).SetValue(owner,value);}
  private static MethodInfo Method(Type type,string name){return type.GetMethod(name,Private);}
  private static bool Checked(object cell){return (bool)Get(cell,"mChecked");}
  public static void Start()
  {if(Main!=null)return;Main=UIManager.GetMainWindow();if(Main==null||Main.Disposed){Main=null;return;}Enabled=true;Next=NextGridDiscovery=DateTime.MinValue;Main.Tick+=Tick;}
  private static void InstallProxy()
  {
   FieldInfo field=typeof(UserToolUtils).GetField("gUserToolUtils",BindingFlags.Static|BindingFlags.NonPublic);
   if(field==null)return;IUserToolUtils current=field.GetValue(null)as IUserToolUtils;
   if(current==null||current==Proxy)return;
   // A later wrapper may retain our proxy. Never build a second chain around it.
   if(Proxy!=null)return;Proxy=new CatalogToolProxy(current);field.SetValue(null,Proxy);
  }
  private static WindowBase Controller(Type type)
  {FieldInfo f=type.GetField("sController",BindingFlags.Static|BindingFlags.NonPublic);return f==null?null:f.GetValue(null)as WindowBase;}
  private static void Tick(WindowBase sender,UIEventArgs args)
  {
   if(!Bootstrap.Ready||DateTime.UtcNow<Next)return;Next=DateTime.UtcNow.AddMilliseconds(100);
   try
   {
    if(!BuyController.Active&&!BuildController.Active){ShopFixtures.Furnishing(null);Detach();return;}
    ShopFixtures.Furnishing(Sims3.Gameplay.Core.LotManager.sActiveBuildBuyLot);
    InstallProxy();Attach(Controller(typeof(BuyController)));Attach(Controller(typeof(BuildController)));
    foreach(FilterLease f in new List<FilterLease>(Filters))
    {if(f.Controller.Disposed||f.Filter.Disposed){Remove(f);continue;}if(f.Faulted){f.Faulted=false;f.NativeCell.GetType().GetMethod("SetChecked").Invoke(f.NativeCell,new object[]{false});f.Changed();}}
    if(DateTime.UtcNow>=NextGridDiscovery){NextGridDiscovery=DateTime.UtcNow.AddMilliseconds(500);foreach(FilterLease f in Filters)DiscoverCatalogGrids(f.Controller);foreach(CustomContentIcon icon in new List<CustomContentIcon>(Badges.Keys))if(icon.Disposed)Badges.Remove(icon);}
    foreach(GridLease grid in new List<GridLease>(CatalogGrids.Values)){if(grid.Controller.Disposed||grid.Grid.Disposed){RemoveGrid(grid);continue;}bool visible=grid.Grid.Visible;if(visible&&!grid.WasVisible)grid.Dirty=true;grid.WasVisible=visible;if(visible&&grid.Dirty){grid.Dirty=false;DecorateGrid(grid.Grid);}}

   }
   catch(Exception ex){Bootstrap.Error("Catalog identity",ex);}
  }
  private static void Attach(WindowBase controller)
  {
   if(controller==null||controller.Disposed)return;
   foreach(FilterLease lease in Filters)if(lease.Controller==controller)return;
   CatalogProductFilter filter=Get(controller,"mCatalogProductFilter")as CatalogProductFilter;if(filter==null||filter.Disposed)return;
   Type cellType=typeof(CatalogProductFilter).GetNestedType("Cell",BindingFlags.NonPublic);
   MethodInfo create=cellType.GetMethod("CreateCell",BindingFlags.Static|BindingFlags.Public,null,new Type[]{typeof(ProductVersion),typeof(bool)},null);
   IList cells=Get(filter,"mCells")as IList;ItemGrid grid=filter.GetChildByID(189775728,true)as ItemGrid;
   if(cells==null||grid==null)return;
   object value=create.Invoke(null,new object[]{ProductVersion.BaseGame,false});WindowBase cell=value as WindowBase;
   if(cell==null)throw new InvalidOperationException("Native catalog cell factory failed");
   FilterLease added=new FilterLease{Controller=controller,Filter=filter,Cells=cells,Grid=grid,Cell=cell,NativeCell=value};
   try
   {
    // Native ProductVersion matching supports both products and saved presets.
    // The query predicate below narrows these candidates to the mod's exact TGIs.
    added.Changed=(VoidEventHandler)Delegate.CreateDelegate(typeof(VoidEventHandler),filter,Method(typeof(CatalogProductFilter),"OtherCell_CheckedChanged"));
    cellType.GetEvent("CheckedChanged").AddEventHandler(value,added.Changed);
    // Reparent first; some native controls finish initialization at this point.
    cells.Add(value);grid.AddItem(new ItemGridCellItem(cell,null));
    Set(value,"mVersion",(ProductVersion)uint.MaxValue);Set(value,"mIconAndCaptionSet",true);
    TextEdit edit=cell.GetChildByID(2,true)as TextEdit;if(edit!=null&&edit.Parent!=null&&edit.Parent.Parent!=null){edit.Parent.Parent.Visible=false;edit.Parent.Parent.Enabled=false;}
    Button check=cell.GetChildByID(1,true)as Button;Text label=cell.GetChildByID(3,false)as Text;
    cell.TooltipText=DisplayName;if(check!=null){check.TooltipText=DisplayName;MultiDrawable drawable=check.Drawable as MultiDrawable;IconDrawable icon=drawable==null?null:drawable[1]as IconDrawable;if(icon!=null)icon.Image=UIManager.LoadUIImage(ResourceKey.CreatePNGKey("Elanvr.OpenForBusiness.Catalog.Icon24",0));}
    if(label!=null){label.Visible=true;label.Caption=DisplayName;}
    // The native grid owns scrolling, row sizing and checkbox selection.
    Filters.Add(added);
    Bootstrap.Trace("OFB_CATALOG_IDENTITY; filter-attached; controller="+controller.GetType().Name);
   }
   catch{cells.Remove(value);cell.Dispose();throw;}
  }
  private static FilterLease QueryFilter()
  {
   if(!Enabled||Busy)return null;
   // Only a direct catalog query is filtered. Collection maintenance, export,
   // gameplay and other mods still receive the untouched native arrays.
   bool checkedFilter=false;foreach(FilterLease lease in Filters)if(!lease.Controller.Disposed&&Checked(lease.NativeCell)){checkedFilter=true;break;}if(!checkedFilter)return null;
   StackFrame[] frames=new StackTrace().GetFrames();if(frames==null)return null;Type caller=null;
   foreach(StackFrame frame in frames){MethodBase method=frame.GetMethod();Type type=method==null?null:method.DeclaringType;
    if(type==null||type==typeof(BusinessCatalogIdentity)||type==typeof(CatalogToolProxy)||type==typeof(UserToolUtils))continue;caller=type;break;}
   if(caller!=typeof(BuyController)&&caller!=typeof(BuildController))return null;
   foreach(FilterLease lease in Filters)if(lease.Controller.GetType()==caller&&!lease.Controller.Disposed&&Checked(lease.NativeCell))return lease;
   return null;
  }
  private static bool Accept(FilterLease filter,object product,ResourceKey key)
  {
   if(BusinessCatalogProducts.Contains(key))return true;
   object everything=Get(filter.Filter,"mCellEverything");
   foreach(object cell in filter.Cells)if(cell!=filter.NativeCell&&cell!=everything&&Checked(cell))
   {MethodInfo match=cell.GetType().GetMethod("ObjectMatchesFilter",BindingFlags.Instance|BindingFlags.Public);if((bool)match.Invoke(cell,new object[]{product,true}))return true;}
   return false;
  }
  public static uint[] FilterHandles(IUserToolUtils inner,uint[] original,bool presets)
  {
   if(original==null)return null;FilterLease filter=QueryFilter();if(filter==null)return original;
   if(presets&&(original.Length&1)!=0)return original;
   Busy=true;try
   {
    List<uint> keep=new List<uint>();List<uint> release=new List<uint>();int stride=presets?2:1;
    // Decide the entire list before releasing anything: an ordinary lookup
    // failure must leave the original list and its native ownership untouched.
    try
    {
     for(int i=0;i<original.Length;i+=stride)
     {
      uint handle=original[i];BuildBuyProduct product=new BuildBuyProduct(handle);GC.SuppressFinalize(product);
      object item=presets?(object)new BuildBuyPreset(product,original[i+1]):product;
      if(Accept(filter,item,product.ProductResourceKey)){keep.Add(handle);if(presets)keep.Add(original[i+1]);}else release.Add(handle);
     }
    }
    catch(ResetException){throw;}
    catch(Exception ex)
    {
     if(ex is TargetInvocationException&&ex.InnerException is ResetException)throw ex.InnerException;
     filter.Faulted=true;Bootstrap.Error("Catalog filter lookup; original handles retained",ex);return original;
    }
    foreach(uint handle in release)
    {
     try{uint number=0;ResourceKey key=new ResourceKey();float scalar=0;inner.ProductGeneric(handle,4,ref number,ref key,ref scalar);}
     catch(ResetException){throw;}
     catch(Exception ex)
     {
      // A failed release may already have consumed this reference. Do not retry
      // it or return rejected handles after any release has been attempted.
      // Keep the safe retained subset and clear only our filter on the next tick.
      filter.Faulted=true;Bootstrap.Error("Catalog filter release; uncertain handle not retried: "+handle,ex);
     }
    }
    return keep.ToArray();
   }
   finally{Busy=false;}
  }
  private static void DiscoverCatalogGrids(WindowBase controller)
  {
   FieldInfo[] fields;if(!GridFields.TryGetValue(controller.GetType(),out fields)){List<FieldInfo> found=new List<FieldInfo>();foreach(FieldInfo field in controller.GetType().GetFields(Private))if(typeof(ItemGrid).IsAssignableFrom(field.FieldType))found.Add(field);fields=found.ToArray();GridFields.Add(controller.GetType(),fields);}
   foreach(FieldInfo field in fields){ItemGrid grid=field.GetValue(controller)as ItemGrid;if(grid==null||grid.Disposed||CatalogGrids.ContainsKey(grid))continue;
    GridLease lease=new GridLease{Grid=grid,Controller=controller};lease.Rows=delegate{lease.Dirty=true;};lease.Size=delegate{lease.Dirty=true;};lease.Scroll=delegate(WindowBase w,UIValueChangedEventArgs e){lease.Dirty=true;};
    grid.ItemRowsChanged+=lease.Rows;grid.VisibleSizeChanged+=lease.Size;if(grid.HScrollbar!=null)grid.HScrollbar.ScrollbarValueChange+=lease.Scroll;if(grid.VScrollbar!=null)grid.VScrollbar.ScrollbarValueChange+=lease.Scroll;CatalogGrids.Add(grid,lease);
   }
  }
  private static void RemoveGrid(GridLease lease)
  {if(!lease.Grid.Disposed){lease.Grid.ItemRowsChanged-=lease.Rows;lease.Grid.VisibleSizeChanged-=lease.Size;if(lease.Grid.HScrollbar!=null)lease.Grid.HScrollbar.ScrollbarValueChange-=lease.Scroll;if(lease.Grid.VScrollbar!=null)lease.Grid.VScrollbar.ScrollbarValueChange-=lease.Scroll;}CatalogGrids.Remove(lease.Grid);}
  private static void DecorateGrid(ItemGrid grid)
  {
   GridRefreshes++;
   foreach(ItemGridCellItem item in grid.Items){CellsRead++;BuildBuyProduct product=item.mTag as BuildBuyProduct;BuildBuyPreset preset=item.mTag as BuildBuyPreset;if(product==null&&preset!=null)product=preset.Product;CustomContentIcon icon=item.mWin==null?null:item.mWin.GetChildByID(35,true)as CustomContentIcon;if(icon!=null)Badge(icon,product!=null&&BusinessCatalogProducts.Contains(product.ProductResourceKey));}
  }
  private static void Badge(CustomContentIcon icon,bool ours)
  {
   BadgeLease lease;if(!Badges.TryGetValue(icon,out lease))
   {
    if(!ours)return;lease=new BadgeLease{Native=icon};string[] sizes=new string[]{"Large","Small","Tiny"};
    for(int i=0;i<3;i++){WindowBase parent=icon.GetChildByID(108303873u+(uint)i,true);if(parent==null)continue;lease.Parents[i]=parent;lease.Images[i]=UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey("Elanvr.OpenForBusiness.Catalog.Badge"+sizes[i],0),parent).GetWindowByExportID(1);}
    Badges.Add(icon,lease);
   }
   if(!ours){Restore(lease);return;}
   for(int i=0;i<3;i++){WindowBase parent=lease.Parents[i],image=lease.Images[i];if(parent==null||parent.Disposed||image==null||image.Disposed)continue;
    for(uint n=0;;n++){WindowBase child=parent.GetChildByIndex(n);if(child==null)break;child.Visible=child==image;}image.Visible=true;}
   lease.Applied=true;
  }
  private static void Restore(BadgeLease lease)
  {
   if(!lease.Applied||lease.Native.Disposed)return;foreach(WindowBase image in lease.Images)if(image!=null&&!image.Disposed)image.Visible=false;
   Method(typeof(CustomContentIcon),"UpdateAllWindows").Invoke(lease.Native,null);lease.Applied=false;
  }
  private static void Remove(FilterLease lease)
  {
   if(!lease.Filter.Disposed){if(Checked(lease.NativeCell))lease.Filter.Reset();lease.NativeCell.GetType().GetEvent("CheckedChanged").RemoveEventHandler(lease.NativeCell,lease.Changed);lease.Cells.Remove(lease.NativeCell);
    if(!lease.Grid.Disposed){List<ItemGridCellItem> remaining=lease.Grid.Items;lease.Grid.Clear();foreach(ItemGridCellItem row in remaining)if(row.mWin!=lease.Cell)lease.Grid.AddItem(row);}}
   if(!lease.Cell.Disposed)lease.Cell.Dispose();Filters.Remove(lease);
  }
  private static void Detach()
  {
   if(Filters.Count>0)Bootstrap.Trace("CATALOG_EVENTS; refreshes="+GridRefreshes+"; cells="+CellsRead);GridRefreshes=CellsRead=0;
   foreach(GridLease grid in new List<GridLease>(CatalogGrids.Values))RemoveGrid(grid);
   foreach(FilterLease lease in new List<FilterLease>(Filters))Remove(lease);
   foreach(BadgeLease lease in Badges.Values){Restore(lease);foreach(WindowBase image in lease.Images)if(image!=null&&!image.Disposed)image.Dispose();}Badges.Clear();
  }
  public static void Stop()
  {
   Enabled=false;if(Main!=null&&!Main.Disposed)Main.Tick-=Tick;Main=null;Detach();
   FieldInfo field=typeof(UserToolUtils).GetField("gUserToolUtils",BindingFlags.Static|BindingFlags.NonPublic);if(field!=null&&Proxy!=null&&field.GetValue(null)==Proxy){field.SetValue(null,Proxy.Inner);Proxy=null;}
  }
 }
}
