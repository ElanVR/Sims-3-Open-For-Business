"""Inspect packed menu geometry, private scene clocks and source contracts.
Not a game execution test.
"""
import hashlib,io,json,struct,subprocess,sys
from pathlib import Path
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from animation_retarget import SkeletonRig
from build_business_animations import rcol_chunks
from s3py.helpers import FNV32
from clip_verify import read_clip
from verify_trade_synchronization import inspect
from dbpf import read_index
from verify_trade_object_capabilities import components,ANIMATION,SACS
O=B/'local_ts3_restaurant_reception';m=json.loads((O/'manifest.json').read_text());checks=0
def check(ok,label):
 global checks
 if not ok:raise AssertionError(label)
 checks+=1
resources={}
for r in m['resources']:
 raw=(O/r['file']).read_bytes();check(hashlib.sha256(raw).hexdigest()==r['sha256'],'Manifest checksum '+r['file']);resources[r['type'],r['group'],r['instance']]=raw
check(len(resources)==len(m['resources']),'Distinct resource keys')
previous=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.12.3/Elanvr_OpenForBusiness_TS3.package');check(not set(resources)&{e[:3]for e in read_index(previous)},'Reception cannot override prior model/animation resources')
o=m['objects'][0];rig=SkeletonRig();rig.read(io.BytesIO((O/'RestaurantMenu.rig').read_bytes()));bones={FNV32.hash(b.name)for b in rig.bones}
check(all(b.flags==0x23 and b.opposite is b for b in rig.bones),'Native enabled bone/counterpart policy');check(all(p['hash']in bones for p in o['palette']),'Weighted menu palette exists in rig')
key=resources[0x02dc343f,0,o['keys']['OBJK']];check(ANIMATION in components(key)and SACS in components(key),'Menu can receive actual object animation tracks')
geo=json.loads(subprocess.check_output([str(B/'build/object_tools/RestockMeshTool.exe'),'geometry',str(O/'RestaurantMenu.modl')],text=True));check(sum(len(x['indices'])//3 for x in geo)==28,'Original menu triangles retained')
for mesh in geo:
 check(all(h in bones for h in mesh['joints']),'Decoded draw palette matches menu rig')
 check(all(0<=x<=1 for v in mesh['vertices']for uv in v['uv']for x in uv),'Menu UV inside original atlas')
for g in m['graphs']:
 r=next(r for r in m['resources']if r.get('name')==g['name']);states=inspect(resources[r['type'],r['group'],r['instance']])
 raw=resources[r['type'],r['group'],r['instance']];chunks=[raw[p:p+n]for p,n in rcol_chunks(raw)];edges={}
 for chunk in chunks:
  if chunk[:4]!=b'S_St':continue
  h=struct.unpack_from('<I',chunk,8)[0];count=struct.unpack_from('<I',chunk,20)[0];refs=struct.unpack_from('<'+'I'*count,chunk,24);edges[h]=[struct.unpack_from('<I',chunks[v&0xfffffff],8)[0]for v in refs]
 for a,b in [('Enter','Begin'),('Begin','Read'),('Read','End'),('End','Exit')]:check(FNV32.hash(b)in edges[FNV32.hash(a)],'Actual graph transition '+a+' -> '+b)
 for phase in g['phases']:
  state=states[FNV32.hash(phase)];check(not state['flags']&0x48,'Finite menu phase '+phase);check({p['actor']for p in state['plays']}=={FNV32.hash('x'),FNV32.hash('menu')},'One body plus actual menu actor')
  clocks=[]
  for play in state['plays']:
   c=read_clip(resources[0x6b20c4f3,0,play['instance']]);clocks.append((c['frames'],round(c['dt'],7)));check(FNV32.hash(c['actor'])==play['actor'],'Packed CLIP actor name matches graph')
   check(bool(play['flags']&0x2000)==(play['actor']==FNV32.hash('menu')),'Only object pose is ObjectOnly')
   if c['actor']=='menu':check(all(h in bones for h,k in c['curves']),'Every prop track has corresponding real bone')
  check(len(set(clocks))==1,'Body and menu share exact phase clock')
 check(not states[FNV32.hash('Exit')]['plays'],'Explicit stopped exit')
src=(B/'src/RestaurantReception.cs').read_text(encoding='utf8');check(src.index('driver.Reset()')<src.index('mMenu.UnParent()'),'Menu driver stops before prop detaches')
check('OnRouteActionsFinished-=observer.Finished' in src and 'finally' in src,'Follower always unsubscribes from native route callback')
check('Teleport('not in src,'Reception never teleports a failed route')
check('party.AllSeated' in src and 'party.HostReserved=true' in src,'Reception reserves the host through seating')
for name in('Begin','Read','End'):check('scene.Play("'+name+'")'in src,'Actual original menu phase requested '+name)
check('Actor.RouteToSlotAndCheckInUse(Target,Slot.RoutingSlot_0)'in(B/'src/RestaurantNative.cs').read_text(),'Host return is a native physical route')
result=dict(status='PASS',checks=checks,resources=len(resources),native_game_executed=False,limitations=m['limitations']);(B/'build/restaurant_reception_audit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result))
