"""Place newly purchased pets beside their buyer; preserve source hardlinks."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3')
def main():
 p=B/'modules/pets/logic/PetShop.cs';s=p.read_text(encoding='utf8')
 backup=O/'spawn/baseline/PetShop.cs';backup.parent.mkdir(parents=True,exist_ok=True)
 if not backup.exists():backup.write_bytes(p.read_bytes())
 old='    try{animal.Pet.Instantiate(actor==null?buyer.LotHome.EntryPoint():actor.Position);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetPurchase.Instantiate",ex);p.RetryAt=Bootstrap.Now+10;return;}'
 new='    try{if(!InstantiatePurchaseBeside(p,animal,buyer,actor)){if(Bootstrap.Ready&&generation==Bootstrap.Generation)p.RetryAt=Bootstrap.Now+10;return;}}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetPurchase.Instantiate",ex);p.RetryAt=Bootstrap.Now+10;return;}'
 assert s.count(old)==1;s=s.replace(old,new)
 marker='  public static void PrepareRemoval()'
 helper='''  private sealed class PetArrival{public Vector3 Position;public int Generation;}
  [Persistable(false)]private static readonly List<PetArrival> PetArrivals=new List<PetArrival>();
  private static bool ArrivalPoint(Vector3 point)
  {return point!=Vector3.Invalid&&!float.IsNaN(point.x)&&!float.IsNaN(point.y)&&!float.IsNaN(point.z)&&!float.IsInfinity(point.x)&&!float.IsInfinity(point.y)&&!float.IsInfinity(point.z);}
  private static bool ArrivalNear(Vector3 a,Vector3 b)
  {float x=a.x-b.x,z=a.z-b.z;return Math.Abs(a.y-b.y)<1&&x*x+z*z<1.5625f;}
  private static bool ArrivalClear(Vector3 point)
  {
   foreach(PetArrival pending in PetArrivals)if(pending.Generation==Bootstrap.Generation&&ArrivalNear(point,pending.Position))return false;
   foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())if(sim!=null&&!sim.HasBeenDestroyed&&sim.InWorld&&ArrivalNear(point,sim.Position))return false;
   return true;
  }
  private static bool ArrivalCurrent(PetPurchaseData purchase,PetOwnershipData animal,Household buyer,int generation)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&generation==Bootstrap.Generation&&purchase.World==(int)GameUtils.GetCurrentWorld()&&purchase.Animal==animal&&animal.Pet!=null&&animal.Committed&&animal.Pet.Household==buyer&&Household.Find(purchase.BuyerHouseholdId)==buyer;}
  private static bool InstantiatePurchaseBeside(PetPurchaseData purchase,PetOwnershipData animal,Household buyer,Sim actor)
  {
   // Instantiate(Vector3) creates the native pet directly at that point. It
   // does not run a placement search before exposing the new actor.
   if(animal.Pet.CreatedSim!=null)return true;
   Sim proxy=actor??Sim.ActiveActor;Lot lot=actor==null?buyer.LotHome:actor.LotCurrent;
   if(proxy==null||proxy.HasBeenDestroyed||!proxy.InWorld||lot==null)return false;
   int generation=Bootstrap.Generation;Vector3 anchor=actor==null?lot.EntryPoint():actor.Position;
   if(!ArrivalPoint(anchor))return false;
   Vector3 facing=actor==null?Vector3.UnitZ:actor.ForwardVector;float length=(float)Math.Sqrt(facing.x*facing.x+facing.z*facing.z);
   if(float.IsNaN(length)||float.IsInfinity(length)||length<.001f)facing=Vector3.UnitZ;else facing=new Vector3(facing.x/length,0,facing.z/length);
   Vector3 side=new Vector3(facing.z,0,-facing.x);
   // Try beside the customer first, then diagonals and the front/back. A
   // bounded native search checks walls/furniture using a conservative adult
   // footprint; our extra separation also covers the buyer and queued arrivals.
   Vector3[] directions={side,side*-1,(side+facing)*.7071068f,(side*-1+facing)*.7071068f,(side+facing*-1)*.7071068f,(side*-1+facing*-1)*.7071068f,facing,facing*-1};
   int room=World.GetRoomId(anchor);
   foreach(float radius in new[]{1.8f,2.6f})foreach(Vector3 direction in directions){
    if(!ArrivalCurrent(purchase,animal,buyer,generation))return false;
    if(animal.Pet.CreatedSim!=null)return true;
    if(actor!=null&&(actor.HasBeenDestroyed||actor.Household!=buyer||actor.LotCurrent!=lot||(actor.Position-anchor).Length()>.25f))return false;
    Vector3 wanted=anchor+direction*radius,position,forward;
    World.FindGoodLocationParams search=new World.FindGoodLocationParams(wanted);search.MaximumSearchRadius=.35f;search.RequiredRoomID=room;
    search.BooleanConstraints|=FindGoodLocationBooleans.PreferEmptyTiles|FindGoodLocationBooleans.Routable;
    if(!GlobalFunctions.FindGoodLocation(proxy,search,out position,out forward))continue;
    if(!ArrivalCurrent(purchase,animal,buyer,generation))return false;
    if(animal.Pet.CreatedSim!=null)return true;
    if(actor!=null&&(actor.HasBeenDestroyed||actor.Household!=buyer||actor.LotCurrent!=lot||(actor.Position-anchor).Length()>.25f))return false;
    if(!ArrivalPoint(position)||(position-wanted).Length()>.75f||Math.Abs(position.y-anchor.y)>.75f||(position-anchor).Length()>3.25f||ArrivalNear(position,anchor)||LotManager.GetLotAtPoint(position)!=lot||World.GetRoomId(position)!=room||!World.IsSimRoutable(position.x,position.z)||!ArrivalClear(position))continue;
    PetArrival reservation=new PetArrival{Position=position,Generation=generation};PetArrivals.Add(reservation);
    try{
     animal.Pet.Instantiate(position);
     if(!ArrivalCurrent(purchase,animal,buyer,generation))return false;
     if(animal.Pet.CreatedSim==null)return false;
     Bootstrap.Trace("PET_PURCHASE_SPAWN; pet="+animal.PetId+"; buyer="+purchase.BuyerId+"; position="+position+"; anchor="+anchor);return true;
    }finally{PetArrivals.Remove(reservation);}
   }
   Bootstrap.Trace("PET_PURCHASE_SPAWN_WAIT; pet="+animal.PetId+"; buyer="+purchase.BuyerId+"; reason=no_clear_routable_position");return false;
  }
'''
 assert s.count(marker)==1;s=s.replace(marker,helper+marker)
 old='  public static void Stop(){Creating.Clear();Prompting=false;}'
 assert s.count(old)==1;s=s.replace(old,'  public static void Stop(){Creating.Clear();PetArrivals.Clear();Prompting=false;}')
 p.write_text(s,encoding='utf8');print('Pet purchase placement updated in place; no assets/transactions changed.')
if __name__=='__main__':main()
