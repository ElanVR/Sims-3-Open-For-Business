"""0.40.10: what the restaurant host does with nobody waiting (TS2 7F1F9E13:100C): a look around, or a phone call.

Clips a2o-restaurantPodium-* and the original call loops, the wall phone handset of the original accessory in the
right hand (events 102 and 101), and a state of the podium without its handset, which is a mesh of its own.
"""
from pathlib import Path
import sys,io,json,hashlib,inspect,subprocess,concurrent.futures
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_workbench_secondary_motion_0352 as brick
from ts2_reader import Package
from animation_catalog import sg_name
from animation_retarget import multiply,inverse,unit
O=Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_10');A=O/'animations';OUT=O/'host';ASSETS=OUT/'assets';POSE='o2a-phoneWall-handset-neutral';LABEL='HostHandset';STEM='accessoryPhoneWallHandset';STATE='handsetOff';FULL='handsetOn'
TALK=['150-gen-a','150-gen-b','150-gen-c','150-gen-d','150-gen-e','100-respond-agree-funny','100-respond-agree-laugh','100-respond-agree-totally','100-respond-disagree-disgust','100-respond-disagree-holdOn','100-respond-disagree-kiddingMe']
LISTEN=['100-listen-disagree-low','100-listen-disagree-med','150-listen-agree-high','150-listen-agree-low','150-listen-agree-med','200-listen-drift-low','200-listen-drift-med','250-listen-drift-high']
SCENES=dict(Answer='a2o-restaurantPodium-answerPhone',HangUp='a2o-restaurantPodium-hangUpPhone',Scan='a2o-restaurantPodium-scan',**{f'Talk{i}':'a2o-phone-call-loop'+n for i,n in enumerate(TALK)},**{f'Listen{i}':'a2o-phone-call-loop'+n for i,n in enumerate(LISTEN)})
SIMS=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/Base/TSData/Res/Sims3D')
PARTS=dict(Objects03=[0xD5DF3280FF157F14],Objects04=[0xE122BFD8FF7FFD25],Objects05=[0x73C170B8FF0BF466],Objects06=[0x1777BAB5FFD02857,0xC0A54310FF1B7872],Objects02=[0x91ABE99EFF0B8978],Objects09=[0x1E86EF81FFEB4346,0x05AEE2F9FFDDA87B])
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
# The native standing slot is .637 m from the podium and the original one .53: only while the hand takes or leaves
# the handset, the right arm reaches that much further (key times in ms, weight).
GAP=.107;LEAN=8;CONTACT=dict(Answer=[(0,0),(80,0),(430,1),(600,1),(900,0)],HangUp=[(0,0),(80,0),(420,1),(560,1),(950,0)])
def weight(phase,time):
 if phase not in CONTACT:return 0.
 t,w=zip(*CONTACT[phase]);w=float(np.interp(time,t,w));return w*w*(3-2*w)
def reach(phase,side,time):return np.array([0.,0.,GAP*weight(phase,time)*(side=='r')])
def lean(phase,tgt,tp,time):
 # The arm alone is a few centimetres short: the back bends a little more, too.
 half=np.radians(LEAN)*weight(phase,time)/2
 if half:bone='b__Spine1__';parent=tgt.bones[bone]['parent'];pq=tgt.world(tp,(parent,))[parent][1];p,q=tp[bone];tp[bone]=(p,unit(multiply(multiply(multiply(inverse(pq),np.array([np.sin(half),0.,0.,np.cos(half)])),pq),q)))
def work(spec):
 brick.OUT=OUT;brick.ANIMS=A;code=inspect.getsource(brick.convert)
 for a,b in(("inspect.getsource(body.convert)","inspect.getsource(body.convert).replace('rotate(COORDINATES,hand),','rotate(COORDINATES,hand)+REACH(s,time),').replace('sw=ss.world(sp)\\n','sw=ss.world(sp);LEAN(tgt,tp,time)\\n')"),("scope=dict(body.__dict__)","scope=dict(body.__dict__,REACH=REACH,LEAN=LEAN)")):assert a in code;code=code.replace(a,b)
 env=dict(brick.__dict__,OUT=OUT,ANIMS=A,REACH=lambda side,time:reach(spec[1],side,time),LEAN=lambda tgt,tp,time:lean(spec[1],tgt,tp,time));exec(code,env);return mark(env['convert'](spec))
def mark(row):
 """The end of the body clip, as in 0.35.31: the scene can leave a call at any moment instead of waiting for it."""
 from s3py.animation import ClipResource,EventSACS
 f=OUT/row['file'];clip=ClipResource();clip.read(io.BytesIO(f.read_bytes()));h=17
 for c in row['phase']:h=(h*31+ord(c))&0xffffffff
 e=EventSACS();e.id=50000+(h%997)*2;e.name='OFBBodyEnd';e.time_code=max(0.,(clip.clip.max_frame_count-1)*clip.clip.frame_duration-.001);clip.event_table.events.append(e);clip.event_table.events.sort(key=lambda x:x.time_code)
 s=io.BytesIO();clip.write(s);f.write_bytes(s.getvalue());row['sha256']=sha(f);row['marker']=e.id;return row
def extract():
 by={r['name'].lower().removesuffix('_anim'):r for r in json.loads((B/'research/animations/ts2_catalog.json').read_text(encoding='utf8'))};packages={}
 for name in[*SCENES.values(),POSE]:
  row=by[name.lower()];p=packages.setdefault(row['package'],None)or Package(row['package']);packages[row['package']]=p;tgi=tuple(int(s,16)for s in row['tgi'])
  raw=p.read(next(e for e in p.entries if e[:3]==tgi));assert hashlib.sha256(raw).hexdigest()==row['sha256'];(A/(name+'_anim.bin')).write_bytes(raw)
 rows=[]
 for package,keys in PARTS.items():
  p=Package(str(SIMS/(package+'.package')))
  for k in keys:
   e=next(e for e in p.entries if e[2]==k);raw=p.read(e);f=ASSETS/('%08X_%016X.bin'%(e[0],k));f.write_bytes(raw);rows.append(dict(name=sg_name(raw),file=str(f),package=package,tgi=list(e[:3]),sha256=sha(f)))
 (ASSETS/'assets.json').write_text(json.dumps(rows,indent=1));return rows
def handset(rows):
 """The original accessory as a hidden prop, through the accepted accessory builder of 0.35.0."""
 import build_workbench_accessories_0350 as acc
 acc.factory.ROWS.extend(rows);acc.factory.BY.update({r['name'].lower():Path(r['file'])for r in rows})
 acc.OUT=OUT/'prop';acc.OUT.mkdir(exist_ok=True);acc.SPECS[:]=[(LABEL,STEM,'BusinessAnimationProp')];acc.main()
 made=json.loads((acc.OUT/'manifest.json').read_text(encoding='utf8'));names=[r for r in made['resources']if r['type']==0xf3a38370];assert len(names)==1
 # A name map of its own: the one of 0.35.0 stays as it is.
 names[0]['instance']=acc.fnv('Elanvr.OFB0410.HostHandset.Names');return[dict(r,file='prop/'+r['file'],name=LABEL)for r in made['resources']]
def podium():
 from s3py.helpers import FNV32
 T=B/'build/object_tools';tool=T/'GeometryStateTool0410.exe'
 subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/warn:0','/out:'+str(tool),*['/reference:'+str(p)for p in T.glob('*.dll')],str(B/'tools/GeometryStateTool0410.cs')],check=True)
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'))['resources'];out=[]
 for t,g,vertices,kept in((0x1661233,0x18000001,160,0),(0x1d10f34,0x18000000,160,0),(0x1d10f34,0x18010000,1338,850),(0x1d10f34,0x18010001,1338,850)):
  row=next(r for r in lock if(r['type'],r['group'],r['instance'])==(t,g,0xC42B9AA6FEFC4903));source=B/row['path'];f=OUT/f'HostStand_{t:08X}_{g:08X}.rcol';assert sha(source)==row['sha256']
  subprocess.run([str(tool),str(source),str(f),str(vertices),str(kept),f'{FNV32.hash(STATE):08X}',f'{FNV32.hash(FULL):08X}'],check=True);out.append(dict(type=t,group=g,instance=0xC42B9AA6FEFC4903,file=f.name,name='HostStand',replaces=row['sha256'],sha256=sha(f)))
 return out
def main():
 for d in(A,OUT,ASSETS):d.mkdir(parents=True,exist_ok=True)
 assets=extract();specs=[('HostIdlea',phase,'x',source,'a',None)for phase,source in SCENES.items()]
 with concurrent.futures.ProcessPoolExecutor(max_workers=5)as pool:rows=list(pool.map(work,specs))
 props=handset(assets);import build_workbench_animations_0350 as motion
 motion.A=A;motion.OUT=OUT;motion.BY.update({r['name'].lower():Path(r['file'])for r in assets});tool=motion.prop_clip('HostIdle','Handset','handset',STEM,POSE,'r_hand_grip')
 brick.graphs.OUT=OUT;brick.motion.OUT=OUT;phases={r['phase']:dict(x=r,handset=tool)if r['phase']!='Scan'else dict(x=r)for r in rows}
 for phase in list(phases):phases[phase+'2']=dict(phases[phase])
 graph=brick.graphs.graph('ElanvrOFB0352HostIdlea',phases,['handset','x'])
 recipes=[dict(name='HostIdle_'+ph,kind='solo',handset=ph!='Scan',actors=[dict(role='x',source=s,source_age='a',target_age='a')])for ph,s in SCENES.items()]
 assert len({r['marker']for r in rows})==len(rows);resources=rows+[tool,graph]+props+podium();assert len({(r['type'],r['group'],r['instance'])for r in resources})==len(resources)
 brick.dump(OUT/'manifest.json',dict(version='0.40.10',resources=resources,recipes=recipes,native_game_executed=False))
 for r in rows:print(r['phase'],r['frames'],'hand',round(r.get('max_hand_error',0),4),'foot',round(r.get('max_foot_error',0),4))
 print('DONE',len(resources))
if __name__=='__main__':main()
