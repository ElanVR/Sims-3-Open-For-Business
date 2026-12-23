using System;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // Discovered and assigned by Tiny UI Fix, with no reference or dependency.
 public static class TinyUIFixForTS3Integration
 {
  public delegate float FloatGetter();
  public static FloatGetter getUIScale=delegate{return 1f;};
 }
 public static class OFBUIScale
 {
  public static float Factor {get{float value=TinyUIFixForTS3Integration.getUIScale();return Single.IsNaN(value)||Single.IsInfinity(value)||value<=0?1f:value;}}
  public static float Pixels(float value){return value*Factor;}
  public static Rect Design(float left,float top,float right,float bottom){float s=Factor;return new Rect(left*s,top*s,right*s,bottom*s);}
  public static Rect Center(float width,float height,float margin)
  {Rect screen=UIManager.GetMainWindow().Area;float s=Factor; width*=s;height*=s;margin*=s;float x=Math.Max(margin,(screen.Width-width)/2),y=Math.Max(margin,(screen.Height-height)/2);return new Rect(x,y,x+width,y+height);}
 }
 public static class UiFontGuard
 {
  // Private OFB styles from old/generated layouts may still be present when a
  // UI scaling patch has not been regenerated. Never replace global TS3 CSS.
  public static uint NativeStyle(uint style)
  {uint n=style-0xD0FC0100;return n==0?0x062eae05u:n==1?0x062eae02u:n==5?0x062eae06u:n==6||n==7?0x062eae00u:n==8?0x062eae07u:0x062eae06u;}
  public static void Prepare(WindowBase root)
  {
   if(root==null||root.Disposed)return;Text text=root as Text;
   if(text!=null&&text.TextStyle>=0xD0FC0100&&text.TextStyle<=0xD0FC0108)text.TextStyle=NativeStyle(text.TextStyle);
   for(uint n=0;n<4096;n++){WindowBase child=root.GetChildByIndex(n);if(child==null)break;Prepare(child);}
  }
 }
}
