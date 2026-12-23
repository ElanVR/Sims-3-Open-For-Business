"""Exercise actual pet terminal flow and native resource key lookup contract."""
from pathlib import Path
import sys,json,subprocess,hashlib,struct
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from verify_pet_policy_0322 import block,run
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/pet_resume_0_32_2');T=O/'tests/flow';C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 T.mkdir(parents=True,exist_ok=True)
 shop=B/'modules/pets/logic/PetShop.cs';interaction=B/'modules/pets/logic/PetShopInteraction.cs'
 s=(O/'tests/checkout/PetCheckout.actual.cs').read_text(encoding='utf8')
 s=s.replace('class PetCheckoutTests0320{','partial class PetCheckoutTests0320{')
 s=s.replace('public class SimDescription{','public class SimDescription{public Sim CreatedSim;')
 s=s.replace('public static void Trace(string s){}','public static int Generation=1;public static List<string> Traces=new List<string>();public static void Trace(string s){Traces.Add(s);}public static void Error(string at,Exception ex){throw new Exception(at,ex);}')
 s=s.replace('public class Sim:Sims3.Gameplay.Abstracts.GameObject{','public class Sim:Sims3.Gameplay.Abstracts.GameObject{public Sims3.Gameplay.Autonomy.Autonomy Autonomy=new Sims3.Gameplay.Autonomy.Autonomy();public Sims3.Gameplay.Interactions.Queue InteractionQueue=new Sims3.Gameplay.Interactions.Queue();public bool RouteResult=true;public int Routes;public Func<bool> DuringWait;public bool RouteToSlotAndCheckInUse(object t,Slot slot){Routes++;return RouteResult;}public void LoopIdle(){}public bool WaitForExitReason(int t,ExitReason r){return DuringWait==null||DuringWait();}')
 s=s.replace('public struct ObjectGuid{public ulong Value;}','public struct ObjectGuid{public ulong Value;public override string ToString(){return Value.ToString();}}')
 s=s.replace('public class VisitData{','public class VisitData{public CustomerBrain Brain=new CustomerBrain();public CustomerActivity Activity;')
 s=s.replace('public class BusinessSession{','public class BusinessSession{public VisitData Find(ulong id){return Customers.Find(delegate(VisitData v){return v.SimId==id;});}public VisitData Admit(Sim a){return Find(a.SimDescription.SimDescriptionId);}public void BeginCheckout(VisitData v){v.Phase=VisitPhase.WaitingForCheckout;}')
 s=s.replace('public static class Market{','public static class Market{public static BusinessSession Session(BusinessData b,bool create){return Sessions[0];}public static VisitData Visit(Sim a,BusinessData b){return Sessions[0].Find(a.SimDescription.SimDescriptionId);}')
 s=s.replace('public static class CustomerBehaviour{','public static class CustomerBehaviour{public static int Decisions;public static CustomerBrain Brain(VisitData v){return v.Brain;}public static bool Afford(VisitData v,StockData s){return Budget(v)>=s.Price;}public static bool WantsToLeave(VisitData v){return true;}public static void Decision(VisitData v,StockData s,bool buy){Decisions++;v.Brain.DecisionRecorded=true;}')
 body=s+'\n'+block(interaction.read_text(encoding='utf8'),' public sealed class PetShopBrowse:')+'\n'+block(shop.read_text(encoding='utf8'),' [Persistable]public sealed class PetDisplayWait:')
 # Extracted classes retain their real usings and namespace.
 prefix='using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Autonomy;'
 body=prefix+s+'\nnamespace Elanvr.OpenForBusiness{'+body[len(s)+1:]+'}'
 actual=T/'PetFlow.actual.cs';actual.write_text(body,encoding='utf8')
 deps=[B/'tests/PetBrowseBoundary0322.cs',B/'modules/pets/logic/PetShopModel.cs',B/'modules/pets/logic/PetShopCheckout.cs',B/'modules/retail/logic/Transaction.cs']
 def execute(name,content):
  p=T/(name+'.cs');p.write_text(content,encoding='utf8');exe=T/(name+'.exe');run([C,'/nologo','/main:PetFlowRunner','/out:'+str(exe),p,*deps]);return run([exe],False)
 result=execute('production',body);assert result.returncode==0,result.stdout+result.stderr;print(result.stdout.strip())
 controls=[]
 for name,old,new in [('wrong_token_group','CreateObjectOutOfWorld("ElanvrOFBPetSaleToken",ProductVersion.BaseGame)','CreateObjectOutOfWorld("ElanvrOFBPetSaleToken",ProductVersion.EP5)'),('no_autonomy_hold','Actor.Autonomy.IncrementAutonomyDisabled();OwnAutonomyLock=true;','OwnAutonomyLock=true;'),('no_autonomy_cleanup','Actor.Autonomy.DecrementAutonomyDisabled();',''),('no_queued_action_cleanup','actor.InteractionQueue.CancelInteraction(action,false);','{}')]:
  assert old in body;bad=execute(name,body.replace(old,new));assert bad.returncode!=0,name;controls.append(dict(name=name,rejected=True))
 # The factory's group selection is independently checked against the actual
 # package NGMP and OBJD keys, rather than an invented receipt factory.
 base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';entries=read_index(base)
 from package_mod import fnv as fnv64
 guid=None
 for e in entries:
  if e[0]!=0xf3a38370:continue
  data=read_resource(base,e);version,count=struct.unpack_from('<II',data)
  for i in range(count):
   name,value=struct.unpack_from('<QQ',data,8+i*16)
   if name==fnv64('ElanvrOFBPetSaleToken'):assert guid is None or guid==value;guid=value
 assert guid is not None
 assert (0x319e4f1d,0,guid)in {e[:3]for e in entries}
 assert (0x319e4f1d,0x48000000,guid)not in {e[:3]for e in entries}
 native=(O/'GlobalFunctions.cs').read_text(encoding='utf-8-sig');assert 'NameGuidMap.GetGuidByName(instanceName), 832458525u, ResourceUtils.ProductVersionToGroupId(version)'in native
 report=dict(status='PASS',output=result.stdout,negative_controls=controls,token_objd=dict(type=0x319e4f1d,group=0,instance=guid),native_game_tested=False,limits='Actual browse/wait and token/stock bodies with doubled native engine boundaries; package keys and decompiled CreateProductKey independently read. No rendering, native route or save replay.',inputs={str(p):sha(p)for p in [shop,interaction,B/'tests/PetBrowseBoundary0322.cs',Path(__file__),*deps]})
 (T/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('Resource group verified; four regression controls rejected.')
if __name__=='__main__':main()
