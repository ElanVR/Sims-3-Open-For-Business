"""Read serialized graph edits independently; no SACS/rendering simulation."""
from pathlib import Path
import hashlib,json,struct,subprocess,sys,math
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from build_business_animations import rcol_chunks
from verify_trade_synchronization import inspect
from s3py.helpers import FNV32
O=B/'local_ts3_animation_transitions'
BASELINE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.4/Elanvr_OpenForBusiness_TS3.package')
checks=0
def check(ok,why):
 global checks
 if not ok:raise AssertionError(why)
 checks+=1

def play_fields(c):
 n=struct.unpack_from('<I',c,40)[0];p=56+16*n
 suffixes=struct.unpack_from('<I',c,p)[0];p+=4+8*suffixes
 check(struct.unpack_from('<I',c,p)[0]==0xdeadbeef,'slot table sentinel');p+=20
 for _ in range(2):
  n=struct.unpack_from('<I',c,p)[0];p+=4+(2*n+2 if n else 0);p=(p+3)//4*4
 check(struct.unpack_from('<I',c,p)[0]==0xdeadbeef,'string table sentinel')
 return p+4

def duration(raw):
 start=12+struct.unpack_from('<I',raw,12)[0];dt,frames=struct.unpack_from('<fH',raw,start+16)
 return(frames-1)*dt

def verify_graph(old,new,clips):
 check(len(old)==len(new),'RCOL length identical');restore=bytearray(new);count=0;short=0
 parts=rcol_chunks(old);newparts=rcol_chunks(new);check(parts==newparts,'all RCOL offsets and chunk counts retained')
 chunks=[old[p:p+n]for p,n in parts]
 for off,size in parts:
  a=old[off:off+size];b=new[off:off+size]
  if a[:4]==b'Play':
   p=play_fields(a);flags=struct.unpack_from('<I',a,p)[0];updated=struct.unpack_from('<I',b,p)[0]
   if flags&0x82:
    check(a==b,'persistent loop node remains byte-identical');continue
   check(updated==flags|0x100,'only native ForceBlend added to Play flags')
   check(not updated&0x8000,'no persistent HoldPose introduced')
   key=struct.unpack_from('<Q',a,8)[0];check(key in clips,'original CLIP resolves')
   d=duration(clips[key]);expected=min(8/30,d/3);fade_in,fade_out=struct.unpack_from('<ff',b,p+12)
   check(math.isclose(fade_in,expected,abs_tol=1e-7)and math.isclose(fade_out,expected,abs_tol=1e-7),'duration-aware finite crossfade')
   check(fade_in+fade_out<=d*2/3+1e-7,'short gesture retains full-weight interval')
   for start,length in[(p,4),(p+12,8)]:restore[off+start:off+start+length]=a[start:start+length]
   count+=1;short+=d<.8
  elif a[:4]==b'Stop':
   actor=struct.unpack_from('<I',a,36)[0]&0xfffffff;name=struct.unpack_from('<I',chunks[actor],8)[0]
   if name in(FNV32.hash('x'),FNV32.hash('y')):
    check(struct.unpack_from('<I',b,8)[0]==struct.unpack_from('<I',a,8)[0]|0x100,'Sim stop blends instead of cutting')
    check(math.isclose(struct.unpack_from('<f',b,24)[0],8/30,abs_tol=1e-7),'Sim stop duration')
    restore[off+8:off+12]=a[8:12];restore[off+24:off+28]=a[24:28]
   else:check(a==b,'object stop contract unchanged')
 check(bytes(restore)==old,'all other bytes identical: actors, states, edges, priorities, clocks, CLIP IDs and object channels')
 return count,short

def main():
 m=json.loads((O/'manifest.json').read_text());check(hashlib.sha256(BASELINE.read_bytes()).hexdigest()==m['previous_package_sha256'],'immutable baseline')
 old={e[:3]:read_resource(BASELINE,e)for e in read_index(BASELINE)};clips={k[2]:v for k,v in old.items()if k[0]==0x6b20c4f3};nodes=short=0
 check(len(m['resources'])==51,'expected complete finite-phase scope')
 for r in m['resources']:
  raw=(O/r['file']).read_bytes();key=r['type'],r['group'],r['instance']
  check(hashlib.sha256(raw).hexdigest()==r['sha256'],'fresh transition graph '+r['file'])
  n,s=verify_graph(old[key],raw,clips);nodes+=n;short+=s
  # The state reader independently resolves actors and decision roots.
  prior=inspect(old[key]);after=inspect(raw)
  check(prior.keys()==after.keys(),'no state inserted/removed')
  for state in prior:
   check(prior[state]['flags']==after[state]['flags']and prior[state]['roots']==after[state]['roots'],'completion/loop/synchronization contract intact')
   for a,b in zip(prior[state]['plays'],after[state]['plays']):
    check({k:v for k,v in a.items()if k!='flags'}=={k:v for k,v in b.items()if k!='flags'},'actor bindings and timing unchanged')
 # Prove that the old zero-force graph and excessive fade regression fail.
 r=m['resources'][0];key=r['type'],r['group'],r['instance'];raw=(O/r['file']).read_bytes()
 try:verify_graph(old[key],old[key],clips)
 except AssertionError:pass
 else:raise AssertionError('old graph was not rejected')
 bad=bytearray(raw);off,size=next((p,n)for p,n in rcol_chunks(raw)if raw[p:p+4]==b'Play');p=play_fields(raw[off:off+size]);struct.pack_into('<f',bad,off+p+12,100)
 try:verify_graph(old[key],bad,clips)
 except AssertionError:pass
 else:raise AssertionError('unbounded fade was not rejected')
 # Separate .NET s3pi implementation parses and roundtrips every chunk.
 deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource']
 exe=B/'build/object_tools/TransitionJazzCheck.exe'
 compiled=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/reference:System.Core.dll','/out:'+str(exe)]+['/reference:'+str(B/'build/object_tools'/(n+'.dll'))for n in deps]+[str(B/'tools/TradeJazzCheck.cs'),str(B/'research/customer_audit/JazzResource.cs')],capture_output=True,text=True)
 if compiled.returncode:raise RuntimeError(compiled.stdout+compiled.stderr)
 parsed=subprocess.run([str(exe)]+[str(O/r['file'])for r in m['resources']],check=True,capture_output=True,text=True)
 # Critical no-yield cleanup and no posture replacement checks complement
 # executable ownership tests; none certify visual runtime results.
 bridge=(B/'src/RestaurantAnimationBridge.cs').read_text()
 check('Animation.StopAllAnimation'not in bridge and '.Posture='not in bridge,'no global animation reset or forced posture replacement')
 result=dict(status='PASS',checks=checks,graphs=len(m['resources']),play_nodes=nodes,short_gesture_nodes=short,maximum_fade_seconds=8/30,independent_reader=parsed.stdout.strip(),asset_manifest_sha256=hashlib.sha256((O/'manifest.json').read_bytes()).hexdigest(),native_game_executed=False)
 (B/'build/animation_transitions_audit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
if __name__=='__main__':main()
