"""Effect slots of the converted objects for 0.40.13.

The rigs already carry the original TS2 effect points as bones (slot_*_fx); the RSLT did not declare them, so no
effect could follow them. Each one becomes a TS3 effect slot with the name hash of its bone and the axes of the
object at rest. Only the RSLT changes: rig, model and every other slot stay byte for byte.
"""
import hashlib,io,json,re,struct,sys
from pathlib import Path
sys.path[:0]=['tools','.','research/animations/vendor']
import numpy as np
from dbpf import read_index,read_resource
from native_animation_slots import read_slots
from animation_retarget import multiply,rotate,inverse,unit
from s3py.helpers import FNV32
from s3py.animation.rig import SkeletonRig
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.12/Elanvr_OpenForBusiness_TS3.package');OUT=Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_13/slots')
MODELS=re.compile(r'slot_(chairsalon|toyfiretruck|kiteflyer|waterwiggler|robot|toybench|twirlandwobble|plant_smell|lemonadestand)')
def matrix(q):return np.array([rotate(q,v)for v in np.eye(3)]).T
def insert(data,slots):
 """data with effect slots (name, bone, 3x4) appended; the chunk and its size in the RCOL table grow alike."""
 p=data.index(b'RSLT');version,*n=struct.unpack_from('<6I',data,p+4);at=p+28
 def skip(count,flags):
  size=count*(8+(4 if flags else 0)+48)
  if count:o=at+size;size+=4+28*struct.unpack_from('<I',data,o)[0]
  return size
 at+=skip(n[0],False);at+=skip(n[1],True);assert n[2]==0,'effect slots already present'
 body=b''.join(struct.pack('<I',s[0])for s in slots)+b''.join(struct.pack('<I',s[1])for s in slots)+b''.join(struct.pack('<12f',*np.asarray(s[2]).ravel())for s in slots)+struct.pack('<I',0)
 out=bytearray(data[:at]+body+data[at:]);struct.pack_into('<I',out,p+16,len(slots))
 # RCOL: the last (position, size) pair of the table describes this single chunk.
 pairs=[o for o in range(0,p-7,4)if struct.unpack_from('<I',data,o)[0]==p and struct.unpack_from('<I',data,o+4)[0]in range(len(data)-p-3,len(data)-p+1)]
 assert len(pairs)==1,pairs;size=struct.unpack_from('<I',data,pairs[0]+4)[0];struct.pack_into('<I',out,pairs[0]+4,size+len(body))
 return bytes(out)
def main():
 OUT.mkdir(parents=True,exist_ok=True);index=read_index(BASE,True);rslt={e[2]:e for e in index if e[0]==0xD3044521};rigs={e[2]:e for e in index if e[0]==0x8EAF13DE};resources=[];report={}
 for e in index:
  if e[0]!=0x736884F1:continue
  proxy=read_resource(BASE,e,True);k=[k for k in rigs if k==e[2]]
  if not k:continue
  data=read_resource(BASE,rigs[k[0]],True)
  if not MODELS.search(' '.join(x.decode()for x in re.findall(rb'slot_\w+_fx',data))):continue
  rig=SkeletonRig();rig.read(io.BytesIO(data));world={}
  def pose(b):
   if b.name not in world:
    p,q=np.array(list(b.position),float),unit(np.array(list(b.orientation),float))
    if b.parent is not None:pp,qq=pose(b.parent);p,q=pp+rotate(qq,p),unit(multiply(qq,q))
    world[b.name]=p,q
   return world[b.name]
  slots=[]
  for b in rig.bones:
   if re.fullmatch(r'slot_\w+_fx',b.name):
    at,q=pose(b);h=FNV32.hash(b.name);slots.append((h,h,np.c_[matrix(inverse(q)),np.zeros(3)]));report.setdefault(hex(e[2]),{})[b.name]=[round(float(v),3)for v in at]
  # The pitcher and the sugar pot of the lemonade stand move on their own bones: one more point on each.
  for b in rig.bones:
   if b.name in('pitcher_rot','sugar_rot')and 'slot_lemonadestand_misc_fx'in report.get(hex(e[2]),{}):
    n='slot_lemonadestand_'+b.name[:-4]+'_fx';at,q=pose(b);slots.append((FNV32.hash(n),FNV32.hash(b.name),np.c_[matrix(inverse(q)),np.zeros(3)]));report[hex(e[2])][n]=[round(float(v),3)for v in at]
  key,=[k for k in rslt if k.to_bytes(8,'little')in proxy];old=read_resource(BASE,rslt[key],True);new=insert(old,slots)
  a,b=read_slots(old),read_slots(new);assert[x['name']for x in b if x['kind']!='effect']==[x['name']for x in a]and all(np.array_equal(x['matrix'],y['matrix'])for x,y in zip(a,[y for y in b if y['kind']!='effect']));assert[x['name']for x in b if x['kind']=='effect']==[s[0]for s in slots]
  name=f'{key:016X}.rslt';(OUT/name).write_bytes(new);resources.append(dict(type=0xD3044521,group=rslt[key][1],instance=key,file=name,name=name,sha256=hashlib.sha256(new).hexdigest(),replaces_sha256=hashlib.sha256(old).hexdigest()))
 assert len({r['instance']for r in resources})==len(resources)
 (OUT/'manifest.json').write_text(json.dumps(dict(resources=resources,slots=report),indent=1),encoding='utf8');print(len(resources),'RSLT');[print(k,v)for k,v in report.items()]
if __name__=='__main__':main()
