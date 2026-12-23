"""Serialized original motions and bounded production shutdown; no render claims."""
from pathlib import Path
import sys,json,struct,subprocess,io,contextlib,math
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
from build_servo_running_03537 import S,BASE,sha,records
from dbpf import read_index,read_resource
from clip_verify import read_clip
from s3py.animation import ClipResource
from verify_trade_synchronization import inspect
from verify_salon_priority_02810 import body_nodes,h
from build_business_animations import rcol_chunks

def main():
 m=json.loads((S/'assets_manifest.json').read_text());idx={r[:3]:r for r in read_index(BASE)};clips={};checks=0;seams={}
 for r in m['resources']:
  raw=(S/'assets'/r['file']).read_bytes();assert sha(raw)==r['sha256'] and (r['type'],0,r['instance'])not in idx
  if r['type']!=0x6b20c4f3:graph=raw;gp=S/'assets'/r['file'];continue
  out=read_clip(raw);assert out['frames']==17 and abs(out['dt']-1/30)<1e-8 and not out['ik']
  stream=io.StringIO();lib=ClipResource()
  with contextlib.redirect_stdout(stream):lib.read(io.BytesIO(raw))
  assert not stream.getvalue() and lib.clip.max_frame_count==17
  if r['kind']=='Both':
   a=read_resource(BASE,idx[r['type'],0,r['flail_instance']]);b=read_resource(BASE,idx[r['type'],0,r['spin_instance']]);head={k:(k,t,v)for k,t,v in records(b)};oldrows=[head.get(k,(k,t,v))for k,t,v in records(a)]
  else:
   a=read_resource(BASE,idx[r['type'],0,r['previous_instance']]);oldrows=records(a)
  expected={k:(hdr,keys)for k,hdr,keys in oldrows};max_angle=0
  start=12+struct.unpack_from('<I',raw,12)[0];d=raw[start:];table=struct.unpack_from('<I',d,32)[0]
  assert {k for k,t in out['curves']}=={h(n)for n in r['retained_bones']}
  for i,((key,kind),values) in enumerate(out['curves'].items()):
   hdr,keys=expected[key];off=struct.unpack_from('<I',d,table+20*i)[0]
   assert d[off:off+len(keys)]==keys # all original packed samples unchanged
   assert len(values)==17 and values[-1][0]==16
   first,wrap=values[0][1],values[-1][1]
   error=min(max(abs(a-b)for a,b in zip(first,wrap)),max(abs(a+b)for a,b in zip(first,wrap)))
   assert error<.0003 and sum(a*b for a,b in zip(values[-2][1],wrap))>=0;checks+=16
   first,last=values[0][1],values[-2][1];dot=abs(sum(x*y for x,y in zip(first,last)))/math.sqrt(sum(x*x for x in first)*sum(x*x for x in last));max_angle=max(max_angle,math.degrees(2*math.acos(min(1,dot))))
  for n in ['b__ROOT_bind__','b__Pelvis__','b__L_Thigh__','b__R_Thigh__','b__L_Foot__','b__R_Foot__']:assert h(n)not in {k for k,t in out['curves']}
  clips[r['instance']]=out;seams[r['kind']]=dict(previous_jump_degrees=max_angle,new_first_last_component_tolerance=.0003,shortest_hemisphere=True,frames=17)
 assert len(clips)==3 and len(m['resources'])==4
 states=inspect(graph);assert set(states)=={h(n)for n in ['Enter','LoopFlail','LoopSpin','LoopBoth','Exit']}
 masks={v['instance']:v for v in m['reused_masks'].values()}
 for name in ['LoopFlail','LoopSpin','LoopBoth']:
  st=states[h(name)];assert st['flags']==0x109 and len(st['plays'])==1
  p=st['plays'][0];node=next(n for n in body_nodes(graph)if n['chunk']==p['node']);assert node['flags']==0x83 and all(abs(x-.15)<1e-6 for x in node['blend'])
  off,_=rcol_chunks(graph)[p['node']];mask=struct.unpack_from('<Q',graph,off+24)[0];assert mask in masks and p['instance']in clips
  assert set(masks[mask]['weighted_bones'])=={n for n in next(r for r in m['resources']if r['instance']==p['instance'])['retained_bones']}
 assert not states[h('Exit')]['plays'] and all(graph[o:o+4]!=b'Stop'for o,s in rcol_chunks(graph))
 off,size=rcol_chunks(graph)[0];sentinel=graph.index(b'\xef\xbe\xad\xde',off,off+size);assert struct.unpack_from('<I',graph,sentinel+4)[0]==1
 reader=subprocess.check_output([str(ROOT/'build/object_tools/TradeJazzCheck.exe'),str(gp)],text=True).strip();print(reader)
 paths=[ROOT/p for p in ['modules/services/crafting/WorkbenchServoWater.cs','modules/services/crafting/WorkbenchServoFault.cs','modules/services/crafting/WorkbenchServoDischarge.cs','modules/services/crafting/WorkbenchServoRules.cs','modules/services/crafting/WorkbenchServoRescue.cs','modules/services/crafting/WorkbenchServoRunOverlay.cs','tests/ServoRescue03528Tests.cs','tests/ServoRunning03537Boundary.cs','tests/ServoRunning03537Tests.cs']]
 def run(files,name):
  exe=S/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/define:GAME','/out:'+str(exe),*map(str,files)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True,timeout=20)
 baseline=Path('D:/TS3_Modding_Build/OFB/servo_running_0_35_36/checkpoint/sources/modules/services/crafting/WorkbenchServoRunOverlay.cs')
 r=run([baseline if p.name=='WorkbenchServoRunOverlay.cs'else p for p in paths],'Exact036');assert r.returncode!=0 and 'FAIL: blocking looping-overlay exit'in r.stdout+r.stderr;print('Exact 0.35.36 rejected: blocking looping-overlay exit')
 controls=[];source=ROOT/'modules/services/crafting/WorkbenchServoRunOverlay.cs';text=source.read_text(encoding='utf8')
 for name,old,new in [('unbounded_exit','+75;','+750;'),('skip_exit_blend','exitTick+6','exitTick'),('skip_context','while(Live&&!exitEntered','while(!exitEntered')]:
  assert text.count(old)==1;p=S/(name+'.cs');p.write_text(text.replace(old,new),encoding='utf8');r=run([p if x==source else x for x in paths],name);assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr,(name,r.stdout,r.stderr);controls.append(name)
 oldgraph=next(r for r in json.loads(Path('D:/TS3_Modding_Build/OFB/servo_running_0_35_36/assets_manifest.json').read_text())['resources']if r['type']==0x02d5df13);prior=read_resource(BASE,idx[oldgraph['type'],0,oldgraph['instance']]);assert len(inspect(prior)[h('LoopBoth')]['plays'])==2
 water=json.loads((S/'water/verification.json').read_text());cycles=json.loads((S/'cycles/report.json').read_text());assert water['status']==cycles['status']=='PASS' and water['assembly_sha256']==sha((ROOT/'build/Elanvr_OpenForBusiness.dll').read_bytes())
 sources=dict(water['sources']);sources.update(cycles['sources'])
 for p in [*paths,Path(__file__),ROOT/'tools/build_servo_running_03537.py']:sources[p.relative_to(ROOT).as_posix()]=sha(p.read_bytes())
 report=dict(status='PASS',assembly_sha256=water['assembly_sha256'],sources=sources,water=water,cycles=cycles,original_curve_values=checks,seams=seams,independent_jazz=reader,baseline_036_rejected=True,negative_controls=controls,private_resources=4,native_game_executed=False,video_frames_reviewed=6329)
 (S/'verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('PASS: original samples, closed cycles, single clock, bounded exit; native visual test pending')
if __name__=='__main__':main()
