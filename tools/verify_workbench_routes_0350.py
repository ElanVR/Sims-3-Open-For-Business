"""Independently compare native serialized slots, rigs and original CRES.

The tool asserts geometric agreement, not successful native pathfinding.
"""
import io,json,subprocess,sys,copy
from pathlib import Path
import numpy as np
from research_workbenches_0350 import B,O,dump
from animation_retarget import Skeleton,COORDINATES,rotate,multiply,inverse,unit
from build_trade_objects import skeleton
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32
COUNT=0
def check(v,msg):
 global COUNT
 COUNT+=1
 if not v:raise AssertionError(msg)
def matrix(p,q):return np.column_stack([np.column_stack([rotate(q,np.eye(3)[i])for i in range(3)]),p])
def compare(obj,serial,rig,source):
 check(len(serial['routes'])==sum(not r['container']for r in obj['routes']),'Every declared route is serialized exactly once')
 check(len(serial['containers'])==sum(r['container']for r in obj['routes']),'Every declared container is serialized exactly once')
 native=Skeleton({b.name:dict(p=np.array(b.position),q=unit(np.array(b.orientation)),parent=b.parent.name if b.parent else None)for b in rig.bones});world=native.world(native.bind());original=source.world(source.bind());byhash={FNV32.hash(n):n for n in native.names}
 for declaration in obj['routes']:
  check(declaration['bone_hash']in byhash,'Slot resolves to a serialized rig joint');name=byhash[declaration['bone_hash']];p,q=world[name];op,oq=original[declaration['source']];expectedp=rotate(COORDINATES,op-np.array(obj['source_center']));expectedq=unit(multiply(multiply(COORDINATES,oq),inverse(COORDINATES)))
  check(np.max(np.abs(p-expectedp))<2e-6,'Native joint position agrees with original CRES frame')
  check(np.max(np.abs(matrix(p,q)-matrix(expectedp,expectedq)))<2e-6,'Native joint orientation agrees with original CRES frame')
  entries=serial['containers'if declaration['container']else'routes'];matches=[r for r in entries if r['slot']==declaration['slot_hash']];check(len(matches)==1,'Unique native slot hash');r=matches[0];check(r['bone']==declaration['bone_hash'],'Native RSLT names the matching joint');check(np.max(np.abs(np.array(r['matrix']).reshape(3,4)-matrix(expectedp,expectedq)))<2e-6,'RSLT matrix agrees independently with original CRES')
def main():
 import build_workbench_objects_0350 as factory
 manifest=json.loads((O/'assets/manifest.json').read_text(encoding='utf8'));t=B/'build/object_tools';exe=t/'WorkbenchSlotsProbe0350.exe';csc='C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe';deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'];subprocess.run([csc,'/nologo','/out:'+str(exe),'/reference:System.Web.Extensions.dll',*['/reference:'+str(t/(n+'.dll'))for n in deps],str(B/'tools/WorkbenchSlotsProbe0350.cs')],check=True,capture_output=True,text=True)
 paths=[O/'assets'/(obj['label']+'.rslt')for obj in manifest['objects']];result=subprocess.run([str(exe),*map(str,paths)],check=True,capture_output=True,text=True);serialized={Path(r['file']).stem:r for r in json.loads(result.stdout)};fixtures=[]
 for obj in manifest['objects']:
  rig=SkeletonRig();rig.read(io.BytesIO((O/'assets'/(obj['label']+'.rig')).read_bytes()));source,_=skeleton(factory.BY[obj['stem'].lower()+'_cres']);serial=serialized[obj['label']];compare(obj,serial,rig,source);fixtures.append((obj,serial,rig,source))
 fixture=next(x for x in fixtures if x[1]['routes']);negative=[]
 for label,mutate in [('wrong_bone',lambda r:r['routes'][0].update(bone=0)),('wrong_position',lambda r:r['routes'][0]['matrix'].__setitem__(3,r['routes'][0]['matrix'][3]+.5)),('half_turn',lambda r:[r['routes'][0]['matrix'].__setitem__(i,-r['routes'][0]['matrix'][i])for i in[0,2,4,6,8,10]]),('missing_route',lambda r:r['routes'].pop())]:
  obj,serial,rig,source=fixture;broken=copy.deepcopy(serial);mutate(broken)
  try:compare(obj,broken,rig,source)
  except AssertionError:negative.append(label)
  else:raise AssertionError('Mutation survived: '+label)
 dump(O/'tests/use_route_verification.json',dict(status='PASS',checks=COUNT,objects=len(fixtures),routes=sum(len(r['routes'])for r in serialized.values()),containers=sum(len(r['containers'])for r in serialized.values()),negative_controls=negative,native_reader='S3PI RSLT',native_game_executed=False,scope='Geometric serialization and original frame agreement; does not execute pathfinding'))
 print('Original product routes PASS:',COUNT,'checks;',len(fixtures),'objects;',len(negative),'negative controls')
if __name__=='__main__':main()
