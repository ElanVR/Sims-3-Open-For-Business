"""Replay real delivery and beside-buyer placement, including original overlap."""
from pathlib import Path
import hashlib,json,subprocess
B=Path(__file__).resolve().parents[1];T=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3/tests/spawn');C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 T.mkdir(parents=True,exist_ok=True);source=B/'modules/pets/logic/PetShop.cs';s=source.read_text(encoding='utf8');a=s.index('  private static void ProcessPurchases()');b=s.index('  public static PetBreed Breed(',a);process=s[a:b];a=s.index('  public static void Finish(');b=s.index('  public static void PrepareRemoval()',a);finish=s[a:b]
 fixture=B/'tests/PetArrivalTests0323.cs';text=fixture.read_text(encoding='utf8').replace('/* PROCESS */',process).replace('/* FINISH */',finish)
 # This fixture exercises real ownership/delivery, not CAS composition. Keep
 # the old lifecycle boundary scoped; the complete new builder is exercised
 # independently by verify_pet_customization_0323 against its own boundaries.
 ownership=B/'modules/pets/logic/PetOwnership.cs';lifecycle=ownership.read_text(encoding='utf8');a=lifecycle.index(' // Transient modal choices.');z=lifecycle.index(' public sealed class PetBreed',a);lifecycle=lifecycle[:a]+lifecycle[z:]
 a=lifecycle.index('  [Persistable(false)]private static long CustomSerial;');z=lifecycle.index('  public static bool IsHeld(PetOwnershipData data)',a);lifecycle=(lifecycle[:a]+lifecycle[z:]).replace('using Sims3.Metadata;\n','')
 adapter=T/'PetOwnership.lifecycle.cs';adapter.write_text(lifecycle,encoding='utf8')
 deps=[B/'tests/PetArrivalCases0323.cs',adapter,B/'modules/retail/logic/Transaction.cs']
 def run(name,body):
  p=T/(name+'.cs');p.write_text(body,encoding='utf8');out=T/(name+'.exe');built=subprocess.run([C,'/nologo','/out:'+str(out),p,*deps],capture_output=True,text=True);assert built.returncode==0,built.stdout+built.stderr
  return subprocess.run([str(out)],capture_output=True,text=True)
 result=run('production',text);assert result.returncode==0,result.stdout+result.stderr;print(result.stdout.strip())
 controls=[]
 for name,old,new in [('original_buyer_overlap','if(!InstantiatePurchaseBeside(p,animal,buyer,actor))','if(animal.Pet.Instantiate(actor==null?buyer.LotHome.EntryPoint():actor.Position)==null)'),('occupied_tiles_accepted','||!ArrivalClear(position)',''),('pending_arrivals_ignored','foreach(PetArrival pending in PetArrivals)if(pending.Generation==Bootstrap.Generation&&ArrivalNear(point,pending.Position))return false;',''),('yield_revalidation_removed','if(!ArrivalCurrent(purchase,animal,buyer,generation))return false;',''),('same_room_guard_removed','||World.GetRoomId(position)!=room','')]:
  assert old in text,name;bad=run(name,text.replace(old,new));assert bad.returncode!=0,name;controls.append(dict(name=name,rejected=True,error=bad.stderr.splitlines()[:4]))
 native=[B/'research/World.cs',B/'research/clothing/native/SimDescription.cs']
 world=native[0].read_text(encoding='utf8');sim=native[1].read_text(encoding='utf8')
 assert 'public int RequiredRoomID;'in world and 'public float MaximumSearchRadius;'in world and 'FindGoodLocationBooleans.PreferEmptyTiles | FindGoodLocationBooleans.Routable'in world
 a=sim.index('public Sim Instantiate(Vector3 position, ResourceKey outfitKey, bool addInitialObjects, bool forceAlwaysAnimate)');z=sim.index('public ',a+10);create=sim[a:z]
 assert 'GlobalFunctions.CreateObjectWithOverrides(instanceName, version, position,'in create and 'FindGoodLocation'not in create
 paths=[source,ownership,fixture,Path(__file__),*deps,*native];report=dict(status='PASS',output=result.stdout,negative_controls=controls,inputs={str(p):sha(p)for p in paths},native_contract='Native Instantiate passes supplied position directly to CreateObjectWithOverrides; World.FGL exposes explicit room and radius constraints.',native_game_tested=False,limits='Actual delivery/ownership/placement controller bodies; CAS composition excluded from the lifecycle adapter and verified separately. Explicit native FGL, simulator, household and actor-creation doubles. No in-game route/render or serialization claim.')
 (T/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('Five negative controls rejected, including exact original spawn-at-buyer call.')
if __name__=='__main__':main()
