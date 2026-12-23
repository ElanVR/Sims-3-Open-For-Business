using System;using System.Collections.Generic;using System.Xml;using System.Globalization;using Sims3.UI;using Sims3.SimIFace;
namespace Sims3.SimIFace{
 public struct Vector2{public float x,y;public Vector2(float a,float b){x=a;y=b;}}
 public struct Rect{public float Left,Top,Right,Bottom;public float Width{get{return Right-Left;}}public float Height{get{return Bottom-Top;}}public Rect(float l,float t,float r,float b){Left=l;Top=t;Right=r;Bottom=b;}}
 public static class StringTable{public static string GetLocalizedString(ulong k){return null;}}
}
namespace Sims3.Gameplay{public delegate void Function();}
namespace Sims3.Gameplay.Actors{public class Sim{public object LotCurrent;}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public bool HasBeenDestroyed,InWorld=true;public object LotCurrent;public object GetThumbnailKey(){return this;}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class TicketMachine{public bool HasBeenDestroyed,InWorld=true;public object LotCurrent;public object GetThumbnailKey(){return this;}}}
namespace Sims3.UI{
 public class UIEventArgs:EventArgs{public bool Handled;}public class UIButtonClickEventArgs:UIEventArgs{}public class UITextChangeEventArgs:UIEventArgs{}public class UITextEditAcceptEventArgs:UIEventArgs{}public class UIHitTestEventArgs:UIEventArgs{public bool HitTestResult;}
 public class UIImage:IDisposable{public static int Live;public UIImage(){Live++;}public void Dispose(){Live--;}}
 public class ImageDrawable{public UIImage Image;}
 public class WindowBase{
  public uint ID,TextStyle;public Rect Area;public WindowBase Parent;public bool Visible=true,Enabled=true,IgnoreMouse,Disposed,ComplexHitTesting;public string TooltipText;public virtual string Caption{get;set;}public List<WindowBase> Children=new List<WindowBase>();
  public event Action<WindowBase,UIHitTestEventArgs> HitTest;
  public WindowBase GetChildByID(uint id,bool recursive){foreach(WindowBase c in Children){if(c.ID==id)return c;if(recursive){WindowBase n=c.GetChildByID(id,true);if(n!=null)return n;}}return null;}
  public void MoveToFront(){if(Parent!=null){Parent.Children.Remove(this);Parent.Children.Insert(0,this);}}
  public Vector2 ScreenToWindow(Vector2 p){for(WindowBase c=this;c!=null;c=c.Parent){p.x-=c.Area.Left;p.y-=c.Area.Top;}return p;}
  public bool Hit(){if(!ComplexHitTesting||HitTest==null)return true;var e=new UIHitTestEventArgs();HitTest(this,e);return e.HitTestResult;}public void Invalidate(){}
 }
 public class Window:WindowBase{public object Drawable=new ImageDrawable();}
 public class Text:WindowBase{}
 public class TextEdit:WindowBase{private string value;public uint MaxTextLength;public bool AcceptsReturn;public event Action<WindowBase,UITextChangeEventArgs> TextChange;public event Action<WindowBase,UITextEditAcceptEventArgs> TextAccept;public override string Caption{get{return value;}set{this.value=value;if(TextChange!=null)TextChange(this,new UITextChangeEventArgs());}}public void Enter(){if(TextAccept!=null)TextAccept(this,new UITextEditAcceptEventArgs());}}
 public class Button:WindowBase{public bool Selected,Toggle;public event Action<WindowBase,UIButtonClickEventArgs> Click;public void Press(){if(!Visible||!Enabled)return;if(Toggle)Selected=!Selected;if(Click!=null)Click(this,new UIButtonClickEventArgs());}}
 public static class UIManager{public static Vector2 Cursor;public static WindowBase GetMainWindow(){return new WindowBase{Area=new Rect(0,0,1280,900)};}public static Vector2 GetCursorPosition(){return Cursor;}}
 public static class UIUtils{public static UIImage GetUIImageFromThumbnailKey(object key){return new UIImage();}}
 public class ModalDialog:IDisposable{
  public enum PauseMode{PauseSimulator}public static bool EnableModalDialogs=true;public static string Layout;public static Action<ModalDialog> Script;public static int Created,Closed;public WindowBase Root{get{return mModalDialogWindow;}}protected WindowBase mModalDialogWindow;protected uint OkayID,CancelID,SelectedID;public bool Ended;
  public ModalDialog(string name,int id,bool b,PauseMode p,string group){if(name!="Elanvr.OpenForBusiness.TicketPrice")throw new Exception("wrong price layout");Created++;var doc=new XmlDocument();doc.Load(Layout);mModalDialogWindow=Read(doc.SelectSingleNode("/graph/object"));}
  static string Prop(XmlNode n,string key,string otherwise){XmlNode p=n.SelectSingleNode("prop[@name='"+key+"']");return p==null?otherwise:p.Attributes["value"].Value;}
  static WindowBase Read(XmlNode n){string kind=n.Attributes["cls"].Value;WindowBase w=kind=="Button"?(WindowBase)new Button():kind=="Text"?(WindowBase)new Text():kind=="TextEdit"?(WindowBase)new TextEdit():new Window();w.TextStyle=Convert.ToUInt32(Prop(n,"TextFont","0").Replace("0x",""),16);w.ID=Convert.ToUInt32(Prop(n,"ControlID","0").Replace("0x",""),16);string[] r=Prop(n,"Area","0,0,0,0").Split(',');w.Area=new Rect(Single.Parse(r[0],CultureInfo.InvariantCulture),Single.Parse(r[1],CultureInfo.InvariantCulture),Single.Parse(r[2],CultureInfo.InvariantCulture),Single.Parse(r[3],CultureInfo.InvariantCulture));w.IgnoreMouse=(Convert.ToUInt32(Prop(n,"WindowFlags","0").Replace("0x",""),16)&16)!=0;if(w is Button)((Button)w).Toggle=Prop(n,"ButtonType","1")=="2";foreach(XmlNode c in n.SelectNodes("prop[@name='Children']/object")){WindowBase child=Read(c);child.Parent=w;w.Children.Add(child);}return w;}
  public WindowBase Child(uint id){return Root.GetChildByID(0xD0FBF000+id,true);}public void StartModal(){if(Script!=null)Script(this);}protected void EndDialog(uint id){Ended=true;Closed++;}public virtual void OnTriggerOk(){}public virtual void OnTriggerCancel(){}public virtual void Dispose(){if(mModalDialogWindow!=null){mModalDialogWindow.Disposed=true;mModalDialogWindow=null;}}
  public uint Pointer(float x,float y){UIManager.Cursor=new Vector2(Root.Area.Left+x,Root.Area.Top+y);foreach(WindowBase c in Root.Children){if(!c.Visible||!c.Enabled||c.IgnoreMouse||x<c.Area.Left||x>=c.Area.Right||y<c.Area.Top||y>=c.Area.Bottom||!c.Hit())continue;if(c is Button)((Button)c).Press();return c.ID;}return 0;}
 }
}
namespace Elanvr.OpenForBusiness{
 public class BusinessData{public ulong LotId=1;public int AdmissionBaseRate=20,AdmissionHourly=23,AdmissionPriceMode;public int PaidSubscriptionRate=23;}
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static void Trace(string s){}}
 public static class Registry{public static BusinessData Business;public static BusinessData At(object lot){return Business;}}
 public static class BusinessUI{public static bool Authorized=true;public static bool Valid(Sims3.Gameplay.Actors.Sim s,BusinessData b){return s!=null&&b!=null&&Authorized&&Registry.Business==b;}}
 public static class TicketVenueValue{public static void Refresh(BusinessData b,bool force){}}
 public static class SaleTool{public static void Stop(){}}
 public static class OFBLayoutLocalization{public static void Prepare(WindowBase r,string n){}}
 public static class UiFontGuard{public static void Prepare(WindowBase r){}}
}
