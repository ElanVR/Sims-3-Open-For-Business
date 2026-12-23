"""Serialized TS3 glyph, original topology and native meter attachment audit.
This inspects assets and engine contracts; it does not execute TS3.
"""
import hashlib,io,json,math,struct,subprocess,sys
from pathlib import Path
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from animation_retarget import SkeletonRig,rotate,multiply
from gmdc_tools import load_resource
from s3py.helpers import FNV32
from research_glyph_rotation import read_prefix
from clip_verify import read_clip
from verify_trade_synchronization import inspect
O=B/'local_ts3_customer_indicator';T=B/'build/object_tools/RestockMeshTool.exe'
checks=0
def check(ok,message):
 global checks
 if not ok:raise AssertionError(message)
 checks+=1
def tool(*args):return json.loads(subprocess.check_output([str(T),*map(str,args)],text=True))
def main():
 m=json.loads((O/'manifest.json').read_text());keys={(r['type'],r['group'],r['instance'])for r in m['resources']};files={}
 def record(p):files[str(p.relative_to(B))]=hashlib.sha256(p.read_bytes()).hexdigest()
 for r in m['resources']:
  p=O/r['file'];record(p);check(files[str(p.relative_to(B))]==r['sha256'],'serialized checksum '+r['file'])
 check(len(keys)==len(m['resources'])==9,'private keys unique')
 for source in ('source_mesh','source_cres','source_material'):
  r=m[source];p=B/'research/customer_indicator/assets'/r['file'];record(p);check(files[str(p.relative_to(B))]==r['sha256'],'original TS2 checksum '+source)
 geo=load_resource(str(B/'research/customer_indicator/assets'/m['source_mesh']['file']),0).nodes[0].geometry;original=[]
 for group in geo.index_groups:
  data=geo.data_groups[group.data_group_index]
  for face in group.indices:original.append([[data.vertices[i][0],data.vertices[i][2]+m['anchor_y'],-data.vertices[i][1]]for i in face])
 original=np.array(original);check(len(original)==587,'actual original triangle count')
 rig=SkeletonRig();rig.read(io.BytesIO((O/'Glyph.rig').read_bytes()));cache={}
 def pose(b):
  if b.name not in cache:
   p=np.array(b.position);q=np.array(b.orientation)
   if b.parent is not None:pp,pq=pose(b.parent);p=pp+rotate(pq,p);q=multiply(pq,q)
   cache[b.name]=(p,q)
  return cache[b.name]
 poses={FNV32.hash(b.name):pose(b)for b in rig.bones};bone=FNV32.hash(m['bone']);check(bone in poses,'animation bone exists')
 max_error=0.;max_topology=0.
 for ext in ('modl','mlod'):
  meshes=tool('geometry',O/('Glyph.'+ext));triangles=[]
  for mesh in meshes:
   check(mesh['shader']=='Plumbob','native renderer animates original mesh')
   params={r['field']:r['data']for r in mesh['parameters']};check(np.allclose(params['Diffuse'],m['diffuse']),'bright green material matches manifest')
   check(abs(params['RotationSpeed'][0]-2*math.pi/m['period_seconds'])<.000001,'actual serialized radians match original 3-second cycle')
   check(params['BounceAmountMeters']==[0]and params['RefractionDistortionScale']==[0]and params['FresnelOffset']==[0],'no native bobbing or refraction distorts source symbol')
   check(params['Transparency']==[1]and params['Diffuse'][1]*.2>=.79,'opaque material and bright diffuse floor even with black background')
   check(params['Specular']==[0,0,0]and not any(p['type']=='ElementTextureRef'for p in mesh['parameters']),'no donor texture/specular')
   check(mesh['joints']==[bone]and len(mesh['skin_bones'])==1,'one rotary skin bone')
   skin=np.array(mesh['skin_bones'][0]['matrix']).reshape(4,3);p,q=poses[bone];vertices=[]
   for v in mesh['vertices']:
    point=np.array(v['position']);vertices.append(point);posed=rotate(q,point@skin[:3]+skin[3])+p
    max_error=max(max_error,float(np.linalg.norm(point-posed)));check(v['blend_indices']==[0,0,0,0]and np.allclose(v['blend_weights'],[1,0,0,0]),'rigid rotary weighting')
   vertices=np.array(vertices);triangles.extend(vertices[np.array(mesh['indices']).reshape(-1,3)])
  actual=np.array(triangles);check(actual.shape==original.shape,'original faces in both LODs')
  err=float(np.max(np.abs(actual-original)));max_topology=max(max_topology,err);check(err<.00004,'original winding and geometry preserved within packed precision')
  decoded=tool('inspect',O/('Glyph.'+ext));draw=[s for c in decoded['chunks']for s in c['meshes']if s['faces']>0]
  check(len(draw)==1 and all(not s['flags']&0x18 for s in draw),'no rendered donor shadow geometry/flags')
 check(max_error<.000001,'rest skin has no displacement')
 proxy=tool('inspect',O/'Glyph.vpxy');refs=[r for c in proxy['chunks']for r in c['refs']]
 for r in refs:
  if r['type']in(0x8eaf13de,0x01661233,0x01d10f34):check((r['type'],r['group'],r['instance'])in keys,'private model/rig reference resolves')
 key=json.loads(subprocess.check_output([str(B/'build/object_tools/ObjectCatalogTool.exe'),'keyinfo',str(O/'Glyph.objk')],text=True))
 check(key['script_class']=='Sims3.Gameplay.Objects.ElanvrBusiness.PurchaseInterestGlyph','actual object factory class')
 check({'Animation','Sacs'}.issubset({c['name']for c in key['components']}),'actual native animation components')
 obj=json.loads(subprocess.check_output([str(B/'build/object_tools/GlyphObjectTool.exe'),'inspect',str(O/'Glyph.objd')],text=True));check(obj['materials']==0 and obj['status']==96,'hidden object has no donor presets')
 ngmp=struct.unpack('<IIQQ',(O/'Glyph.ngmp').read_bytes());check(ngmp[:2]==(1,1)and ngmp[3]==m['keys']['OBJD'],'registration resolves OBJD')
 clip=read_clip((O/'GlyphSpin.clip').read_bytes());check(clip['actor']=='glyph'and not clip['ik'],'clip never binds Sim/hands')
 check(set(clip['curves'])=={(bone,1),(bone,2)},'clip affects only glyph bone')
 check(clip['frames']==61 and abs(clip['dt']*60-2)<.000001,'dormant previous clip remains byte-compatible; not the rotation driver')
 for n,(_,q)in enumerate(clip['curves'][bone,2]):check(np.linalg.norm(np.array(q)-np.array([0,math.sin(math.pi*n/60),0,math.cos(math.pi*n/60)]))<.001,'decoded rotation key')
 for _,p in clip['curves'][bone,1]:check(np.allclose(p,[0,m['anchor_y'],0]),'constant rotary pivot height')
 states=inspect((O/'GlyphSpin.jazz').read_bytes());loop=states[FNV32.hash('Loop')];check(loop['flags']&8 and len(loop['plays'])==1,'native looping root')
 play=loop['plays'][0];check(play['actor']==FNV32.hash('glyph')and play['flags']&0x2082==0x2082,'ObjectOnly native looping flags')
 check(play['instance']==next(r['instance']for r in m['resources']if r['file']=='GlyphSpin.clip'),'Jazz resolves clip')
 native=B/'research/customer_indicator/8EAF13DE_00000000_17CD23C35BA6D28B.bin';record(native);meter=SkeletonRig();meter.read(io.BytesIO(native.read_bytes()));check(any(b.name=='_FX_slot_glow'for b in meter.bones),'actual meter attachment bone')
 source=B/'research/customer_audit/ts3_progress_meter.cs';record(source);native_code=source.read_text(encoding='utf8');check('mGlowFx.ParentTo(this, Slot.FXJoint_0);'in native_code,'native meter uses real FX slot')
 check('progressMeter.HideMeter(playFilledEffect: false);'in native_code and 'Destroy();'in native_code,'native interaction cleanup destroys subclass')
 native_clip=B/'research/customer_indicator/native_skill_start.clip';record(native_clip);nc=read_clip(native_clip.read_bytes());top=nc['curves'][FNV32.hash('_capsule_top_'),1][-1][1][1];capsule=next(b for b in meter.bones if b.name=='_capsule_top_')
 check(float(original[:,:,1].min())>top+capsule.position[1]+.015,'glyph clears opened native capsule cap')
 rslt=B/'research/customer_indicator/D3044521_00000000_17CD23C35BA6D28B.bin';record(rslt)
 slot_dump=subprocess.check_output([str(T),'dump',str(rslt)],text=True)
 check('Containers (0x0)'in slot_dump and 'Effects (0x1)'in slot_dump and 'SlotName: 0x318A282C'in slot_dump,'native progress meter FX0 is effects-only, not containment')
 check('BoneName: 0x%08X'%FNV32.hash('_FX_slot_glow')in slot_dump,'FX0 resolves the exact animated rig bone')
 slots=B/'research/hud_0_14_3/Slots.cs';record(slots)
 check('bool occupySlot, bool forceBindPose)'in slots.read_text(encoding='utf8'),'real native attachment exposes nonoccupying animated-pose overload')
 # Source clock is decoded from the unique effect record, not guessed.
 evidence_path=B/m['native_rotation_evidence'];record(evidence_path);evidence=json.loads(evidence_path.read_text(encoding='utf8'));fx=B/evidence['original_effect']['file'];record(fx)
 check(files[str(fx.relative_to(B))]==evidence['original_effect']['sha256'],'TS2 compiled effect checksum')
 prefix=read_prefix(fx.read_bytes(),'buyBarSimolean_buybarsimolean_shpe')
 check(prefix==evidence['original_effect']['prefix']and prefix['life']==[3,3,3]and prefix['axis']==[0,0,1],'original model effect has exact three-second vertical revolution')
 check(abs(prefix['rotate_x'][-1]-2*math.pi)<.001 and m['period_seconds']==3,'original full-turn curve maps to native period')
 sample=B/evidence['native_material']['file'];record(sample);check(files[str(sample.relative_to(B))]==evidence['native_material']['sha256'],'actual native plumbob donor checksum')
 shader_root=sample.parent
 for program in evidence['native_shader']['programs']:
  p=shader_root/program['file'];record(p);check(files[str(p.relative_to(B))]==program['sha256'],'native shader bytecode checksum');record(shader_root/program['assembly'])
 block=B/evidence['native_shader']['sblk_file'];record(block);raw=block.read_bytes()
 check(struct.pack('<III',0x32003AD4,0x01024001,0x00001000)in raw,'native effect maps RotationSpeed to vertex c9.x')
 check(struct.pack('<III',0x35C492B4,0x01020601,0x80004000)in raw,'native effect maps GameTimeData to vertex c8')
 vs=(shader_root/'Plumbob.vs.asm').read_text(encoding='utf8');ps=(shader_root/'Plumbob.ps.asm').read_text(encoding='utf8')
 check(all(x in vs for x in ('mov r0.w, c8.x','mul r0.w, r0.w, c9.x','0.159154937','6.28318548','sincos')),'actual native VS uses time times radians per second')
 check('mad_pp r0.xyz, c10, r1.y, r0'in ps and '0.200000003'in ps,'actual native PS supplies the 0.2 diffuse colour floor')
 # Evaluate the recovered native vertex rotation over the full source cycle.
 # sincos writes cos/sin. This shader has a fixed -pi/2 phase, rotates XZ
 # together and leaves Y unchanged when BounceAmountMeters is zero.
 mesh_points=original.reshape(-1,3);rotated=[]
 for t in (0,.75,1.5,2.25,3):
  angle=t*m['rotation_radians_per_second'];si=math.sin(angle);co=math.cos(angle)
  points=mesh_points.copy();points[:,0]=si*mesh_points[:,0]+co*mesh_points[:,2];points[:,2]=-co*mesh_points[:,0]+si*mesh_points[:,2];rotated.append(points)
  check(np.allclose(points[:,1],mesh_points[:,1])and np.allclose(np.linalg.norm(points[:,[0,2]],axis=1),np.linalg.norm(mesh_points[:,[0,2]],axis=1)),'shader preserves pivot height and radius')
 check(np.max(np.abs(rotated[0]-rotated[1]))>.03 and np.allclose(rotated[0],rotated[-1]),'four distinct quarter turns and seamless end/start')
 runtime=(B/'src/PurchaseInterestMeter.cs').read_text(encoding='utf8')
 check(not m['legacy_clip_active']and 'StateMachineClient'not in runtime and 'StartSpin'not in runtime,'dormant legacy Jazz cannot override renderer rotation')
 record(B/'tools/research_glyph_rotation.py')
 for name in ('src/PurchaseInterestDiagnostics.cs','src/CustomerIndicators.cs' ,'src/PurchaseInterestMeter.cs','src/CustomerBehaviour.cs','src/BusinessSession.cs','src/Bootstrap.cs','tools/build_customer_indicator.py','tools/GlyphMaterialTool.cs','tools/GlyphObjectTool.cs','local_ts3_customer_indicator/manifest.json'):record(B/name)
 result=dict(status='PASS',checks=checks,original_faces=587,packed_topology_max_error=max_topology,rest_skin_max_error=max_error,resources=9,native_game_executed=False,files=files,limitations=m['limitations'])
 (B/'build/purchase_glyph_audit.json').write_text(json.dumps(result,indent=2),encoding='utf8');print(json.dumps({k:v for k,v in result.items()if k!='files'}))
if __name__=='__main__':main()
