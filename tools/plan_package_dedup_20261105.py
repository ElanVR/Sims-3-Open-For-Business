from pathlib import Path
import os,json,hashlib,collections,concurrent.futures
O=Path('D:/TS3_Modding_Build/OFB/storage_cleanup_20261105');ROOTS=[Path(x)for x in ['D:/TS3_Modding_Build/OFB','D:/TS3_Modding_Releases','D:/TS3_Modding_Backups','D:/TS3_Modding_Archives_20261008']]
def sha(p):
 h=hashlib.sha256()
 with p.open('rb')as f:
  for b in iter(lambda:f.read(256*1024),b''):h.update(b)
 return h.hexdigest()
def main():
 bysize=collections.defaultdict(list)
 for root in ROOTS:
  if not root.exists():continue
  for directory,dirs,names in os.walk(root,followlinks=False):
   dirs[:]=[n for n in dirs if not(Path(directory)/n).is_symlink()and not(Path(directory)/n).is_junction()]
   for n in names:
    p=Path(directory)/n
    if p.suffix.lower()!='.package'or'pet_buy_ui_0_32_3'in p.parts:continue
    s=p.stat()
    if s.st_size>=32*2**20 and s.st_nlink==1:bysize[s.st_size].append(p)
 candidates=[p for group in bysize.values()if len(group)>1 for p in group];groups=collections.defaultdict(list);print('Checking',len(candidates),'historical packages by SHA256',flush=True)
 def hashed(p):
  before=p.stat();h=sha(p);after=p.stat();assert(before.st_size,before.st_mtime_ns)==(after.st_size,after.st_mtime_ns);return dict(path=str(p.resolve()),sha256=h,bytes=before.st_size,mtime_ns=before.st_mtime_ns)
 with concurrent.futures.ThreadPoolExecutor(max_workers=1)as pool:
  for i,row in enumerate(pool.map(hashed,candidates)):
   groups[row['sha256']].append(row)
   if i%12==0:print('Hashed',i+1,'/',len(candidates),flush=True)
 matches=[sorted(g,key=lambda x:x['path'])for g in groups.values()if len(g)>1];saved=sum(g[0]['bytes']*(len(g)-1)for g in matches)
 (O/'package_dedup_plan.json').write_text(json.dumps(dict(roots=list(map(str,ROOTS)),groups=matches,logical_duplicate_bytes=saved,preserve_paths=True,read_only_archives=True),indent=2),encoding='utf8');print('Plan:',len(matches),'groups;',round(saved/2**30,2),'GiB duplicate bytes',flush=True)
if __name__=='__main__':main()
