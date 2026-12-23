"""Scoped graph blend edits against immutable 0.17.4. No motion resampling.

ForceBlend is the native JazzAnimationFlags bit used by TattooChair's explicit
blends. Eight frames is a modest crossfade, within its native 4/16-frame range.
Do not touch native carry/IK masks, clocks, events, routing or state contracts.
"""
from pathlib import Path
import hashlib,json,struct,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from build_business_animations import rcol_chunks
from package_mod import fnv
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.4/Elanvr_OpenForBusiness_TS3.package')
SHA='ed7304a58645b6a026418645f6b4f7913da65de56d021a47fd313d9f494f7ff8'
OUT=B/'local_ts3_animation_transitions';BLEND=8/30
FOLDERS=['local_ts3_trade_animations','local_ts3_restaurant_reception','local_ts3_restaurant_order','local_ts3_restaurant_completion','local_ts3_clothing_animations']

def sha(raw):return hashlib.sha256(raw).hexdigest()

def play_offset(node):
 count=struct.unpack_from('<I',node,40)[0];p=56+16*count
 suffixes=struct.unpack_from('<I',node,p)[0];p+=4+8*suffixes
 assert struct.unpack_from('<I',node,p)[0]==0xdeadbeef;p+=20
 for _ in range(2):
  n=struct.unpack_from('<I',node,p)[0];p+=4+(2*n+2 if n else 0);p=(p+3)//4*4
 assert struct.unpack_from('<I',node,p)[0]==0xdeadbeef
 return p+4

def patch(raw,durations):
 result=bytearray(raw);plays=[];stops=[]
 # Keep persistent loop nodes byte-identical, including restock's script-
 # controlled work loops. Only the finite entry/stop motions get new blends.
 chunks=[(p,raw[p:p+n])for p,n in rcol_chunks(raw)]
 for off,node in chunks:
  if node[:4]==b'Play':
   p=play_offset(node);flags=struct.unpack_from('<I',node,p)[0]
   if flags&0x82:continue
   struct.pack_into('<I',result,off+p,flags|0x100)
   # A 0.3-second gesture must still reach its real pose. Reserve at least
   # the middle third at full weight instead of overlapping two long fades.
   key=struct.unpack_from('<Q',node,8)[0];fade=min(BLEND,durations[key]/3)
   struct.pack_into('<ff',result,off+p+12,fade,fade);plays.append(off)
  # Only Sim stops fade. Object stop/visibility and parent disposal retain
  # their exact previous timing; a mesh must not outlive its scene owner.
  elif node[:4]==b'Stop':
   actor=struct.unpack_from('<I',node,36)[0]&0xfffffff
   actor_name=struct.unpack_from('<I',chunks[actor][1],8)[0]
   from s3py.helpers import FNV32
   if actor_name in(FNV32.hash('x'),FNV32.hash('y')):
    flags=struct.unpack_from('<I',node,8)[0];struct.pack_into('<I',result,off+8,flags|0x100)
    struct.pack_into('<f',result,off+24,BLEND);stops.append(off)
 return(bytes(result),dict(play_nodes=len(plays),sim_stops=len(stops)))if plays else None

def main():
 assert sha(OLD.read_bytes())==SHA,'Changed immutable 0.17.4 baseline'
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};OUT.mkdir(exist_ok=True)
 durations={}
 for (typ,group,key),raw in old.items():
  if typ!=0x6b20c4f3:continue
  start=12+struct.unpack_from('<I',raw,12)[0]
  dt,frames=struct.unpack_from('<fH',raw,start+16);durations[key]=(frames-1)*dt
 rows=[];skipped=[]
 for folder in FOLDERS:
  manifest=json.loads((B/folder/'manifest.json').read_text())
  for r in manifest['resources']:
   if r['type']!=0x02d5df13:continue
   # The bag, parcel and tray have approved native carry graphs/masks.
   if 'carry'in r['file'].lower():skipped.append(r['file']);continue
   key=r['type'],r['group'],r['instance'];raw=old[key];edited=patch(raw,durations)
   if edited is None:skipped.append(r['file']);continue
   new,counts=edited;file=Path(r['file']).name
   if any(x['file']==file for x in rows):raise ValueError('Duplicate graph '+file)
   (OUT/file).write_bytes(new)
   rows.append(dict(type=key[0],group=key[1],instance=key[2],file=file,source_folder=folder,previous_sha256=sha(raw),sha256=sha(new),**counts))
 result=dict(version='0.17.5',resources=rows,skipped=skipped,previous_package_sha256=SHA,maximum_blend_seconds=BLEND,maximum_blend_frames=8,short_gesture_cap='one third of its actual CLIP duration per fade',clips_resampled=0,native_game_executed=False)
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2));print('Transition graphs:',len(rows),'Skipped persistent graphs:',len(skipped))
if __name__=='__main__':main()
