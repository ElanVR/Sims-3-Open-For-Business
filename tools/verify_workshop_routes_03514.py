"""Production access/router tests and original locomotion profile oracle."""
from pathlib import Path
import sys,subprocess,hashlib,json,xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1];STAGE=Path('D:/TS3_Modding_Build/OFB/robot_fixes_0_35_14')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 sources=[ROOT/'modules/services/crafting/WorkbenchRobotRouting.cs',ROOT/'modules/services/crafting/WorkbenchAccess.cs',ROOT/'modules/services/crafting/WorkbenchToyRules.cs',ROOT/'tests/WorkshopRoute03514Tests.cs'];csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 def run(paths,name):
  exe=STAGE/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),*map(str,paths)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True,timeout=20)
 result=run(sources,'WorkshopRoutes');assert result.returncode==0,result.stdout+result.stderr;print(result.stdout.strip());negative=[]
 for n,name,old,new in [(0,'zero_classification','RouteFlags=(uint)(CASAgeGenderFlags.Adult|CASAgeGenderFlags.Male|CASAgeGenderFlags.Human)','RouteFlags=0'),(0,'zero_locomotion','new RouteAnimationSpec("Walk",(uint)CASAgeGenderFlags.Adult,(uint)CASAgeGenderFlags.Male,(uint)CASAgeGenderFlags.Human)','new RouteAnimationSpec("walk")'),(0,'empty_route_follower','if(route.GetNumPaths()==0){TraceRoute("ROUTE_ALREADY_AT_GOAL","paths=0",null);return true;}',''),(1,'collect_work_slot','if(!collecting)return actor.RouteToSlotAndCheckInUse','if(true)return actor.RouteToSlotAndCheckInUse'),(1,'lost_recheck','||station.InUse)return false;',' )return false;')]:
  text=sources[n].read_text(encoding='utf8');assert text.count(old)==1,(name,text.count(old));p=STAGE/(name+'.cs');p.write_text(text.replace(old,new),encoding='utf8');paths=list(sources);paths[n]=p;bad=run(paths,name);assert bad.returncode!=0 and 'FAIL:' in bad.stdout+bad.stderr,name;negative.append(name)
 native=Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/research/robot_navigation/0333406C_00000000_E7BF9FF6C2C605C8.bin');doc=ET.fromstring(native.read_bytes());style=next(s for s in doc.findall('Style') if s.get('name')=='Walk');assert not any(v.get('age') is None for v in style);variant=next(v for v in style if v.get('age')=='adult' and v.get('gender')=='male');controllers={c.get('name') for c in doc.findall('MoveController')};assert all(variant.get(a) in controllers for a in ['start','cycle','stop','turn'])
 probe=ROOT/'tests/WorkshopRoute03514Probe.cs';exe=STAGE/'Probe.exe';subprocess.run([csc,'/nologo','/out:'+str(exe),str(probe)],check=True);il=subprocess.run([str(exe),str(ROOT/'build/Elanvr_OpenForBusiness.dll'),str((ROOT/'local_refs').resolve())],capture_output=True,text=True);assert il.returncode==0,il.stdout+il.stderr;print(il.stdout.strip())
 report=dict(status='PASS',result=result.stdout.strip(),compiled_hooks=il.stdout.strip(),assembly_sha256=sha(ROOT/'build/Elanvr_OpenForBusiness.dll'),negative_controls=negative,native_profile={'file':str(native),'sha256':sha(native),'style':'Walk','variant':variant.attrib,'previous_zero_age_has_no_variant':True},native_game_executed=False,sources={str(p.relative_to(ROOT)):sha(p) for p in sources})
 (STAGE/'verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
if __name__=='__main__':main()
