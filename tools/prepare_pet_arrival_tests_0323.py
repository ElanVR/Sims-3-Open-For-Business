"""Extend original delivery boundaries with native placement collaborators."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def main():
 s=(B/'tests/PetDeliveryTests0320.cs').read_text(encoding='utf8')
 s=s.replace('public class PersistableAttribute:Attribute{}','public class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool v){}}')
 s=s.replace('public struct Vector3{}','''public struct Vector3{public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}public static Vector3 Invalid=new Vector3(float.MaxValue,0,0),UnitZ=new Vector3(0,0,1);public float Length(){return(float)Math.Sqrt(x*x+y*y+z*z);}public static Vector3 operator+(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);}public static Vector3 operator-(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}public static Vector3 operator*(Vector3 a,float n){return new Vector3(a.x*n,a.y*n,a.z*n);}public static bool operator==(Vector3 a,Vector3 b){return a.x==b.x&&a.y==b.y&&a.z==b.z;}public static bool operator!=(Vector3 a,Vector3 b){return!(a==b);}public override bool Equals(object o){return o is Vector3&&this==(Vector3)o;}public override int GetHashCode(){return x.GetHashCode();}}''')
 s=s.replace('public static class World{public static bool ResourceExists(ResourceKey k){return true;}}','''[Flags]public enum FindGoodLocationBooleans{Routable=1,PreferEmptyTiles=2}
 public static class World{
  public struct FindGoodLocationParams{public Vector3 StartPosition;public float MaximumSearchRadius;public int RequiredRoomID;public FindGoodLocationBooleans BooleanConstraints;public FindGoodLocationParams(Vector3 p){StartPosition=p;MaximumSearchRadius=10000000;RequiredRoomID=-1;BooleanConstraints=FindGoodLocationBooleans.Routable|FindGoodLocationBooleans.PreferEmptyTiles;}}
  public static bool Routable=true,WrongRoom;public static bool ResourceExists(ResourceKey k){return true;}public static int GetRoomId(Vector3 p){return WrongRoom&&p.x!=10?9:0;}public static bool IsSimRoutable(float x,float z){return Routable;}
 }''')
 s=s.replace('public Vector3 EntryPoint(){return new Vector3();}','public Vector3 Entry=new Vector3(10,0,20);public Vector3 EntryPoint(){return Entry;}')
 s=s.replace('public class Sim{public bool HasBeenDestroyed;','public class Sim{public static Sim ActiveActor;public bool InWorld=true;public Sims3.Gameplay.Core.Lot LotCurrent;public Vector3 ForwardVector=Vector3.UnitZ;public bool HasBeenDestroyed;')
 s=s.replace('public static bool NullInstantiation;','public static bool NullInstantiation;public static int InstantiateCalls;')
 s=s.replace('public Sim Instantiate(Vector3 p){if(InstantiateYield!=null)InstantiateYield();if(NullInstantiation)return null;return CreatedSim=new Sim{Household=Household,SimDescription=this};}','public Sim Instantiate(Vector3 p){InstantiateCalls++;if(InstantiateYield!=null)InstantiateYield();if(NullInstantiation)return null;CreatedSim=new Sim{Household=Household,SimDescription=this,Position=p,LotCurrent=Household.LotHome};Sims3.Gameplay.Queries.Sims.Add(CreatedSim);return CreatedSim;}')
 s=s.replace('namespace Elanvr.OpenForBusiness{','''namespace Sims3.Gameplay{
 public static class Queries{public static List<Sim> Sims=new List<Sim>();public static T[] GetObjects<T>(){return Sims.ToArray()as T[];}}
 public static class GlobalFunctions{public static bool Fail,Collapse,Invalid,Vertical,Far;public static int Calls;public static Action Yield;public static Func<Vector3,bool> Accept;public static List<Vector3> Requested=new List<Vector3>();public static bool FindGoodLocation(Sim proxy,World.FindGoodLocationParams p,out Vector3 position,out Vector3 forward){Calls++;Requested.Add(p.StartPosition);if(p.MaximumSearchRadius!=.35f||p.RequiredRoomID!=0||p.BooleanConstraints!=(FindGoodLocationBooleans.Routable|FindGoodLocationBooleans.PreferEmptyTiles))throw new Exception("native placement search contract");if(Yield!=null)Yield();position=Collapse?new Vector3(10,0,20):Invalid?Vector3.Invalid:Vertical?p.StartPosition+new Vector3(0,3,0):Far?p.StartPosition+new Vector3(10,0,0):p.StartPosition;forward=Vector3.UnitZ;return !Fail&&(Accept==null||Accept(p.StartPosition));}}
}
namespace Sims3.Gameplay.Core{public static class LotManager{public static Lot Current;public static bool WrongLot;public static Lot GetLotAtPoint(Vector3 p){return WrongLot?new Lot():Current;}}}
namespace Elanvr.OpenForBusiness{''',1)
 s=s.replace('class PetDeliveryTests0320{','partial class PetArrivalTests0323{')
 s=s.replace('static Sim AddHuman(Household h,ulong id){','static Sim AddHuman(Household h,ulong id){')
 s=s.replace('Sim s=new Sim{Household=h,SimDescription=d};','Sim s=new Sim{Household=h,SimDescription=d,LotCurrent=h.LotHome,Position=new Vector3(10,0,20)};Sims3.Gameplay.Queries.Sims.Add(s);')
 s=s.replace('PetShop.Refunds=0;}','PetShop.Refunds=0;ArrivalReset();}')
 s=s.replace(' static void Main(){',' public static void BaselineMain(){')
 s=s.replace('  /* PROCESS */','  public static void ClearArrivals(){PetArrivals.Clear();}\n  /* PROCESS */')
 s='using Sims3.Gameplay;using Sims3.Gameplay.Core;'+s
 (B/'tests/PetArrivalTests0323.cs').write_text(s,encoding='utf8')
 print('New0323 delivery/placement boundary prepared; legacy fixtures unchanged.')
if __name__=='__main__':main()
