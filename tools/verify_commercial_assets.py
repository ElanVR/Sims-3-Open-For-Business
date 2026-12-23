"""Independent packed mesh, rig, catalog, route, texture and animation readback."""
import io,json,math,hashlib,struct,subprocess,sys
from pathlib import Path
import numpy as np
from animation_retarget import BASE as B,rotate,multiply
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32
from clip_verify import read_clip
from native_animation_slots import read_slots
from verify_trade_synchronization import inspect
from wall_profile import profile
from build_trade_objects import skeleton
from gmdc_tools import load_resource
from dbpf import read_index
O=B/'local_ts3_commercial_objects';M=B/'local_ts3_commercial_animations';T=B/'build/object_tools';checks=0
def check(ok,label):
 global checks
 if not ok:raise AssertionError(label)
 checks+=1
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def run(name,*args):return subprocess.check_output([str(T/(name+'.exe'))]+list(map(str,args)),text=True)
def rig(path):
 r=SkeletonRig();r.read(io.BytesIO(path.read_bytes()));poses={}
 def world(b):
  if b.name in poses:return poses[b.name]
  p,q=np.array(b.position),np.array(b.orientation)
  if b.parent is not None:pp,qq=world(b.parent);p,q=pp+rotate(qq,p),multiply(qq,q)
  poses[b.name]=(p,q);return p,q
 for b in r.bones:world(b)
 return r,{FNV32.hash(n):v for n,v in poses.items()}
def main():
 m=json.loads((O/'manifest.json').read_text(encoding='utf8'));motion=json.loads((M/'manifest.json').read_text(encoding='utf8'));rows=json.loads((B/'research/commercial_objects/assets/assets.json').read_text(encoding='utf8'));bysha={r['sha256']:B/'research/commercial_objects/assets'/r['file']for r in rows};keys=set();old={e[:3]for e in read_index(Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.8/Elanvr_OpenForBusiness_TS3.package'))}
 for folder,manifest in [(O,m),(M,motion)]:
  for r in manifest['resources']:
   key=r['type'],r['group'],r['instance'];check(key not in keys and key not in old,'No resource collision '+r['file']);keys.add(key);check(sha(folder/r['file'])==r['sha256'],'Resource checksum '+r['file'])
   if r['type']==0xb2d882:
    raw=(folder/r['file']).read_bytes();h,w=struct.unpack_from('<2I',raw,12);levels=struct.unpack_from('<I',raw,28)[0];check(raw[:4]==b'DDS 'and raw[84:88]==b'DXT5','Native DXT5');check(levels==max(w,h).bit_length(),'Complete mip chain');check(len(raw)==128+sum(max(1,(max(1,w>>n)+3)//4)*max(1,(max(1,h>>n)+3)//4)*16 for n in range(levels)),'Native mip lengths')
 catalogs=[json.loads(line)['data']for line in run('ObjectCatalogTool','inspect',O).splitlines()];details=[];rigs={}
 for obj in m['objects']:
  label=obj['label'];r,poses=rig(O/(label+'.rig'));rigs[label]=set(poses);check(len(poses)==len(r.bones),'Unique bone hashes');check(all(b.flags==0x23 for b in r.bones),'Native bone flags')
  gs=json.loads((O/(label+'.json')).read_text(encoding='utf8'));expected=[];skel,_=skeleton(bysha[obj['source_cres_sha256']]);world=skel.world(skel.bind());points=[]
  for group in gs:
   check(sha(Path(group['source']))==group['source_sha256'],'Original mesh checksum');check(not any(n in group['name'].lower()for n in ['shadow','null']),'No baked source shadow geometry');geo=load_resource(group['source'],0).nodes[0].geometry;ix=next(ix for ix in geo.index_groups if ix.name==group['name']);d=geo.data_groups[ix.data_group_index];bp,bq=world[group['bind']];points.extend(rotate(bq,np.array(d.vertices[i]))+bp for face in ix.indices for i in face)
  if obj['wall']:
   wall=profile()['wall_plane_z'];back=min(v[1]for v in points);points=[[-v[0],-v[1]-wall+back,v[2]]for v in points]
  expected=np.array([[v[0],v[2],-v[1]]for v in points]);errors=[];last=[]
  for ext in ['modl','mlod']:
   meshes=json.loads(run('CommercialMeshTool','geometry',O/(label+'.'+ext)));actual=np.array([mesh['vertices'][i]['position']for mesh in meshes for i in mesh['indices']]);check(actual.shape==expected.shape and np.max(np.linalg.norm(actual-expected,axis=1))<.001,'Original triangles/positions '+label+'/'+ext)
   for mesh in meshes:
    check(set(mesh['joints'])<=set(poses),'All draw bones in private rig');check(mesh['swizzle_count']==len(mesh['vertices']),'Native buffer swizzle');check(mesh['shader']in ['Phong','FullBright','PhongAlpha','GlassForObjects','GlassForObjectsTranslucent'],'Known native material '+mesh['shader']);skin={b['hash']:np.array(b['matrix']).reshape(4,3)for b in mesh['skin_bones']}
    for v in mesh['vertices']:
     p=np.array(v['position']);uv=np.array(v['uv'][0]);weights=np.array(v['blend_weights']);check(np.isfinite(p).all()and np.isfinite(uv).all()and abs(weights.sum()-1)<1e-5,'Finite geometry and normalized weights');check(np.all(uv>=0)and np.all(uv<=1),'Atlas UV bounds');posed=np.zeros(3)
     for index,w in zip(v['blend_indices'],weights):
      if not w:continue
      h=mesh['joints'][index];inv=skin[h];bp,bq=poses[h];posed+=(rotate(bq,p@inv[:3]+inv[3])+bp)*w
     errors.append(float(np.linalg.norm(posed-p)))
   info=json.loads(run('CommercialMeshTool','inspect',O/(label+'.'+ext)));check(all(not mesh['flags']&0x18 for c in info['chunks']for mesh in c['meshes']if mesh['faces']),'No donor/drop shadow passes');last=actual
  check(max(errors)<.001,'Bind pose preserves original mesh '+label)
  if obj['wall']:check(abs(last[:,2].min()-profile()['wall_plane_z'])<.001,'Actual native painting wall plane '+label)
  proxy=json.loads(run('CommercialMeshTool','inspect',O/(label+'.vpxy')));refs=[v for c in proxy['chunks']for v in c['refs']];check(all((v['type'],v['group'],v['instance'])in keys for v in refs if v['type']in [0x8eaf13de,0x1661233,0x1d10f34,0xd382bf57,0xd3044521]),'Private model/rig/physics references')
  cat=next(c for c in catalogs if c['name']==obj['name']);check(cat['price']==obj['price']and cat['name_guid']==obj['keys']['Name']and cat['desc_guid']==obj['keys']['Description'],'Catalog names, prices and descriptions');key=json.loads(run('ObjectCatalogTool','keyinfo',O/(label+'.objk')));check(key['script_class']=='Sims3.Gameplay.Objects.ElanvrBusiness.'+obj['script'],'Exact factory ScriptClass '+label);check({'Animation','Sacs'}<=set(c['name']for c in key['components']),'Native animation components')
  slots=read_slots((O/(label+'.rslt')).read_bytes());declared=json.loads((O/(label+'.slots.json')).read_text(encoding='utf8'));check(len(slots)==len(declared),'No unwanted donor slots')
  for slot,d in zip(slots,declared):check(slot['name']==d['slot_hash']and slot['bone']==d['bone_hash']and slot['bone']in poses and np.allclose(slot['matrix'].reshape(-1),d['matrix'],atol=1e-6),'Serialized slot transform/bone')
  if label=='CarDisplay':check(slots[0]['bone']==FNV32.hash('turntable_rot')and abs(slots[0]['matrix'][1,3]-.711)<1e-6,'Car attaches to moving platform at original deck height')
  details.append(dict(label=label,triangles=len(expected)//3,skin_error=max(errors)))
 check(len(m['awning_styles'])==13 and m['awning_modules']==91,'All thirteen complete modular awning styles')
 clips={r['instance']:read_clip((M/r['file']).read_bytes())for r in motion['resources']if r['type']==0x6b20c4f3};roles={FNV32.hash(n):label for n,label in [('machine','TicketMachine'),('ticket','Ticket'),('printed','Ticket'),('platform','CarDisplay')]}
 for clip in clips.values():
  check(abs(clip['dt']-1/30)<1e-7,'Shared thirty Hz animation clock');actor=FNV32.hash(clip['actor'])
  if actor in roles:check({h for h,k in clip['curves']}<=rigs[roles[actor]],'Every animated object bone exists '+clip['name'])
 for graph in motion['graphs']:
  raw=(M/(graph['name']+'.jazz')).read_bytes();states=inspect(raw);phase='LoopRotate'if graph.get('loop')else'Start';state=states[FNV32.hash(phase)];plays=state['plays'];check(len(plays)==len({p['actor']for p in plays}),'One Play per actor');clocks=[]
  for play in plays:
   clip=clips[play['instance']];check(FNV32.hash(clip['actor'])==play['actor'],'Graph actor agrees with packed clip');check(play['speed']==1,'Original animation speed');check(bool(play['flags']&2)==bool(graph.get('loop')),'Only display motion loops');clocks.append((clip['frames'],clip['dt']))
  check(len(set(clocks))==1,'All actors share exact phase duration');check(len(plays)==(1 if graph.get('loop')else 4),'Machine/printed ticket/hand ticket/Sim begin in one phase')
  if not graph.get('loop'):check(not state['flags']&0x48,'Finite unilateral machine state')
 (B/'build/commercial_assets_audit.json').write_text(json.dumps(dict(status='PASS',checks=checks,objects=details,resources=len(keys),native_game_executed=False),indent=2),encoding='utf8');print('Commercial assets PASS:',len(details),'objects,',len(keys),'resources,',checks,'checks (packed readback; native rendering not executed)')
if __name__=='__main__':main()
