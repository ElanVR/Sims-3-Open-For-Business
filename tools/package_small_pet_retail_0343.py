"""DLL-only small-pet retail release, backed by native and regression evidence."""
from package_retail_motion_0341 import B,sha,load,dump,script_resource,read_index,read_resource,regression
from pathlib import Path
import struct,shutil
O=Path('D:/TS3_Modding_Build/OFB/small_pet_retail_0_34_3');VERSION='0.34.3';BASEHASH='1c0a7e9b641ce973af4e17f2c28c972b28ca3095bf4f02ba43af057ca4f4b0ff'
def proofs():
 c=load(B/'build/compile_manifest.json');assert c['version']==VERSION+'.0'and len(c['sources'])==218 and c['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll');assert all(sha(B/p)==h for p,h in c['sources'].items())
 old=load(O/'baseline/compile_manifest.json')['sources'];assert len(old)==217
 changed={Path(p).name for p,h in c['sources'].items()if p in old and h!=old[p]};assert changed=={'Bootstrap.cs','Registry.cs','Market.cs','SaleUse.cs','PetShop.cs','FixtureMotion.cs','PetPriceDialog.cs'},changed
 assert {Path(p).name for p in c['sources']if p not in old}=={'SmallPetRetail.cs'}
 g=load(B/'build/ticket_0_21_2_stamp.json');rows=load(B/'build/ticket_0_21_2_tests.json');assert g['status']=='PASS'and len(rows)==g['test_suites']==59 and all(r['exit_code']==0 for r in rows);assert g['assembly_sha256']==c['assembly_sha256']and g['inputs']==regression.inputs()and g['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 f=load(O/'tests/focused.json');assert f['status']=='PASS'and f['assembly_sha256']==c['assembly_sha256']and f['sources']==c['sources']and f['assertions']==183 and len(f['negative_controls'])==4 and all(r['rejected']for r in f['negative_controls']);assert sha(B/'tests/SmallPetRetailTests0343.cs')==f['test_sha256']and sha(B/'tools/verify_small_pet_retail_0343.py')==f['verifier_sha256'];assert all(sha(p)==h for p,h in f['native_evidence'].items());return c,g,f
def main():
 c,g,f=proofs();base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH;prior={e[:3]:e for e in read_index(base)};assert len(prior)==5575;key,=[k for k in prior if k[0]==0x073faa07]
 script=O/'Script_0.34.3.bin';script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.pending');assert not out.exists()and not pending.exists();rows=[]
 with pending.open('wb')as stream:
  stream.write(bytes(96))
  for k,e in prior.items():
   raw=script.read_bytes()if k==key else read_resource(base,e);stream.write(bytes((-stream.tell())%4));off=stream.tell();stream.write(raw);rows.append((k,off,len(raw)))
  stream.write(bytes((-stream.tell())%4));off=stream.tell();index=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);stream.write(index);h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for p,n in [(36,len(rows)),(44,len(index)),(60,3),(64,off)]:struct.pack_into('<I',h,p,n)
  stream.seek(0);stream.write(h)
 actual={e[:3]:e for e in read_index(pending)};assert set(actual)==set(prior);locales=0
 for k,e in actual.items():
  expected=script.read_bytes()if k==key else read_resource(base,prior[k]);assert read_resource(pending,e)==expected
  if k[0]==0x220557da:locales+=1
 assert locales==23;proofs();pending.rename(out)
 for name in ['Elanvr_OpenForBusiness.dll','compile_manifest.json']:shutil.copyfile(B/'build'/name,O/name)
 for name in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/name,O/'tests'/name)
 for rel,h in c['sources'].items():dest=O/'sources'/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/rel,dest);assert sha(dest)==h
 shutil.copyfile(B/'docs/MASCOTAS_PEQUENAS_0_34_3.md',O/'candidate/LEEME.md')
 dump(O/'candidate/manifest.json',dict(status='PASS',version=VERSION,assembly_version=VERSION+'.0',assembly_sha256=c['assembly_sha256'],package_sha256=sha(out),baseline_version='0.34.2',baseline_sha256=BASEHASH,installed_baseline_sha256=BASEHASH,sources=218,resources=5575,changed_existing_resources=1,added_resources=0,unchanged_resources=5574,locale_tables=23,regression_suites=59,focused_reports=1,verification_report=str(O/'tests/focused.json'),verification_sha256=sha(O/'tests/focused.json'),regression_report=str(O/'tests/ticket_0_21_2_tests.json'),regression_report_sha256=sha(O/'tests/ticket_0_21_2_tests.json'),native_game_tested=False,saves_changed=False,patches=[dict(type=key[0],group=key[1],instance=key[2],file=script.name,size=script.stat().st_size,sha256=sha(script))]));print('PASS:S3SA only;5574 unchanged resources;23STBL and every CLIP/JAZZ preserved')
if __name__=='__main__':main()
