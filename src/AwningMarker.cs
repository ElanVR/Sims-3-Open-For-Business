using System;
using System.Collections.Generic;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // Screen projection of the construction vertices, with the game's original
 // foundation post icon. Noninteractive children cannot swallow scene input.
 internal sealed class AwningMarker : IDisposable
 {
  private Window Root;private readonly Window Main;private const uint Base=0xd0fba000;
  private readonly Dictionary<int,WindowBase> Controls=new Dictionary<int,WindowBase>();private WindowBase Post;
  internal AwningMarker(Window main)
  {
   Main=main;Root=UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey("Elanvr.OpenForBusiness.Awning.Marker",0),main).GetWindowByExportID(1)as Window;
   if(Root==null)throw new InvalidOperationException("Falta el marcador de toldos.");
   try{Root.IgnoreMouse=true;Root.Visible=false;Post=Require(Base+1);
    for(int i=100;i<196;i++)Controls.Add(i,Require(Base+(uint)i));
    for(int i=200;i<232;i++)Controls.Add(i,Require(Base+(uint)i));
   }catch{Root.Dispose();Root=null;throw;}
  }
  private WindowBase Require(uint id)
  {WindowBase control=Root.GetChildByID(id,true);if(control==null)throw new InvalidOperationException("Falta el control del marcador de toldos: "+id.ToString("x8"));control.IgnoreMouse=true;return control;}
  private bool Project(Vector3 position,out Vector2 screen)
  {screen=new Vector2();Vector2 raw;if(!World.GetScreenSpacePos(position,out raw))return false;screen=Main.ScreenToWindow(raw);return true;}
  private void Segment(int first,int count,Vector2 a,Vector2 b,uint color,bool solid)
  {
   for(int i=0;i<count;i++){
    WindowBase dot=Controls[first+i];float f=(i+.5f)/count,x=a.x+(b.x-a.x)*f,y=a.y+(b.y-a.y)*f;
    float w=solid?Math.Max(2,Math.Abs(b.x-a.x)/count+1):3,h=solid?Math.Max(2,Math.Abs(b.y-a.y)/count+1):3;
    dot.Area=new Rect(x-w*.5f,y-h*.5f,x+w*.5f,y+h*.5f);dot.FillColor=new Color(color);dot.Visible=true;
   }
  }
  internal void Show(Lot lot,AwningRectangle r,float height,bool valid)
  {
   if(Root==null||Root.Disposed)return;Root.Area=new Rect(0,0,Main.Area.Width,Main.Area.Height);
   Vector2[] p=new Vector2[4];int[] x={r.X0,r.X1+1,r.X1+1,r.X0},z={r.Z0,r.Z0,r.Z1+1,r.Z1+1};
   for(int i=0;i<4;i++)if(!Project(AwningBuilder.Position(lot,x[i],z[i],height+.03f),out p[i])){Hide();return;}
   uint color=valid?0xffe5ffffu:0xffff5555u;for(int i=0;i<4;i++)Segment(100+i*24,24,p[i],p[(i+1)%4],color,false);
   Vector2 top;Vector3 post=AwningBuilder.Position(lot,r.X0,r.Z0,height+1.8f);
   if(!Project(post,out top)){Hide();return;}Segment(200,32,p[0],top,color,true);
   WindowBase icon=Post;icon.Area=new Rect(top.x-OFBUIScale.Pixels(32),top.y-OFBUIScale.Pixels(32),top.x+OFBUIScale.Pixels(32),top.y+OFBUIScale.Pixels(32));icon.ShadeColor=new Color(valid?0xffffffffu:0xffff7777u);
   Root.Visible=true;Root.MoveToFront();
  }
  internal void Hide(){if(Root!=null&&!Root.Disposed)Root.Visible=false;}
  public void Dispose(){if(Root!=null&&!Root.Disposed)Root.Dispose();Root=null;}
 }
}
