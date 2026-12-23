"""0.36.3 D1: identify the original objects created by Food-Social Event-Animation.
Read-only. GUIDs come from the New Object operands of 7F1FCAC0:1026/103C."""
from pathlib import Path
import sys,json,struct,glob
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from ts2_reader import Package,name
ROOT='D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/'
OBJD,STR=0x4F424A44,0x53545223
WANT={0x12E7F3F1:'tumbler',0xFFDDB6DA:'utensil0',0xEC33DCC4:'utensil1',0x8C9AFB5C:'toastingGlass',0xCF827123:'ringHolder',0x8CB96585:'ringNew0',0xECA05B04:'ringNew1'}
def strings(raw):
 fmt,n=struct.unpack_from('<HH',raw,64);pos=68;out=[]
 if fmt!=0xFFFD:return out
 for _ in range(n):
  lang=raw[pos];pos+=1;e=raw.index(b'\0',pos);s=raw[pos:e].decode('utf8','replace');pos=raw.index(b'\0',e+1)+1
  if lang==1:out.append(s)
 return out
def main():
 found={}
 for path in sorted(glob.glob(ROOT+'*/TSData/Res/Objects/objects.package')):
  p=Package(path);objd={}
  for e in p.entries:
   if e[0]==OBJD:
    raw=p.read(e);guid=struct.unpack_from('<I',raw,0x5C)[0]
    if guid in WANT:objd[(e[1],e[2])]=(guid,name(raw))
  for (grp,inst),(guid,nm) in objd.items():
   cres=[];
   for e in p.entries:
    if e[0]==STR and e[1]==grp and e[2]==0x85:cres=strings(p.read(e))
   found.setdefault(WANT[guid],[]).append(dict(guid='%08X'%guid,name=nm,group='%08X'%grp,instance=inst,package=path,cres_names=cres))
 out=B/'research/restaurant_parity_0363/d1/props.json';out.write_text(json.dumps(found,indent=1),encoding='utf8')
 for k,v in found.items():
  for r in v[:2]:print(k,r['guid'],r['name'],r['group'],Path(r['package']).parts[-5],r['cres_names'][:6])
if __name__=='__main__':main()
