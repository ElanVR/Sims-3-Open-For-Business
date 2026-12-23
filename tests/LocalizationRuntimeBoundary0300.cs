using System;
using System.Collections.Generic;
namespace Sims3.SimIFace
{
 public static class StringTable
 {
  public static string CurrentLocale="es-ES",LastKey;
  public static bool FailLocale,FailLookup,EmptyLookup;
  public static int Lookups;
  private static readonly Dictionary<string,string> Values=new Dictionary<string,string>();
  public static string GetLocale(){if(FailLocale)throw new InvalidOperationException("native unavailable");return CurrentLocale;}
  public static void Put(string locale,string key,string value){Values[locale+"|"+key]=value;}
  public static bool GetLocalizedString(string key,out string text)
  {
   LastKey=key;Lookups++;if(FailLookup)throw new InvalidOperationException("native unavailable");
   if(EmptyLookup){text=string.Empty;return true;}return Values.TryGetValue(CurrentLocale+"|"+key,out text);
  }
 }
 public struct Rect{public float Width;public Rect(float width){Width=width;}}
}
namespace Sims3.UI
{
 using Sims3.SimIFace;
 public class WindowBase
 {
  public bool Disposed;public readonly List<WindowBase> Children=new List<WindowBase>();
  public WindowBase GetChildByIndex(uint n){return n<Children.Count?Children[(int)n]:null;}
 }
 public class Text:WindowBase
 {
  public enum TextWrapModes{kTWNone,Wrapped}
  public enum OverflowModes{kTONone,Clipped}
  public Rect Area=new Rect(100);public string Caption="Original";
  public TextWrapModes WordWrap=TextWrapModes.Wrapped;public OverflowModes Overflow=OverflowModes.Clipped;
  public uint TextStyle;public int Measures;public bool FontLoaded=true;
  public void AutoSize(bool value){Measures++;Area=new Rect(FontLoaded?42:0);}
 }
}
namespace Elanvr.OpenForBusiness{public static class Bootstrap{public static void Trace(string text){}}}
