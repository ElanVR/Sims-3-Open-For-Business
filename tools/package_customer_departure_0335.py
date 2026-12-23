"""Frozen 0.33.5 departure-policy overlay on the accepted 0.33.4 resource set."""
from pathlib import Path
import sys,json,struct,shutil,subprocess,argparse,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
import verify_ticket_0_21_2 as regression
O=Path('D:/TS3_Modding_Build/OFB/customer_departure_0_33_5');VERSION='0.33.5';BASEHASH='7a46f1d4b1b250d57ce939a975b78b1cad7067db916ed7521b3330aa17b947e8'
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf8')
def compile_proof():
 m=load(B/'build/compile_manifest.json');assert m['version']==VERSION+'.0'and len(m['sources'])==209
 assert sha(B/'build/Elanvr_OpenForBusiness.dll')==m['assembly_sha256']and all(sha(B/p)==h for p,h in m['sources'].items())
 old=load(O/'baseline/compile_manifest.json')['sources'];assert len(old)==208 and set(old)<set(m['sources'])
 return m
def gate_proof():
 m=load(B/'build/ticket_0_21_2_stamp.json');rows=load(B/'build/ticket_0_21_2_tests.json');assert m['status']=='PASS'and m['test_suites']==len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert m['inputs']==regression.inputs()and m['assembly_sha256']==compile_proof()['assembly_sha256']and m['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json');return m
def inputs():
 m=compile_proof();paths={B/p for p in m['sources']}|{B/'build/compile_manifest.json',B/'build/Elanvr_OpenForBusiness.dll',B/'docs/SALIDA_CLIENTES_0_33_5.md',B/'tests/run_tests.py',B/'tools/verify_perks_bags_0332.py',B/'build/SocialInteractionB_native.cs',B/'research/customer_audit/NativeInteractionQueue.cs',B/'tests/CustomerRuntimeTests.cs',B/'tests/ClothingCarryRecoveryTests.cs',B/'tests/ShoppingBagPostureTests.cs',B/'tests/BusinessSocialFlowTests.cs',B/'tests/run_perks_runtime_0330.py',B/'tests/PerksRuntimeTests0330.cs',B/'tests/PerkNativeBoundary0330.cs'}
 paths.update((B/'tools').glob('*0335*'));paths.update((B/'tests').glob('*0335*'));paths.update((O/'session').glob('*.json'))
 return {str(p.resolve()):sha(p)for p in sorted(paths,key=str)if p.is_file()}

def focused():
 compile_proof();before=inputs();r=subprocess.run([sys.executable,str(B/'tools/verify_customer_departure_0335.py')],cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace');assert r.returncode==0,(r.stdout,r.stderr);assert before==inputs()
 proof=load(O/'tests/focused_verification.json');assert proof['status']=='PASS'and all(sha(p)==h for p,h in proof['reports'].items())
 reports=dict(proof['reports']);reports[str(O/'tests/focused_verification.json')]=sha(O/'tests/focused_verification.json')
 dump(O/'tests/release_verification.json',dict(status='PASS',version=VERSION,inputs=before,assembly_sha256=compile_proof()['assembly_sha256'],reports=reports,native_game_tested=False));print(r.stdout)
def focused_proof():
 m=load(O/'tests/release_verification.json');assert m['status']=='PASS'and m['inputs']==inputs()and all(sha(p)==h for p,h in m['reports'].items());return m
def package():
 c=compile_proof();gate_proof();focused_proof();base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH;entries=read_index(base);prior={e[:3]:e for e in entries};assert len(prior)==5122
 patches={}
 key,=[k for k in prior if k[0]==0x073faa07];script=O/'Script_0.33.5.bin';script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches[key]=script
 assert len(patches)==1 and set(patches)<=set(prior)and sum(k[0]==0x220557da for k in prior)==23
 out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';out.parent.mkdir(exist_ok=True);assert not out.exists();pending=out.with_suffix('.pending');assert not pending.exists();rows=[]
 with pending.open('wb')as f:
  f.write(bytes(96))
  for e in entries:
   k=e[:3];raw=patches[k].read_bytes()if k in patches else read_resource(base,e);f.write(bytes((-f.tell())%4));offset=f.tell();f.write(raw);rows.append((k,offset,len(raw)))
  f.write(bytes((-f.tell())%4));offset=f.tell();index=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);f.write(index);h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for p,n in [(36,len(rows)),(44,len(index)),(60,3),(64,offset)]:struct.pack_into('<I',h,p,n)
  f.seek(0);f.write(h)
 actual={e[:3]:e for e in read_index(pending)};assert set(actual)==set(prior)
 for k,e in actual.items():assert read_resource(pending,e)==(patches[k].read_bytes()if k in patches else read_resource(base,prior[k])),k
 assert all(k[0]!=0x025c90a6 for k in actual)
 compile_proof();gate_proof();focused_proof();pending.rename(out)
 for rel,h in c['sources'].items():
  dest=O/'sources'/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/rel,dest);assert sha(dest)==h
 for name in ['compile_manifest.json','Elanvr_OpenForBusiness.dll']:shutil.copyfile(B/'build'/name,O/name)
 for name in ['ticket_0_21_2_stamp.json','ticket_0_21_2_tests.json']:shutil.copyfile(B/'build'/name,O/'tests'/name)
 proof=O/'tests/release_verification.json';gate=O/'tests/ticket_0_21_2_tests.json'
 dump(O/'candidate/manifest.json',dict(status='PASS',version=VERSION,assembly_version=VERSION+'.0',assembly_sha256=c['assembly_sha256'],package_sha256=sha(out),baseline_sha256=BASEHASH,sources=209,resources=5122,changed_existing_resources=1,unchanged_resources=5121,locale_tables=23,regression_suites=59,focused_suites=3,verification_report=str(proof),verification_sha256=sha(proof),regression_report=str(gate),regression_report_sha256=sha(gate),native_game_tested=False,saves_changed=False,patches=[dict(type=k[0],group=k[1],instance=k[2],file=p.relative_to(O).as_posix(),size=p.stat().st_size,sha256=sha(p))for k,p in patches.items()]))
 shutil.copyfile(B/'docs/SALIDA_CLIENTES_0_33_5.md',O/'candidate/LEEME.md');print('PASS:5122 resources, S3SA updated; all23STBL preserved,5121 byte-identical; no save changed.')
if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('--verify',action='store_true');a=p.parse_args();focused()if a.verify else package()
