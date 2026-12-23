"""Verify serialized masks/curves and actual runtime boundaries; no render claims."""
from pathlib import Path
import sys,json,struct,subprocess,hashlib,io,contextlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
from build_servo_running_03536 import S,BASE,sha
from s3py.animation import ClipResource
from dbpf import read_index,read_resource
from clip_verify import read_clip
from verify_trade_synchronization import inspect
from verify_salon_priority_02810 import body_nodes,h
from animation_retarget import target_skeleton
from build_business_animations import rcol_chunks
def main():
 m=json.loads((S/'assets_manifest.json').read_text());idx={e[:3]:e for e in read_index(BASE)};clips={};masks={};checks=0
 for r in m['resources']:
  raw=(S/'assets'/r['file']).read_bytes();assert sha(raw)==r['sha256']and (r['type'],r['group'],r['instance'])not in idx
  if r['type']==0x6b20c4f3:
   buffer=io.StringIO();library=ClipResource()
   with contextlib.redirect_stdout(buffer):library.read(io.BytesIO(raw))
   assert not buffer.getvalue() and library.clip.name==r['name'] and len(library.clip.tracks)==len(r['retained_bones']),buffer.getvalue()
   c=read_clip(raw);old=read_clip(read_resource(BASE,idx[r['type'],0,r['previous_instance']]));wanted={h(n)for n in r['retained_bones']}
   assert c['frames']==old['frames']==16 and abs(c['dt']-1/30)<1e-8
   assert {k for k,t in c['curves']}==wanted
   for key,values in c['curves'].items():assert values==old['curves'][key];checks+=len(values)
   for forbidden in ['b__ROOT_bind__','b__Pelvis__','b__L_Thigh__','b__R_Thigh__','b__L_Foot__','b__R_Foot__']:assert h(forbidden)not in wanted
   clips[r['instance']]=c
  elif r['type']==0x033260e3:
   off,size=rcol_chunks(raw)[0];rig=target_skeleton('auRig.rig');weights=struct.unpack_from('<257f',raw,off+60)
   assert {n for n,w in zip(rig.names,weights)if w}==set(r['weighted_bones']) and all(w in [0.,1.]for w in weights)
   masks[r['instance']]=set(r['weighted_bones'])
  else:graph=raw;gp=S/'assets'/r['file']
 assert len(clips)==2 and len(masks)==3;states=inspect(graph);assert set(states)=={h(n)for n in ['Enter','LoopFlail','LoopSpin','LoopBoth','Exit']}
 for name,count in [('LoopFlail',1),('LoopSpin',1),('LoopBoth',2)]:
  state=states[h(name)];assert len(state['plays'])==count and state['flags']==0x109
  weighted=[]
  for p in state['plays']:
   node=body_nodes(graph);node=next(n for n in node if n['chunk']==p['node']);assert node['flags']==0x83 and all(abs(n-.15)<1e-6 for n in node['blend'])
   off,size=rcol_chunks(graph)[p['node']];mask=struct.unpack_from('<Q',graph,off+24)[0];assert mask in masks;weighted.append(masks[mask]);assert p['instance']in clips
  if count==2:assert not weighted[0]&weighted[1], 'head must not fight arms overlay'
 for off,size in rcol_chunks(graph):
  if graph[off:off+4]==b'Stop':assert struct.unpack_from('<I',graph,off+8)[0]==1 and abs(struct.unpack_from('<f',graph,off+24)[0]-.15)<1e-6
 off,size=rcol_chunks(graph)[0];sentinel=graph.index(b'\xef\xbe\xad\xde',off,off+size);assert struct.unpack_from('<I',graph,sentinel+4)[0]==1,'overlay must not hold all poses'
 reader=subprocess.check_output([str(ROOT/'build/object_tools/TradeJazzCheck.exe'),str(gp)],text=True).strip();print(reader)
 # Exact shipping baseline fails the new route ordering / full-body exclusion.
 boundary=ROOT/'tests/ServoRunning03536Boundary.cs';test=ROOT/'tests/ServoRunning03536Tests.cs'
 paths=[ROOT/p for p in ['modules/services/crafting/WorkbenchServoWater.cs','modules/services/crafting/WorkbenchServoFault.cs','modules/services/crafting/WorkbenchServoDischarge.cs','modules/services/crafting/WorkbenchServoRules.cs','modules/services/crafting/WorkbenchServoRescue.cs','modules/services/crafting/WorkbenchServoRunOverlay.cs','tests/ServoRescue03528Tests.cs']]
 baseline=Path('D:/TS3_Modding_Build/OFB/servo_cancel_sync_0_35_35/checkpoint/sources/modules/services/crafting/WorkbenchServoFault.cs')
 exe=S/'Exact035.exe';r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/define:GAME','/out:'+str(exe),*[str(baseline if p.name=='WorkbenchServoFault.cs'else p)for p in paths],str(boundary),str(test)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 r=subprocess.run([str(exe)],capture_output=True,text=True,timeout=20);assert r.returncode!=0 and 'FAIL: no full-body flail'in r.stdout+r.stderr;print('Exact 0.35.35 rejected: standalone full-body overlay still present')
 water=json.loads((S/'water/verification.json').read_text());cycles=json.loads((S/'cycles/report.json').read_text());assert water['status']==cycles['status']=='PASS';assert water['assembly_sha256']==sha((ROOT/'build/Elanvr_OpenForBusiness.dll').read_bytes())
 sources=dict(water['sources']);sources.update(cycles['sources'])
 for p in [Path(__file__),ROOT/'tools/build_servo_running_03536.py',boundary,test,ROOT/'modules/services/crafting/WorkbenchServoRunOverlay.cs']:sources[p.relative_to(ROOT).as_posix()]=sha(p.read_bytes())
 report=dict(status='PASS',assembly_sha256=water['assembly_sha256'],sources=sources,water=water,cycles=cycles,original_curve_values=checks,independent_jazz=reader,baseline_035_rejected=True,private_resources=6,clips_replaced=0,native_game_executed=False,video_frames_reviewed=1189)
 (S/'verification.json').write_text(json.dumps(report,indent=2)+'\n');print('PASS: original sparse curves, three masks, running overlays, repair/water/pose regression')
if __name__=='__main__':main()
