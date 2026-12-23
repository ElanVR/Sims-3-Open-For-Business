"""Verified S3SA-only recovery, preserving every 0.34.0 asset."""
from pathlib import Path
import sys,json,hashlib,struct,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from dbpf import read_index,read_resource
from package_mod import script_resource
import verify_ticket_0_21_2 as regression
O=Path('D:/TS3_Modding_Build/OFB/retail_motion_recovery_0_34_1');VERSION='0.34.1';BASEHASH='3542e09fb3b889e7ba0a427148104cd0135347d21b74531cda6d0ea904b0e505'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2),encoding='utf8')
def proofs():
 c=load(B/'build/compile_manifest.json');assert c['version']==VERSION+'.0'and len(c['sources'])==217 and c['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll');assert all(sha(B/p)==h for p,h in c['sources'].items())
 old=load(O/'baseline/compile_manifest.json')['sources'];assert len(old)==216
 changed={Path(p).name for p,h in c['sources'].items()if p in old and h!=old[p]};assert changed=={'Bootstrap.cs','BusinessSocial.cs','BusinessSoloScene.cs','CustomerBasket.cs','CustomerBehaviour.cs','EmployeeManagement.cs','EmployeeOrder.cs','Interactions.cs','Market.cs','OriginalBusinessSocial.cs','ShoppingBagPosture.cs'},changed
 assert {Path(p).name for p in c['sources']if p not in old}=={'BusinessAnimationHandoff.cs'}
 for name in ['EmployeeHire.cs','BusinessPerkRallyScene.cs','ClothingAnimationHandoff.cs','ClothingFittingJourney.cs','OFBLocalization.cs']:assert c['sources']['src\\'+name]==old['src\\'+name]
 g=load(B/'build/ticket_0_21_2_stamp.json');rows=load(B/'build/ticket_0_21_2_tests.json');assert g['status']=='PASS'and len(rows)==g['test_suites']==59 and all(r['exit_code']==0 for r in rows);assert g['assembly_sha256']==c['assembly_sha256']and g['inputs']==regression.inputs()and g['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 f=load(O/'tests/focused_verification.json');assert f['status']=='PASS'and f['assembly_sha256']==c['assembly_sha256']and f['sources']==c['sources']and len(f['reports'])==3;assert all(sha(p)==h for p,h in f['reports'].items());return c,g,f
def main():
 c,g,f=proofs();base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH;prior={e[:3]:e for e in read_index(base)};assert len(prior)==5479;key,=[k for k in prior if k[0]==0x073faa07]
 script=O/'Script_0.34.1.bin';script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.pending');assert not out.exists()and not pending.exists();rows=[]
 with pending.open('wb')as stream:
  stream.write(bytes(96))
  for k,e in prior.items():
   raw=script.read_bytes()if k==key else read_resource(base,e);stream.write(bytes((-stream.tell())%4));off=stream.tell();stream.write(raw);rows.append((k,off,len(raw)))
  stream.write(bytes((-stream.tell())%4));off=stream.tell();index=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);stream.write(index);h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for p,n in [(36,len(rows)),(44,len(index)),(60,3),(64,off)]:struct.pack_into('<I',h,p,n)
  stream.seek(0);stream.write(h)
 actual={e[:3]:e for e in read_index(pending)};assert set(actual)==set(prior);locales=clips=graphs=0
 for k,e in actual.items():
  expected=script.read_bytes()if k==key else read_resource(base,prior[k]);assert read_resource(pending,e)==expected
  if k[0]==0x220557da:locales+=1
  if k[0]==0x6b20c4f3:clips+=1
  if k[0]==0x02d5df13:graphs+=1
 assert locales==23;proofs();pending.rename(out)
 for name in ['Elanvr_OpenForBusiness.dll','compile_manifest.json']:shutil.copyfile(B/'build'/name,O/name)
 for name in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/name,O/'tests'/name)
 for rel,h in c['sources'].items():dest=O/'sources'/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/rel,dest);assert sha(dest)==h
 shutil.copyfile(B/'docs/BOLSAS_Y_VENTAS_0_34_1.md',O/'candidate/LEEME.md')
 dump(O/'candidate/manifest.json',dict(status='PASS',version=VERSION,assembly_version=VERSION+'.0',assembly_sha256=c['assembly_sha256'],package_sha256=sha(out),baseline_version='0.34.0',baseline_sha256=BASEHASH,installed_baseline_sha256=BASEHASH,sources=217,resources=5479,changed_existing_resources=1,added_resources=0,unchanged_resources=5478,locale_tables=23,unchanged_clips=clips,unchanged_graphs=graphs,regression_suites=59,focused_reports=3,verification_report=str(O/'tests/focused_verification.json'),verification_sha256=sha(O/'tests/focused_verification.json'),regression_report=str(O/'tests/ticket_0_21_2_tests.json'),regression_report_sha256=sha(O/'tests/ticket_0_21_2_tests.json'),native_game_tested=False,saves_changed=False,patches=[dict(type=key[0],group=key[1],instance=key[2],file=script.name,size=script.stat().st_size,sha256=sha(script))]));print('PASS:S3SA only;5478 unchanged resources;23STBL and every CLIP/JAZZ preserved')
if __name__=='__main__':main()
