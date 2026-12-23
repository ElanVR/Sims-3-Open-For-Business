"""Native object definition correction; no historical assets regenerated."""
from pathlib import Path
import hashlib,json,subprocess,sys,struct,shutil
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
from dbpf import read_index,read_resource
S=Path('D:/TS3_Modding_Build/OFB/robot_steering_0_35_16');BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.15/Elanvr_OpenForBusiness_TS3.package');HASH='16fa0288b08afcfd3622679072aea89bbe8738c87a5001b9dd25cb9d6d7d9d59'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def decode(b):
 version,offset,size=struct.unpack_from('<III',b);pos=12;count=b[pos];pos+=1;components=list(struct.unpack_from('<'+'I'*count,b,pos));pos+=count*4;data=[]
 def string():
  nonlocal pos
  n,=struct.unpack_from('<I',b,pos);pos+=4;s=b[pos:pos+n];assert s.isascii();pos+=n;return s.decode('ascii')
 count=b[pos];pos+=1
 for i in range(count):
  key=string();kind=b[pos];pos+=1
  if kind in (0,3):value=string()
  else:assert kind in (1,2,4);value=struct.unpack_from('<I',b,pos)[0];pos+=4
  data.append((key,kind,value))
 assert pos+1==8+offset
 return version,components,data,b[pos:]
def main():
 S.mkdir(exist_ok=True);assert sha(BASE)==HASH;rows=[]
 for e in read_index(BASE):
  if e[0]!=0x02dc343f:continue
  b=read_resource(BASE,e)
  if b'WorkbenchRobotBody' not in b:continue
  path=S/('robot_%016X.objk'%e[2]);path.write_bytes(b);rows.append(dict(type=e[0],group=e[1],instance=e[2],file=str(path)))
 assert len(rows)==4
 native=[('The Sims 3 Pets','FullBuild0_p10.package',0x48000000,0x98a9bd),('The Sims 3 Island Paradise','FullBuild_p19.package',0x90000000,0x98b27c)]
 evidence=[]
 for folder,name,group,instance in native:
  p=Path('D:/The Sims 3 Ultimate Collection')/folder/'GameData/Shared/Packages'/name;e,=[e for e in read_index(p) if e[:3]==(0x02dc343f,group,instance)];out=S/('original_%016X.objk'%instance);out.write_bytes(read_resource(p,e));evidence.append(dict(package=str(p),key=e[:3],file=str(out),sha256=sha(out)))
 libs=ROOT/'build/object_tools'
 for name in ['s3pi.ObjKeyResource.dll','s3pi.Interfaces.dll','s3pi.Settings.dll','System.Custom.dll']:shutil.copy2(libs/name,S/name)
 exe=S/'RobotSteeringTool.exe';args=['C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe','/nologo','/out:'+str(exe),*['/r:'+str(S/n)for n in ['s3pi.ObjKeyResource.dll','s3pi.Interfaces.dll','System.Custom.dll']],str(ROOT/'tools/RobotSteering03516Tool.cs')]
 r=subprocess.run(args,capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 r=subprocess.run([str(exe),str(S),str(S/'patched')],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip());checks=0
 for row in rows:
  old=Path(row['file']);new=S/'patched'/old.name;a,b=decode(old.read_bytes()),decode(new.read_bytes());assert a[0]==b[0] and a[1]+[0x61bd317c]==b[1] and a[2]+[('steeringInstance',3,'Sim')]==b[2] and a[3]==b[3];checks+=1;row.update(file=str(new),sha256=sha(new),previous_sha256=sha(old))
 report=dict(status='PASS',resources=4,result=r.stdout.strip(),independent_binary_checks=checks,native_non_sim_donors=evidence,native_game_executed=False,sources={n:sha(ROOT/n) for n in ['tools/RobotSteering03516Tool.cs','tools/build_robot_steering_03516.py']})
 (S/'verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');(S/'assets_manifest.json').write_text(json.dumps(dict(base=str(BASE),base_sha256=HASH,resources=rows),indent=2)+'\n',encoding='utf8')
if __name__=='__main__':main()
