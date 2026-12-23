// UI boundary follows SceneMgrWindow's actual dispatch: UserToolMouseDown/Up
// only see LMB; RMB reaches MouseUp. No game process is started by this host.
using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Xml;using Sims3.SimIFace;using Function=Sims3.Gameplay.Function;
namespace Sims3.SimIFace
{
 public static class CameraController{public static Vector3 GetPosition(){return new Vector3(0,10,0);}}
 public static class UserToolUtils
 {
  public class BuildBuyGenericEventArgs:EventArgs{public uint FuncID;}
  public static event EventHandler<BuildBuyGenericEventArgs> BuildBuyGenericEvent;
  public static void Emit(uint id){if(BuildBuyGenericEvent!=null)BuildBuyGenericEvent(null,new BuildBuyGenericEventArgs{FuncID=id});}
 }
}
namespace Sims3.Gameplay{public delegate void Function();public static class GameStates{public static bool IsLiveState;}}
namespace Sims3.UI
{
 public struct Vector2{public float x,y;public Vector2(float X,float Y){x=X;y=Y;}}
 public struct Rect{public Vector2 TopLeft,BottomRight;public Rect(float x,float y,float x1,float y1){TopLeft=new Vector2(x,y);BottomRight=new Vector2(x1,y1);}public float Width{get{return BottomRight.x-TopLeft.x;}}public float Height{get{return BottomRight.y-TopLeft.y;}}}
 public enum MouseKeys{kNone=0,kMouseLeft=1000,kMouseRight=1002}
 [Flags]public enum Modifiers{kModifierMaskNone=0,kModifierMaskControl=2,kModifierMaskLMB=8,kModifierMaskAlt=4,kModifierMaskMMB=16}
 public enum InputContext{kICMouse,kICKeyboard}
 public enum ThumbnailSize{Medium}public enum TriggerActivationMode{kPermanent}
 public struct ThumbnailKey{public ThumbnailKey(ResourceKey key,ThumbnailSize size){}}
 public class UIEventArgs:EventArgs{public uint Type;}
 public class UIButtonClickEventArgs:UIEventArgs{public bool Handled;}
 public class UIMouseEventArgs:UIEventArgs{public MouseKeys MouseKey;public Modifiers Modifiers;public bool Handled;}
 public class UITriggerEventArgs:UIEventArgs{public uint TriggerCode;public bool Handled;}
 public class UIFocusChangeEventArgs:UIEventArgs{public InputContext InputContext;}
 public delegate void UIEventHandler<T>(WindowBase sender,T e);
 public enum ScenePickObjectType{None,Terrain,Object,Floor}public struct ScenePickArgs{public ScenePickObjectType mObjectType;public Vector3 mWorldPos;public int mX,mY;public UIMouseEventArgs mMouseEvent;}
 public delegate bool ScenePickHandler(WindowBase sender,ref ScenePickArgs e);
 public class WindowBase
 {
  internal uint WinHandle{get;private set;}public uint CursorID;public bool IgnoreMouse;public Color FillColor,ShadeColor;public WindowBase(){WinHandle=UIManager.Allocate();}public Vector2 ScreenToWindow(Vector2 v){return v;}public uint ID;public bool ClickToFront;public bool NativeDestroyed;public bool Disposed,Visible=true,Enabled=true;public WindowBase Parent;public Rect Area;public Vector2 Position{get{return Area.TopLeft;}}public string TooltipText;
  public readonly List<WindowBase> Children=new List<WindowBase>();
  public event UIEventHandler<UIEventArgs> Tick;public event UIEventHandler<UITriggerEventArgs> TriggerDown{add{UIManager.Register(this,24,value);}remove{UIManager.Remove(this,24,value);}}public event UIEventHandler<UITriggerEventArgs> TriggerUp{add{UIManager.Register(this,25,value);}remove{UIManager.Remove(this,25,value);}}
  public event UIEventHandler<UIMouseEventArgs> MouseDown{add{UIManager.Register(this,6,value);}remove{UIManager.Remove(this,6,value);}}public event UIEventHandler<UIMouseEventArgs> MouseUp{add{UIManager.Register(this,7,value);}remove{UIManager.Remove(this,7,value);}}public event UIEventHandler<UIMouseEventArgs> MouseMove{add{UIManager.Register(this,8,value);}remove{UIManager.Remove(this,8,value);}}public event UIEventHandler<UIFocusChangeEventArgs> FocusLost{add{UIManager.Register(this,27,value);}remove{UIManager.Remove(this,27,value);}}
  public WindowBase Add(WindowBase window,uint id){window.ID=id;window.Parent=this;Children.Add(window);return window;}
  public WindowBase GetChildByID(uint id,bool recursive){foreach(WindowBase w in Children){if(w.ID==id&&!w.Disposed)return w;if(recursive){WindowBase r=w.GetChildByID(id,true);if(r!=null)return r;}}return null;}
  public WindowBase GetChildByIndex(uint n){return n<Children.Count?Children[(int)n]:null;}
  public void RemoveChild(WindowBase child){Children.Remove(child);child.Parent=null;}
  public void MoveToFront(){if(Parent!=null){Parent.Children.Remove(this);Parent.Children.Add(this);}}
  public void MoveToBack(){if(Parent!=null){Parent.Children.Remove(this);Parent.Children.Insert(0,this);}}
  public void Dispose(){if(UIManager.NativeLayoutOwnership&&NativeDestroyed){UIManager.InvalidNativeDestroys++;throw new InvalidOperationException("Native window already destroyed while managed WinHandle is nonzero");}if(Disposed)return;Disposed=true;Visible=false;foreach(WindowBase w in new List<WindowBase>(Children))w.Dispose();if(Parent!=null)Parent.RemoveChild(this);}
  public uint AddTriggerHook(string s,TriggerActivationMode mode,int priority){return 1;}public void RemoveTriggerHook(uint id){}
  public void EmitTick(){if(Tick!=null)Tick(this,new UIEventArgs());}
  public void Escape(){UIManager.Send(this,24,new UITriggerEventArgs{TriggerCode=69926913});}
  public void EmitMouseUp(UIMouseEventArgs e){UIManager.Send(this,7,e);}
  public void LoseFocus(){UIManager.Send(this,27,new UIFocusChangeEventArgs{InputContext=InputContext.kICMouse});}
 }
 public class Window:WindowBase{public object Drawable=new ImageDrawable();}
 public class Text:WindowBase{public string Caption;}
 public class Button:Window
 {
  public enum ButtonTypes:uint{Standard=1,Toggle=2,Radio=3}
  public ButtonTypes ButtonType=ButtonTypes.Standard;public uint ButtonGroupID;public bool Selected,Depressed,Highlighted;public event UIEventHandler<UIButtonClickEventArgs> Click{add{UIManager.Register(this,678582774u,value);}remove{UIManager.Remove(this,678582774u,value);}}
  public void Press(){if(!Enabled)return;if(ButtonType==ButtonTypes.Radio){if(Parent!=null)foreach(WindowBase w in Parent.Children){Button other=w as Button;if(other!=null&&other.ButtonType==ButtonTypes.Radio&&other.ButtonGroupID==ButtonGroupID)other.Selected=false;}Selected=true;}else if(ButtonType==ButtonTypes.Toggle)Selected=!Selected;UIManager.Send(this,678582774u,new UIButtonClickEventArgs());}
 }
 public class UIImage{public bool Disposed;public void Dispose(){Disposed=true;}}
 public class ImageDrawable{public UIImage Image;}
 public static class EAText{public static string GetMoneyString(long n){return "§"+n;}}
 public static class UIUtils{public static UIImage GetUIImageFromThumbnailKey(ThumbnailKey key){return new UIImage();}}
 public struct ItemGridCellItem{public WindowBase mWin;public object mTag;public ItemGridCellItem(WindowBase w,object t){mWin=w;mTag=t;}}
 public struct ItemGridCellClickEvent{public MouseKeys mButton;public object mTag;}
 public class ItemGrid:Window
 {
  public delegate void Handler(ItemGrid sender,ItemGridCellClickEvent e);public event Handler ItemClicked;
  public List<ItemGridCellItem> Items=new List<ItemGridCellItem>();public int SelectedItem;public uint VisibleColumns=2,VisibleRows=2;public Vector2 CellArea=new Vector2(54,54);public Rect CellPadding=new Rect(0,0,-2,0),GridPadding=new Rect(6,10,13,4);public uint ItemRows{get{return(uint)((Count+(int)VisibleColumns-1)/(int)VisibleColumns);}}public int Count{get{return Items.Count;}}
  public void AddItem(ItemGridCellItem i){Items.Add(i);}public static bool FailClearOnce;public void Clear(){if(FailClearOnce){FailClearOnce=false;throw new InvalidOperationException("Injected native grid cleanup failure");}foreach(var i in Items)i.mWin.Dispose();Items.Clear();}
  public void Pick(int i){SelectedItem=i;if(ItemClicked!=null)ItemClicked(this,new ItemGridCellClickEvent{mButton=MouseKeys.kMouseLeft,mTag=Items[i].mTag});}
 }
 public class ExpandableCatalogGrid:Window{
  public ItemGrid Grid=new ItemGrid();public uint ClosedNumRows=2;public float ExtraHeight;private bool expanded;
  public event Action ExpandChanged;public ExpandableCatalogGrid(){Add(Grid,174056508);Grid.Area=new Rect(0,0,350,128);}
  public bool Expanded{get{return expanded;}set{if(expanded==value)return;expanded=value;uint rows=value?Math.Min(Grid.ItemRows,6):ClosedNumRows;ExtraHeight=value?(rows-ClosedNumRows)*(Grid.CellArea.y+Grid.CellPadding.Height):0;Grid.VisibleRows=rows;if(ExpandChanged!=null)ExpandChanged();}}
 }
 public class Layout:IDisposable{
  public WindowBase Root;public bool IsCatalog,ShutdownCalled,Disposed;
  public WindowBase GetWindowByExportID(uint id){return Root;}
  public void Shutdown(){if(IsCatalog&&UIManager.NativeLayoutOwnership&&Root.Parent==null)UIManager.EarlyLayoutDetaches++;ShutdownCalled=true;}
  public void Dispose(){if(Disposed)return;Disposed=true;if(Root==null)return;
   if(IsCatalog&&UIManager.NativeLayoutOwnership)NativeDestroy(Root);else if(!Root.Disposed)Root.Dispose();
  }
  // UIWindowShutdownCallback removes the registry entry. It does not call the
  // ordinary Window wrapper's Dispose or clear that wrapper's WinHandle.
  private static void NativeDestroy(WindowBase w){foreach(WindowBase child in new List<WindowBase>(w.Children))NativeDestroy(child);w.NativeDestroyed=true;w.Visible=false;if(w.Parent!=null){w.Parent.Children.Remove(w);w.Parent=null;}}
 }
 public class SceneMgrWindow:Window
 {
  public SceneMgrWindow(){Area=new Rect(0,0,1280,720);}
  public bool ForwardingEventsToUserTools,IgnoreMouseFromCamera;public int NativeInputs,NativeFocus,NativeKeys;private ScenePickArgs Pick;
  public event ScenePickHandler UserToolMouseDown,UserToolMouseUp,UserToolMouseMove;
  public void InitNative(){MouseDown+=SceneMgrWindow_MouseMessage;MouseUp+=SceneMgrWindow_MouseMessage;MouseMove+=SceneMgrWindow_MouseMessage;FocusLost+=SceneMgrWindow_FocusLost;TriggerDown+=OnTriggerDown;TriggerUp+=OnTriggerUp;}
  public void StartForwardingEventsToUserTools(){ForwardingEventsToUserTools=true;}public void StartForwardingEventsToGame(){ForwardingEventsToUserTools=false;}
  private void SceneMgrWindow_MouseMessage(WindowBase sender,UIMouseEventArgs e)
  {
   if(e.Type==7)UIManager.ReleaseCapture(InputContext.kICMouse,this);
   if(IgnoreMouseFromCamera)return;if(e.Type==6)UIManager.SetCaptureTarget(InputContext.kICMouse,this);
   if(!ForwardingEventsToUserTools){NativeInputs++;return;}
   ScenePickArgs p=GetPickArgs();p.mMouseEvent=e;
   ScenePickHandler h=e.Type==6?UserToolMouseDown:e.Type==7?UserToolMouseUp:UserToolMouseMove;
   if(h==null||!h(this,ref p))NativeInputs++;
  }
  private void SceneMgrWindow_FocusLost(WindowBase sender,UIFocusChangeEventArgs e){NativeFocus++;}
  private void OnTriggerDown(WindowBase sender,UITriggerEventArgs e){NativeKeys++;}
  private void OnTriggerUp(WindowBase sender,UITriggerEventArgs e){NativeKeys++;}
  public ScenePickArgs GetPickArgs(){return Pick;}
  public void Input(int kind,int x,int z,Modifiers modifiers)
  {
   World.Pick=new Vector3(x,0,z);UIManager.CursorPosition=new Vector2(x,z);
   Pick=new ScenePickArgs{mX=x,mY=z,mWorldPos=World.Pick,mObjectType=ScenePickObjectType.Terrain};
   UIManager.Send(this,(uint)(kind==0?6:kind==1?8:7),new UIMouseEventArgs{MouseKey=MouseKeys.kMouseLeft,Modifiers=modifiers});
  }
  public void Right(){EmitMouseUp(new UIMouseEventArgs{MouseKey=MouseKeys.kMouseRight});}
  public void Key(uint code){UIManager.Send(this,24,new UITriggerEventArgs{TriggerCode=code});}
 }
 public class BuildController:Window
 {
  private Window mCurrentCatalogWindow;private ItemGrid mCurrentCatalogGrid,mCurrCatalogGrid;private ExpandableCatalogGrid mCurrExpandableCatalogGrid;
  private Window mCatalogPreviewPanelReshowWin=new Window(),mCatalogProductFilter=new Window();
  public static BuildController Instance;public BuildController(){Instance=this;}
  public static WindowBase Current{get{return Instance.mCurrentCatalogWindow;}set{Instance.mCurrentCatalogWindow=(Window)value;}}
  public static int NativeCategories,NativeBacks,NativeModes;public static bool SawAwningAtNavigation;
  public static int ResizeCalls,PreviewUpdates;public static float PreviewHeight;
  public void UpdateCatalogPreviewHeight(){PreviewUpdates++;PreviewHeight=mCurrExpandableCatalogGrid==null?0:mCurrExpandableCatalogGrid.ExtraHeight;}
  public static bool Active=true;public static int Cancelled,FoundationCreations,NativeUndo,NativeRedo;
  private Button mMiddlePuckBackButton=new Button{Visible=false};private Window mCollectionsTabHolder=new Window();
  public Window Middle,Mode;public static WindowBase GetCurrentCatalogWindow(){return Current;}
  private void CancelCurrentTool(bool shutdown){Cancelled++;}
  private void ShowMiddlePuck(bool show){Middle.Visible=show;Mode.Visible=!show;mMiddlePuckBackButton.Visible=show;mCollectionsTabHolder.Visible=!show;}
	public static void ResizeCatalogGrid(ItemGrid catalogGrid, int numItems, Window currentCatalogWindow, Window middlePuckWindow, bool forceResize)
	{
 ResizeCalls++;
		if (!(catalogGrid != null))
		{
			return;
		}
		if (currentCatalogWindow != null)
		{
			float catalogWidthToDisplayAllItems = GetCatalogWidthToDisplayAllItems(catalogGrid, numItems);
			float num = middlePuckWindow.Position.x + middlePuckWindow.Parent.Position.x;
			float num2 = UIManager.GetSceneWindow().Area.Width - num;
			float num3 = num2 - currentCatalogWindow.Area.TopLeft.x;
			float num4 = catalogGrid.Area.TopLeft.x;
			WindowBase parent = catalogGrid.Parent;
			WindowBase parent2 = currentCatalogWindow.Parent;
			while (parent != null && parent != parent2)
			{
				num4 += parent.Area.TopLeft.x;
				parent = parent.Parent;
			}
			float num5 = 100f;
			if (currentCatalogWindow != null)
			{
				num5 = currentCatalogWindow.Area.Width;
			}
			float num6 = 4f;
			if (currentCatalogWindow.ID == 1040)
			{
				num6 = 37f;
			}
			float num7 = num3 + currentCatalogWindow.Area.TopLeft.x - num4 - num6;
			float num8 = catalogGrid.CellPadding.Width + catalogGrid.CellPadding.TopLeft.x * 2f;
			float num9 = catalogGrid.CellArea.x + num8;
			if (catalogWidthToDisplayAllItems > num7)
			{
				int num10 = (int)(catalogWidthToDisplayAllItems - num7);
				int num11 = num10 / (int)num9 + 1;
				catalogWidthToDisplayAllItems -= (float)num11 * num9;
				forceResize = true;
			}
			else
			{
				int num12 = (int)(num5 - catalogWidthToDisplayAllItems);
				int num13 = num12 / (int)num9 + 1;
				catalogWidthToDisplayAllItems += (float)num13 * num9;
				if (catalogWidthToDisplayAllItems > num7)
				{
					num12 = (int)(catalogWidthToDisplayAllItems - num7);
					num13 = num12 / (int)num9 + 1;
					catalogWidthToDisplayAllItems -= (float)num13 * num9;
					forceResize = true;
				}
			}
			if (forceResize || catalogGrid.Area.Width <= catalogWidthToDisplayAllItems)
			{
				catalogGrid.Area = new Rect(catalogGrid.Area.TopLeft.x, catalogGrid.Area.TopLeft.y, catalogGrid.Area.TopLeft.x + catalogWidthToDisplayAllItems, catalogGrid.Area.BottomRight.y);
				currentCatalogWindow.Area = new Rect(currentCatalogWindow.Area.TopLeft.x, currentCatalogWindow.Area.TopLeft.y, num4 + catalogWidthToDisplayAllItems + num6, currentCatalogWindow.Area.BottomRight.y);
			}
		}
		int selectedItem = catalogGrid.SelectedItem;
		catalogGrid.VisibleColumns = GetNumColumnsToDisplay(catalogGrid);
		catalogGrid.SelectedItem = selectedItem;
	}
	private static uint GetNumColumnsToDisplay(ItemGrid grid)
	{
		float num = grid.CellPadding.Width + grid.CellPadding.TopLeft.x * 2f;
		float num2 = grid.Area.Width - 16f;
		num2 -= grid.GridPadding.TopLeft.x + grid.GridPadding.BottomRight.x;
		uint val = (uint)((num2 - grid.CellArea.x) / (num + grid.CellArea.x) + 1f);
		return Math.Max(2u, val);
	}
	private static float GetCatalogWidthToDisplayAllItems(ItemGrid grid, int numItems)
	{
		float num = grid.CellPadding.Width + grid.CellPadding.TopLeft.x * 2f;
		float num2 = grid.GridPadding.TopLeft.x + grid.GridPadding.BottomRight.x;
		float num3 = grid.CellArea.x + num;
		int num4 = ((numItems == 0) ? 1 : (1 + (numItems - 1) / 2));
		return (float)(1 + num4) * num3 + num2;
	}
  public void InitNativeHistory(Button undo,Button redo){undo.Click+=OnUndoClick;redo.Click+=OnRedoClick;
   mMiddlePuckBackButton.Area=new Rect(7,5,42,144);Middle.Add(mMiddlePuckBackButton,115904816);mMiddlePuckBackButton.Click+=OnCatalogBackButtonClick;
   for(uint id=4096;id<=4120;id++){Button b=GetChildByID(id,true)as Button;if(b!=null)b.Click+=OnToolSelectionPuckButtonClick;}
   var puck=new Sims3.UI.Hud.PuckController();Button buy=Add(new Button(),2415915008u+2563)as Button,live=Add(new Button(),2415915008u+2564)as Button;puck.Init(buy,live);
  }
  public void ObserveNavigation(){foreach(WindowBase w in Middle.Children)if(w.ID==0xd0fb9010&&w.Visible&&!w.Disposed)SawAwningAtNavigation=true;}
  private void OnCatalogBackButtonClick(WindowBase sender,UIButtonClickEventArgs e){ObserveNavigation();NativeBacks++;ShowMiddlePuck(false);CancelCurrentTool(false);}
  private void OnToolSelectionPuckButtonClick(WindowBase sender,UIButtonClickEventArgs e){ObserveNavigation();NativeCategories++;if(mCurrentCatalogWindow!=null)mCurrentCatalogWindow.Visible=false;Window next=new Window();Middle.Add(next,sender.ID+10000);mCurrentCatalogWindow=next;mCurrentCatalogGrid=mCurrCatalogGrid=new ItemGrid();mCurrExpandableCatalogGrid=new ExpandableCatalogGrid();ShowMiddlePuck(true);}

  private void OnUndoClick(WindowBase sender,UIButtonClickEventArgs e){NativeUndo++;e.Handled=true;}
  private void OnRedoClick(WindowBase sender,UIButtonClickEventArgs e){NativeRedo++;e.Handled=true;}
 }
 public static class UIManager
 {
  public static bool NativeLayoutOwnership;public static int InvalidNativeDestroys,EarlyLayoutDetaches;
  private static uint Next;internal static uint Allocate(){return ++Next;}
  private class Glue{protected List<Delegate> mEventHandlers=new List<Delegate>();public void Add(Delegate d){mEventHandlers=new List<Delegate>(mEventHandlers);mEventHandlers.Add(d);}public void Remove(Delegate d){mEventHandlers=new List<Delegate>(mEventHandlers);mEventHandlers.Remove(d);}public List<string> Names(){List<string> r=new List<string>();foreach(Delegate d in mEventHandlers)r.Add(d.Method.Name);return r;}public void Invoke(WindowBase w,UIEventArgs e){foreach(Delegate d in mEventHandlers)d.DynamicInvoke(w,e);}}
  private class Data{public readonly Dictionary<uint,Glue> EventTypesAndCallbacks=new Dictionary<uint,Glue>();}
  private static Dictionary<uint,Data> mEventRegistry=new Dictionary<uint,Data>();
  internal static void Register(WindowBase w,uint type,Delegate d){Data a;if(!mEventRegistry.TryGetValue(w.WinHandle,out a)){a=new Data();mEventRegistry.Add(w.WinHandle,a);}Glue g;if(!a.EventTypesAndCallbacks.TryGetValue(type,out g)){g=new Glue();a.EventTypesAndCallbacks.Add(type,g);}g.Add(d);}
  internal static void Remove(WindowBase w,uint type,Delegate d){mEventRegistry[w.WinHandle].EventTypesAndCallbacks[type].Remove(d);}
  public static string HandlerNames(WindowBase w,uint type){return string.Join(",",mEventRegistry[w.WinHandle].EventTypesAndCallbacks[type].Names().ToArray());}internal static void Send(WindowBase w,uint type,UIEventArgs e){e.Type=type;Data a;Glue g;if(mEventRegistry.TryGetValue(w.WinHandle,out a)&&a.EventTypesAndCallbacks.TryGetValue(type,out g))g.Invoke(w,e);}
  private static WindowBase Capture;public static bool OverCatalog;public static Vector2 CursorPosition;
  public static bool FailCursorOnce;public static uint Override;public static void SetOverrideCursor(uint id){if(FailCursorOnce){FailCursorOnce=false;throw new InvalidOperationException("Injected native cursor release failure");}Override=id;}
  public static WindowBase GetCaptureTarget(InputContext c){return Capture;}
  public static void SetCaptureTarget(InputContext c,WindowBase w){Capture=w;}
  public static void ReleaseCapture(InputContext c,WindowBase w){if(Capture!=w)return;Capture=null;w.LoseFocus();}
  public static Vector2 GetCursorPosition(){return CursorPosition;}
  public static WindowBase HitTest(WindowBase parent,float x,float y){
   for(int i=parent.Children.Count-1;i>=0;i--){WindowBase w=parent.Children[i];if(!w.Visible||w.Disposed||w.NativeDestroyed)continue;
    if(x<w.Area.TopLeft.x||x>=w.Area.BottomRight.x||y<w.Area.TopLeft.y||y>=w.Area.BottomRight.y)continue;
    WindowBase child=HitTest(w,x-w.Area.TopLeft.x,y-w.Area.TopLeft.y);if(child!=null)return child;if(!w.IgnoreMouse)return w;
   }return null;
  }
  public static WindowBase PointClick(WindowBase parent,float x,float y){WindowBase w=HitTest(parent,x,y);Button b=w as Button;if(b!=null)b.Press();return w;}
  public static WindowBase GetWindowFromPoint(Vector2 p){return OverCatalog?(WindowBase)Main:Scene;}
  public static Window Main;public static SceneMgrWindow Scene;public static int NativeCells;public static bool Modal;
  public static readonly List<string> LayoutFiles=new List<string>();
  public static Window GetMainWindow(){return Main;}public static SceneMgrWindow GetSceneWindow(){return Scene;}public static bool IsModal(){return Modal;}
  public static Layout LoadLayout(ResourceKey key)
  {
   if(key.Name!="BuildCatalogItem")throw new Exception("Unexpected cell layout");NativeCells++;Window cell=new Window();cell.Add(new Text(),33);cell.Add(new Text(),34);cell.Add(new Window(),32);cell.Add(new Window(),35);return new Layout{Root=cell};
  }
  public static Layout LoadLayoutAndAddToWindow(ResourceKey key,WindowBase parent)
  {
   if(!key.Name.EndsWith(".Button")&&!key.Name.EndsWith(".Catalog")&&!key.Name.EndsWith(".Marker"))throw new Exception("Unexpected private layout: "+key.Name);
   string folder=Environment.GetEnvironmentVariable("OFB_AWNING_LAYOUT_ROOT");if(string.IsNullOrEmpty(folder))folder=Path.Combine(Environment.CurrentDirectory,"ui/awning_tool/layouts");
   string file=Path.Combine(folder,key.Name+".xml");XmlDocument xml=new XmlDocument();xml.Load(file);LayoutFiles.Add(file);
   XmlElement element=xml.SelectSingleNode("/graph/object")as XmlElement;if(element==null||element.GetAttribute("id")!="0x00000001")throw new InvalidDataException("Missing exported private layout root: "+file);
   WindowBase root=ReadWindow(element,file);parent.Add(root,root.ID);
   return new Layout{Root=root,IsCatalog=key.Name.EndsWith(".Catalog")};
  }
  // Read the actual authored control tree and its literal uint32 IDs. The old
  // boundary invented matching IDs, hiding overflowing IDs in both assets.
  private static uint UIntProperty(XmlElement o,string name,uint fallback,string file)
  {
   XmlElement p=o.SelectSingleNode("prop[@name='"+name+"']")as XmlElement;if(p==null)return fallback;string text=p.GetAttribute("value");ulong value;
   try{value=text.StartsWith("0x",StringComparison.OrdinalIgnoreCase)?ulong.Parse(text.Substring(2),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture):ulong.Parse(text,CultureInfo.InvariantCulture);}catch(Exception e){throw new InvalidDataException("Invalid uint32 "+name+"="+text+" in "+file,e);}
   if(value>uint.MaxValue)throw new InvalidDataException("UINT32_OVERFLOW "+name+"="+text+" in "+file);return(uint)value;
  }
  private static WindowBase ReadWindow(XmlElement element,string file)
  {
   string cls=element.GetAttribute("cls");WindowBase window;
   if(cls=="Window")window=new Window();else if(cls=="Button"||cls=="Sims3IconButton")window=new Button();else if(cls=="Text")window=new Text();else if(cls=="ExpandableCatalogGrid")window=new ExpandableCatalogGrid();else throw new InvalidDataException("Unsupported window "+cls+" in "+file);
   window.ID=UIntProperty(element,"ControlID",0,file);uint flags=UIntProperty(element,"WindowFlags",3,file);window.Visible=(flags&1)!=0;window.Enabled=(flags&2)!=0;window.IgnoreMouse=(flags&16)!=0;window.ClickToFront=(flags&4)!=0;
   Button button=window as Button;if(button!=null){button.ButtonType=(Button.ButtonTypes)UIntProperty(element,"ButtonType",1,file);button.ButtonGroupID=UIntProperty(element,"ButtonGroupID",0,file);button.Selected=(UIntProperty(element,"ButtonStateFlags",0,file)&4)!=0;}
   XmlElement area=element.SelectSingleNode("prop[@name='Area']")as XmlElement;if(area!=null){string[] a=area.GetAttribute("value").Split(',');if(a.Length!=4)throw new InvalidDataException("Bad Area in "+file);window.Area=new Rect(float.Parse(a[0],CultureInfo.InvariantCulture),float.Parse(a[1],CultureInfo.InvariantCulture),float.Parse(a[2],CultureInfo.InvariantCulture),float.Parse(a[3],CultureInfo.InvariantCulture));}
   foreach(XmlElement child in element.SelectNodes("prop[@name='Children']/object")){WindowBase next=ReadWindow(child,file);window.Add(next,next.ID);}return window;
  }
 }
}
namespace Elanvr.OpenForBusiness
{
 public static class BusinessBuildTools
 {
  public static List<Function> Queue=new List<Function>();public static void Defer(Function f){Queue.Add(f);}public static void Stop(bool live){}
  public static void Flush(){while(Queue.Count>0){Function f=Queue[0];Queue.RemoveAt(0);f();}}
 }
}

namespace Sims3.UI.Hud{
 public class PuckController{
  public void Init(Sims3.UI.Button buy,Sims3.UI.Button live){buy.Click+=OnBuyClick;live.Click+=OnLiveClick;}
  private void OnBuyClick(Sims3.UI.WindowBase sender,Sims3.UI.UIButtonClickEventArgs e){Sims3.UI.BuildController.Instance.ObserveNavigation();Sims3.UI.BuildController.NativeModes++;Sims3.UI.BuildController.Active=false;}
  private void OnLiveClick(Sims3.UI.WindowBase sender,Sims3.UI.UIButtonClickEventArgs e){Sims3.UI.BuildController.Instance.ObserveNavigation();Sims3.UI.BuildController.NativeModes++;Sims3.UI.BuildController.Active=false;}
 }
}
