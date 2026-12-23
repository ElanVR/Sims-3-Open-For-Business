"""Independent serialized original geometry/skin, shelf slots, counters and motion audit."""
from pathlib import Path
import json,io,sys,hashlib,struct
import numpy as np
from animation_retarget import BASE as B,rotate
from verify_commercial_assets import rig,run
from build_trade_objects import skeleton
from gmdc_tools import load_resource
from s3py.helpers import FNV32
from native_animation_slots import read_slots
from clip_verify import read_clip
from verify_trade_synchronization import inspect
from dbpf import read_index
O=B/'local_ts3_shop_fixtures';M=B/'local_ts3_fixture_motion';checks=0
def check(ok,text):
 global checks
 if not ok:raise AssertionError(text)
 checks+=1
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 m=json.loads((O/'manifest.json').read_text(encoding='utf8'));motion=json.loads((M/'manifest.json').read_text(encoding='utf8'));old={e[:3]for e in read_index(Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.20.0/Elanvr_OpenForBusiness_TS3.package'))};keys=set();details=[];rigs={}
 for folder,manifest in [(O,m),(M,motion)]:
  for r in manifest['resources']:
   key=r['type'],r['group'],r['instance'];check(key not in keys and key not in old,'Private nonconflicting resource '+r['file']);keys.add(key);check(sha(folder/r['file'])==r['sha256'],'Resource checksum')
   if r['type']==0xb2d882:
    raw=(folder/r['file']).read_bytes();h,w=struct.unpack_from('<2I',raw,12);levels=struct.unpack_from('<I',raw,28)[0];check(raw[:4]==b'DDS 'and raw[84:88]==b'DXT5'and levels==max(w,h).bit_length(),'Native full mip chain')
    check(len(raw)==128+sum(max(1,(max(1,w>>n)+3)//4)*max(1,(max(1,h>>n)+3)//4)*16 for n in range(levels)),'Exact block compressed lengths')
 catalogs=[json.loads(s)['data']for s in run('ObjectCatalogTool','inspect',O).splitlines()]
 for obj in m['objects']:
  label=obj['label'];r,poses=rig(O/(label+'.rig'));rigs[label]=set(poses);check(len(r.bones)==len(poses),'Unique native bone hashes');check(all(b.flags==0x23 for b in r.bones),'Native flags');check(sha(Path(obj['source_cres']))==obj['source_cres_sha256'],'Unmodified original skeleton')
  gs=json.loads((O/(label+'.json')).read_text(encoding='utf8'));s,_=skeleton(Path(obj['source_cres']));world=s.world(s.bind());expected=[]
  for group in gs:
   check(not any(n in group['name'].lower()for n in ['shadow','null']),'No original fake shadow subsets');check(sha(Path(group['source']))==group['source_sha256'],'Original geometry provenance');geo=load_resource(group['source'],0).nodes[0].geometry;ix=next(i for i in geo.index_groups if i.name==group['name']);data=geo.data_groups[ix.data_group_index];mesh=Path(group['source']);bind='root_rot'if 'root_rot'in world else'root_trans'if 'root_trans'in world else s.names[0];p,q=world[bind]
   for face in ix.indices:
    for index in face:
     v=np.array(data.vertices[index]);v=rotate(q,v)+p if geo.inverse_transforms is None else v;expected.append([v[0],v[2],-v[1]])
  expected=np.array(expected);errors=[]
  for ext in ['modl','mlod']:
   meshes=json.loads(run('CommercialMeshTool','geometry',O/(label+'.'+ext)));actual=np.array([mesh['vertices'][i]['position']for mesh in meshes for i in mesh['indices']]);check(actual.shape==expected.shape and np.max(np.linalg.norm(actual-expected,axis=1))<.001,'Exact original triangles '+label+'/'+ext)
   for mesh in meshes:
    check(set(mesh['joints'])<=set(poses),'Draw palette bound to real rig');check(mesh['swizzle_count']==len(mesh['vertices']),'Native swizzle');skin={b['hash']:np.array(b['matrix']).reshape(4,3)for b in mesh['skin_bones']}
    for v in mesh['vertices']:
     point=np.array(v['position']);weights=np.array(v['blend_weights']);check(np.isfinite(point).all()and abs(weights.sum()-1)<1e-5,'Finite positions and normalized weights');uv=np.array(v['uv'][0]);check(np.all(uv>=0)and np.all(uv<=1),'Original tiled UV atlas bounded');rest=np.zeros(3)
     for index,weight in zip(v['blend_indices'],weights):
      if not weight:continue
      h=mesh['joints'][index];bp,bq=poses[h];inv=skin[h];rest+=(rotate(bq,point@inv[:3]+inv[3])+bp)*weight
     errors.append(float(np.linalg.norm(rest-point)))
   info=json.loads(run('CommercialMeshTool','inspect',O/(label+'.'+ext)));check(all(not mesh['flags']&0x18 for c in info['chunks']for mesh in c['meshes']if mesh['faces']),'No donor shadow draw pass')
  check(max(errors)<.001,'Animated skin rest pose '+label)
  cat=next(c for c in catalogs if c['name']==obj['name']);check(cat['price']==obj['price']and cat['name_guid']==obj['keys']['Name']and cat['desc_guid']==obj['keys']['Description'],'Catalog labels and original price');check(bool(cat['status']&1)==obj['visible_in_catalog'],'Only usable objects in catalog');factory=json.loads(run('ObjectCatalogTool','keyinfo',O/(label+'.objk')));check(factory['script_class']=='Sims3.Gameplay.Objects.ElanvrBusiness.'+obj['script'],'Factory binding')
  declared=json.loads((O/(label+'.slots.json')).read_text(encoding='utf8'));slots=read_slots((O/(label+'.rslt')).read_bytes());check(len(declared)==len(slots),'No donor slots');check(len({x['slot_hash']for x in declared})==len(declared),'Unique native slots')
  byname={v['name']:v for v in slots}
  for row in declared:
   actual=byname[row['slot_hash']];check(row['slot_hash']==actual['name']and row['bone_hash']==actual['bone']and row['bone_hash']in poses and np.allclose(row['matrix'],actual['matrix'].reshape(-1),atol=1e-6),'Packed native slot transform');check(actual['flags']==row.get('flags',0),'Original slot placement categories')
  details.append(dict(label=label,triangles=len(expected)//3,skin_rest_error=max(errors),slots=len(slots)))
 for family in ['ClubCounter','LoftCounter']:
  raw=(O/(family+'.modlr')).read_bytes();donor=(B/'research/shop_fixtures/native/NativeCounter.modlr').read_bytes();expected=bytearray(donor)
  for value,suffix in [(0x5f3,''),(0x1128,'Top'),(0x112f,'Corner')]:
   key=next(o['keys']['OBJD']for o in m['objects']if o['label']==family+suffix);at=donor.index(struct.pack('<IIQ',0x319e4f1d,0,value));expected[at:at+16]=struct.pack('<IIQ',0x319e4f1d,0,key)
  check(raw==expected,'Native counter modular section layout preserved')
 _,stoolposes=rig(B/'local_ts3_clothing_objects/ClothingStepStool.rig');rigs['ChildStool']=set(stoolposes)
 clips={r['instance']:read_clip((M/r['file']).read_bytes())for r in motion['resources']if r['type']==0x6b20c4f3}
 for graph in motion['graphs']:
  states=inspect((M/(graph['name']+'.jazz')).read_bytes());plays=states[FNV32.hash('Start')]['plays'];clocks=[]
  for play in plays:
   clip=clips[play['instance']];check(FNV32.hash(clip['actor'])==play['actor']and play['speed']==1,'Graph actor and original timing');clocks.append((clip['frames'],clip['dt']));check(not play['flags']&2,'Reach animation finite')
   if clip['actor']=='display':check({h for h,k in clip['curves']}<=rigs['FoodShrine']&rigs['FoodTemple'],'Actual animated freezer door bones in both rigs')
   if clip['actor']=='stool':check({h for h,k in clip['curves']}<=rigs['ChildStool'],'Original child stool bone binding')
  check(len(set(clocks))==1,'Sim and freezer door start on same phase clock')
 runtime=json.loads((B/'build/fixture_catalog.json').read_text(encoding='utf8'));check(len(runtime['visible'])==124,'Complete visible OFB collection');check(all(o['keys']['OBJD']in runtime['visible']for o in m['objects']if o['visible_in_catalog']),'New visible fixtures included in collection');check(all(o['keys']['OBJD']not in runtime['visible']for o in m['objects']if not o['visible_in_catalog']),'Hidden counter sections excluded')
 result=dict(status='PASS',checks=checks,objects=details,resources=len(keys),native_game_executed=False);(B/'build/fixture_assets_audit.json').write_text(json.dumps(result,indent=2),encoding='utf8');print('Fixture assets PASS:',len(details),'objects,',len(keys),'resources,',checks,'checks; TS3 rendering not executed')
if __name__=='__main__':main()
