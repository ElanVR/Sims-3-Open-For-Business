"""Additional original mirror motions and reverse garment-return scenes.

Never regenerates the approved checkout, carry, dining or clothing resources.
"""
from pathlib import Path
import sys,io,json,hashlib,copy
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import build_clothing_animations as c
import build_trade_animations as trade
from s3py.animation import ClipResource,EventSACS
from package_mod import fnv
from ts2_reader import Package
O=B/'local_ts3_clothing_extensions';O.mkdir(exist_ok=True);c.OUT=O;trade.OUT=O;trade.RESOURCES=[];trade.CLIPS=[]
old=B/'local_ts3_clothing_animations';m=json.loads((old/'manifest.json').read_text());clips={r['name']:r for r in m['clips']};graphs=[]
def store(name,p,source,reverse=False):
 p.resource_name=name;p.clip.name=name;p.key=ClipResource.create_key(name)
 stream=io.BytesIO();p.write(stream);raw=stream.getvalue();file=name+'.clip';(O/file).write_bytes(raw)
 # All exporter body/prop names use the same TS3 clip-name hash routine.
 key=p.key.i
 r=dict(type=0x6b20c4f3,group=0,instance=key,name=name,file=file,sha256=hashlib.sha256(raw).hexdigest(),source=source,reverse=reverse,frames=p.clip.max_frame_count,duration_seconds=(p.clip.max_frame_count-1)*p.clip.frame_duration)
 trade.RESOURCES.append({k:r[k]for k in ['type','group','instance','name','file','sha256']});trade.CLIPS.append(r);return r
for age in ['a','c']:
 original=next(g for g in m['graphs']if g['name']=='ElanvrOFBClothingRack'+('Child'if age=='c'else''));states={'Enter':{},'PutBack':{},'Exit':{}}
 for role,name in original['states']['GetClothes'].items():
  record=clips[name];p=ClipResource();p.read(io.BytesIO((old/record['file']).read_bytes()));last=p.clip.max_frame_count-1;duration=last*p.clip.frame_duration
  for track in p.clip.tracks:
   for curve in track.curves.values():
    if not curve.frames:continue
    if curve.frames[-1].frame_index<last:
     end=copy.deepcopy(curve.frames[-1]);end.frame_index=last;curve.frames.append(end)
    for frame in curve.frames:frame.frame_index=last-frame.frame_index
    curve.frames.sort(key=lambda frame:frame.frame_index)
  events=[]
  for event in p.event_table.events:
   if event.id==49000:continue
   event.time_code=max(0,duration-event.time_code);events.append(event)
  terminal=EventSACS();terminal.id=49000;terminal.time_code=duration;terminal.name='OFBClothingPhaseDone';events.append(terminal);p.event_table.events=sorted(events,key=lambda e:e.time_code)
  new_name=age+'_elanvrOFB_clothingReturn_x'if role=='x'else age+'2o_elanvrOFB_clothingReturn_parcel'
  new=store(new_name,p,record['sha256'],True);states['PutBack'][role]=new
 name='ElanvrOFBClothingReturn'+('Child'if age=='c'else'');g=c.state_graph(name,['x','rack','parcel'],states,{'Enter':['PutBack'],'PutBack':['Exit'],'Exit':[]});g['duration_seconds']={'PutBack':duration};graphs.append(g)
# Original rack 2010 STR#0081 indices3–5: inspect clothes in the mirror.
catalog=json.loads((B/'research/animations/ts2_catalog.json').read_text(encoding='utf8'));packages={};source_records=[]
for source in ['a-cas-lookMirror-casualLook','a-cas-lookMirror-pickTeeth','a-cas-lookMirror-twistLook']:
 matches=[r for r in catalog if r['name'].lower()==(source+'_anim').lower()];record=next((r for r in matches if '/EP3/'in r['package'].replace('\\','/')),matches[0]);path=record['package']
 if path not in packages:packages[path]=Package(Path(path))
 package=packages[path];key=tuple(int(s,16)for s in record['tgi']);raw=package.read(next(e for e in package.entries if e[:3]==key));assert hashlib.sha256(raw).hexdigest()==record['sha256'];(c.SOURCE/(source+'_anim.bin')).write_bytes(raw);source_records.append(record)
trade.A=c.SOURCE;trade.OUT=O;trade.CACHE={};trade.save=c.phase_save;trade.source_pose=c.clothing_pose;trade.ROOT_OFFSETS={};trade.CONVERSION_FINGERPRINT+='ClothingMirror0190'
states={'Enter':{},'Exit':{}};durations={}
for phase,source in zip(['Casual','Teeth','Twist'],['a-cas-lookMirror-casualLook','a-cas-lookMirror-pickTeeth','a-cas-lookMirror-twistLook']):
 duration=trade.source(source)['duration_ms'];states[phase]={'x':trade.body_clip(source,'x',age='a',duration=duration)};durations[phase]=duration/1000
g=c.state_graph('ElanvrOFBClothingMirror',['x'],states,{'Enter':['Casual','Teeth','Twist'],'Casual':['Teeth','Twist','Exit'],'Teeth':['Casual','Twist','Exit'],'Twist':['Casual','Teeth','Exit'],'Exit':[]});g['duration_seconds']=durations;graphs.append(g)
assert not {(r['type'],r['group'],r['instance'])for r in trade.RESOURCES}&{(r['type'],r['group'],r['instance'])for r in m['resources']},'Extension collides with approved clothing resources'
(O/'manifest.json').write_text(json.dumps(dict(resources=trade.RESOURCES,clips=trade.CLIPS,graphs=graphs,original_mirror_sources=source_records,native_game_executed=False),indent=2),encoding='utf8')
rows=['// Additional scenes; approved clothing/carry graphs remain unchanged.','namespace Elanvr.OpenForBusiness { public static class ClothingExtensionInfo {','public static bool TryPhase(string graph,string phase,out int markers,out double duration){ markers=-1;duration=0;']
for graph in graphs:
 for phase,roles in graph['states'].items():rows.append('if(graph=="'+graph['name']+'"&&phase=="'+phase+'"){markers='+str(len(roles))+';duration='+str(graph['duration_seconds'].get(phase,0))+';return true;}')
rows+=['return false;}}}'];(B/'src/ClothingExtensionInfo.cs').write_text('\n'.join(rows),encoding='utf8');print('Additional clothing scenes:',len(graphs),'resources:',len(trade.RESOURCES))
