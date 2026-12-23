using System;
using System.Collections.Generic;
using Sims3.SimIFace;
using Sims3.UI;
class UiRuntimeTests
{
 static int checks;
 static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
 static WindowBase W(uint n){return new WindowBase{ID=0xD0FB1000+n};}
 static Text T(uint n,uint style,float measured){return new Text{ID=0xD0FB1000+n,TextStyle=style,MeasuredWidth=measured,Caption="Caption retained",Area=new Rect(11,17,165,41),WordWrap=Text.TextWrapModes.kTWOn,Overflow=Text.OverflowModes.kTOClip};}
 static void Main()
 {
  WindowBase root=W(0),pane=W(0x900),bg=W(7),icon=W(10),frame=W(9),paneBg=W(0xA00),cash=W(0x901),fill=W(0x310),glass=W(0x300);Text label=T(4,0xD0FC0103,0),title=T(0xA10,0xD0FC0106,63);
  // Start with the broken order: backgrounds in front of labels and buttons.
  root.Add(pane);root.Add(bg);root.Add(icon);root.Add(label);root.Add(frame);pane.Add(paneBg);pane.Add(title);root.Add(cash);cash.Add(glass);cash.Add(fill);
  Elanvr.OpenForBusiness.Ts2Skin.PrepareLayout(root,"Elanvr.OpenForBusiness.Tracker");
  Check(root.Children.IndexOf(icon)<root.Children.IndexOf(bg),"tracker icon above puck");
  Check(root.Children.IndexOf(bg)<root.Children.IndexOf(pane),"puck above side pane");
  Check(pane.Children.IndexOf(title)<pane.Children.IndexOf(paneBg),"title above pane background");
  Check(root.Children.IndexOf(label)<root.Children.IndexOf(bg),"rank label above puck");
  Check(cash.Children.IndexOf(glass)<cash.Children.IndexOf(fill),"original glass and centre line stay above changing cash fill");Check(!Elanvr.OpenForBusiness.Ts2Skin.Hit(0xabba8000,0,0,147,148),"transparent tracker corner cannot intercept world clicks");Check(Elanvr.OpenForBusiness.Ts2Skin.Hit(0xabba8000,80,80,147,148),"visible tracker body remains interactive");Check(!Elanvr.OpenForBusiness.Ts2Skin.Hit(0xabba8005,1,1,470,147),"transparent side-pane corner permits world clicks");Check(Elanvr.OpenForBusiness.Ts2Skin.Hit(0xabba8005,150,60,470,147),"visible side pane catches clicks");
  Check(label.TextStyle==0x062eae06,"unavailable font uses native TS3 style");
  Check(title.TextStyle==0xD0FC0106,"available original font retained");
  foreach(Text t in new Text[]{label,title}){Check(t.Caption=="Caption retained","font probe preserves caption");Check(t.Area.Width==154&&t.Area.Height==24,"font probe preserves geometry");Check(t.WordWrap==Text.TextWrapModes.kTWOn,"probe preserves wrapping");Check(t.Overflow==Text.OverflowModes.kTOClip,"probe preserves clipping");Check(t.MeasureCalls==1,"style measured once");}
  Elanvr.OpenForBusiness.Ts2Skin.PrepareLayout(root,"Elanvr.OpenForBusiness.Tracker");Check(title.MeasureCalls==1,"cached font avoids remeasurement");
  WindowBase price=W(0x500),priceBg=W(0x5F0),segment=W(0x510),okay=W(0x501);price.Add(priceBg);price.Add(segment);price.Add(okay);
  Elanvr.OpenForBusiness.Ts2Skin.PrepareLayout(price,"Elanvr.OpenForBusiness.Price");Check(price.Children.IndexOf(segment)<price.Children.IndexOf(priceBg),"price wedge above background");Check(price.Children.IndexOf(okay)<price.Children.IndexOf(priceBg),"price accept above background");
  WindowBase hire=W(0x500),hireBg=W(0x5F0),portrait=W(0x553);hire.Add(hireBg);hire.Add(portrait);
  Elanvr.OpenForBusiness.Ts2Skin.PrepareLayout(hire,"Elanvr.OpenForBusiness.Hire");Check(hire.Children.IndexOf(portrait)<hire.Children.IndexOf(hireBg),"shared root ID cannot apply price layers to hiring");
  Text throws=T(99,0xD0FC0108,30);throws.ThrowOnMeasure=true;Elanvr.OpenForBusiness.UiFontGuard.Prepare(throws);Check(throws.TextStyle==0x062eae07,"measurement failure recovers text");Check(throws.Caption=="Caption retained"&&throws.Area.Width==154,"failed probe restores content and geometry");
  Text native=T(98,0x062eae08,30);Elanvr.OpenForBusiness.UiFontGuard.Prepare(native);Check(native.MeasureCalls==0&&native.TextStyle==0x062eae08,"native font untouched");
  Elanvr.OpenForBusiness.Ts2Skin.PrepareLayout(null,"anything");root.Disposed=true;Elanvr.OpenForBusiness.Ts2Skin.PrepareLayout(root,"Elanvr.OpenForBusiness.Tracker");Check(root.Disposed,"null and disposed layouts ignored");
  Console.WriteLine(checks+" UI runtime assertions passed (native drawing/font APIs simulated; no game executed)");
 }
}
namespace Elanvr.OpenForBusiness{public static class Bootstrap{public static void Trace(string text){}}}
namespace Sims3.SimIFace
{
 public struct Vector2{public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}}
 public struct Rect{public float Width,Height;public Rect(float l,float t,float r,float b){Width=r-l;Height=b-t;}}
}
namespace Sims3.UI
{
 public class WindowBase
 {
  public uint ID,TextStyle;public bool Disposed,ComplexHitTesting;public Rect Area;public WindowBase Parent;public readonly List<WindowBase> Children=new List<WindowBase>();
  public event Action<WindowBase,UIHitTestEventArgs> HitTest;
  public Vector2 ScreenToWindow(Vector2 p){return p;}
  public void Add(WindowBase w){w.Parent=this;Children.Add(w);}
  public WindowBase GetChildByIndex(uint n){return n<Children.Count?Children[(int)n]:null;}
  public WindowBase GetChildByID(uint id,bool recursive){foreach(WindowBase c in Children){if(c.ID==id)return c;if(recursive){WindowBase found=c.GetChildByID(id,true);if(found!=null)return found;}}return null;}
  public void MoveToFront(){if(Parent==null)return;Parent.Children.Remove(this);Parent.Children.Insert(0,this);}
 }
 public class Text:WindowBase
 {
  public enum TextWrapModes{kTWNone,kTWOn}public enum OverflowModes{kTONone,kTOClip}
  public string Caption;public TextWrapModes WordWrap;public OverflowModes Overflow;public float MeasuredWidth;public bool ThrowOnMeasure;public int MeasureCalls;
  public void AutoSize(bool vertical){MeasureCalls++;Area=new Rect(0,0,MeasuredWidth,1);if(ThrowOnMeasure)throw new Exception("Unavailable font");}
 }
 public class UIHitTestEventArgs{public bool Handled,HitTestResult;}
 public static class UIManager{public static WindowBase GetMainWindow(){return null;}public static Vector2 GetCursorPosition(){return new Vector2();}}
}
