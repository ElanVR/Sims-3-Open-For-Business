"""Replay actual native compositor blending and native body IK slot binding."""
from pathlib import Path
import hashlib,io,json,struct,subprocess,sys,xml.etree.ElementTree as E
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import numpy as np
from PIL import Image
from animation_retarget import *
from s3py.animation.rig import BoneDelta
from clip_verify import read_clip
from research_workbenches_0350 import O,dump
from build_servo_compositor_0357 import STAGE,BASE,HASH,MULT,BOND,sha
from dbpf import read_index,read_resource
COUNT=0

def check(b,label):
 global COUNT
 COUNT+=1
 if not b:raise AssertionError(label)

def values(part):return {v.get('key'):v.get('value') for v in E.fromstring(part['presets'][0]['xml']).find('complate').findall('value')}
def main():
 out=STAGE/'tests';out.mkdir(exist_ok=True);m=json.loads((STAGE/'assets_manifest.json').read_text());check(sha(BASE)==HASH,'Exact installed 0.35.6 base');rows=m['resources'];check(len(rows)==4 and sum(r['added'] for r in rows)==2,'Only two private body CASPs and two new private assets')
 idx={e[:3]:e for e in read_index(BASE)}
 for r in rows:
  key=tuple(r[k] for k in ['type','group','instance']);check(sha(r['file'])==r['sha256'],'Pinned asset hash')
  if r['added']:check(key not in idx,'New private TGI')
  else:check(read_resource(BASE,idx[key])==Path(r['previous_file']).read_bytes(),'Actual previous body CASP')
 parts=[r for r in rows if r['type']==0x034aeecb];probe=O/'research/servo_native/vendor/WorkbenchCasProbe0357.exe';run=subprocess.run([str(probe),*[r['file'] for r in parts],*[r['previous_file'] for r in parts]],capture_output=True,text=True,check=True);decoded=json.loads(run.stdout);dump(out/'cas_parts.json',decoded)
 neutral=next(r for r in rows if r['type']==0xb2d882);pixels=np.array(Image.open(neutral['file']).convert('RGBA'));check(np.all(pixels[:,:,:3]==128) and np.all(pixels[:,:,3]==255),'Exact neutral RGB and full opacity');check(struct.unpack_from('<I',Path(neutral['file']).read_bytes(),28)[0]==5,'Complete five-level mip chain')
 xml=E.fromstring((STAGE/'research/CasRgbaMask.xml').read_text());steps=xml.find('texturePart').find("destination[@textureName='diffuse']");multiply=next(s for s in steps if s.get('type')=='DrawImage' and s.get('texture')=='($Multiplier)' and s.get('colorWrite')=='Color');check(multiply.get('srcBlend')=='DestColor' and multiply.get('dstBlend')=='SrcColor','Actual native compositor is source*dest + dest*source')
 colors=np.arange(256,dtype=float)/255.;before=np.clip(colors*1.+colors*1.,0,1);after=np.clip(colors*(128/255.)+colors*(128/255.),0,1);check(np.max(abs(after-colors))<=1/255.,'Neutral multiplier preserves original colour within one display level');check(np.max(abs(before-colors))>.49,'Old white multiplier rejected: doubles brightness and clips')
 for r in parts:
  new=next(p for p in decoded if p['file']==r['file']);old=next(p for p in decoded if p['file']==r['previous_file']);nv,ov=values(new),values(old);check(nv['Multiplier']==f'key:00B2D882:00000000:{MULT:016X}','Actual body preset uses neutral multiplier');check({k:v for k,v in nv.items() if k!='Multiplier'}=={k:v for k,v in ov.items() if k!='Multiplier'},'All original colour, overlay, shader inputs and other preset values retained');check(len(new['bonds'])==5 and not old['bonds'],'Native five morph positions restored instead of missing normal BOND')
  for i in new['bonds']:check(new['keys'][i]==dict(type=0x0355e0a6,group=0,instance=f'{BOND:016X}'),'Every fixed Servo morph selects the private normal body profile')
  for f in ['vpxy','diffuse','specular','blends','lods','clothing','dataType','ageGender','categories']:check(new[f]==old[f],'Unrelated CAS field retained: '+f)
 bondrow=next(r for r in rows if r['type']==0x0355e0a6);raw=Path(bondrow['file']).read_bytes();native=(STAGE/'research/amBodyEP2FrankenSim.normal.bond').read_bytes();check(raw[36:]==native[36:],'Original native body target payload preserved exactly');check(struct.unpack_from('<QII',raw,20)==(BOND,0x355e0a6,0),'Private BOND root key');bond=BoneDelta();bond.read(io.BytesIO(raw));sk=target_skeleton();world=sk.world(sk.bind());names={FNV32.hash(n):n for n in sk.names}
 for h,d in bond.deltas.items():
  check(h in names and names[h].endswith('_slot'),'Only original body/contact/attachment slots modified');check(np.linalg.norm(np.array(d.orientation)-[0,0,0,1])<1e-8 and np.linalg.norm(np.array(d.scale)-[1,1,1])<1e-8,'No joint rotation or body scaling')
 points={}
 for side in 'LR':
  n='b__'+side+'_ThighTarget_slot';check(np.linalg.norm(sk.bones[n]['p'])<1e-8,'Native rig has no shaped default thigh target');p,q=world[n];parent=sk.bones[n]['parent'];delta=bond.deltas[FNV32.hash(n)];points[side]=p+rotate(world[parent][1],delta.position)
 check(np.linalg.norm(world['b__L_ThighTarget_slot'][0]-world['b__R_ThighTarget_slot'][0])<1e-8,'Old missing BOND collapses both hands to same pelvis point');check(points['L'][0]>.18 and points['R'][0]<-.18,'Native robot profile restores opposite-side hand targets');check(np.linalg.norm(points['L']-points['R'])>.38,'Hands separated by original native robot target distance')
 meshes=json.loads(Path('D:/TS3_Modding_Build/OFB/servo_skinning_0_35_6/tests/decoded.json').read_text());g=next(r['chunks'][0] for r in meshes if Path(r['file']).name=='MaleBody.lod1.geom');pelvis=FNV32.hash('b__Pelvis__');vertices=[v['position'] for v in g['geometry']['vertices'] if any(w>0 and g['bones'][(v['joints']>>(8*i))&255]==pelvis for i,w in enumerate(v['weights']))];radius=max(abs(v[0]) for v in vertices);check(min(abs(p[0]) for p in points.values())>radius+.04,'Restored hand targets lie outside original Servo hip geometry with clearance')
 for name in ['a_idle_neutral_loop_1','a_idle_neutral_loop_2','a_idle_neutral_loop_3']:
  clip=read_clip(Path('D:/TS3_Modding_Build/OFB/servo_skinning_0_35_6/research',name+'.clip').read_bytes());targets={n for chain in clip['ik'] for i,a,n in chain};check({'b__L_ThighTarget_slot','b__R_ThighTarget_slot'}.issubset(targets),'Actual native idle references both previously collapsed targets')
 inputs=['tools/ServoBodyPatch0357.cs','tools/build_servo_compositor_0357.py','tools/verify_servo_compositor_0357.py','modules/services/crafting/WorkbenchServoAppearance.cs','tests/ServoAppearance0353Tests.cs']
 dump(STAGE/'verification.json',dict(status='PASS',checks=COUNT,resources=4,added=2,body_cas_parts=2,native_bond_slots=len(bond.deltas),old_missing_bond_rejected=True,old_white_multiplier_rejected=True,hand_target_separation=float(np.linalg.norm(points['L']-points['R'])),servo_hip_radius=radius,native_game_executed=False,sources={p:sha(ROOT/p) for p in inputs},limitations='Native compositor equation and slot/clip contracts replayed. Native render and IK solver blending still require game validation.'))
 print('Servo compositor/body IK PASS:',COUNT,'checks; hand target separation',float(np.linalg.norm(points['L']-points['R'])))
if __name__=='__main__':main()
