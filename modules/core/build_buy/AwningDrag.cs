using System;
namespace Elanvr.OpenForBusiness
{
 // Construction drags run between grid vertices, as in the foundation tool.
 // The builder consumes inclusive tile coordinates, so the far vertex is excluded.
 public struct AwningRectangle
 {
  public int X0,Z0,X1,Z1;
  public int Width {get{return X1-X0+1;}}
  public int Depth {get{return Z1-Z0+1;}}
 }
 public static class AwningDrag
 {
  public static int Snap(float coordinate){return (int)Math.Floor(coordinate+.5f);}
  public static AwningRectangle Rectangle(int x0,int z0,int x1,int z1)
  {
   AwningRectangle r=new AwningRectangle();r.X0=Math.Min(x0,x1);r.Z0=Math.Min(z0,z1);
   r.X1=Math.Max(r.X0,Math.Max(x0,x1)-1);r.Z1=Math.Max(r.Z0,Math.Max(z0,z1)-1);return r;
  }
  // Project a native floor pick onto the displayed storey's construction plane.
  // A canopy or a floor on another storey must not shift the construction grid.
  public static bool Project(float cameraX,float cameraY,float cameraZ,float pickX,float pickY,float pickZ,float height,out float x,out float z)
  {
   x=pickX;z=pickZ;float dy=pickY-cameraY;if(Math.Abs(dy)<.001f)return false;
   float t=(height-cameraY)/dy;if(t<=0||float.IsNaN(t)||float.IsInfinity(t))return false;
   x=cameraX+(pickX-cameraX)*t;z=cameraZ+(pickZ-cameraZ)*t;return !float.IsNaN(x)&&!float.IsNaN(z)&&!float.IsInfinity(x)&&!float.IsInfinity(z);
  }
 }
}
