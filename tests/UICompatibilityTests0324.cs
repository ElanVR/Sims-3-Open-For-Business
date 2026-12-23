using System;using System.Collections.Generic;using Sims3.UI;using Sims3.SimIFace;using Elanvr.OpenForBusiness;
namespace Sims3.SimIFace {
 public struct Vector2{public float x,y;public Vector2(float a,float b){x=a;y=b;}}
 public struct Rect{public Vector2 TopLeft,BottomRight;public float Width{get{return BottomRight.x-TopLeft.x;}}public float Height{get{return BottomRight.y-TopLeft.y;}}public Rect(float a,float b,float c,float d){TopLeft=new Vector2(a,b);BottomRight=new Vector2(c,d);}}
}
namespace Sims3.UI {
 public class WindowBase{public bool Disposed,Visible=true;public uint ID;public WindowBase Parent;public Rect Area;public readonly List<WindowBase> Children=new List<WindowBase>();public float OffsetX,OffsetY;public WindowBase GetChildByIndex(uint n){return n<Children.Count?Children[(int)n]:null;}public Vector2 WindowToScreen(Vector2 v){return new Vector2(v.x+OffsetX,v.y+OffsetY);}public Vector2 ScreenToWindow(Vector2 v){return new Vector2(v.x-OffsetX,v.y-OffsetY);}}
 public class Text:WindowBase{public uint TextStyle;}
 public static class UIManager{public static WindowBase Main=new WindowBase{Area=new Rect(0,0,1920,1080)};public static WindowBase GetMainWindow(){return Main;}}
 public class NotificationManager{public static NotificationManager Instance;public WindowBase NotificationHolder;}
}
namespace Elanvr.OpenForBusiness {
 public static class Ts2Skin{public static bool Hit(uint id,float x,float y,float w,float h){return x>=0&&y>=0&&x<w&&y<h;}}
 // Production method bodies are injected by the verifier, not rewritten here.
 public static partial class TrackerProbe{
  public static WindowBase sRoot,sMain=UIManager.Main;public static bool sCollapsed,sExpanded=true;public static int sView;
  public static void Place(){Position(sMain.Area);}public static bool Click(float x,float y){return TrackerHit(x,y);}
 }
}
class UICompatibilityTests0324{
 static int checks;static void Check(bool yes,string why){if(!yes)throw new Exception(why);checks++;}static void Near(float a,float b){Check(Math.Abs(a-b)<.002f,a+" != "+b);}
 static void Main(){
  Near(OFBUIScale.Factor,1); // Absence of Tiny UI Fix needs no special setup.
  foreach(float scale in new float[]{1f,1.25f,1.5f,2f,2.5f}){
   TinyUIFixForTS3Integration.getUIScale=delegate{return scale;};Rect modal=OFBUIScale.Center(774,548,0);Near(modal.Width,774*scale);Near(modal.Height,548*scale);Near(modal.TopLeft.x,Math.Max(0,(1920-774*scale)/2));
   Rect tile=OFBUIScale.Design(256,136,486,480);Near(tile.TopLeft.x,256*scale);Near(tile.Width,230*scale);
   TrackerProbe.sRoot=new WindowBase{Parent=new WindowBase()};NotificationManager.Instance=null;TrackerProbe.Place();Rect hud=TrackerProbe.sRoot.Area;Near(hud.Width,512*scale);Near(hud.Height,177*scale);Near(hud.TopLeft.x,Math.Max(4*scale,1920-512*scale));
   Check(TrackerProbe.Click(430*scale,30*scale),"scaled tracker hit");Check(!TrackerProbe.Click(510*scale,175*scale),"transparent tracker corner");
   TrackerProbe.sCollapsed=true;Check(!TrackerProbe.Click(100*scale,80*scale),"collapsed panel is click-through");TrackerProbe.sCollapsed=false;
   NotificationManager.Instance=new NotificationManager{NotificationHolder=new WindowBase{Area=new Rect(0,0,100,100),OffsetY=30}};TrackerProbe.Place();Near(TrackerProbe.sRoot.Area.TopLeft.y,Math.Min(130+8*scale,Math.Max(4*scale,1080-417*scale)));
   // Parent/screen conversion is already physical; do not scale its offset.
   TrackerProbe.sRoot.Parent.OffsetX=70;TrackerProbe.Place();Near(TrackerProbe.sRoot.Area.TopLeft.x,Math.Max(4*scale,1850-512*scale));
  }
  foreach(float bad in new float[]{0,-1,Single.NaN,Single.PositiveInfinity}){TinyUIFixForTS3Integration.getUIScale=delegate{return bad;};Near(OFBUIScale.Factor,1);}
  WindowBase root=new WindowBase();for(uint n=0;n<9;n++)root.Children.Add(new Text{TextStyle=0xd0fc0100+n});Text foreign=new Text{TextStyle=0x12345678};root.Children.Add(foreign);UiFontGuard.Prepare(root);for(int n=0;n<9;n++)Check(((Text)root.Children[n]).TextStyle<0xd0fc0100,"private style resolves to native");Check(foreign.TextStyle==0x12345678,"foreign style never modified");
  Console.WriteLine(checks+" UI compatibility assertions PASS; native drawing not exercised.");
 }
}
