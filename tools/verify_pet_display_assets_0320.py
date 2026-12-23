"""Read final resources independently against Pets originals and native TS3 contracts.

This verifies data, native metadata replay and resource graphs, not in-game draw.
"""
from pathlib import Path
import sys,json,io,struct,hashlib,subprocess,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
from animation_retarget import rotate,multiply,inverse,unit,COORDINATES,SkeletonRig
from build_trade_objects import skeleton
from gmdc_tools import load_resource
from s3py.helpers import FNV32
from s3py.animation import ClipResource
from native_animation_slots import read_slots
from verify_salon_assets_0280 import pose_world
from verify_shadow_streams_0311 import typed_streams
from verify_shadows_0309 import verify_shadow,read,meshes,block,u32
from build_business_animations import rcol_chunks
from build_animation_transitions_0_17_5 import play_offset
from package_mod import fnv
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0');OUT=O/'assets';AN=O/'animations';UI=O/'ui'
PROBE=Path('D:/TS3_Modding_Build/OFB/salon_0_28_0/native/SalonResourceProbe0280.exe');T=B/'build/object_tools';checks=0
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def check(ok,why):
 global checks
 if not ok:raise AssertionError(why)
 checks+=1
def run(tool,*args):return subprocess.check_output([str(T/(tool+'.exe'))]+list(map(str,args)),text=True)
def probe(verb,p):return json.loads(subprocess.check_output([str(PROBE),verb,str(p)],text=True))
def key(r):return r['type'],r['group'],r['instance']

def verify_layout(m):
 r=m['resources'][0];g=E.parse(UI/r['file']);controls={int(p.get('value'),0):o for o in g.findall('.//object')if(p:=o.find("prop[@name='ControlID']"))is not None};root=m['root_id'];check(root==0xd0fcb000,'Private pet root literal');check(len(controls)==30,'Exactly30 unique controls')
 check(g.find("object/prop[@name='ControlID']").get('value')==hex(root),'Root control ID directly on root, not double added')
 check(all(root<=v<root+0x1000 and v<=0xffffffff for v in controls),'Valid uint32 private control IDs')
 for i in [1,2,3,4,5,6,8,0x20,0x21,0x22,0x30,0x31,0x40,0x41,0x42,0x50,0x58]+list(range(0x100,0x109)):check(root+i in controls,'Controller control resolves '+hex(i))
 source=E.parse(m['source_skin']);src=next(o for o in source.findall('.//object')if o.find("prop[@name='ControlID']")is not None and int(o.find("prop[@name='ControlID']").get('value'),0)==0xd0fba050);scene=controls[root+0x50]
 check(scene.get('cls')==src.get('cls')and scene.get('clsid')==src.get('clsid'),'Accepted SceneMgrWindow class')
 for n in ['CustomControlID','CustomControlFlags']:check(E.tostring(scene.find("prop[@name='%s']"%n))==E.tostring(src.find("prop[@name='%s']"%n)),'Native BabyMaker custom control '+n)
 check(scene.find("prop[@name='CustomControlID']").get('value')=='0x03961f14','BabyMaker native control, not thumbnail')
 check(scene.find("prop[@name='Area']").get('value')=='34,70,320,490','Dedicated preview bounds')
 check(sha(m['source_skin'])==m['source_skin_sha256'],'Accepted Uniform source unchanged')
 edit=controls[root+0x40];check(edit.get('cls')=='TextEdit'and edit.find("prop[@name='TextFont']").get('value')=='0x062eae00','Native editable font for name')
 check(edit.find("prop[@name='Max Text Length']").get('value')=='32','Bounded pet name edit')
 for i,o in controls.items():
  area=[float(v)for v in o.find("prop[@name='Area']").get('value').split(',')];check(0<=area[0]<area[2]<=765 and 0<=area[1]<area[3]<=615,'All controls within modal')
  if i in [root+3,root+4]:continue
  cap=o.find("prop[@name='Caption']")
  if cap is not None:check(cap.get('value')=='','All captions assigned from localized controller')
 for i in range(9):check(controls[root+0x100+i].get('cls')=='Button','Native keyboard selectable breed item')
 for p in g.findall(".//prop[@name='Children']"):check(int(p.get('count'))==len(p),'Serialized child count')
 return dict(controls=len(controls),root_id=root,preview=[34,70,320,490],native_game_render_verified=False)

def main():
 m=json.loads((OUT/'manifest.json').read_text(encoding='utf8'));a=json.loads((AN/'manifest.json').read_text(encoding='utf8'));u=json.loads((UI/'manifest.json').read_text(encoding='utf8'));allr=m['resources']+a['resources']+u['resources'];keyset=set(map(key,allr));check(len(allr)==68,'63objects4animations1layout');check(len(keyset)==len(allr),'All new TGIs distinct');check(not any(r['type']==0x073faa07 for r in allr),'No DLL in asset overlays')
 baseline=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));basekeys=set(map(key,baseline['resources']));check(not(keyset&basekeys),'No accepted TGI is replaced')
 for folder,manifest in [(OUT,m),(AN,a),(UI,u)]:
  for r in manifest['resources']:check(sha(folder/r['file'])==r['sha256'],'Final resource SHA '+r['file'])
 originals=json.loads(Path(m['original_resources']).read_text(encoding='utf8'));assets={r['name'].lower():Path(r['file'])for r in originals}
 for r in originals:check(sha(r['file'])==r['sha256'],'Original resource remains exact '+r['name'])
 catalogs={Path(x['file']).name:x['data']for x in map(json.loads,run('ObjectCatalogTool','inspect',OUT).splitlines())};details=[];negative=0
 template=read((B/'research/retail_0_6/native/01D10F34_18010000_0000000018D0EFEE.bin').read_bytes());native_shader=block(template,u32(meshes(next(c for c in template['chunks']if c[:4]==b'MLOD'))[0][1],8))
 for obj in m['objects']:
  label=obj['label'];cat=catalogs[label+'.objd'];check(cat['price']==obj.get('price',0),'Packed price '+label);check(bool(cat['status']&1)==obj['visible_in_catalog'],'Visible cases and hidden receipt')
  check(cat['name_guid']==obj['keys']['Name']and cat['desc_guid']==obj['keys']['Description'],'Catalog numeric localization hashes '+label)
  info=json.loads(run('ObjectCatalogTool','keyinfo',OUT/(label+'.objk')));check(info['script_class']==obj['script_class'],'Safe exact script class '+label);check({'Model','Animation','Sacs'}.issubset({c['name']for c in info['components']}),'Native SACS/model components '+label)
  if label=='PetSaleToken':check(obj['reuses_accepted_parcel_model']and not obj['visible_in_catalog'],'Receipt never replaces case or animal');continue
  check(cat['price']==222,'Original TS2 case price');check(next(r for r in obj['resources']if r['type']==0x319e4f1d)['group']==0x48000000 and obj['catalog_group']==0x48000000,'Native EP5 catalog branding group');check(key(cat['tgi'][cat['objk_index']])in keyset,'Catalog OBJK reference resolves')
  source,_=skeleton(assets[obj['source_cres'].lower()]);sw=source.world(source.bind());axis=np.array(obj['axis']);check(np.max(np.abs(axis-COORDINATES))<1e-10,'Unified object coordinate transform');rig=SkeletonRig();rig.read(io.BytesIO((OUT/(label+'.rig')).read_bytes()));rw=pose_world(rig);check(len(rw)==len(rig.bones),'Unique rig hashes');gs=json.loads((OUT/(label+'.json')).read_text(encoding='utf8'));expected=[]
  for g in gs:
   geo=load_resource(str(assets[g['source_mesh'].lower()]),0).nodes[0].geometry;ix=next(x for x in geo.index_groups if x.name==g['name'].rsplit('_',1)[0]);d=geo.data_groups[ix.data_group_index];bind=g['source_mesh'].removesuffix('_gmdc').split('_',1)[1]
   for face in ix.indices:
    for i in face:
     p=np.array(d.vertices[i])
     if not ix.bones and geo.inverse_transforms is None:bp,bq=sw[bind];p=rotate(bq,p)+bp
     expected.append(rotate(axis,p))
  expected=np.array(expected);position_errors=[];skin_errors=[];sun=[]
  check(len(expected)==1198*3,'Original visible triangle count')
  for ext in ['modl','mlod']:
   visible=probe('geometry',OUT/(label+'.'+ext));actual=[];geometry=[];check([v['shader']for v in visible]==['Phong','Phong','PhongAlpha'],'Opaque/pattern/frame and invariant glass')
   for mesh in visible:
    check(all(h in rw for h in mesh['joints']),'All palette joints in rig');skin={v['hash']:np.array(v['matrix']).reshape(4,3)for v in mesh['skin_bones']};palette=mesh['joints'];positions=[]
    for v in mesh['vertices']:
     p=np.array(v['position']);positions.append(list(p));weights=v['blend_weights'];check(abs(sum(weights)-1)<1e-5,'Normalized native skin weights');posed=np.zeros(3)
     for i,w in zip(v['blend_indices'],weights):
      if not w:continue
      h=palette[i];matrix=skin[h];bp,bq=rw[h];posed+=(rotate(bq,p@matrix[:3]+matrix[3])+bp)*w
     skin_errors.append(float(np.linalg.norm(posed-p)))
    actual.extend(mesh['vertices'][i]['position']for i in mesh['indices']);geometry.append(dict(shader=mesh['shader'],positions=positions,indices=mesh['indices']))
   actual=np.array(actual);check(actual.shape==expected.shape,'Packed topology exactly original');err=float(np.max(np.linalg.norm(actual-expected,axis=1)));position_errors.append(err);check(err<.001,'Source orientation/position within1mm both LOD');check(max(skin_errors)<.001,'Neutral inverse binds within1mm')
   packed=read((OUT/(label+'.'+ext)).read_bytes());lod=next(c for c in packed['chunks']if c[:4]==b'MLOD');flags=[u32(v,24)for _,v in meshes(lod)if u32(v,44)];check(len(flags)==3 and all(f&0x1000 for f in flags[:2])and not flags[2]&0x1000,'Caster only physical opaque surfaces')
   if ext=='modl':
    modl=next(c for c in packed['chunks']if c[:4]==b'MODL')
    for i in range(2):
     ref,flags_,id,mi,ma=struct.unpack_from('<IIIff',modl,len(modl)-40+20*i);check(id==0x10000+i and flags_==0,'Two native solar LODs');check(mi>3.4e38 and ma>3.4e38,'Both solar endpoints float.MaxValue');check(packed['refs'][(ref&0xfffffff)-1]==(obj['keys']['Model'],0x01d10f34,0x18010000+i),'Active private shadow references')
   sr=next(r for r in obj['resources']if r['type']==0x01d10f34 and r['group']==(0x18010001 if ext=='modl'else 0x18010000));raw=(OUT/sr['file']).read_bytes();check(len(typed_streams(raw))==1,'Active VBUF/IBUF are solar native types0311');n,f,e=verify_shadow(raw,dict(meshes=geometry),key(sr),native_shader);check(f==1182,'Glass excluded from sun shadow');sun.append(dict(lod=ext,vertices=n,triangles=f,max_error=e))
   if not negative:
    bad=bytearray(raw);npublic,k,cs,offsets=__import__('verify_shadow_streams_0311').parse(bad);active=typed_streams(raw)[0][0];struct.pack_into('<I',bad,20+16*active+8,0x01d0e6fb)
    try:typed_streams(bad)
    except AssertionError:negative+=1
   render=json.loads(run('RenderBindingTool0217','info',OUT/(label+'.'+ext)));active={v['material']for v in render['meshes']};check(len(active)==3,'Independent material target names');check([v['set']for v in render['meshes']]==['MTST','MTST','MATD'],'Native Default materialsets only on recolorable draws')
   material=json.loads(run('SwatchBindingTool0251','model-info',OUT/(label+'.'+ext)));mutable={FNV32.hash(p)for p in obj['swatches']['mutable_parts']};targets=[(mat,k['key'])for mat in material['materials']if mat['name']in active for k in mat['maps']if k['field']=='DiffuseMap'];changing=[k for mat,k in targets if mat['name']in mutable];fixed=[k for mat,k in targets if mat['name']not in mutable];check(len(changing)==2 and all(k['type']==0x033a1435 and key(k)in keyset for k in changing),'Both opaque subsets use native compositor');check(len(fixed)==1 and fixed[0]['type']==0xb2d882,'Glass remains invariant DDS')
  slots=read_slots((OUT/(label+'.rslt')).read_bytes());check(len(slots)==2,'Original one route/one pet slot')
  for row in obj['routes']:
   slot=next(s for s in slots if s['name']==row['slot_hash']);check(slot['bone']==row['bone_hash']and slot['bone']in rw,'Native alias bone resolves');p,q=sw[row['source']];p=rotate(axis,p);q=unit(multiply(multiply(axis,q),inverse(axis)));mat=np.column_stack([*[rotate(q,np.eye(3)[i])for i in range(3)],p]);check(np.max(np.abs(slot['matrix']-mat))<1e-5,'Source CRES slot geometry/orientation preserved');check(np.linalg.norm(slot['matrix'][:,3]-rw[slot['bone']][0])<1e-5,'Rig fallback slot agrees')
  check(np.max(np.abs(np.array(obj['routes'][1]['position'])-[0,.77341932,.96249992]))<1e-5,'Original display pet slot height/depth');check(obj['footprint']==[-.49,-.49,.49,1.49],'Two-tile footprint with native clearance')
  footprint=json.loads(subprocess.check_output([str(O/'native/PetDisplayPhysicsTool0320.exe'),'inspect',str(OUT/(label+'.ftpt'))],text=True));check(len(footprint)==2,'Exactly placement and route polygons');check([(p['name'],p['flags'])for p in footprint]==[(0x6df0afe0,5),(0x909e52f6,6)],'Native footprint names and flags');check(all(np.max(np.abs(np.array(p['lower'])-[-.49,-.49]))<1e-6 and np.max(np.abs(np.array(p['upper'])-[.49,1.49]))<1e-6 for p in footprint),'Native footprint bounds readback')
  check(np.max(np.abs(footprint[0]['polygon']-np.array([[-.49,-.49],[-.49,1.49],[.49,1.49],[.49,-.49]])))<1e-6,'Serialized rectangular winding and geometry')
  route=obj['routes'][0];check(np.max(np.abs(np.array(route['position'])-[0,0,2]))<1e-6 and rotate(route['orientation'],[0,0,1])[2]<-.9,'Native route lies outside front and already faces case')
  glass=next(g for g in gs if 'glass'in g['name']);check(glass['properties']['stdMatCullMode']=='cullClockwise','Original glass culling mode source recorded; source triangle winding exact')
  for rr in obj['resources']:
   if rr['type']!=0xb2d882:continue
   raw=(OUT/rr['file']).read_bytes();height,width=struct.unpack_from('<II',raw,12);levels=struct.unpack_from('<I',raw,28)[0];check(raw[84:88]==b'DXT5'and levels==max(width,height).bit_length(),'BC3 full mip chain for each preset');check(len(raw)==128+sum(max(1,(max(1,width>>i)+3)//4)*max(1,(max(1,height>>i)+3)//4)*16 for i in range(levels)),'Native texture byte length')
  replay=json.loads((OUT/(label+'.native_swatch_commit.json')).read_text(encoding='utf8'));check(replay['status']=='PASS'and replay['cases']==16 and all(v['native_swap_accepted']and v['apply_and_roundtrip_checked']and v['compositor_submissions']==2 for v in replay['results']),'16 original presets apply and roundtrip native metadata');check(len(set(v['sha256']for v in obj['swatches']['variants']))==16,'16 distinct original frame/pattern combinations');check(len(obj['swatches']['mutable_parts'])==2,'Only opaque subsets recolorable');details.append(dict(label=label,triangles=1198,source_max_error=max(position_errors),skin_max_error=max(skin_errors),sun=sun,swatch_replays=16))
 check(negative==1,'Wrong active solar stream type rejected')
 raw=(OUT/'PetShopObjects.ngmp').read_bytes();version,count=struct.unpack_from('<II',raw);check(version==1 and count==6,'Six aliases in NGMP')
 actual=dict(struct.unpack_from('<QQ',raw,8+16*i)for i in range(count))
 for obj in m['objects']:
  for alias in obj['aliases']:check(actual[fnv(alias)]==obj['keys']['OBJD'],'Factory alias maps correct catalog')
 anim=[]
 for c in a['clips']:
  clip=ClipResource();clip.read(io.BytesIO((AN/c['file']).read_bytes()));duration=(clip.clip.max_frame_count-1)*clip.clip.frame_duration;check(abs(duration-2.7)<1e-5,'Exact original2.7s purchase duration');check(clip.actor_name=='x','Human actor name');check(all(type(e).__name__=='EventSACS'for e in clip.event_table.events),'No unresolved original native sound/FX');check(len(clip.event_table.events)==1 and clip.event_table.events[0].id==0,'Original item pickup event preserved');root=next(t for t in clip.clip.tracks if t.track_key==FNV32.hash('b__ROOT_bind__'));check(rotate(root.orientations.frames[0].data,[0,0,1])[2]>.9,'Human purchase forward+Z, no double yaw');check(c['max_hand_error_m']<.001 and c['max_foot_error_m']<.001,'Original physical goals');anim.append(dict(name=c['name'],duration=duration))
 clipkeys={c['instance']for c in a['clips']}
 for g in a['graphs']:
  raw=(AN/(g['name']+'.jazz')).read_bytes();chunks=rcol_chunks(raw);states={};names={FNV32.hash(n):n for n in g['states']}
  for i,(p,n)in enumerate(chunks):
   if raw[p:p+4]==b'S_St':states[i]=(names[struct.unpack_from('<I',raw,p+8)[0]],p,n)
  check(len(states)==3 and g['automatic_loop_states']==[],'Finite Enter/Start/Exit graph, no loop')
  for i,(name,p,n)in states.items():
   count=struct.unpack_from('<I',raw,p+20)[0];edges=[struct.unpack_from('<I',raw,p+24+4*j)[0]&0xfffffff for j in range(count)];check([states[j][0]for j in edges]==g['transitions'][name],'Packed finite transitions '+name)
  plays=[(p,n)for p,n in chunks if raw[p:p+4]==b'Play'];check(len(plays)==1,'One purchase play, no duplicate animation')
  p,n=plays[0];check(struct.unpack_from('<Q',raw,p+8)[0]in clipkeys,'Private CLIP reference resolves');actorref=struct.unpack_from('<I',raw,p+play_offset(raw[p:p+n])+28)[0]&0xfffffff;ap,al=chunks[actorref];check(raw[ap:ap+4]==b'S_AD'and struct.unpack_from('<I',raw,ap+8)[0]==FNV32.hash('x'),'Actual actor referencex')
 uiresult=verify_layout(u);closure=json.loads((O/'research/ui_image_closure.json').read_text(encoding='utf8'));check(not closure['missing'],'All UI artwork resolves');refs=set()
 for node in E.parse(UI/u['resources'][0]['file']).iter():
  if node.get('key'):refs.add(tuple(int(v,16)for v in node.get('key').split(':')))
 check(refs==set(map(tuple,closure['refs'])),'Artwork closure matches actual XML');nativekeys=set()
 for rr in closure['native']:
  e=next(e for e in read_index(rr['package'])if e[:3]==tuple(rr['key']));check(hashlib.sha256(read_resource(rr['package'],e)).hexdigest()==rr['sha256'],'Exact native UI artwork source');nativekeys.add(tuple(rr['key']))
 check(refs<=basekeys|nativekeys,'Artwork resolves in accepted resources or base game');uiresult.update(artwork_references=len(refs),baseline_artwork=len(refs&basekeys),native_artwork=len(nativekeys));report=dict(status='PASS',checks=checks,resources=len(allr),objects=details,animations=anim,layout=uiresult,negative_controls=negative,native_game_tested=False,render_verified=False,source_originals=len(originals),limitations=['Native pet Sim sizes and animation/contact require TS3 gameplay validation.','Native metadata swatch replay validates commit, not GPU render.'])
 report['inputs']={str(B/'tools'/name):sha(B/'tools'/name)for name in ['research_pet_assets_0320.py','build_pet_display_assets_0320.py','build_pet_display_animations_0320.py','build_pet_shop_ui_0320.py','PetDisplayPhysicsTool0320.cs','verify_pet_display_assets_0320.py']};report['runtime_installation_guard_required']=True;report['native_EP5_catalog_branding_group']=0x48000000
 (O/'assets_verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps({k:v for k,v in report.items()if k!='inputs'}))
if __name__=='__main__':main()
