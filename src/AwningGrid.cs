using System;using System.Collections.Generic;
namespace Elanvr.OpenForBusiness
{
 // Pure topology. Coordinates are lot-local metres (one Build tile), never
 // world X/Z or routing-grid quadrants. Native calls live in AwningBuilder.
 public sealed class AwningCell
 {
  public int X,Z,Level,Style;public float Height;
  public AwningCell Copy(){return new AwningCell{X=X,Z=Z,Level=Level,Style=Style,Height=Height};}
  public string Key{get{return X+","+Z;}}
 }
 public struct AwningShape{public string Piece;public int Turns;public AwningShape(string piece,int turns){Piece=piece;Turns=turns;}}
 public static class AwningGrid
 {
  public const int MaxTiles=1024;
  public static string Key(int x,int z){return x+","+z;}
  public static Dictionary<string,AwningCell> Copy(Dictionary<string,AwningCell> cells)
  {Dictionary<string,AwningCell> result=new Dictionary<string,AwningCell>();foreach(AwningCell c in cells.Values)result.Add(c.Key,c.Copy());return result;}
  public static int Price(int style){return AwningCatalog.Prices[style];}
  public static int Value(Dictionary<string,AwningCell> cells){int price=0;foreach(AwningCell c in cells.Values)price+=Price(c.Style);return price;}
  public static bool Change(Dictionary<string,AwningCell> source,int x0,int z0,int x1,int z1,int level,int style,float height,bool erase,out Dictionary<string,AwningCell> result,out string error)
  {
   result=null;error=null;if(style<0||style>=13){error=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Estilo de toldo inválido.");return false;}
   int left=Math.Min(x0,x1),right=Math.Max(x0,x1),bottom=Math.Min(z0,z1),top=Math.Max(z0,z1);
   if(((long)right-left+1)*((long)top-bottom+1)>MaxTiles){error=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Dibuja el toldo en secciones de hasta 1.024 casillas.");return false;}
   Dictionary<string,AwningCell> next=Copy(source);bool changed=false;
   for(int z=bottom;z<=top;z++)for(int x=left;x<=right;x++){
    string key=Key(x,z);AwningCell old;
    if(erase){if(next.Remove(key))changed=true;continue;}
    if(next.TryGetValue(key,out old)){if(old.Style!=style){error=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Borra el otro estilo antes de sustituirlo.");return false;}continue;}
    next[key]=new AwningCell{X=x,Z=z,Style=style,Level=level,Height=height};changed=true;
   }
   if(!changed){error=global::Elanvr.OpenForBusiness.OFBLocalization.Text("No hay cambios en esa selección.");return false;}
   if(next.Count>MaxTiles){error=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Hay demasiadas casillas de toldo en esta planta.");return false;}
   // Equal styles join; unlike styles retain the original one-tile gap.
   foreach(AwningCell c in next.Values)for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++){
    AwningCell other;if(next.TryGetValue(Key(c.X+x,c.Z+z),out other)&&other.Style!=c.Style){error=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Deja una casilla entre estilos diferentes.");return false;}
   }
   result=next;return true;
  }
  public static bool Same(Dictionary<string,AwningCell> cells,AwningCell c,int x,int z)
  {AwningCell other;return cells.TryGetValue(Key(c.X+x,c.Z+z),out other)&&other.Style==c.Style&&Math.Abs(other.Height-c.Height)<.08f;}
  public static int TurnMask(int mask,int turns)
  {for(int n=0;n<turns;n++)mask=((mask<<1)&15)|((mask>>3)&1);return mask;}
  public static AwningShape Orient(string piece,int original,int wanted)
  {for(int turn=0;turn<4;turn++)if(TurnMask(original,turn)==wanted)return new AwningShape(piece,turn);throw new ArgumentException("Invalid awning orientation");}
  public static AwningShape Shape(int neighbours,int diagonals,bool wall)
  {
   int count=0;for(int n=0;n<4;n++)if((neighbours&(1<<n))!=0)count++;
   if(count==0)return new AwningShape("Isolated",0);
   // COORDINATES maps the original open/high -Y edge to native -Z.
   if(count==1)return Orient(wall?"HCap":"HCapPole",4,neighbours);
   if(count==2){if(neighbours==5||neighbours==10)return Orient("HExt",5,neighbours);
    int corner=neighbours==3?1:neighbours==6?2:neighbours==12?4:8;
    return Orient((diagonals&corner)!=0?"QCap":"HCorner",(diagonals&corner)!=0?12:6,neighbours);}
   if(count==3){int missing=(~neighbours)&15;int turn=0;while(TurnMask(11,turn)!=neighbours)turn++;
    int backA=1<<((turn+3)%4),backB=1<<turn;int d=((diagonals&backA)!=0?1:0)+((diagonals&backB)!=0?1:0);
    if(d==2)return Orient("QExt",4,TurnMask(missing,2));
    return new AwningShape(d==0?"HT":"QT",turn);
   }
   if(diagonals==15)return new AwningShape("Tile",0);
   if(diagonals==0)return new AwningShape("HCross",0);
   // Original QT has a broad back (SE+SW quarters) and a narrow front.
   // QCross has three broad quarters, with its valley in the NE quarter.
   // These are full four-way junctions; select their facing from diagonals.
   for(int turn=0;turn<4;turn++){
    if(TurnMask(6,turn)==diagonals)return new AwningShape("QT",turn);
    if(TurnMask(14,turn)==diagonals)return new AwningShape("QCross",turn);
   }
   return new AwningShape("QCross",0);
  }
  public static AwningShape Shape(Dictionary<string,AwningCell> cells,AwningCell c,int walls)
  {
   int mask=walls,diagonal=0;int[] dx={0,1,0,-1},dz={1,0,-1,0};
   for(int n=0;n<4;n++){if(Same(cells,c,dx[n],dz[n]))mask|=1<<n;if(Same(cells,c,dx[n]+dx[(n+1)%4],dz[n]+dz[(n+1)%4]))diagonal|=1<<n;
    if((walls&(1<<n))!=0)diagonal|=(1<<n)|(1<<((n+3)%4));}
   return Shape(mask,diagonal,walls!=0);
  }
 }

 // Native-frame offsets measured from the original beam geometry. Separate
 // poles must meet their roof, rather than the construction tile's vertices.
 public struct AwningSupport
 {
  public float X,Z;public int Sides;
  public AwningSupport(float x,float z,int sides){X=x;Z=z;Sides=sides;}
 }
 public static class AwningSupports
 {
  // Half-width, cap depth, mirrored isolated depth, QCap diagonal, HCorner diagonal.
  private static readonly float[][] Profiles=new float[][]{
   new float[]{0.437500f,0.170700f,0.489902f,0.069672f,0.443440f}, // awningIntl
   new float[]{0.437500f,-0.081441f,0.239414f,0.254862f,0.299365f}, // awningRoundBlueStripes
   new float[]{0.437500f,-0.063038f,0.252238f,0.265872f,0.309535f}, // awningRoundBrassBlue
   new float[]{0.437500f,-0.063038f,0.252238f,0.265872f,0.309535f}, // awningRoundCreamGreen
   new float[]{0.437500f,-0.081441f,0.239414f,0.254862f,0.299365f}, // awningRoundGreenStripes
   new float[]{0.437500f,0.252411f,0.472063f,0.437500f,0.437396f}, // awningSlantBlue
   new float[]{0.437500f,0.252411f,0.472063f,0.437500f,0.437396f}, // awningSlantBlueStripes
   new float[]{0.437500f,0.252411f,0.472063f,0.437500f,0.437396f}, // awningSlantRed
   new float[]{0.437500f,0.252411f,0.472063f,0.437500f,0.437396f}, // awningSlantRedStripes
   new float[]{0.437500f,0.018625f,0.443625f,0.432527f,0.432495f}, // awningStoryBookMidas
   new float[]{0.437500f,0.018625f,0.443625f,0.432527f,0.432495f}, // awningStoryBookPurple
   new float[]{0.437500f,0.018625f,0.443625f,0.432527f,0.432495f}, // awningStoryBookRose
   new float[]{0.437500f,0.018625f,0.443625f,0.432527f,0.432495f}, // awningStoryBookWhite
  };
  public static AwningSupport[] Get(int style,string piece,int turns)
  {
   float[] p=Profiles[style];AwningSupport[] points;
   if(piece=="Isolated")points=new AwningSupport[]{new AwningSupport(-p[0],p[2],9),new AwningSupport(p[0],p[2],3),new AwningSupport(p[0],-p[2],6),new AwningSupport(-p[0],-p[2],12)};
   else if(piece=="HCap")points=new AwningSupport[]{new AwningSupport(-p[0],p[1],9),new AwningSupport(p[0],p[1],3)};
   else if(piece=="QCap")points=new AwningSupport[]{new AwningSupport(p[3],p[3],3)};
   else if(piece=="HCorner")points=new AwningSupport[]{new AwningSupport(-p[4],p[4],9)};
   else return new AwningSupport[0]; // Original HCapPole/HT/QT/cross meshes include their own posts.
   for(int i=0;i<points.Length;i++)for(int t=0;t<turns;t++)points[i]=new AwningSupport(points[i].Z,-points[i].X,AwningGrid.TurnMask(points[i].Sides,1));
   return points;
  }
 }
}
