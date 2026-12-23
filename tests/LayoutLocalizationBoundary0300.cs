using System;
using System.Collections.Generic;
namespace Sims3.SimIFace
{
 public struct Vector2{public float x,y;public Vector2(float px,float py){x=px;y=py;}}
 public struct Rect{public float Width,Height;public Rect(float w,float h){Width=w;Height=h;}}
 public static class StringTable
 {
  public static string CurrentLocale="es-ES";public static int Lookups;
  private static readonly Dictionary<string,string> Values=new Dictionary<string,string>();
  public static string GetLocale(){return CurrentLocale;}
  public static void Put(string locale,string key,string value){Values[locale+"|"+key]=value;}
  public static bool GetLocalizedString(string key,out string text){Lookups++;return Values.TryGetValue(CurrentLocale+"|"+key,out text);}
 }
}
namespace Sims3.UI
{
 using Sims3.SimIFace;
 public class UIHitTestEventArgs:EventArgs{public bool HitTestResult,Handled;}
 public delegate void HitTestHandler(WindowBase w,UIHitTestEventArgs e);
 public static class UIManager{public static Vector2 GetCursorPosition(){return new Vector2(0,0);}}
 public class WindowBase
 {
  public uint ID;public bool Disposed,ComplexHitTesting;public string Caption="",TooltipText="",AreaLiteral="";
  public Rect Area=new Rect(100,100);public readonly List<WindowBase> Children=new List<WindowBase>();
  public event HitTestHandler HitTest;
  public Vector2 ScreenToWindow(Vector2 point){return point;}
  public void MoveToFront(){}
  public WindowBase GetChildByID(uint id,bool recurse)
  {
   foreach(WindowBase child in Children)if(child.ID==id)return child;
   if(recurse)foreach(WindowBase child in Children){WindowBase found=child.GetChildByID(id,true);if(found!=null)return found;}
   return null;
  }
 }
}
namespace Elanvr.OpenForBusiness{public static class UiFontGuard{public static void Prepare(Sims3.UI.WindowBase root){}}}
