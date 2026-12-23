"""Overlay new private scenes and the verified DLL on immutable 0.33.8."""
from build_business_scenes_0340 import *
from dbpf import read_index,read_resource
from package_mod import script_resource
import shutil
import verify_ticket_0_21_2 as regression
VERSION='0.34.0';BASEHASH='1138c0a5372911bdad06cb1705db8cbf8256680ad99ea70f5abc7f9036f772be'
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def proofs():
 c=load(B/'build/compile_manifest.json');assert c['version']==VERSION+'.0'and len(c['sources'])==216;assert c['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll');assert all(sha(B/p)==h for p,h in c['sources'].items())
 baseline=load(O/'baseline/compile_manifest.json');assert len(baseline['sources'])==210
 changed={Path(p).name for p,h in c['sources'].items()if p in baseline['sources']and h!=baseline['sources'][p]}
 assert changed=={'Bootstrap.cs','BusinessInfluence.cs','BusinessPerkLesson.cs','BusinessSession.cs','BusinessSocial.cs','ClothingSuggest.cs','CustomerAttention.cs','CustomerBehaviour.cs','EmployeeManagement.cs','FixtureMotion.cs','Interactions.cs','OpenOwnedBusiness.cs','RestaurantCustomers.cs','ShoppingBagPosture.cs','TicketBrowsing.cs'},changed
 assert c['sources']['src\\EmployeeHire.cs']==baseline['sources']['src\\EmployeeHire.cs']
 gate=load(B/'build/ticket_0_21_2_stamp.json');reports=load(B/'build/ticket_0_21_2_tests.json');assert gate['status']=='PASS'and gate['test_suites']==len(reports)==59 and all(r['exit_code']==0 for r in reports)
 assert gate['assembly_sha256']==c['assembly_sha256']and gate['inputs']==regression.inputs()and gate['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 f=load(O/'tests/focused_verification.json');assert f['status']=='PASS'and f['sources']==c['sources']and f['assembly_sha256']==c['assembly_sha256']and f['asset_manifest_sha256']==sha(OUT/'manifest.json')and len(f['reports'])==5;assert all(sha(p)==h for p,h in f['reports'].items())
 return c,gate,f
def main():
 c,g,f=proofs();base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH;prior={e[:3]:e for e in read_index(base)};assert len(prior)==5128
 key,=[k for k in prior if k[0]==0x073faa07];script=O/'Script_0.34.0.bin';script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches={key:script}
 for r in load(OUT/'manifest.json')['resources']:
  k=(r['type'],r['group'],r['instance']);assert k not in patches and k not in prior;path=OUT/r['file'];assert sha(path)==r['sha256'];patches[k]=path
 assert len(patches)==352
 out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.pending');assert not out.exists()and not pending.exists();rows=[]
 with pending.open('wb')as stream:
  stream.write(bytes(96))
  for k in list(prior)+[k for k in patches if k not in prior]:
   raw=patches[k].read_bytes()if k in patches else read_resource(base,prior[k]);stream.write(bytes((-stream.tell())%4));off=stream.tell();stream.write(raw);rows.append((k,off,len(raw)))
  stream.write(bytes((-stream.tell())%4));off=stream.tell();index=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);stream.write(index)
  h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for p,n in [(36,len(rows)),(44,len(index)),(60,3),(64,off)]:struct.pack_into('<I',h,p,n)
  stream.seek(0);stream.write(h)
 actual={e[:3]:e for e in read_index(pending)};assert len(actual)==5479 and set(actual)==set(prior)|set(patches);locales=0;preserved=0
 for k,e in actual.items():
  raw=read_resource(pending,e);expected=patches[k].read_bytes()if k in patches else read_resource(base,prior[k]);assert raw==expected
  if k not in patches:preserved+=1
  if k[0]==0x220557da:assert k not in patches;locales+=1
 assert preserved==5127 and locales==23
 # The nine user-approved Hire/Rally clips are verified explicitly as well.
 for r in load(Path('D:/TS3_Modding_Build/OFB/social_motion_0_33_8/scene/manifest.json'))['resources']:
  k=(r['type'],r['group'],r['instance']);assert k not in patches and hashlib.sha256(read_resource(pending,actual[k])).hexdigest()==r['sha256']
 proofs();pending.rename(out)
 for p,h in c['sources'].items():dest=O/'sources'/p;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/p,dest);assert sha(dest)==h
 for name in ['Elanvr_OpenForBusiness.dll','compile_manifest.json']:shutil.copyfile(B/'build'/name,O/name)
 for name in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/name,O/'tests'/name)
 shutil.copyfile(B/'docs/ESCENAS_NEGOCIOS_0_34_0.md',O/'candidate/LEEME.md')
 dump(O/'candidate/manifest.json',dict(status='PASS',version=VERSION,assembly_version=VERSION+'.0',assembly_sha256=c['assembly_sha256'],package_sha256=sha(out),baseline_sha256=BASEHASH,installed_baseline_sha256=BASEHASH,baseline_version='0.33.8',sources=216,resources=5479,changed_existing_resources=1,added_resources=351,unchanged_resources=5127,locale_tables=23,regression_suites=59,focused_reports=5,verification_report=str(O/'tests/focused_verification.json'),verification_sha256=sha(O/'tests/focused_verification.json'),regression_report=str(O/'tests/ticket_0_21_2_tests.json'),regression_report_sha256=sha(O/'tests/ticket_0_21_2_tests.json'),native_game_tested=False,saves_changed=False,accepted_hire_rally_clips_preserved=True,patches=[dict(type=k[0],group=k[1],instance=k[2],file=p.relative_to(O).as_posix(),size=p.stat().st_size,sha256=sha(p))for k,p in patches.items()]))
 print('PASS:5479 resources; 351 new scenes; DLL; 5127 preserved; 23STBL identical')
if __name__=='__main__':main()
