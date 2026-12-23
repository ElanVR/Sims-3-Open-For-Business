"""Preserve original Servo art; fix native colour gain and body IK slots."""
from pathlib import Path
import copy,hashlib,io,json,struct,subprocess,sys
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
from PIL import Image
from package_mod import fnv
from dbpf import read_index,read_resource
from research_workbenches_0350 import O,dump
STAGE=Path('D:/TS3_Modding_Build/OFB/servo_compositor_0_35_7')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.6/Elanvr_OpenForBusiness_TS3.package')
HASH='eabb30969fc676dc6b60b72f570b6417cab100f4ed65d088a6cb5359e7310b0f'
MULT=fnv('Elanvr.OFB0357.Servo.BodyNeutralMultiplier');BOND=fnv('Elanvr.OFB0357.Servo.BodyTargets')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def neutral_dds():
 parts=[];header=None
 for i in range(5):
  s=io.BytesIO();Image.new('RGBA',(max(1,16>>i),max(1,16>>i)),(128,128,128,255)).save(s,format='DDS');raw=s.getvalue();assert raw[84:88]==bytes(4)
  if header is None:header=bytearray(raw[:128])
  parts.append(raw[128:])
 struct.pack_into('<I',header,8,struct.unpack_from('<I',header,8)[0]|0x20000);struct.pack_into('<I',header,28,5);struct.pack_into('<I',header,108,0x401008);return bytes(header)+b''.join(parts)
def main():
 assert sha(BASE)==HASH;out=STAGE/'assets';out.mkdir(exist_ok=True);idx={e[:3]:e for e in read_index(BASE)};rows=[]
 def add(key,p,repair):
  before=read_resource(BASE,idx[key]) if key in idx else None
  if before is not None:
   previous=out/(p.name+'.0356');previous.write_bytes(before)
  else:previous=None
  rows.append(dict(type=key[0],group=key[1],instance=key[2],file=str(p),sha256=sha(p),repair=repair,added=before is None,previous_file=str(previous) if previous else None,previous_sha256=sha(previous) if previous else None))
 p=out/'BodyNeutralMultiplier.dds';p.write_bytes(neutral_dds());assert (0xb2d882,0,MULT) not in idx;add((0xb2d882,0,MULT),p,'body_neutral_multiplier')
 # Native complete robot normal BOND: only slot translations; no animated
 # joint translation/rotation/scale and no occult identity are introduced.
 meta=json.loads((STAGE/'research/native_cas.json').read_text());source=next(r for r in meta if r['name']=='amBodyEP2FrankenSim');k=source['keys'][source['bonds'][0]];key=(k['type'],k['group'],int(k['instance'],16));game=Path('D:/The Sims 3 Ultimate Collection/The Sims 3 Ambitions/GameData/Shared/Packages/FullBuild_p04.package');nativeidx={e[:3]:e for e in read_index(game)};raw=read_resource(game,nativeidx[key]);assert raw==(STAGE/'research/amBodyEP2FrankenSim.normal.bond').read_bytes()
 data=bytearray(raw);header=struct.unpack_from('<5I',data);assert header==(3,1,0,0,1);assert struct.unpack_from('<QII',data,20)==(key[2],key[0],key[1]);struct.pack_into('<QII',data,20,BOND,0x0355e0a6,0);p=out/'BodyTargets.bond';p.write_bytes(data);assert p.read_bytes()[36:]==raw[36:];assert (0x355e0a6,0,BOND) not in idx;add((0x355e0a6,0,BOND),p,'body_ik_targets')
 vendor=O/'research/servo_native/vendor';exe=vendor/'ServoBodyPatch0357.exe';deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','WorkbenchCASP0350'];r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe','/nologo','/reference:System.Xml.Linq.dll','/reference:System.Xml.dll','/out:'+str(exe),*['/reference:'+str(vendor/(n+'.dll')) for n in deps],str(ROOT/'tools/ServoBodyPatch0357.cs')],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 plan=json.loads((O/'servo_cas/build_plan.json').read_text())
 for part in plan['parts']:
  if not part['name'].endswith('Body'):continue
  key=(0x034aeecb,0,int(part['key']['instance'],16));p=out/(part['name']+'.input.casp');p.write_bytes(read_resource(BASE,idx[key]));target=out/(part['name']+'.casp');subprocess.run([str(exe),str(p),str(target),f'{MULT:016X}',f'{BOND:016X}'],check=True);add(key,target,'body_cas_binding')
 dump(STAGE/'assets_manifest.json',dict(version='0.35.7',base=str(BASE),base_sha256=HASH,resources=rows,native_bond_source=dict(package=str(game),key=list((k['type'],k['group'],int(k['instance'],16))),sha256=hashlib.sha256(raw).hexdigest()),native_game_executed=False))
 print('Servo colour/IK patch:',len(rows),'resources; no GEOM, BONE or CLIP changes')
if __name__=='__main__':main()
