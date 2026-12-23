// A deterministic native boundary for executing the production builder. It
// cannot test TS3 rendering, picking or routing, and never starts the game.
using System;using System.Collections.Generic;using Sims3.SimIFace;using Sims3.Gameplay.Core;using Sims3.Gameplay.Objects.ElanvrBusiness;
namespace Sims3.SimIFace{
 public struct ResourceKey{public ulong InstanceId;public uint TypeId,GroupId;public ResourceKey(ulong i,uint t,uint g){InstanceId=i;TypeId=t;GroupId=g;}}
 public struct ObjectGuid{public ulong Id;public ObjectGuid(ulong id){Id=id;}}
 public struct Vector3{public float x,y,z;public Vector3(float X,float Y,float Z){x=X;y=Y;z=Z;}public static Vector3 operator +(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);}}
 public struct Matrix44{public struct Position4{public Vector3 V3;}public Position4 pos;public int Turn;public Vector3 TransformVector(Vector3 p){return Turn==0?p:new Vector3(-p.z,p.y,p.x);}public Vector3 InverseTransformVector(Vector3 p){return Turn==0?p:new Vector3(p.z,p.y,-p.x);}public Vector3 InverseTransformPoint(Vector3 p){return InverseTransformVector(new Vector3(p.x-pos.V3.x,p.y-pos.V3.y,p.z-pos.V3.z));}}
 public struct LotLocation{public int mX,mZ;public sbyte mLevel;public static LotLocation Invalid;}
 public enum eRoomDefinition{Standard}public enum ProductVersion{BaseGame}
 public static class World{
  public delegate void WallsChangedEventHandler(object sender,WallsEventArgs e);public class WallsEventArgs:EventArgs{public ulong LotId;public WallsEventArgs(ulong lot){LotId=lot;}}
  public static event WallsChangedEventHandler OnWallsChangedCallback;public static void EmitWalls(ulong id){if(OnWallsChangedCallback!=null)OnWallsChangedCallback(null,new WallsEventArgs(id));}
  public static bool InvalidLot,Diagonal;public static float Floor;public static int Walls;public static Func<Vector3,int> WallMaskAt;
  public class FamilyFundsMakeChangeEventArgs:EventArgs{public int Amount;public FamilyFundsMakeChangeEventArgs(int n){Amount=n;}}
  public static ulong GetLotLocation(Vector3 p,ref LotLocation location){return InvalidLot?999:LotManager.sActiveBuildBuyLot.LotId;}
  public static float GetLevelHeight(float x,float z,int level){return Floor;}
  public static bool HasDiagonalWall(ulong id,LotLocation loc){return Diagonal;}
  public static bool WallExistsBetweenPoints(ulong id,Vector3 a,Vector3 b,eRoomDefinition room){float x=b.x-a.x,z=b.z-a.z;int mask=z>.5?1:x>.5?2:z<-.5?4:8;return((WallMaskAt==null?Walls:WallMaskAt(a))&mask)!=0;}
  public static void ObjectSetOpacity(ObjectGuid id,float opacity,float time){foreach(var o in CommercialAwning.All)if(o.ObjectId.Id==id.Id)o.Opacity=opacity;}
  public static void ObjectSetColorTint(ObjectGuid id,float r,float g,float b,float t){}
  public static void MarkLotWorthDirty(ulong lot){}
 }
}
namespace Sims3.Gameplay.Abstracts{public class GameObject{}}
namespace Sims3.Gameplay.Core{
 public class Lot{
  public ulong LotId;public Matrix44 WorldToLotTransform;
  public List<T> GetObjects<T>(){List<T> r=new List<T>();foreach(CommercialAwning o in CommercialAwning.All)if(o.InWorld&&!o.HasBeenDestroyed&&o.Lot==this&&o is T)r.Add((T)(object)o);return r;}
 }
 public static class LotManager{
  public static Lot sActiveBuildBuyLot;public static int Money=10000,Charges;public static bool RejectCharge;
  public static bool FamilyFundsMakeChange(object sender,World.FamilyFundsMakeChangeEventArgs e){Charges++;if(RejectCharge||Money+e.Amount<0)return false;Money+=e.Amount;return true;}
 }
}
namespace Sims3.Gameplay{
 public static class Queries{public static T[] GetObjects<T>(){List<T> list=new List<T>();foreach(var o in CommercialAwning.All)if(!o.HasBeenDestroyed&&o is T)list.Add((T)(object)o);return list.ToArray();}}
 public static class GlobalFunctions{
  public static int Created,FailCreateAt=-1;
  public static object CreateObjectOutOfWorld(string name,ProductVersion version){Created++;if(Created==FailCreateAt)return null;var obj=new CommercialAwning{ObjectId=new ObjectGuid((ulong)Created),Lot=LotManager.sActiveBuildBuyLot};CommercialAwning.All.Add(obj);return obj;}
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{
 public class CommercialAwning{
  public static List<CommercialAwning> All=new List<CommercialAwning>();public static bool FailAdd;
  public bool ToolMade,ToolPreview,TileRoot,InWorld,HasBeenDestroyed,VisibilityBound;public int TileX,TileZ,Style,DeckLevel,Price;public int ToolOrientationVersion;public int ToolSupportVersion;public float BaseHeight,Opacity=1;public ulong ToolModel;public Lot Lot;public ObjectGuid ObjectId;public Vector3 Position,Forward;public Vector3 ForwardVector{get{return Forward;}}
  public void InitialStoreDepreciation(int n){Price=n;}public void RefreshToolModel(){if(ToolModel==0)throw new Exception("Missing model");}
  public void SetPosition(Vector3 p){Position=p;}public void SetForward(Vector3 p){Forward=p;}
  public void AddToWorld(){if(FailAdd){FailAdd=false;throw new Exception("Native add failure");}InWorld=true;}public void RemoveFromWorld(){InWorld=false;}public void Destroy(){HasBeenDestroyed=true;InWorld=false;}
 }
}
namespace Sims3.UI{
 public class BuildModel{public bool Free;public bool NoCharge(){return Free;}public int AvailableFunds{get{return LotManager.Money;}}}
 public class Responder{public static readonly Responder Instance=new Responder();public BuildModel BuildModel=new BuildModel();}
}
namespace Elanvr.OpenForBusiness{
 public static class Bootstrap{public static void Error(string label,Exception e){}public static void Trace(string s){}}
 public static class BusinessContext{public static bool Editing=true;}
}

namespace Elanvr.OpenForBusiness{public static class AwningVisibility{public static void Bind(Sims3.Gameplay.Objects.ElanvrBusiness.CommercialAwning obj){obj.VisibilityBound=true;}}}

// Optional UI scaling boundary; legacy scenarios run at their original scale.
namespace Elanvr.OpenForBusiness {
 public static class TinyUIFixForTS3Integration
 {
  public delegate float FloatGetter();
  public static FloatGetter getUIScale=delegate{return 1f;};
 }
 public static class OFBUIScale
 {
  public static float Factor {get{float value=TinyUIFixForTS3Integration.getUIScale();return Single.IsNaN(value)||Single.IsInfinity(value)||value<=0?1f:value;}}
  public static float Pixels(float value){return value*Factor;}
  public static Sims3.UI.Rect Design(float left,float top,float right,float bottom){float s=Factor;return new Sims3.UI.Rect(left*s,top*s,right*s,bottom*s);}
  public static Sims3.UI.Rect Center(float width,float height,float margin)
  {Sims3.UI.Rect screen=Sims3.UI.UIManager.GetMainWindow().Area;float s=Factor; width*=s;height*=s;margin*=s;float x=Math.Max(margin,(screen.Width-width)/2),y=Math.Max(margin,(screen.Height-height)/2);return new Sims3.UI.Rect(x,y,x+width,y+height);}
 }
}
