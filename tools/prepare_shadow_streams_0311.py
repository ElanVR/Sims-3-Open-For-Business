"""Capture active buffer-resource types, not just their VBUF/IBUF serialization tags."""
from pathlib import Path
import sys,json,shutil,collections
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from prepare_shadows_0309 import sha
from verify_shadows_0309 import read,u32,meshes
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/shadow_streams_0_30_11')
def stream_contract(raw):
 r=read(raw);result=[]
 for c in r['chunks']:
  if c[:4]!=b'MLOD':continue
  for _,mesh in meshes(c):
   if not u32(mesh,44):continue
   row=dict(vertices=u32(mesh,44),triangles=u32(mesh,48),flags=u32(mesh,24)>>8,vertex_format=u32(mesh,12))
   for name,at in [('vertex',16),('index',20)]:
    reference=u32(mesh,at);kind=reference>>28;assert kind in[0,1];i=(reference&0xfffffff)-1+(r['public']if kind==1 else 0);instance,type,group=r['keys'][i]
    row[name]=dict(chunk=i,instance=instance,type=type,group=group,tag=r['chunks'][i][:4].decode('ascii'))
   result.append(row)
 return result
def main():
 for d in ['baseline','research','assets','candidate']:(O/d).mkdir(parents=True,exist_ok=True)
 old=Path('D:/TS3_Modding_Build/OFB/shadow_lods_0_30_10');p=old/'candidate/Elanvr_OpenForBusiness_TS3.package';assert sha(p)=='53b3440a6e7f38744fa3b0c1ea3b836a7cb424c04a8cd95f2ce79e04ce37954d'
 if not(O/'baseline/Elanvr_OpenForBusiness_TS3.package').exists():
  shutil.copyfile(p,O/'baseline/Elanvr_OpenForBusiness_TS3.package');shutil.copytree(old/'sources',O/'baseline',dirs_exist_ok=True)
  for n in ['current_release.json','current_resource_lock.json']:shutil.copyfile(B/'.project'/n,O/'baseline'/n)
 image=Path('C:/Users/adaf2/AppData/Local/Temp/elanvr-clipboard-4eb7dcb0-7429-41fc-ad81-7d33bc8b57e1.png')
 if image.exists():shutil.copyfile(image,O/'research/user_no_shadows_0_30_10.png')
 # Read owned native resources directly again, without passing through a writer.
 game=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/FullBuild0.package');ix={e[:3]:e for e in read_index(game)}
 native=[]
 for path in Path('D:/TS3_Modding_Build/OFB/shadows_0_30_9/research').glob('native_01D10F34_*.rcol'):
  key=tuple(int(x,16)for x in path.stem.split('_')[1:]);raw=read_resource(game,ix[key]);dest=O/'research'/path.name;dest.write_bytes(raw);native.append(dict(key=key,package=str(game),file=str(dest),sha256=sha(dest),streams=stream_contract(raw)))
 assert len(native)==80
 pairs=collections.Counter((s['vertex']['type'],s['index']['type'])for row in native for s in row['streams']);assert set(pairs)=={(0x0229684b,0x0229684f)}
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));current=[]
 for row in lock['resources']:
  if row['type']!=0x01d10f34 or row['group']not in[0x18010000,0x18010001]:continue
  p=B/row['path'];assert sha(p)==row['sha256'];current.append(dict(key=[row['type'],row['group'],row['instance']],path=row['path'],sha256=row['sha256'],streams=stream_contract(p.read_bytes())))
 assert len(current)==490
 observed=collections.Counter((s['vertex']['type'],s['index']['type'])for row in current for s in row['streams']);assert set(observed)=={(0x01d0e6fb,0x01d0e70f)}
 report=dict(status='MISMATCH_CONFIRMED',native_sources=native,current=current,native_active_types=[0x0229684b,0x0229684f],generated_active_types=[0x01d0e6fb,0x01d0e70f],cause_in_writer='Generic VBUF.ResourceType/IBUF.ResourceType lose native shadow aliases when Add creates replacement chunk TGIs',native_game_render_verified=False)
 (O/'research/stream_contract.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(dict(native_shadows=80,generated_shadows=490,native_types=[hex(v)for v in report['native_active_types']],generated_types=[hex(v)for v in report['generated_active_types']])) )
if __name__=='__main__':main()
