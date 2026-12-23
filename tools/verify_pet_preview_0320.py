"""Replay the actual isolated preview branch and traverse the installed CAS JAZZ.

This checks graph/API contracts, not visual native rendering.
"""
from pathlib import Path
import hashlib,json,struct,subprocess
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0')
T=O/'tests/native';T.mkdir(parents=True,exist_ok=True)
C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def run(args):
 r=subprocess.run(list(map(str,args)),capture_output=True,text=True)
 assert r.returncode==0,(r.stdout,r.stderr)
 return r.stdout
def fnv(s):
 h=0x811c9dc5
 for x in s.lower().encode():h=((h*0x1000193)^x)&0xffffffff
 return h
def main():
 source=B/'ui/shared/sim_preview/scripts/ClothingSimPreview.cs';code=source.read_text(encoding='utf8')
 start=code.index('  public void StartIdle(');end=code.index('  public override void Dispose()',start);method=code[start:end]
 human='''   mDriver=StateMachineClient.Acquire(this,"cas");if(mDriver==null)return;
   mDriver.AddInterest<TraitNames>();mDriver.AddInterest<BuffNames>();mDriver.AddInterest<MoodFlavor>();
   mDriver.SetActor("x",this);mDriver.SetParameter("x:Species",Species.human);mDriver.SetParameter("x:age",CASLogic.AgeFromFlags(flags&CASAgeGenderFlags.AgeMask));
   mDriver.EnterState("x","standing");mDriver.RequestState(false,"x","standing",DriverRequestFlags.kInterrupt);
'''
 assert method.count(human)==1,'human branch changed'
 fixture=B/'tests/PetPreviewTests0320.cs';actual=T/'PetPreviewTests.actual.cs';actual.write_text(fixture.read_text(encoding='utf8').replace('/* START_IDLE */',method),encoding='utf8')
 exe=T/'PetPreviewTests.exe';run([C,'/nologo','/out:'+str(exe),actual]);output=run([exe]);print(output.strip())
 refs=[p for p in (B/'local_refs').glob('*.dll')if p.name.lower()not in ['mscorlib.dll','system.dll','system.xml.dll','0cae1c361e05b2b3.dll']]
 imports='using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.CAS;using Sims3.SimIFace;using Sims3.SimIFace.CAS;using Sims3.SimIFace.Enums;using Sims3.SimIFace.SACS;'
 probe=T/'PetPreview.NativeCompile.cs';probe.write_text(imports+'public sealed class PetPreviewProbe:GameObject{StateMachineClient mDriver;'+method+'}',encoding='utf8')
 run([C,'/nologo','/target:library','/out:'+str(T/'PetPreview.NativeCompile.dll')]+['/r:'+str(p)for p in refs]+[probe])
 graph=O/'research/native/The Sims 3.cas.jazz';raw=graph.read_bytes();_,_,_,external,n=struct.unpack_from('<5I',raw);table=20+(external+n)*16
 chunks=[]
 for i in range(n):
  offset,length=struct.unpack_from('<II',raw,table+i*8);assert offset>=table+n*8 and offset+length<=len(raw);chunks.append(raw[offset:offset+length])
 ints=[struct.unpack('<%dI'%(len(c)//4),c)for c in chunks]
 params={i:(v[2],v[3])for i,v in enumerate(ints)if chunks[i][:4]==b'S_PD'};states={v[2]:i for i,v in enumerate(ints)if chunks[i][:4]==b'S_St'}
 assert fnv('Enter')in states and fnv('BodyLoops')in states
 def reflist(v,j):return [x&0xfffffff for x in v[j+1:j+1+v[j]]],j+1+v[j]
 def walk(i,values,seen):
  if i in seen:return set()
  assert 0<=i<n;seen.add(i);v=ints[i];tag=chunks[i][:4];out=[]
  if tag==b'Play':return {i}
  if tag==b'S_St':out=[v[4]&0xfffffff]
  elif tag==b'S_DG':_,j=reflist(v,3);out,j=reflist(v,j)
  elif tag==b'SNSN':out=[v[2]&0xfffffff]
  elif tag==b'SoPn':
   key,default=params[v[2]&0xfffffff];value=values.get(key,default);j=4
   for z in range(v[3]):
    match=v[j];refs,j=reflist(v,j+1)
    if match==value:out+=refs
  elif tag==b'Rand':
   j=3
   for z in range(v[2]):refs,j=reflist(v,j+1);out+=refs
  else:raise AssertionError(('unhandled reachable native chunk',i,tag))
  return set().union(*(walk(k,values,seen)for k in out))
 paths=[]
 for species in ['cat','dog','littledog']:
  for age in ['child','adult','elder']:
   plays=walk(states[fnv('BodyLoops')],{fnv('x:Species'):fnv(species),fnv('x:age'):fnv(age)},set())
   assert plays,('native graph has no pet body pose',species,age)
   paths.append(dict(species=species,age=age,play_nodes=sorted(plays)))
 result=dict(status='PASS',output=output,native_api_compile=True,human_path_unchanged=True,native_game_render_verified=False,graph=dict(path=str(graph),sha256=hashlib.sha256(raw).hexdigest(),chunks=n,paths=paths),source_sha256=hashlib.sha256(method.encode()).hexdigest())
 (T/'preview_verification.json').write_text(json.dumps(result,indent=2),encoding='utf8');print('Nine native species/age graph paths reach pet poses; real DLL API compile passes. Native rendering untested.')
if __name__=='__main__':main()
