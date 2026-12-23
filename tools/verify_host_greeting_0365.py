"""0.36.5 host greeting (Show To Table handshake) verification.

Measures the PACKED clips on the real TS3 rigs, both Sims placed face to face
at the route separation the runtime uses (RestaurantRules.GreetSeparation):
 - every role faces its partner (its right hand on its own right side);
 - right palms meet and HOLD (<= 8 cm between palm centres for >= 0.9 s, the
   original r_handcontrol1 contact window is ~1.3 s) at a common height (median over the hold <= 3 cm).
Negative controls that must FAIL: the installed 0.36.4 clips, and the fixed
child pair at the old 1.0 m. Also checks the source wiring of the separation.
"""
import sys,json,re
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
import preview_dining_socials_0363 as pv
from s3py.helpers import FNV32
B=pv.B;R=B/'build/handshake_review'
def load(folder):
 m=json.loads((folder/'manifest.json').read_text());clips={};graphs={}
 for r in m['resources']:
  if r['type']==0x6b20c4f3:clips[r['instance']]=folder/r['file']
  elif r['type']==0x02d5df13:graphs[Path(r['file']).stem]=folder/r['file']
 return clips,graphs
def measure(folder,graph,gap):
 clips,graphs=load(folder);pv.CLIPS.update(clips);pv._cache.clear()
 st=pv.inspect(graphs[graph].read_bytes())[FNV32.hash('Start')];hashes={FNV32.hash(a):a for a in 'xy'}
 plays={hashes[p['actor']]:pv.clip(p['instance'])for p in st['plays']}
 place={'x':(np.zeros(3),pv.yaw(0)),'y':(np.array([0.,0.,gap]),pv.yaw(180))}
 n=max(pv.frames(c)for c in plays.values());gaps=[];heights=[];facing={}
 for f in range(n):
  palm={}
  for a,c in plays.items():
   age='c' if Path(c['path']).name.startswith('c_') else 'a';sk=pv.RIG[age];tw=sk.world(pv.posed(sk,c,min(f,pv.frames(c)-1)))
   w={k:pv.to_world(place[a],v[0])for k,v in tw.items()}
   palm[a]=(w['b__R_Hand__']+w['b__R_Mid0__'])/2
   if f==0:
    # Facing: the R shoulder must be on the Sim's right (= its forward x up).
    fwd=pv.rotate(place[a][1],np.array([0.,0.,1.]));right=np.cross(fwd,np.array([0.,1.,0.]))
    facing[a]=float(np.dot(w['b__R_UpperArm__']-w['b__L_UpperArm__'],right))>0
  gaps.append(float(np.linalg.norm(palm['x']-palm['y'])));heights.append(abs(float(palm['x'][1]-palm['y'][1])))
 held=[i for i,g in enumerate(gaps)if g<=.08]
 return dict(graph=graph,folder=folder.name,gap=gap,facing=facing,min_palm=round(min(gaps),3),held_s=round(len(held)/30.,2),
  height_diff_at_hold=round(float(np.median([heights[i]for i in held])),3)if held else None,
  height_diff_max=round(max(heights[i]for i in held),3)if held else None,
  # Median over the hold: onset/release frames are inside the 8 cm window too.
  ok=all(facing.values())and len(held)/30.>=.9 and float(np.median([heights[i]for i in held]))<=.03 if held else False)
def main():
 src=(B/'modules/restaurant/logic/RestaurantRules.cs').read_text(encoding='utf8')
 m=re.search(r'GreetingSeparation=([\d.]+)f, GreetingChildSeparation=([\d.]+)f',src);adult,child=float(m.group(1)),float(m.group(2))
 peers=(B/'modules/restaurant/logic/RestaurantPeers.cs').read_text(encoding='utf8');obs=(B/'modules/shared/socials/OriginalBusinessSocial.cs').read_text(encoding='utf8')
 wiring={'base_default_1m':'protected virtual float OriginalSeparation{get{return 1f;}}'in obs,
  'base_uses_property':',true,OriginalSeparation,false)'in obs and ',true,1f,false)'not in obs,
  'greeting_override':'protected override float OriginalSeparation{get{return RestaurantRules.GreetSeparation(Target!=null&&Target.SimDescription.Child);}}'in peers,
  'legacy_pair_path':'c.Task==RestaurantTask.Greet?RestaurantRules.GreetSeparation(Target.SimDescription.Child)'in peers}
 fixed,installed=R/'fixed',R/'installed'
 positives=[measure(fixed,'ElanvrOFB0340HandshakeAdult',adult),measure(fixed,'ElanvrOFB0340HandshakeChild',child)]
 negatives=[measure(installed,'ElanvrOFB0340HandshakeAdult',adult),measure(installed,'ElanvrOFB0340HandshakeChild',child),measure(fixed,'ElanvrOFB0340HandshakeChild',1.)]
 passed=all(wiring.values())and all(p['ok']for p in positives)and not any(n['ok']for n in negatives)
 out=dict(passed=passed,separation=dict(adult=adult,child=child),wiring=wiring,positives=positives,negatives_rejected=[not n['ok']for n in negatives],negatives=negatives)
 S=Path('D:/TS3_Modding_Build/OFB/host_greeting_0_36_5');S.mkdir(parents=True,exist_ok=True);(S/'verify_results.json').write_text(json.dumps(out,indent=1))
 for r in positives+negatives:print(r['folder'],r['graph'],'gap',r['gap'],'facing',r['facing'],'min',r['min_palm'],'held',r['held_s'],'dh(med/max)',r['height_diff_at_hold'],r.get('height_diff_max'),'OK'if r['ok']else'FAIL')
 print('wiring',wiring);print('PASS'if passed else'FAIL');sys.exit(0 if passed else 1)
if __name__=='__main__':main()
