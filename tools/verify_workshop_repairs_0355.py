"""Serialized assets, anatomical axes, real scene controllers and IL finally audit."""
from pathlib import Path
import hashlib,io,json,subprocess,sys,struct
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import numpy as np
from PIL import Image
from animation_retarget import *
from build_trade_objects import skeleton
from build_workbench_servo_cas_0350 import original
from native_animation_slots import read_slots,slot_local
from build_workshop_repairs_0355 import STAGE,BASE,HASH,sha
from dbpf import read_index,read_resource
from research_workbenches_0350 import O,dump
COUNT=0

def check(test,label):
 global COUNT
 COUNT+=1
 if not test:raise AssertionError(label)

def command(args):
 r=subprocess.run(list(map(str,args)),capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;return r.stdout.strip()

def main():
 out=STAGE/'tests';out.mkdir(exist_ok=True);m=json.loads((STAGE/'assets_manifest.json').read_text(encoding='utf8'));check(sha(BASE)==HASH,'Exact user-confirmed 0.35.4 base')
 index={e[:3]:e for e in read_index(BASE)};rows=m['resources'];check(len(rows)==43,'Bounded 43 asset replacement set')
 tool=ROOT/'build/object_tools/WorkshopRepairTool0355.exe';probe=ROOT/'build/object_tools/WorkbenchCasMeshProbe0350.exe';csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 drag=slots=0;negative=[]
 for row in rows:
  path=Path(row['file']);old=Path(row['previous_file']);key=tuple(row[k] for k in ['type','group','instance']);check(sha(path)==row['sha256'] and sha(old)==row['previous_sha256'],'Pinned asset hashes');check(read_resource(BASE,index[key])==old.read_bytes(),'Previous resource exact match')
  if row['repair']=='live_drag':
   a=int(command([tool,'flags',old]));b=int(command([tool,'flags',path]));check(not a&0x10000 and b==a|0x10000,'Only native live-drag flag enabled');drag+=1
  if row['type']==0xd3044521:
   label=row['label'];actual=read_slots(path.read_bytes());prior=read_slots(old.read_bytes());rig=SkeletonRig();rigrow=next(r for r in rows if r.get('label')==label and r['type']==0x8eaf13de);rig.read(io.BytesIO(Path(rigrow['file']).read_bytes()));world=Skeleton({b.name:dict(p=np.array(b.position),q=np.array(b.orientation),parent=b.parent.name if b.parent else None) for b in rig.bones});w=world.world(world.bind())
   desired={0:'slot_containment',10:'slot_containment',11:'slot_containment'} if label=='ToyWorkbench' else {0:'slot_robotcraftingstation_0',10:'slot_robotcraftingstation_0',11:'slot_robotcraftingstation_1'}
   for n,source in desired.items():
    alias='ContainmentSlot_'+str(n);native=next(s for s in actual if s['name']==FNV32.hash(alias));p,q=slot_local(native);sp,sq=w[source];ap,aq=w[alias];check(np.linalg.norm(p-sp)<2e-6 and abs(np.dot(q,sq))>1-2e-6,'Serialized RSLT follows intended source joint');check(np.linalg.norm(ap-sp)<1e-8 and abs(np.dot(aq,sq))>1-1e-8,'Animated RIG alias follows source parent');slots+=1
   for a in actual:
    if a['name'] not in {FNV32.hash('ContainmentSlot_'+str(n)) for n in desired}:
     b=next(s for s in prior if s['name']==a['name']);check(np.array_equal(a['matrix'],b['matrix']),'Route and unrelated aliases preserved')
   if label=='RobotWorkbench':check(not np.array_equal(next(s for s in actual if s['name']==FNV32.hash('ContainmentSlot_10'))['matrix'],next(s for s in prior if s['name']==FNV32.hash('ContainmentSlot_10'))['matrix']),'Old left-shifted counter position rejected')
 meshrows=[r for r in rows if r['type']==0x015a1849];decoded=json.loads(command([probe,'--geometry',*[r['file'] for r in meshrows]]));by={Path(r['file']).name:r['chunks'][0] for r in decoded};dump(out/'serialized_servo.json',decoded)
 olddecoded=json.loads((O/'servo_cas/independent_geometry.json').read_text(encoding='utf8'));oldby={Path(r['file']).name:r['chunks'][0] for r in olddecoded};t=target_skeleton();tw=t.world(t.bind());foot_errors=[]
 for row in meshrows:
  name=Path(row['file']).name;new=by[name];old=oldby[name];raw=Path(row['file']).read_bytes();check(struct.unpack_from('<5I',raw)==(3,0,0,0,1) and raw[20:36]==bytes(16),'Native visible CAS envelope preserved');check(new['bones']==old['bones'] and new['geometry']['faces']==old['geometry']['faces'],'Original topology and bone assignment palette preserved');check(any('Reflective' in s and '0.0910' in s for s in new['material']),'Original source metal reflection restored')
  if 'Body' not in name:continue
  stem='auBodyLobotNaked'+('LOD15' if '.lod1.' not in name else '');g=load_resource(str(original.original(stem+'_tslocator_gmdc')),0).nodes[0].geometry;sk,indices=skeleton(original.original('auBodyLobotNaked_cres'));sw=sk.world(sk.bind());ix=next(x for x in g.index_groups if x.name not in ['shadow','null']);d=g.data_groups[ix.data_group_index];used=sorted({v for f in ix.indices for v in f});dest=new['geometry']['vertices'];before=old['geometry']['vertices']
  for side in 'lr':
   selected=[(i,v) for i,v in enumerate(used) if len(d.bones[v])==1 and indices[ix.bones[d.bones[v][0]]]==side+'_foot']
   original_points=np.array([d.vertices[v] for i,v in selected]);a=np.column_stack([original_points,np.ones(len(selected))]);after=np.array([dest[i]['position'] for i,v in selected]);previous=np.array([before[i]['position'] for i,v in selected]);newfit=np.linalg.lstsq(a,after,rcond=None)[0];oldfit=np.linalg.lstsq(a,previous,rcond=None)[0]
   source=sw[side+'_toe'][0]-sw[side+'_foot'][0];expected=unit(tw['b__'+side.upper()+'_Toe__'][0]-tw['b__'+side.upper()+'_Foot__'][0]);newdir=unit(source@newfit[:3]);olddir=unit(source@oldfit[:3]);error=float(np.linalg.norm(newdir-expected));check(error<1e-5,'Serialized foot points toward actual native toe');check(np.dot(olddir,expected)<0,'Old upward-pointing foot rejected');foot_errors.append(error)
  for i,v in enumerate(used):
   weighted={indices[ix.bones[j]] for j in d.bones[v] if j!=255}
   if not any(n.endswith(('_foot','_toe')) for n in weighted):check(np.max(abs(np.array(dest[i]['position'])-before[i]['position']))<2e-7,'Head/torso/arms/legs preserved outside foot correction')
 for row in rows:
  if row['repair']=='servo_opaque_texture':
   im=np.array(Image.open(row['file']).convert('RGBA'));old=np.array(Image.open(row['previous_file']).convert('RGBA'));check(np.all(im[:,:,3]==255),'Original opaque TXMT honored by CAS');check(np.array_equal(im[:,:,:3],old[:,:,:3]),'Original source RGB preserved exactly')
 scene=[ROOT/'modules/services/crafting/WorkbenchAnimation.cs',ROOT/'modules/services/crafting/WorkbenchSceneProps.cs',ROOT/'tests/WorkbenchScene0355Tests.cs'];exe=out/'Scene.exe';command([csc,'/nologo','/out:'+str(exe),*scene]);scene_result=command([exe]);print(scene_result)
 previous=Path('D:/TS3_Modding_Build/OFB/workbench_alignment_0_35_4/checkpoint/sources/modules/services/crafting')
 for label,paths in [('shared_material_slot',[scene[0],previous/'WorkbenchSceneProps.cs',scene[2]]),('unentered_stop',[previous/'WorkbenchAnimation.cs',scene[1],scene[2]])]:
  exe=out/(label+'.exe');command([csc,'/nologo','/out:'+str(exe),*paths]);r=subprocess.run([str(exe)],capture_output=True,text=True);check(r.returncode!=0,'Old controller rejected: '+label);negative.append(label)
 exe=out/'Finally.exe';command([csc,'/nologo','/out:'+str(exe),ROOT/'tests/WorkbenchFinally0355Probe.cs']);il_result=command([exe,ROOT/'build/Elanvr_OpenForBusiness.dll',(ROOT/'local_refs').resolve()]);print(il_result)
 script=read_resource(BASE,next(e for e in index.values() if e[0]==0x073faa07));blocks=struct.unpack_from('<H',script,69)[0];old=out/'Previous0354.dll';old.write_bytes(script[71+8*blocks:]);r=subprocess.run([str(exe),str(old),str((ROOT/'local_refs').resolve())],capture_output=True,text=True);check(r.returncode!=0 and 'yielding Stop' in r.stderr+r.stdout,'Previous installed DLL rejected by finally audit');negative.append('finally_yield')
 inputs=[ROOT/'tools/build_workshop_repairs_0355.py',ROOT/'tools/verify_workshop_repairs_0355.py',ROOT/'tools/WorkshopRepairTool0355.cs',ROOT/'tests/WorkbenchFinally0355Probe.cs',*scene,ROOT/'modules/services/crafting/WorkbenchInteraction.cs',ROOT/'modules/services/crafting/WorkbenchObjects.cs']
 dump(STAGE/'verification.json',dict(status='PASS',checks=COUNT,resources=len(rows),drag_products=drag,source_slots=slots,servo_meshes=len(meshrows),foot_direction_max_error=max(foot_errors),scene_result=scene_result,finally_result=il_result,negative_controls=negative,native_game_executed=False,sources={str(p.relative_to(ROOT)):sha(p) for p in inputs}))
 print('Workshop repairs PASS:',COUNT,'checks;',drag,'drag products;',slots,'slots;',len(meshrows),'Servo meshes')
if __name__=='__main__':main()
