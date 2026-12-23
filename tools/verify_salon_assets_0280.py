"""Inspect serialized private salon resources against original geometry and native contracts."""
import sys,json,io,struct,hashlib,subprocess,math
from pathlib import Path
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
from animation_retarget import rotate,multiply,SkeletonRig
from build_trade_objects import skeleton
from gmdc_tools import load_resource
from s3py.helpers import FNV32
from s3py.animation import ClipResource
from build_business_animations import rcol_chunks
from build_animation_transitions_0_17_5 import play_offset
from animation_retarget import inverse,unit,COORDINATES
from native_animation_slots import read_slots
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/salon_0_28_0');OUT=O/'objects';AN=O/'animations';PROBE=O/'native/SalonResourceProbe0280.exe';checks=0

def check(ok,why):
 global checks
 if not ok:raise AssertionError(why)
 checks+=1

def pose_world(rig):
 cache={}
 def world(b):
  if b.name in cache:return cache[b.name]
  p=np.array(b.position);q=np.array(b.orientation)
  if b.parent is not None:pp,pq=world(b.parent);p=pp+rotate(pq,p);q=multiply(pq,q)
  cache[b.name]=(p,q);return p,q
 for b in rig.bones:world(b)
 return{FNV32.hash(n):pq for n,pq in cache.items()}

def main():
 m=json.loads((OUT/'manifest.json').read_text());a=json.loads((AN/'manifest.json').read_text());assets={r['name'].lower():Path(r['file'])for r in json.loads((O/'research/assets/assets.json').read_text())};resources=m['resources']+a['resources'];keys=[(r['type'],r['group'],r['instance'])for r in resources];check(len(set(keys))==len(keys),'All salon keys distinct');details=[];keyset=set(keys);private_refs=[]
 check(all(r['type']!=0x073faa07 for r in resources),'Asset additions contain no script assembly')
 catalogs={Path(x['file']).name:x['data']for x in [json.loads(line)for line in subprocess.check_output([str(B/'build/object_tools/ObjectCatalogTool.exe'),'inspect',str(OUT)],text=True).splitlines()]}
 for folder,manifest in [(OUT,m),(AN,a)]:
  for r in manifest['resources']:check(hashlib.sha256((folder/r['file']).read_bytes()).hexdigest()==r['sha256'],'Resource SHA '+r['file'])
 for obj in m['objects']:
  label=obj['label'];axis=np.array(obj['axis']);center=np.array(obj['source_center']);src,_=skeleton(assets[obj['source_cres'].lower()]);sw=src.world(src.bind());rig=SkeletonRig();rig.read(io.BytesIO((OUT/(label+'.rig')).read_bytes()));rw=pose_world(rig);check(len(rw)==len(rig.bones),'Rig hash uniqueness '+label);gs=json.loads((OUT/(label+'.json')).read_text());expected=[]
  for g in gs:
   geo=load_resource(str(assets[g['source_mesh'].lower()]),0).nodes[0].geometry;ix=next(x for x in geo.index_groups if x.name==g['name'].rsplit('_',1)[0]);d=geo.data_groups[ix.data_group_index]
   # Unskinned draw nodes are local to the CRES joint named in the GMDC.
   bind=g['source_mesh'].removesuffix('_gmdc').split('_',1)[1]
   for face in ix.indices:
    for i in face:
     p=np.array(d.vertices[i])
     if not ix.bones and geo.inverse_transforms is None:bp,bq=sw[bind];p=rotate(bq,p)+bp
     expected.append(rotate(axis,p-center))
  expected=np.array(expected);errors=[]
  for ext in ['modl','mlod']:
   meshes=json.loads(subprocess.check_output([str(PROBE),'geometry',str(OUT/(label+'.'+ext))],text=True));actual=[]
   for mesh in meshes:
    check(mesh['shader']=='Phong','Opaque salon draw '+label);palette=mesh['joints'];check(all(h in rw for h in palette),'Palette present in rig');skin={v['hash']:np.array(v['matrix']).reshape(4,3)for v in mesh['skin_bones']}
    for v in mesh['vertices']:
     p=np.array(v['position']);weights=v['blend_weights'];check(abs(sum(weights)-1)<1e-5,'Packed weights sum');check(all(0<=z<=1 for z in v['uv'][0]),'Bounded atlas UV');check(np.isfinite(p).all(),'Finite vertices');posed=np.zeros(3)
     for i,w in zip(v['blend_indices'],weights):
      if w==0:continue
      h=palette[i];matrix=skin[h];bp,bq=rw[h];posed+=(rotate(bq,p@matrix[:3]+matrix[3])+bp)*w
     errors.append(float(np.linalg.norm(posed-p)))
    actual.extend(mesh['vertices'][i]['position']for i in mesh['indices'])
   actual=np.array(actual);check(actual.shape==expected.shape,'Exact source triangle topology '+label);error=float(np.max(np.linalg.norm(actual-expected,axis=1)));check(error<.001,'Source position conversion '+label);check(max(errors)<.001,'Inverse bind neutral pose '+label)
  catalog=catalogs[label+'.objd'];check(catalog['price']==obj['price'],'Packed catalog price '+label);check(bool(catalog['status']&1)==obj['visible_in_catalog'],'Only salon chair visible in Buy');check(catalog['name_guid']==obj['keys']['Name']and catalog['desc_guid']==obj['keys']['Description'],'Private localization GUIDs');check(all(fnv(k)==obj['keys']['Name'if k.endswith('.Name')else'Description']and bool(v)for k,v in obj['strings'].items()),'Nonempty exact localized strings')
  objk=catalog['tgi'][catalog['objk_index']];check((objk['type'],objk['group'],objk['instance'])in keyset,'Catalog OBJK resolves');keyinfo=json.loads(subprocess.check_output([str(B/'build/object_tools/ObjectCatalogTool.exe'),'keyinfo',str(OUT/(label+'.objk'))],text=True));check(keyinfo['script_class']==obj['script_class'],'Exact safe gameplay namespace');check({'Model','Animation','Sacs'}.issubset({c['name']for c in keyinfo['components']}),'Native animation and SACS components');check(all((k['type'],k['group'],k['instance'])in keyset for k in keyinfo['tgi']if k['type']==0x736884f1),'OBJK VPXY private closure')
  proxy=json.loads(subprocess.check_output([str(PROBE),'inspect',str(OUT/(label+'.vpxy'))],text=True));refs=[k for ch in proxy['chunks']for k in ch['refs']];check(all((k['type'],k['group'],k['instance'])in keyset for k in refs),'VPXY full private resource closure');private_refs.extend(refs)
  slots=read_slots((OUT/(label+'.rslt')).read_bytes());check(len(slots)==len(obj['routes']),'Exact RSLT slot count')
  for row in obj['routes']:
   slot=next(v for v in slots if v['name']==row['slot_hash']);check(slot['bone']==row['bone_hash']and slot['bone']in rw,'Routing/containment bone resolves');check(np.max(np.abs(slot['matrix']-np.array(row['matrix']).reshape(3,4)))<1e-5,'Serialized slot transform');check(np.linalg.norm(slot['matrix'][:,3]-rw[slot['bone']][0])<1e-5,'RSLT fallback agrees with rig');sourcep,sourceq=sw[row['source']];expectedp=rotate(axis,sourcep-center);expectedq=unit(multiply(multiply(axis,sourceq),inverse(axis)));expectedm=np.column_stack([*[rotate(expectedq,np.eye(3)[j])for j in range(3)],expectedp]);check(np.max(np.abs(slot['matrix']-expectedm))<1e-5,'Routing comes from full original CRES transform with COORDINATES')
  if label=='SalonChair':
   seat=next(b for b in rig.bones if b.name=='ContainmentSlot_0');check(seat.parent.name=='chair_rot','Seat follows original animated hydraulic joint');check(np.max(np.abs(axis-np.array([0,math.sqrt(.5),math.sqrt(.5),0])))<1e-10,'Same complete COORDINATES as accepted register/fridge');info=json.loads(subprocess.check_output([str(B/'build/object_tools/RenderBindingTool0217.exe'),'info',str(OUT/(label+'.modl'))],text=True));check(all(v['set']=='MTST'and v['states'][0]['state']=='Default'for v in info['meshes']),'Mutable draws have native Default material set');names={v['material']for v in info['meshes']};check(len(names)==len(info['meshes']),'Independent material target names');mi=json.loads(subprocess.check_output([str(B/'build/object_tools/SwatchBindingTool0251.exe'),'model-info',str(OUT/(label+'.modl'))],text=True));maps=[v['key']for mat in mi['materials']if mat['name']in names for v in mat['maps']if v['field']=='DiffuseMap'];check(len(maps)==len(names)and all(k['type']==0x033a1435 and(k['type'],k['group'],k['instance'])in keyset for k in maps),'Every mutable draw binds private native TXTC, never raw default DDS');private_refs.extend(maps)
  details.append(dict(label=label,triangles=len(expected)//3,packed_max_position_error_m=error,max_neutral_skin_error_m=max(errors)))
  for r in obj['resources']:
   if r['type']!=0xb2d882:continue
   raw=(OUT/r['file']).read_bytes();h,w=struct.unpack_from('<II',raw,12);n=struct.unpack_from('<I',raw,28)[0];check(raw[84:88]==b'DXT5','Native BC3');check(n==max(w,h).bit_length(),'Complete mip chain');check(len(raw)==128+sum(max(1,(max(1,w>>i)+3)//4)*max(1,(max(1,h>>i)+3)//4)*16 for i in range(n)),'DDS compressed byte length')
 check(m['objects'][0]['price']==1200,'Original chair catalog price');check(len(m['objects'][0]['swatches']['variants'])==4,'Four original chair color combinations');check(len({v['sha256']for v in m['objects'][0]['swatches']['variants']})==4,'Swatches contain distinct original pixels');replay=json.loads((OUT/'native_swatch_commit.json').read_text());check(replay['status']=='PASS'and replay['cases']==4,'Real native metadata apply/roundtrip')
 clips={c['name']:c for c in a['clips']};report=[]
 for g in a['graphs']:
  raw=(AN/g['file']).read_bytes();chunks=rcol_chunks(raw);root=raw[chunks[0][0]:sum(chunks[0])];i=root.index(struct.pack('<I',0xdeadbeef));check(struct.unpack_from('<I',root,i+4)[0]==9,'Native unilateral HoldAllPoses');states={};statebyhash={FNV32.hash(n):n for n in g['states']}
  for index,(p,n)in enumerate(chunks):
   if raw[p:p+4]==b'S_St':states[index]=(statebyhash[struct.unpack_from('<I',raw,p+8)[0]],p,n)
  for index,(name,p,n)in states.items():
   count=struct.unpack_from('<I',raw,p+20)[0];edges=[struct.unpack_from('<I',raw,p+24+4*j)[0]&0xfffffff for j in range(count)];names=[states[j][0]for j in edges];check(set(names)==set(g['transitions'][name]),'Packed transitions equal contract '+name)
   if name!='Exit':check('Exit'in names,'Cancellation Exit exists '+name)
  actor_ids={i:FNV32.hash(n)for i,(p,n)in enumerate(chunks)if raw[p:p+4]==b'S_AD'for n in g['actors']if struct.unpack_from('<I',raw,p+8)[0]==FNV32.hash(n)}
  clipkeys={r['instance']:r for r in a['resources']if r['type']==0x6b20c4f3};byinstance={v['instance']:v for v in a['clips']}
  for index,(state,p,n)in states.items():
   dg=struct.unpack_from('<I',raw,p+16)[0]&0xfffffff;dp,dn=chunks[dg];check(raw[dp:dp+4]==b'S_DG','State decision graph resolves');nc=struct.unpack_from('<I',raw,dp+12)[0];nodes=[struct.unpack_from('<I',raw,dp+16+4*j)[0]&0xfffffff for j in range(nc)];roles_seen=[]
   for nodeid in nodes:
    np_,nn=chunks[nodeid];tag=raw[np_:np_+4]
    if tag==b'Play':
     ck=struct.unpack_from('<Q',raw,np_+8)[0];check(ck in clipkeys,'Packed JAZZ private CLIP closure');x=play_offset(raw[np_:np_+nn]);actorref=struct.unpack_from('<I',raw,np_+x+28)[0]&0xfffffff;check(actorref in actor_ids,'Play actor reference resolves');role=next(v for v in g['actors']if FNV32.hash(v)==actor_ids[actorref]);check(byinstance[ck]['role']==role,'Actual packed Play schedules matching CLIP actor');roles_seen.append(role)
    elif state=='Exit':check(tag==b'Stop','Exit contains only native Stop nodes')
   if state not in ['Enter','Exit']:check(set(roles_seen)==set(g['actors'])and len(roles_seen)==6,'Actual state has exactly six parallel Play roots '+state)
   if state=='Exit':check(len(nodes)==6,'Exit stops all six actors')
  for phase,roles in g['states'].items():
   if not roles:continue
   check(set(roles)=={'x','y','chair','scissors','powder','mirror'},'All six actors every phase');ends=[]
   for role,n in roles.items():
    r=clips[n];c=ClipResource();c.read(io.BytesIO((AN/r['file']).read_bytes()));end=(c.clip.max_frame_count-1)*c.clip.frame_duration;ev=[e for e in c.event_table.events if e.id==49000];check(len(ev)==1 and abs(ev[0].time_code-end)<1e-5,'Serialized terminal marker '+n);check(all(type(e).__name__=='EventSACS'for e in c.event_table.events),'No unresolved TS2 audio/FX executable event '+n);check(c.actor_name==role,'CLIP actor name matches JAZZ '+role);check((0x6b20c4f3,0,r['instance'])in keyset,'JAZZ CLIP private closure');ends.append(end)
   check(max(ends)-min(ends)<1e-5,'All actor durations agree '+phase)
  report.append(dict(graph=g['name'],durations=g['durations']))
 check(max(x['source_pelvis_jump_m']for x in a['continuity'])<.02,'Original route/seat switches stay continuous');check(all(c['metrics']['max_foot_error_m']<.001 for c in a['clips']if'metrics'in c),'Resolved physical foot goals are reachable');check(all(c['metrics']['max_hand_error_m']<.05 for c in a['clips']if'metrics'in c),'Native arm adaptation remains within5cm source world goals')
 result=dict(status='PASS',checks=checks,objects=details,graphs=report,resources=len(resources),game_executed=False,render_verified=False,native_metadata_replay=True,private_reference_count=len(private_refs),source_inputs={n:hashlib.sha256((B/'tools'/n).read_bytes()).hexdigest()for n in ['build_salon_objects_0280.py','build_salon_animations_0280.py','verify_salon_assets_0280.py','SalonPhysicsTool0280.cs']},warning='No in-game lighting/contact/animation claim; source/serialized-resource checks only.');(O/'assets_verification.json').write_text(json.dumps(result,indent=2));print(json.dumps(result))
if __name__=='__main__':main()
