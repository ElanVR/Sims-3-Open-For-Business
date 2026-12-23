from pathlib import Path
import subprocess,sys,json,struct
B=Path(__file__).resolve().parents[1]
sources=['tests/ClothingBoothFlowTests.cs','tests/ClothingBoothEngineDoubles.cs','tests/ClothingRuntimeTests.cs']+['src/'+n+'.cs'for n in ['ClothingAnimationSession','ClothingCategoryMenu','ClothingMirrorUse','ClothingAnimationHandoff','RestaurantAnimationBridge','ClothingRetail','ClothingObjects','ClothingRules','ClothingModels','ClothingAnimationInfo','ClothingTryOn','ClothingTrial','ClothingWardrobe','ClothingBoothSocials','ClothingBoothRouting','ClothingRomanceRules','ClothingChildStool','ClothingFittingJourney','ClothingRackUse','ClothingExtensionInfo']]
sys.path[:0]=[str(B/'tools'),str(B)]
from build_business_animations import rcol_chunks
def member(text,label):
 p=text.index(label);a=text.index('{',p);z=a+1;depth=1
 while depth:depth+=(text[z]=='{')-(text[z]=='}');z+=1
 return text[p:z]
access=B/'build/ClothingBoothDefaultIndex.cs';access.write_text('using System.Collections;using Sims3.Gameplay.CAS;namespace Elanvr.OpenForBusiness{public static partial class ClothingAccess{'+member((B/'src/ClothingAccess.cs').read_text(encoding='utf8'),'public static int DefaultIndex(')+'}}',encoding='utf8');sources.append(str(access))
# Production now localizes through OFBLocalization/LedgerText and resumes retail
# consideration after a fitting; those subsystems are outside this flow test.
stubs=B/'build/ClothingBoothLegacyStubs.cs';stubs.write_text('using Sims3.Gameplay.Interactions;namespace Elanvr.OpenForBusiness{public static class BusinessTravel{public static Sims3.Gameplay.Core.Lot LotOf(Sims3.Gameplay.Actors.Sim s){return s==null?null:s.LotCurrent;}public static bool SameLot(Sims3.Gameplay.Actors.Sim s,Sims3.Gameplay.Abstracts.GameObject o){return s!=null&&o!=null&&o.LotCurrent!=null&&s.LotCurrent==o.LotCurrent;}public static System.IDisposable Assume(Sims3.Gameplay.Actors.Sim a,Sims3.Gameplay.Abstracts.GameObject t,bool auto){return new NoScope();}public static bool Arrive(Sims3.Gameplay.Actors.Sim a,Sims3.Gameplay.Abstracts.GameObject t,bool auto){return true;}private sealed class NoScope:System.IDisposable{public void Dispose(){}}}public static class OFBLocalization{public static string Text(string source,params object[] arguments){return arguments.Length==0?source:string.Format(source,arguments);}}public sealed class LedgerText{readonly string mText;public LedgerText(string source,params object[] arguments){mText=OFBLocalization.Text(source,arguments);}public static implicit operator string(LedgerText text){return text.mText;}}public static class RetailConsideration{public static bool Continue(VisitData visit,StockData stock,InteractionInstance owner,int bonus){return false;}}}',encoding='utf8');sources.append(str(stubs))
# Use the real native EnterWhileHolding/Enter/Acquire algorithms. Only the
# engine parent verification boundary is a double. The previous fake omitted
# object binding and could therefore not catch an absent JAZZ actor.
native=(B/'research/customer_audit/NativeCarrySystem.cs').read_text(encoding='utf-8-sig');utils=(B/'research/clothing/native/CarryUtils.cs').read_text(encoding='utf-8-sig')
host='using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;namespace Sims3.Gameplay.ActorSystems{public static partial class CarrySystem{public static void EnterWhileHolding(Sim a,ClothingParcel parcel){EnterWhileHolding(a,parcel,parcel.CustomCarryGraphName,parcel.CustomCarryGraphObjectName);}'+member(native,'public static void Enter(Sim a, IGameObject target, string objectName)').replace('IGameObject','GameObject')+member(native,'public static void EnterWhileHolding(Sim a, IGameObject target, string customCarryGraphName, string customCarryGraphObjectName)').replace('IGameObject','GameObject')+'}public static class CarryUtils{'+member(utils,'public static void Acquire(Sim a, string carryGraphName)')+'public static void VerifyAnimationParent(GameObject target,Sim actor){if(target.Parent!=actor)throw new System.Exception("Carry parent is not prepared");}}}'
generated=B/'build/ClothingNativeCarryHost.cs';generated.write_text(host,encoding='utf8');sources.append(str(generated))
manifest=json.loads((B/'local_ts3_clothing_animations/manifest.json').read_text(encoding='utf8'));resources={r['instance']:r for r in manifest['resources']};rows=[]
for r in resources.values():r['folder']='local_ts3_clothing_animations'
extra=json.loads((B/'local_ts3_clothing_extensions/manifest.json').read_text());manifest['graphs']+=extra['graphs']
for r in extra['resources']:r['folder']='local_ts3_clothing_extensions';resources[r['instance']]=r
for graph in manifest['graphs']:
 r=resources[graph['instance']];raw=(B/r['folder']/r['file']).read_bytes();hashes=[struct.unpack_from('<I',raw,p+8)[0]for p,n in rcol_chunks(raw)if raw[p:p+4]==b'S_AD'];rows.append('result["'+graph['name']+'"]=new uint[]{'+','.join(str(h)+'u'for h in hashes)+'};')
transitions=[]
for graph in manifest['graphs']:
 r=resources[graph['instance']];raw=(B/r['folder']/r['file']).read_bytes();chunks=rcol_chunks(raw);states={0x10000000+i:struct.unpack_from('<I',raw,p+8)[0]for i,(p,n)in enumerate(chunks)if raw[p:p+4]==b'S_St'}
 from s3py.helpers import FNV32
 names={FNV32.hash(name):name for name in graph['states']};names.update({h:'hash_'+format(h,'08X')for h in states.values()if h not in names});pairs=[]
 for p,n in chunks:
  if raw[p:p+4]!=b'S_St':continue
  name=names[struct.unpack_from('<I',raw,p+8)[0]];count=struct.unpack_from('<I',raw,p+20)[0];nextstates=[names[states[ref]]for ref in struct.unpack_from('<'+'I'*count,raw,p+24)];pairs.append('{"'+name+'",new string[]{'+','.join('"'+s+'"'for s in nextstates)+'}}')
 transitions.append('result["'+graph['name']+'"]=new Dictionary<string,string[]>{'+','.join(pairs)+'};')
generated=B/'build/ClothingPackedActors.cs';generated.write_text('using System.Collections.Generic;internal static class PackedClothingActors{public static Dictionary<string,uint[]> Build(){Dictionary<string,uint[]> result=new Dictionary<string,uint[]>();'+''.join(rows)+'return result;}public static Dictionary<string,Dictionary<string,string[]>> Transitions(){Dictionary<string,Dictionary<string,string[]>> result=new Dictionary<string,Dictionary<string,string[]>>();'+''.join(transitions)+'return result;}}',encoding='utf8');sources.append(str(generated))
exe=B/'build/ClothingBoothFlowTests.exe'
p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/define:GAME,BOOTH_TEST','/main:ClothingBoothFlowTests',f'/out:{exe}']+[str(B/n)for n in sources],capture_output=True,text=True)
print(p.stdout,p.stderr)
if p.returncode:raise SystemExit(p.returncode)
raise SystemExit(subprocess.call([str(exe)]))
