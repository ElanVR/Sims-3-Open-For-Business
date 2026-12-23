// UI boundary follows SceneMgrWindow's actual dispatch: UserToolMouseDown/Up
// only see LMB; RMB reaches MouseUp. No game process is started by this host.
using System;using System.Collections.Generic;using Sims3.SimIFace;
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
namespace Sims3.Gameplay{public static class GameStates{public static bool IsLiveState;}}
namespace Sims3.UI
{
 public struct Vector2{public float x,y;public Vector2(float X,float Y){x=X;y=Y;}}
 public struct Rect{public Vector2 TopLeft,BottomRight;public Rect(float x,float y,float x1,float y1){TopLeft=new Vector2(x,y);BottomRight=new Vector2(x1,y1);}public float Width{get{return BottomRight.x-TopLeft.x;}}}
 public enum MouseKeys{kNone=0,kMouseLeft=1000,kMouseRight=1002}
 [Flags]public enum Modifiers{kModifierMaskNone=0,kModifierMaskControl=2,kModifierMaskLMB=8}
 public enum InputContext{kICMouse,kICKeyboard}
 public enum ThumbnailSize{Medium}public enum TriggerActivationMode{kPermanent}
 public struct ThumbnailKey{public ThumbnailKey(ResourceKey key,ThumbnailSize size){}}
 public class UIEventArgs:EventArgs{}
 public class UIButtonClickEventArgs:UIEventArgs{public bool Handled;}
 public class UIMouseEventArgs:UIEventArgs{public MouseKeys MouseKey;public Modifiers Modifiers;public bool Handled;}
 public class UITriggerEventArgs:UIEventArgs{public uint TriggerCode;public bool Handled;}
 public class UIFocusChangeEventArgs:UIEventArgs{public InputContext InputContext;}
 public delegate void UIEventHandler<T>(WindowBase sender,T e);
 public struct ScenePickArgs{public int mX,mY;public UIMouseEventArgs mMouseEvent;}
 public delegate bool ScenePickHandler(WindowBase sender,ref ScenePickArgs e);
 public class WindowBase
 {
  public uint ID;public bool Disposed,Visible=true,Enabled=true;public WindowBase Parent;public Rect Area;public string TooltipText;
  public readonly List<WindowBase> Children=new List<WindowBase>();
  public event UIEventHandler<UIEventArgs> Tick;public event UIEventHandler<UITriggerEventArgs> TriggerDown;
  public event UIEventHandler<UIMouseEventArgs> MouseUp;public event UIEventHandler<UIFocusChangeEventArgs> FocusLost;
  public WindowBase Add(WindowBase window,uint id){window.ID=id;window.Parent=this;Children.Add(window);return window;}
  public WindowBase GetChildByID(uint id,bool recursive){foreach(WindowBase w in Children){if(w.ID==id&&!w.Disposed)return w;if(recursive){WindowBase r=w.GetChildByID(id,true);if(r!=null)return r;}}return null;}
  public void MoveToFront(){}public void Dispose(){Disposed=true;Visible=false;foreach(WindowBase w in Children)w.Dispose();}
  public uint AddTriggerHook(string s,TriggerActivationMode mode,int priority){return 1;}public void RemoveTriggerHook(uint id){}
  public void EmitTick(){if(Tick!=null)Tick(this,new UIEventArgs());}
  public void Escape(){if(TriggerDown!=null)TriggerDown(this,new UITriggerEventArgs{TriggerCode=69926913});}
  public void EmitMouseUp(UIMouseEventArgs e){if(MouseUp!=null)MouseUp(this,e);}
  public void LoseFocus(){if(FocusLost!=null)FocusLost(this,new UIFocusChangeEventArgs{InputContext=InputContext.kICMouse});}
 }
 public class Window:WindowBase{public object Drawable=new ImageDrawable();}
 public class Text:WindowBase{public string Caption;}
 public class Button:Window
 {
  public bool Selected;public event UIEventHandler<UIButtonClickEventArgs> Click;
  public void Press(){if(Enabled&&Click!=null)Click(this,new UIButtonClickEventArgs());}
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
  public List<ItemGridCellItem> Items=new List<ItemGridCellItem>();public int SelectedItem;public int Count{get{return Items.Count;}}
  public void AddItem(ItemGridCellItem i){Items.Add(i);}public void Clear(){foreach(var i in Items)i.mWin.Dispose();Items.Clear();}
  public void Pick(int i){SelectedItem=i;if(ItemClicked!=null)ItemClicked(this,new ItemGridCellClickEvent{mButton=MouseKeys.kMouseLeft,mTag=Items[i].mTag});}
 }
 public class ExpandableCatalogGrid:Window{public ItemGrid Grid=new ItemGrid();}
 public class Layout{public WindowBase Root;public WindowBase GetWindowByExportID(uint id){return Root;}}
 public class SceneMgrWindow:Window
 {
  public bool ForwardingEventsToUserTools;public int NativeInputs;
  public event ScenePickHandler UserToolMouseDown,UserToolMouseUp,UserToolMouseMove;
  public void StartForwardingEventsToUserTools(){ForwardingEventsToUserTools=true;}public void StartForwardingEventsToGame(){ForwardingEventsToUserTools=false;}
  public void Input(int kind,int x,int z,Modifiers modifiers)
  {
   World.Pick=new Vector3(x,0,z);ScenePickArgs e=new ScenePickArgs{mX=x,mY=z,mMouseEvent=new UIMouseEventArgs{MouseKey=MouseKeys.kMouseLeft,Modifiers=modifiers}};
   ScenePickHandler h=kind==0?UserToolMouseDown:kind==1?UserToolMouseMove:UserToolMouseUp;if(h==null||!h(this,ref e))NativeInputs++;
  }
  public void Right(){EmitMouseUp(new UIMouseEventArgs{MouseKey=MouseKeys.kMouseRight});}
 }
 public class BuildController:Window
 {
  public static bool Active=true;public static WindowBase Current;public static int Cancelled,FoundationCreations;
  private Window mMiddlePuckBackButton=new Window(),mCollectionsTabHolder=new Window();
  public Window Middle,Mode;public static WindowBase GetCurrentCatalogWindow(){return Current;}
  private void CancelCurrentTool(bool shutdown){Cancelled++;}
  private void ShowMiddlePuck(bool show){Middle.Visible=show;Mode.Visible=!show;mMiddlePuckBackButton.Visible=show;mCollectionsTabHolder.Visible=!show;}
  public static void ResizeCatalogGrid(ItemGrid g,int n,Window panel,Window middle,bool force){panel.Area=new Rect(0,0,600,159);}
 }
 public static class UIManager
 {
  public static Window Main;public static SceneMgrWindow Scene;public static int NativeCells;public static bool Modal;
  public static Window GetMainWindow(){return Main;}public static SceneMgrWindow GetSceneWindow(){return Scene;}public static bool IsModal(){return Modal;}
  public static Layout LoadLayout(ResourceKey key)
  {
   if(key.Name!="BuildCatalogItem")throw new Exception("Unexpected cell layout");NativeCells++;Window cell=new Window();cell.Add(new Text(),33);cell.Add(new Text(),34);cell.Add(new Window(),32);cell.Add(new Window(),35);return new Layout{Root=cell};
  }
  public static Layout LoadLayoutAndAddToWindow(ResourceKey key,WindowBase parent)
  {
   Window root=new Window();parent.Add(root,0xd0fb9010);
   if(key.Name.EndsWith(".Button"))root.Add(new Button(),0xd0fb9001);
   else if(key.Name.EndsWith(".Catalog")){root.Add(new ExpandableCatalogGrid(),0xd0fb9012);root.Add(new Text(),0xd0fb9011);foreach(uint i in new uint[]{0x20,0x21,0x23,0x24})root.Add(new Button(),0xd0fb9000+i);}
   else throw new Exception("The floating palette must not be loaded");
   return new Layout{Root=root};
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
