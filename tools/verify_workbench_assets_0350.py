"""Independent byte/schema checks for staged workbench resources.

This does not execute TS3 rendering, navigation, or native persistence. Its
negative controls must reject malformed flags/arcs, swapped actors, and bad UI
IDs even if exporter metadata still says that those resources are correct.
"""
from pathlib import Path
import sys,json,hashlib,struct,subprocess,io,math,xml.etree.ElementTree as ET
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import animation_retarget
from clip_verify import read_clip
from build_business_animations import rcol_chunks
from s3py.animation import ClipResource
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32
from dbpf import read_index
from research_workbenches_0350 import O,dump
from build_localization_stbl_0300 import read_table
COUNT=0
def check(value,message):
 global COUNT
 COUNT+=1
 if not value:raise AssertionError(message)
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def graph(raw,clips):
 parts=rcol_chunks(raw);states={};actors={};arcs={}
 for index,(off,size)in enumerate(parts):
  tag=raw[off:off+4]
  if tag==b'S_AD':actors[index]=struct.unpack_from('<I',raw,off+8)[0]
  elif tag==b'S_St':
   name,flags=struct.unpack_from('<II',raw,off+8);states[index]=name;check(not flags&8 or name in[FNV32.hash(n)for n in['LoopWalk','LoopWalkBad','LoopIdle','LoopCarryPlate','LoopCarryChinese','LoopCarryPizza']],'Only explicit locomotion/carry states loop; LoopStop is finite');count=struct.unpack_from('<I',raw,off+20)[0];arcs[index]=[struct.unpack_from('<I',raw,off+24+4*n)[0]&0xfffffff for n in range(count)]
  elif tag==b'S_SM':
   marker=raw.index(b'\xef\xbe\xad\xde',off,off+size);check(struct.unpack_from('<I',raw,marker+4)[0]==9,'Unilateral actor with HoldAllPoses')
 for index,targets in arcs.items():
  check(all(t in states for t in targets),'Every target is a real state');check(states[index]!=FNV32.hash('Exit')or not targets,'Exit is terminal')
 enter=next(i for i,n in states.items()if n==FNV32.hash('Enter'));check(bool(arcs[enter]),'Enter reaches a playable state')
 playable=set()
 for off,size in parts:
  if raw[off:off+4]!=b'Play':continue
  key=struct.unpack_from('<Q',raw,off+8)[0];check(key in clips,'Graph clip exists in the same staged set');flags=struct.unpack_from('<I',raw,off+92)[0];check(flags in[5,0x2005,0x87,0x2087],'Known finite/loop object/Sim flags');check(struct.unpack_from('<f',raw,off+108)[0]==0,'No outgoing fade to bind pose');actor_index=struct.unpack_from('<I',raw,off+120)[0]&0xfffffff;check(actor_index in actors,'Play actor is declared');actor=actors[actor_index];is_sim=actor in[FNV32.hash('x'),FNV32.hash('y')];check(bool(flags&0x2000)!=is_sim,'Props are object Plays; Sims are body Plays');check(is_sim or struct.unpack_from('<f',raw,off+104)[0]==0,'Objects enter their authored pose without blending from bind');check(actor==FNV32.hash(clips[key]['actor']),'CLIP actor matches its Play actor');playable.add(key)
 return parts,arcs,states
def main():
 global COUNT
 folders=['assets','accessories','food_assets','animations','product_poses','robot_motion','munchie_motion','robot_repair_motion','servo_motion','remote_pound_motion','toy_motion','use_tuning','ui','servo_cas','localization','food_localization']
 if '--original-toys-0351' in sys.argv:folders.append('original_use_0351')
 if '--secondary-0352' in sys.argv:folders.append('secondary_motion_0352')
 manifests={folder:json.loads((O/folder/'manifest.json').read_text(encoding='utf8'))for folder in folders};resources={};baseline={e[:3]for e in read_index(O/'baseline/Elanvr_OpenForBusiness_TS3.package')};clips={};graphs=[]
 for folder,manifest in manifests.items():
  for row in manifest['resources']:
   path=O/folder/row['file'];key=tuple(row[k]for k in['type','group','instance']);check(key not in resources,'Unique private TGI');check(key not in baseline,'No accepted resource overwritten');check(path.is_file()and sha(path)==row['sha256'],'Manifest pins actual bytes');resources[key]=path
   if row['type']==0x6b20c4f3:
    raw=path.read_bytes();clip=read_clip(raw);check(clip['name']==row['name'],'Serialized clip name');check(clip['frames']==row['frames'],'Serialized frame count');check(math.isclose(clip['dt'],1/30,abs_tol=1e-8),'30 Hz authored frame clock');reader=ClipResource();reader.read(io.BytesIO(raw));clips[row['instance']]=dict(actor=reader.actor_name,row=row,path=path)
    for (bone,kind),keys in clip['curves'].items():
     check(keys[0][0]==0 and keys[-1][0]==clip['frames']-1,'Complete bounded curve');
     if kind==2:
      for frame,values in keys:check(abs(sum(x*x for x in values)-1)<.005,'Unit quaternion in every frame')
   elif row['type']==0x02d5df13:graphs.append(path)
 for path in graphs:graph(path.read_bytes(),clips)
 native=subprocess.run([str(B/'build/object_tools/TradeJazzCheck.exe'),*map(str,graphs)],check=True,capture_output=True,text=True);check('roundtripped'in native.stdout,'Independent S3PI Jazz schema roundtrip')
 # Deliberately corrupt independently read bytes, preserving metadata.
 negatives=[];sample=next(p for p in graphs if 'WorkbenchToys'in p.name);raw=sample.read_bytes();parts=rcol_chunks(raw)
 def reject(name,mutate):
  broken=bytearray(raw);mutate(broken)
  try:graph(broken,clips)
  except(AssertionError,ValueError,StopIteration,struct.error):negatives.append(name);return
  raise AssertionError('Negative control survived: '+name)
 sm=next((p,n)for p,n in parts if raw[p:p+4]==b'S_SM');mark=raw.index(b'\xef\xbe\xad\xde',* [sm[0],sm[0]+sm[1]])+4;reject('lost_hold_pose',lambda b:struct.pack_into('<I',b,mark,1));play=next(p for p,n in parts if raw[p:p+4]==b'Play'and struct.unpack_from('<I',raw,p+92)[0]&0x2000);reject('prop_as_sim',lambda b:struct.pack_into('<I',b,play+92,5));state=next(p for p,n in parts if raw[p:p+4]==b'S_St'and struct.unpack_from('<I',raw,p+20)[0]);reject('invalid_state_target',lambda b:struct.pack_into('<I',b,state+24,0x1fffffff))
 loop_stop=next(p for p,n in parts if raw[p:p+4]==b'S_St'and struct.unpack_from('<I',raw,p+8)[0]==FNV32.hash('LoopStop'));reject('looping_stop_state',lambda b:struct.pack_into('<I',b,loop_stop+12,struct.unpack_from('<I',b,loop_stop+12)[0]|8));reject('prop_blends_from_bind',lambda b:struct.pack_into('<f',b,play+104,.25))
 for obj in manifests['assets']['objects']:
  if not obj['visible_in_catalog']:continue
  rig=SkeletonRig();rig.read(io.BytesIO((O/'assets'/(obj['label']+'.rig')).read_bytes()));by={bone.name:bone for bone in rig.bones}
  for alias in obj['routes']:
   bone=by[next(n for n in by if FNV32.hash(n)==alias['bone_hash'])]
   if alias['container']:check(bone.parent.name==alias['source']and max(map(abs,bone.position))<1e-8,'Containment follows animated original slot')
 xml=ET.parse(O/'ui/Elanvr.OpenForBusiness.Workbench.Customize.xml');ids=[]
 for node in xml.findall('.//object'):
  prop=node.find("prop[@name='ControlID']")
  if prop is None:continue
  key=int(prop.get('value'),0);check(0<=key<=0xffffffff,'uint32 UI ID');check(key not in ids,'Unique UI control ID');ids.append(key)
 check(len(ids)==36,'Original customization control coverage including dialog root')
 for index in range(10):
  node=next(n for n in xml.findall('.//object')if n.find("prop[@name='ControlID']")is not None and int(n.find("prop[@name='ControlID']").get('value'),0)==0xd0fd2100+index);images=node.findall(".//prop[@name='Image']/value");check(len(images)==8,'All swatch button states');lookup={r['instance']:r for r in manifests['ui']['resources']}
  for image in images:check(lookup[int(image.get('key').split(':')[-1],16)]['source_image']==0xfeedcc93,'Blank original thumbnail frame, not checkmark')
 T=B/'build/object_tools';csc='C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe';exe=T/'WorkbenchBindingCheck0350.exe';subprocess.run([csc,'/nologo','/out:'+str(exe),'/reference:System.Web.Extensions.dll',*['/reference:'+str(T/(n+'.dll'))for n in['s3pi.ObjKeyResource','s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom']],str(B/'tools/WorkbenchBindingCheck0350.cs')],check=True,capture_output=True,text=True);objks=[path for(key,path)in resources.items()if key[0]==0x02dc343f];result=subprocess.run([str(exe),str(B/'local_refs'),str(B/'build/Elanvr_OpenForBusiness.dll'),*map(str,objks)],check=True,capture_output=True,text=True);bindings=json.loads(result.stdout);check(len(bindings)==len(objks)and all(r['found']for r in bindings),'Every packaged OBJK script resolves in real compiled DLL')
 tables=[read_table((O/'localization'/r['file']).read_bytes())for r in manifests['localization']['resources']];check(len(tables)==23,'All supported languages');check(all(set(t)==set(tables[0])for t in tables),'Same numeric messages in every language');check(all(v.strip()and'\ufffd'not in v for t in tables for v in t.values()),'No missing/corrupt translated strings');
 import project
 source_hashes={r['new']:sha(B/r['new'])for r in project.current_sources()}
 report=dict(status='PASS',checks=COUNT,resources=len(resources),clips=len(clips),graphs=len(graphs),compiled_dll_sha256=sha(B/'build/Elanvr_OpenForBusiness.dll'),production_source_hashes=source_hashes,script_bindings=bindings,negative_controls=negatives,native_schema_roundtrip=native.stdout.strip(),native_game_executed=False,remaining='Product use, robot AI, playable Servo controller and lifecycle tests must complete before packaging')
 dump(O/'tests/asset_verification.json',report);print('Workbench assets PASS:',COUNT,'checks;',len(resources),'resources;',len(clips),'clips;',len(graphs),'graphs;',len(negatives),'negative controls')
if __name__=='__main__':main()
