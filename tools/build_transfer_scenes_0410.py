"""0.40.10: "Transfer Lot Ownership" (EP3 7F2E6559:1000/1001). The giver talks, the other Sim nods or answers "absolutely"."""
from pathlib import Path
import json,hashlib,concurrent.futures
import build_jack_watch_0410 as watch
from ts2_reader import Package
brick=watch.brick;base=brick.body
O=watch.O;A=watch.A;OUT=O/'transfer'
T='a-soc-talkTalk-loop'
TALK,LISTEN,YES,GLAD=T+'1xTalkYou',T+'1xListenBreathe',T+'1xRespondShrugYes',T+'2xRespondHiAbsolutely-HS'
SCENES={'TransferAsk':(TALK,LISTEN,0),'TransferYes':(LISTEN,YES,1),'TransferGlad':(LISTEN,GLAD,1)} # x, y, who sets the length
def layered(anim,under):
 """The talking clips only move the upper body: the legs and pelvis are those of the clip playing underneath."""
 top,low=anim['targets'][0],under['targets'][0];own={c['name']for c in top['channels']}
 top['channels']=top['channels']+[c for c in low['channels']if c['name']not in own];top['ik']=low['ik'];return anim
def work(task):
 name,role,source,length=task;brick.OUT=OUT;brick.ANIMS=A
 read,pose=base.read_anim,base.pose_at;own=read(A/(source+'_anim.bin'))['duration_ms']
 # The listening pose is a loop: repeat it for as long as the other Sim speaks.
 # upper body over the listening pose
 def longer(path):anim=read(path)if source==LISTEN else layered(read(path),read(A/(LISTEN+'_anim.bin')));anim['duration_ms']=max(anim['duration_ms'],length);return anim
 def looped(src,anim,t,*rest,**more):return pose(src,anim,t if t<=own else t%own,*rest,**more)
 base.read_anim=longer;base.pose_at=looped
 try:
  row=brick.convert((name,name,role,source,'a',None))
 finally:base.read_anim=read;base.pose_at=pose
 return row
def main():
 OUT.mkdir(parents=True,exist_ok=True)
 by={r['name'].lower().removesuffix('_anim'):r for r in json.loads((watch.B/'research/animations/ts2_catalog.json').read_text(encoding='utf8'))};packages={};span={}
 for s in(TALK,LISTEN,YES,GLAD):
  row=by[s.lower()];p=packages.setdefault(row['package'],None)or Package(row['package']);packages[row['package']]=p
  tgi=tuple(int(v,16)if isinstance(v,str)else v for v in row['tgi']);raw=p.read(next(e for e in p.entries if e[:3]==tgi));assert hashlib.sha256(raw).hexdigest()==row['sha256']
  (A/(s+'_anim.bin')).write_bytes(raw);span[s]=base.read_anim(A/(s+'_anim.bin'))['duration_ms']
 print(span);rows=[];resources={};recipes=[]
 for name,(x,y,lead)in SCENES.items():
  # The same listening clip has another length in each scene, so every scene owns its clips.
  length=span[(x,y)[lead]];state={}
  for role,source in(('x',x),('y',y)):
   r=work((name,role,source,length));old=OUT/r['file'];new=r['name'].replace('elanvrOFB0352_','elanvrOFB0340_'+name+'_')
   data=old.read_bytes();r['name']=new;r['instance']=base.fnv(new)if not str(r['instance']).startswith('0x')else hex(base.fnv(new));f=OUT/(new+'.clip');f.write_bytes(data);old.unlink();r['file']=f.name;r['sha256']=base.sha(f);state[role]=r;rows.append(r)
  g='ElanvrOFB0340'+name+'Adult';raw=base.finite(g,['x','y'],state);f=OUT/(g+'.jazz');f.write_bytes(raw)
  rows.append(dict(type=0x02d5df13,group=0,instance=base.fnv(g),name=g,file=f.name,sha256=base.sha(f)))
  recipes.append(dict(name=name+'Adult',kind='pair',actors=[dict(role=k,source=s,source_age='a',target_age='a',scaled_original=False,**({}if s==LISTEN else{'legs':LISTEN}))for k,s in(('x',x),('y',y))]))
 for f in OUT.glob('*.json'):f.unlink()
 assert len({r['instance']for r in rows})==len(rows)==9
 base.dump(OUT/'manifest.json',dict(version='0.40.10',resources=rows,recipes=recipes,native_game_executed=False))
 for r in rows:print(r['name'],r.get('frames'),r.get('duration_ms'),r['instance'])
if __name__=='__main__':main()
