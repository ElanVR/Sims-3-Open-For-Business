using System;using System.Collections;using System.Collections.Generic;using System.Reflection;using System.Runtime.CompilerServices;
using Sims3.SimIFace;using Sims3.SimIFace.BuildBuy;using Sims3.UI;using Elanvr.OpenForBusiness;
namespace Elanvr.OpenForBusiness
{
 public static class Bootstrap {public static bool Ready=true;public static int Errors;public static void Error(string a,Exception b){Errors++;Console.WriteLine(a+":"+b);}public static void Trace(string a){}}
 public static class OFBLocalization {public static string Text(string source){return source;}}
}
namespace Sims3.SimIFace
{
 public class ResetException:Exception{}
 [Flags]public enum ProductVersion:uint{Undefined=0,BaseGame=1,EP5=512,EP1=2}
 public struct ResourceKey{public ulong InstanceId;public uint TypeId,GroupId;public ResourceKey(ulong i,uint t,uint g){InstanceId=i;TypeId=t;GroupId=g;}public static ResourceKey CreatePNGKey(string n,uint g){return new ResourceKey(1,0x2f7d0004,g);}public static ResourceKey CreateUILayoutKey(string n,uint g){return new ResourceKey(1,0x025c95b6,g);}}
 public static class UserToolUtils
 {private static IUserToolUtils gUserToolUtils;public static void Assign(IUserToolUtils v){gUserToolUtils=v;}public static IUserToolUtils Current{get{return gUserToolUtils;}}
  public static uint[] Query(bool presets){return presets?gUserToolUtils.GetCollectionPresetList(1):gUserToolUtils.GetProductList(4);}
  public static ResourceKey Key(uint handle){uint n=0;ResourceKey k=new ResourceKey();float f=0;gUserToolUtils.ProductGeneric(handle,0,ref n,ref k,ref f);return k;}}
}
namespace Sims3.SimIFace.BuildBuy
{
 public class BuildBuyProduct{public uint Handle;public static int Finalized;public BuildBuyProduct(uint h){Handle=h;}~BuildBuyProduct(){Finalized++;}public ResourceKey ProductResourceKey{get{return UserToolUtils.Key(Handle);}}}
 public class BuildBuyPreset{public BuildBuyProduct Product;public uint ID;public BuildBuyPreset(BuildBuyProduct p,uint id){Product=p;ID=id;}}
}
namespace Sims3.UI
{
 public delegate void VoidEventHandler();public delegate void UIEventHandler(WindowBase w,UIEventArgs e);public class UIEventArgs{}public class UIValueChangedEventArgs:UIEventArgs{}public delegate void UIEventHandler<T>(WindowBase w,T e);
 public class UIImage{}public class ImageDrawable{public UIImage Image;}public class IconDrawable:ImageDrawable{}public class MultiDrawable{public object this[uint id]{get{return new IconDrawable();}}}
 public class WindowBase
 {public bool Disposed,Visible=true,Enabled=true;public string TooltipText;public uint Id;public WindowBase Parent;public List<WindowBase> Children=new List<WindowBase>();public virtual void Dispose(){Disposed=true;foreach(WindowBase c in Children)c.Dispose();}
  public WindowBase GetChildByID(uint id,bool deep){foreach(WindowBase c in Children){if(c.Id==id)return c;if(deep){WindowBase found=c.GetChildByID(id,true);if(found!=null)return found;}}return null;}
  public static int TreeReads;public WindowBase GetChildByIndex(uint i){TreeReads++;return i<Children.Count?Children[(int)i]:null;}public void Add(WindowBase c){Children.Add(c);c.Parent=this;}}
 public class Window:WindowBase{public event UIEventHandler Tick;public void Raise(){if(Tick!=null)Tick(this,new UIEventArgs());}}
 public class Text:WindowBase{public string Caption;}public class TextEdit:WindowBase{}public class Button:WindowBase{public MultiDrawable Drawable=new MultiDrawable();}
 public class Layout{WindowBase Root;public Layout(WindowBase r){Root=r;}public WindowBase GetWindowByExportID(int n){return Root;}}
 public static class UIManager{public static Window Main=new Window();public static Window GetMainWindow(){return Main;}public static UIImage LoadUIImage(ResourceKey key){return new UIImage();}public static Layout LoadLayoutAndAddToWindow(ResourceKey k,WindowBase parent){Window w=new Window{Id=0xd0fcd001};parent.Add(w);return new Layout(w);}}
 public struct ItemGridCellItem{public WindowBase mWin;public object mTag;public ItemGridCellItem(WindowBase w,object t){mWin=w;mTag=t;}}
 public class Scrollbar:Window{public event UIEventHandler<UIValueChangedEventArgs> ScrollbarValueChange;public void Scroll(){if(ScrollbarValueChange!=null)ScrollbarValueChange(this,new UIValueChangedEventArgs());}}
 public class ItemGrid:Window{public delegate void ItemGridItemRowsChangedCallback();public delegate void ItemGridVisibleSizeChangedCallback();public event ItemGridItemRowsChangedCallback ItemRowsChanged;public event ItemGridVisibleSizeChangedCallback VisibleSizeChanged;public Scrollbar HScrollbar=new Scrollbar(),VScrollbar=new Scrollbar();public int Reads;private void Changed(){if(ItemRowsChanged!=null)ItemRowsChanged();}private List<ItemGridCellItem> rows=new List<ItemGridCellItem>();public List<ItemGridCellItem> Items{get{Reads++;return new List<ItemGridCellItem>(rows);}}public void Replace(int i,ItemGridCellItem item){rows[i]=item;Changed();}public void Clear(){rows.Clear();Children.Clear();Changed();}public void AddItem(ItemGridCellItem item){rows.Add(item);Add(item.mWin);Changed();}}
 public class CustomContentIcon:Window
 {public int Restores;public CustomContentIcon(){Id=35;for(int i=0;i<3;i++){Window p=new Window{Id=108303873u+(uint)i};p.Add(new Window{Id=108303632,Visible=true});Add(p);}}
  private void UpdateAllWindows(){Restores++;foreach(WindowBase p in Children)foreach(WindowBase w in p.Children)w.Visible=w.Id!=0xd0fcd001;}}
 public class CatalogProductFilter:Window
 {
  private class Cell:Window
  {private bool mChecked,mIconAndCaptionSet;private ProductVersion mVersion;public event VoidEventHandler CheckedChanged;public Cell(ProductVersion v,bool c){mVersion=v;mChecked=c;Add(new Button{Id=1});Add(new Text{Id=3});}
   public static Cell CreateCell(ProductVersion version,bool isChecked){return new Cell(version,isChecked);}public void Toggle(){mChecked=!mChecked;if(CheckedChanged!=null)CheckedChanged();}
   public bool ObjectMatchesFilter(object value,bool sub){if(CatalogProductFilter.ThrowMatch)throw new InvalidOperationException("native matcher failed");if(!mChecked)return false;BuildBuyPreset preset=value as BuildBuyPreset;BuildBuyProduct p=value as BuildBuyProduct;if(p==null&&preset!=null)p=preset.Product;if(p==null)return false;return ((uint)mVersion&(1u<<(int)(p.ProductResourceKey.GroupId>>27)))!=0;}
   public void Set(bool v){mChecked=v;}public void SetChecked(bool v){Set(v);}public bool IsChecked{get{return mChecked;}}}
  public static bool ThrowMatch;public bool IsChecked(int i){return mCells[i].IsChecked;}private List<Cell> mCells=new List<Cell>();private Cell mCellEverything;public ItemGrid Grid=new ItemGrid{Id=189775728};public int Changes;
  public CatalogProductFilter(){mCellEverything=Cell.CreateCell(ProductVersion.BaseGame,true);mCells.Add(mCellEverything);mCells.Add(Cell.CreateCell(ProductVersion.EP5,false));Add(Grid);foreach(Cell c in mCells)Grid.AddItem(new ItemGridCellItem(c,null));}
  private void OtherCell_CheckedChanged(){bool any=false;foreach(Cell c in mCells)if(c!=mCellEverything&&c.IsChecked)any=true;mCellEverything.Set(!any);Changes++;}
  public void Reset(){mCellEverything.Set(true);foreach(Cell c in mCells)if(c!=mCellEverything)c.Set(false);Changes++;}
  public void Toggle(int index){mCells[index].Toggle();if(index!=mCells.Count-1)OtherCell_CheckedChanged();}public bool Matches(object item){foreach(Cell c in mCells)if(c.ObjectMatchesFilter(item,true))return true;return false;}
 }
 public class BuyController:Window
 {private static BuyController sController;private CatalogProductFilter mCatalogProductFilter=new CatalogProductFilter();private ItemGrid mCatalogGrid=new ItemGrid();public ItemGrid Catalog{get{return mCatalogGrid;}}public static bool Active{get{return sController!=null;}}
  public BuyController(){sController=this;Add(mCatalogProductFilter);Add(Catalog);}public CatalogProductFilter Filter{get{return mCatalogProductFilter;}}
  [MethodImpl(MethodImplOptions.NoInlining)]public uint[] Query(bool presets){return UserToolUtils.Query(presets);}public static void Close(){sController=null;}}
 public class BuildController:Window
 {private static BuildController sController;private CatalogProductFilter mCatalogProductFilter=new CatalogProductFilter();public static bool Active{get{return sController!=null;}}public BuildController(){sController=this;Add(mCatalogProductFilter);}public CatalogProductFilter Filter{get{return mCatalogProductFilter;}}
  [MethodImpl(MethodImplOptions.NoInlining)]public uint[] Query(bool presets){return UserToolUtils.Query(presets);}public static void Close(){sController=null;}}
}
class CatalogIdentityTests0320
{
 static int Checks;static void Check(bool b,string s){Checks++;if(!b)throw new Exception(s);}static void Tick(){typeof(BusinessCatalogIdentity).GetField("Next",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,DateTime.MinValue);UIManager.Main.Raise();}
 static bool Same(uint[] a,uint[] b){if(a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
 static object Seed(Type t){if(t.IsByRef)t=t.GetElementType();if(t==typeof(string))return "untouched";if(t==typeof(ResourceKey))return new ResourceKey(73,8,9);if(t==typeof(uint[]))return new uint[]{19,23};if(t==typeof(ulong[]))return new ulong[]{47,51};if(t==typeof(byte[]))return new byte[]{3,4};if(t==typeof(uint))return 17u;if(t==typeof(ulong))return 29UL;if(t==typeof(float))return 11f;if(t==typeof(int))return 7;if(t==typeof(bool))return true;return null;}
 public static void Main()
 {
  RecordingNative native=new RecordingNative();CatalogToolProxy proxy=new CatalogToolProxy(native);int methods=0;
  foreach(MethodInfo method in typeof(IUserToolUtils).GetMethods())
  {object[] args=Array.ConvertAll<ParameterInfo,object>(method.GetParameters(),delegate(ParameterInfo p){return Seed(p.ParameterType);});native.Calls=0;method.Invoke(proxy,args);Check(native.Calls==1&&native.Last==method.Name,"forward exactly once: "+method.Name);methods++;}
  Check(methods==65,"complete native interface");native.Keys[10]=new ResourceKey(0x001CEDFF9491A0F1UL,0x319e4f1d,0);native.Keys[11]=new ResourceKey(0x001CEDFF9491A0F1UL,0x319e4f1d,1);native.Keys[12]=new ResourceKey(99,0x319e4f1d,0x48000000);native.Keys[13]=new ResourceKey(199,0x319e4f1d,0);
  native.ProductList=new uint[]{10,11,12,13};native.PresetList=new uint[]{10,7,10,9,12,20,13,4};native.Releases.Clear();UserToolUtils.Assign(native);
  BuyController buy=new BuyController();BuildController build=new BuildController();BusinessCatalogIdentity.Start();Tick();
  Check(buy.Filter.Grid.Items.Count==3&&build.Filter.Grid.Items.Count==3,"one category in each native filter");Tick();Check(buy.Filter.Grid.Items.Count==3,"repeated attach idempotent");Check(UserToolUtils.Current is CatalogToolProxy,"query boundary installed");
  Check(object.ReferenceEquals(buy.Query(false),native.ProductList),"unselected exact array passthrough");buy.Filter.Toggle(2);
  Check(Same(buy.Query(false),new uint[]{10}),"exact TGI membership, foreign group excluded");Check(native.Releases.Count==3,"rejected product handles released once");native.Releases.Clear();
  Check(Same(buy.Query(true),new uint[]{10,7,10,9}),"presets and recolors preserved in order");Check(native.Releases.Count==2,"rejected preset-pair handles released once");
  Check(object.ReferenceEquals(UserToolUtils.Query(true),native.PresetList),"collection maintenance outside native controllers is unfiltered");
  buy.Filter.Toggle(1);Check(Same(buy.Query(false),new uint[]{10,12}),"union with selected native expansion");buy.Filter.Reset();Check(object.ReferenceEquals(buy.Query(true),native.PresetList),"native all resets custom category");
  build.Filter.Toggle(2);Check(Same(build.Query(true),new uint[]{10,7,10,9}),"build collection filtering");Check(object.ReferenceEquals(buy.Query(false),native.ProductList),"build and buy filters isolated");
  Window slot=new Window();CustomContentIcon badge=new CustomContentIcon();slot.Add(badge);buy.Catalog.AddItem(new ItemGridCellItem(slot,new BuildBuyProduct(10)));Tick();
  for(int i=0;i<3;i++){WindowBase parent=badge.Children[i];Check(parent.GetChildByID(0xd0fcd001,false)!=null,"badge at native size "+i);Check(parent.GetChildByIndex(0).Visible==false,"native origin hidden only on mod item");}
  int idleReads=buy.Catalog.Reads,idleTrees=WindowBase.TreeReads;for(int n=0;n<100;n++)Tick();Check(buy.Catalog.Reads==idleReads,"unchanged catalog causes zero repeated cell enumerations across100ticks");Check(WindowBase.TreeReads==idleTrees,"unchanged catalog causes zero full UI tree traversal");
  buy.Catalog.HScrollbar.Scroll();buy.Catalog.VScrollbar.Scroll();Tick();Check(buy.Catalog.Reads==idleReads+1,"scroll notifications coalesce into one grid refresh");
  buy.Catalog.Visible=false;buy.Catalog.HScrollbar.Scroll();Tick();Check(buy.Catalog.Reads==idleReads+1,"hidden grid is not enumerated");buy.Catalog.Visible=true;Tick();Check(buy.Catalog.Reads==idleReads+2,"showing dirty grid paints once");
  buy.Catalog.Replace(0,new ItemGridCellItem(slot,new BuildBuyProduct(13)));Tick();Check(badge.Restores==1&&badge.Children[0].Children[0].Visible,"recycled slot restores native icon");
  buy.Catalog.Replace(0,new ItemGridCellItem(slot,new BuildBuyPreset(new BuildBuyProduct(10),17)));Tick();Check(!badge.Children[0].Children[0].Visible,"custom recolor uses original product membership");
  BusinessCatalogIdentity.Stop();Check(UserToolUtils.Current==native,"native boundary restored");Check(buy.Filter.Grid.Items.Count==2&&build.Filter.Grid.Items.Count==2,"only our filter cells removed");Check(badge.Children[0].Children[0].Visible,"native item art restored on stop");
  BusinessCatalogIdentity.Start();Tick();buy.Filter.Reset();build.Filter.Reset();buy.Filter.Toggle(2);native.Releases.Clear();native.FailLookup=12;
  Check(object.ReferenceEquals(buy.Query(false),native.ProductList)&&native.Releases.Count==0,"lookup failure returns untouched original handles");native.FailLookup=0;Tick();Check(!buy.Filter.IsChecked(2),"lookup fault clears only our filter on UI tick");
  buy.Filter.Toggle(2);buy.Filter.Toggle(1);native.Releases.Clear();CatalogProductFilter.ThrowMatch=true;
  Check(object.ReferenceEquals(buy.Query(false),native.ProductList)&&native.Releases.Count==0,"reflection matcher failure retains all native handles");CatalogProductFilter.ThrowMatch=false;Tick();Check(buy.Filter.IsChecked(1)&&!buy.Filter.IsChecked(2),"fault preserves selected native expansion");
  for(int mode=0;mode<2;mode++){buy.Filter.Reset();buy.Filter.Toggle(2);native.FailRelease=11;native.FailAfterRelease=mode==1;native.ReleaseAttempts.Clear();native.Releases.Clear();uint[] kept=buy.Query(false);Check(Same(kept,new uint[]{10}),"partial release failure never returns rejected handles");Check(Same(native.ReleaseAttempts.ToArray(),new uint[]{11,12,13}),"ambiguous failed release attempted once and remaining releases continue");Check(native.Releases.Contains(11)==(mode==1),"both before-side-effect and after-side-effect release faults covered");native.FailRelease=0;Tick();Check(!buy.Filter.IsChecked(2),"release fault clears our filter");}
  buy.Filter.Toggle(2);native.FailLookup=12;native.ResetLookup=true;native.Releases.Clear();bool reset=false;try{buy.Query(false);}catch(ResetException){reset=true;}Check(reset&&native.Releases.Count==0,"native reset propagates without releasing retained arrays");native.FailLookup=0;native.ResetLookup=false;Check(Same(buy.Query(false),new uint[]{10}),"busy guard released after native reset");BusinessCatalogIdentity.Stop();
  for(int cycle=0;cycle<10;cycle++){BusinessCatalogIdentity.Start();Tick();Check(buy.Filter.Grid.Items.Count==3&&build.Filter.Grid.Items.Count==3,"reopen has one category per controller");BusinessCatalogIdentity.Stop();Check(UserToolUtils.Current==native&&buy.Filter.Grid.Items.Count==2&&build.Filter.Grid.Items.Count==2,"repeated close restores exact native ownership");}
  Check(Bootstrap.Errors==4,"only the four deliberately injected ordinary faults logged");Console.WriteLine("PASS "+Checks+" catalog integration checks; native rendering and input are not exercised.");
 }
}
