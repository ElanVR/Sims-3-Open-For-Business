from pathlib import Path
import os,json,collections,time
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/storage_cleanup_20261105');O.mkdir(exist_ok=True)
ROOTS=[B.parent.parent,Path('C:/Users/adaf2/Documents/Elanvr'),Path('D:/TS3_Modding_Build/OFB'),Path('D:/TS3_Modding_Releases')]
def main():
 rows=[];errors=[];seen=set();links=[]
 for root in ROOTS:
  if not root.exists():continue
  groups=collections.defaultdict(lambda:[0,0]);files=[]
  for folder,dirs,names in os.walk(root,followlinks=False):
   keep=[]
   for d in dirs:
    p=Path(folder)/d
    if p.is_symlink()or p.is_junction():links.append(dict(path=str(p),target=str(p.resolve())))
    else:keep.append(d)
   dirs[:]=keep
   for n in names:
    p=Path(folder)/n
    try:
     s=p.stat();ident=s.st_dev,s.st_ino
     if ident in seen:continue
     seen.add(ident);rel=p.relative_to(root);group=str(root.joinpath(*rel.parts[:2]));groups[group][0]+=s.st_size;groups[group][1]+=1
     if s.st_size>=50*1024*1024:files.append(dict(path=str(p),bytes=s.st_size,links=s.st_nlink))
    except OSError as e:errors.append([str(p),str(e)])
  rows.append(dict(root=str(root),bytes=sum(v[0]for v in groups.values()),groups=[dict(path=k,bytes=v[0],files=v[1])for k,v in sorted(groups.items(),key=lambda x:-x[1][0])],large_files=sorted(files,key=lambda x:-x['bytes'])))
 report=dict(roots=rows,links=links,errors=errors,utc=time.time());(O/'inventory.json').write_text(json.dumps(report,indent=2),encoding='utf8')
 for row in rows:
  print(row['root'],round(row['bytes']/2**30,2),'GiB')
  for g in row['groups'][:18]:print(round(g['bytes']/2**30,2),'GiB',g['files'],g['path'])
 print('Inventory saved',O/'inventory.json','errors',len(errors))
if __name__=='__main__':main()
