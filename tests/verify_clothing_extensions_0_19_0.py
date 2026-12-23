"""Independent resource/layout readback. Does not run the TS3 renderer."""
from pathlib import Path
import hashlib,json,sys,io,struct,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from build_business_animations import rcol_chunks
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from clip_verify import read_clip
from package_mod import fnv
from dbpf import read_index
checks=0
def check(value,why):
 global checks
 if not value:raise AssertionError(why)
 checks+=1
old=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.18.0/Elanvr_OpenForBusiness_TS3.package');keys={e[:3]for e in read_index(old)};new={}
for folder in ['local_ts3_clothing_collection','local_ts3_clothing_extensions','local_ts3_clothing_catalog_0_19_0']:
 manifest=json.loads((B/folder/'manifest.json').read_text(encoding='utf8'))
 for r in manifest['resources']:
  key=(r['type'],r['group'],r['instance']);raw=(B/folder/r['file']).read_bytes();check(hashlib.sha256(raw).hexdigest()==r['sha256'],'Resource checksum '+r['file']);check(key not in new,'No new collision');check((key in keys)==('catalog'in folder),'Only price patches override baseline resources');new[key]=raw
m=json.loads((B/'local_ts3_clothing_extensions/manifest.json').read_text(encoding='utf8'))
for c in m['clips']:
 raw=new[0x6b20c4f3,0,c['instance']];parsed=ClipResource();parsed.read(io.BytesIO(raw));clip=read_clip(raw)
 check(ClipResource.create_key(c['name']).i==c['instance'],'Native CLIP name hash includes correct age/role convention');check(clip['frames']==c['frames']and abs(clip['dt']-1/30)<1e-7,'Frame contract')
 ends=[e for e in parsed.event_table.events if e.id==49000];check(len(ends)==1 and abs(ends[0].time_code-(clip['frames']-1)*clip['dt'])<1e-6,'Exactly one terminal event at final frame')
 for curve in clip['curves'].values():check(all(all(abs(x)<1e6 for x in value)for frame,value in curve),'No non-finite/out-of-range curve values')
 if c.get('reverse'):
  original=json.loads((B/'local_ts3_clothing_animations/manifest.json').read_text(encoding='utf8'));source=next(r for r in original['resources']if r['sha256']==c['source']);prior=read_clip((B/'local_ts3_clothing_animations'/source['file']).read_bytes())
  for key,curve in clip['curves'].items():check(all(abs(a-b)<.002 for a,b in zip(curve[-1][1],prior['curves'][key][0][1])),'Return ends at original pickup start')
for graph in m['graphs']:
 raw=new[0x02d5df13,0,graph['instance']];chunks=rcol_chunks(raw);actors={0x10000000+i:struct.unpack_from('<I',raw,p+8)[0]for i,(p,n)in enumerate(chunks)if raw[p:p+4]==b'S_AD'}
 check(set(actors.values())=={FNV32.hash(n)for n in graph['actors']},'Graph actors match driver contract')
 for p,n in chunks:
  if raw[p:p+4]!=b'Play':continue
  instance=struct.unpack_from('<Q',raw,p+8)[0];flags=struct.unpack_from('<I',raw,p+92)[0];actor=actors[struct.unpack_from('<I',raw,p+120)[0]]
  check((0x6b20c4f3,0,instance)in new,'Every play root resolves private CLIP');check((flags&0xff)==5,'Animation phase is finite');check(bool(flags&0x2000)==(actor!=FNV32.hash('x')),'Native Sim/object policy preserved')
layout=B/'assets/Elanvr.OpenForBusiness.ClothingCollection.xml';root=E.parse(layout).getroot().find('object');children=root.find("prop[@name='Children']");ids=[]
for control in children:
 id=int(control.find("prop[@name='ControlID']").attrib['value'],16);ids.append(id);area=list(map(float,control.find("prop[@name='Area']").attrib['value'].split(',')));check(0<=area[0]<area[2]<=603 and 0<=area[1]<area[3]<=494,'Control inside dialog bounds')
 for image in control.findall(".//prop[@type='image']"):
  key=image.attrib.get('key','')
  if key:check(tuple(int(v,16)for v in key.split(':'))in new,'Original panel image resolves new private key')
check(len(set(ids))==len(ids),'Unique control identifiers');base=0xd0fb8000
for offset in [1,2,3,4,5,6,8,0x50,0x51]+list(range(0x20,0x24))+list(range(0x100,0x106))+list(range(0x120,0x126))+list(range(0x140,0x146)):check(base+offset in ids,'Every runtime control exists')
check(root.find("prop[@name='FillDrawable']")is not None,'Dialog keeps readable outer frame');check(len(children)==int(children.attrib['count']),'Layout child count correct')
report=dict(status='PASS',checks=checks,new_animation_resources=len(m['resources']),native_game_executed=False);(B/'build/clothing_extensions_0_19_0_tests.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(report))
