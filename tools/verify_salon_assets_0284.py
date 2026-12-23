from pathlib import Path
import hashlib,json,struct,subprocess,sys,xml.etree.ElementTree as E
from prepare_salon_runtime_0284 import B,O,sha
sys.path[:0]=[str(B),str(B/'tools')]
from build_business_animations import rcol_chunks
from verify_trade_synchronization import inspect
from s3py.helpers import FNV32
checks=0
def check(value,why):
 global checks
 assert value,why;checks+=1
def main():
 assets=json.loads((O/'assets_manifest.json').read_text(encoding='utf8'));check(len(assets['resources'])==71,'Expected private UI and two graphs')
 for row in assets['resources']:check(sha(O/row['file'])==row['sha256'],'Resource digest '+row['file'])
 for g in json.loads((O/'animation_contract.json').read_text(encoding='utf8')):
  path=O/'animations'/(g['name']+'.jazz');raw=path.read_bytes();chunks=rcol_chunks(raw);states={};byhash={FNV32.hash(n):n for n in g['states']}
  for i,(p,n)in enumerate(chunks):
   if raw[p:p+4]==b'S_St':states[i]=(byhash[struct.unpack_from('<I',raw,p+8)[0]],p,n)
  actual=inspect(raw);before=inspect((O/'baseline'/path.name).read_bytes())
  for i,(name,p,n)in states.items():
   count=struct.unpack_from('<I',raw,p+20)[0];edges=[struct.unpack_from('<I',raw,p+24+4*j)[0]&0xfffffff for j in range(count)]
   check({states[j][0]for j in edges}==set(g['transitions'][name]),'Serialized transitions '+name)
   check(name not in g['transitions'][name],'No same destination reentry '+name)
   if name not in ['Enter','Exit']:
    phase=actual[FNV32.hash(name)];check(len(phase['plays'])==6,'All six actor roots '+name)
    original=before[FNV32.hash('Loop'if name.startswith('Work')else name)]
    for a,b in zip(phase['plays'],original['plays']):
     for field in ['actor','instance','flags','speed','timing_priority']:check(a[field]==b[field],'Unchanged Play payload '+name+'/'+field)
  for count in range(2,6):
   route=['Enter','Start1','Start2','Loop']+['Work'+str(n)for n in range(1,count)]+['Good','Exit']
   for a,b in zip(route,route[1:]):check(b in g['transitions'][a],'Every badge route is traversable')
 graph=E.parse(O/'ui/Elanvr.OpenForBusiness.SalonAppearance.xml').getroot();ids=[]
 for node in graph.findall('.//object'):
  prop=node.find("prop[@name='ControlID']")
  if prop is not None:ids.append(int(prop.get('value'),0))
 check(len(ids)==len(set(ids))and all(0<=n<=0xffffffff for n in ids),'Unique literal uint32 IDs')
 for node in graph.findall(".//object[@cls='Button']"):
  check(node.find("prop[@name='ButtonStateFlags']").get('value')=='1','Native button enabled flag')
 for id in [1,2,3,4,6,7,8,0x30,0x31,0x50,0x58,0x70,0x71]+list(range(0x40,0x47))+list(range(0x80,0x85))+list(range(0x90,0x95))+list(range(0x100,0x10c))+list(range(0x120,0x12c)):
  check(0xd0fbc000+id in ids,'Controller ID in actual layout '+hex(id))
 source=(B/'ui/salon/scripts/SalonAppearance.cs').read_text(encoding='utf8');check('TransitionToCASMirrorMode'not in source and 'cas.LoadSim'not in source,'No live CAS transition')
 old=(O/'baseline/sources/src/SalonAppearance.cs').read_text(encoding='utf8');check('TransitionToCASMirrorMode'in old,'Negative baseline used full CAS')
 # Exercise the actual old source with the new repeated-destination detector.
 exe=O/'tests/SalonWorkNegative.exe';r=subprocess.run([r'C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(O/'baseline/sources/src/SalonAnimation.cs'),str(B/'tests/SalonWorkStateTests.cs')],capture_output=True,text=True);check(r.returncode==0,r.stdout+r.stderr)
 r=subprocess.run([str(exe)],capture_output=True,text=True);check(r.returncode!=0 and 'Repeated native destination'in r.stdout+r.stderr,'Old work path rejected by distinct-state contract')
 (O/'assets_verification.json').write_text(json.dumps(dict(status='PASS',checks=checks,negative_work_output=r.stdout+r.stderr,native_game_executed=False,inputs={str(p):sha(p)for p in [Path(__file__),B/'tests/SalonWorkStateTests.cs',O/'assets_manifest.json',O/'animation_contract.json']}),indent=2),encoding='utf8')
 print(checks,'salon graph/layout checks PASS; same CLIPs, distinct work states, literal controls; native engine pending')
if __name__=='__main__':main()
