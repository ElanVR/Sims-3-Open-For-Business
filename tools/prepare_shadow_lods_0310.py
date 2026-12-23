from pathlib import Path
import sys,json,shutil,struct,collections
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from prepare_shadows_0309 import sha
from verify_shadows_0309 import read,u32
O=Path('D:/TS3_Modding_Build/OFB/shadow_lods_0_30_10')
def lods(raw):
 out=[]
 for c in read(raw)['chunks']:
  if c[:4]!=b'MODL':continue
  n=u32(c,8);start=len(c)-20*n
  for i in range(n):
   ref,flags,id,minimum,maximum=struct.unpack_from('<IIIff',c,start+20*i);out.append(dict(id=id,reference=ref,flags=flags,minimum=minimum,maximum=maximum))
 return out
def main():
 for d in ['baseline','research','assets','candidate']:(O/d).mkdir(parents=True,exist_ok=True)
 base=Path('D:/TS3_Modding_Build/OFB/shadows_0_30_9/candidate/Elanvr_OpenForBusiness_TS3.package');assert sha(base)=='c3447181e1bba98b30e8b013f9e6b8bf4db3c15696802d2e9e11596ed8edfa97'
 if not (O/'baseline/Elanvr_OpenForBusiness_TS3.package').exists():
  shutil.copyfile(base,O/'baseline/Elanvr_OpenForBusiness_TS3.package');shutil.copytree(base.parents[1]/'sources',O/'baseline',dirs_exist_ok=True)
  for n in ['current_release.json','current_resource_lock.json']:shutil.copyfile(B/'.project'/n,O/'baseline'/n)
 game=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/FullBuild0.package');entries=read_index(game);ids={int(p.stem.split('_')[-1],16)for p in Path('D:/TS3_Modding_Build/OFB/shadows_0_30_9/research').glob('native_01D10F34_*.rcol')};native=[]
 for e in entries:
  if e[0]!=0x01661233 or e[2]not in ids:continue
  raw=read_resource(game,e);ls=lods(raw)
  if not any(r['id']>=0x10000 for r in ls):continue
  p=O/'research'/('native_%08X_%08X_%016X.rcol'%e[:3]);p.write_bytes(raw);native.append(dict(package=str(game),key=e[:3],file=str(p),sha256=sha(p),lods=ls))
 assert len(native)>=30
 shadows=[r for item in native for r in item['lods']if r['id']>=0x10000]
 counts=collections.Counter((r['minimum'],r['maximum'])for r in shadows);assert len(counts)==1 and next(iter(counts))==(struct.unpack('<f',bytes.fromhex('ffff7f7f'))[0],)*2,counts
 report=dict(status='PASS',native_models=len(native),native_shadow_entries=len(shadows),ranges=[dict(minimum=k[0],maximum=k[1],count=v)for k,v in counts.items()],sources=native,engine_selection='Native float.MaxValue sentinels, not visible mesh distance ranges')
 (O/'research/native_lod_contract.json').write_text(json.dumps(report,indent=2),encoding='utf8')
 # Both detail resources actually exist in the installed package; verify the complete chain.
 installed=Path('D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package');assert sha(installed)==sha(base)
 ix={e[:3]:e for e in read_index(installed)};coverage=[]
 for k,e in ix.items():
  if k[0]!=0x01661233:continue
  raw=read_resource(installed,e);r=read(raw);ls=lods(raw)
  if not any(l['id']>=0x10000 for l in ls):continue
  chain=[]
  for l in ls:
   if l['reference']>>28!=3:continue
   instance,type,group=r['refs'][(l['reference']&0xfffffff)-1];target=(type,group,instance);assert target in ix
   chain.append(dict(lod=l['id'],target=target,sha256=__import__('hashlib').sha256(read_resource(installed,ix[target])).hexdigest()))
  assert {x['lod']for x in chain}>={0,0x10000,0x10001};coverage.append(dict(key=k,lods=ls,chain=chain))
 assert len(coverage)==245
 (O/'research/installed_lod_chains.json').write_text(json.dumps(dict(models=len(coverage),high_and_medium_present=True,models_with_lods=coverage),indent=2),encoding='utf8')
 print(json.dumps(dict(native_models=len(native),native_shadow_entries=len(shadows),installed_models_with_both_shadow_lods=len(coverage),native_shadow_range=next(iter(counts)))))
if __name__=='__main__':main()
