"""Frozen 0.32.2 repair overlay; preserve all other 0.32.0 resource bytes."""
from pathlib import Path
import sys,json,hashlib,struct,subprocess,shutil,argparse,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools'),str(B/'tests')]
from dbpf import read_index,read_resource
from package_mod import script_resource
import verify_ticket_0_21_2 as regression
O=Path('D:/TS3_Modding_Build/OFB/pet_resume_0_32_2');VERSION='0.32.2';BASEHASH='e0076a3071ef7fabe8e4d4f9e4dca42fec2514e95d1eb0049d19fcf3e7ceaa1b'
CHANGED={'Bootstrap.cs','CustomerBehaviour.cs','CustomerWindowShopping.cs','RetailConsideration.cs','BusinessSocial.cs','PetShop.cs','PetShopInteraction.cs','OFBDebug.cs'}
FOCUSED=[('tools/verify_pet_policy_0322.py','tests/checkout/verification.json'),('tools/verify_pet_flow_0322.py','tests/flow/verification.json'),('tools/verify_pet_dispatch_0322.py','tests/dispatch/verification.json')]

def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,value):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(value,indent=2,ensure_ascii=False),encoding='utf8')
def compile_proof():
 c=load(B/'build/compile_manifest.json');assert c['version']==VERSION+'.0'and len(c['sources'])==202
 assert c['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 assert all(sha(B/p)==h for p,h in c['sources'].items())
 old=load(O/'baseline/compile_manifest.json')['sources'];assert set(old)==set(c['sources'])
 changed={Path(p).name for p,h in c['sources'].items()if h!=old[p]};assert changed==CHANGED,changed
 return c
def gate_proof():
 m=load(B/'build/ticket_0_21_2_stamp.json');rows=load(B/'build/ticket_0_21_2_tests.json')
 assert m['status']=='PASS'and m['test_suites']==len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert m['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')and m['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')and m['inputs']==regression.inputs()
 return m
def inputs():
 c=compile_proof();paths={B/'build/compile_manifest.json',B/'build/Elanvr_OpenForBusiness.dll',O/'GlobalFunctions.cs',B/'tests/PetCheckoutTests0321.cs',B/'tests/RetailConsiderationBoundary0301.cs',B/'tests/RetailConsiderationTests0301.cs',B/'docs/PET_PURCHASES_0_32_2.md'}|{B/p for p in c['sources']}
 paths.update((B/'tools').glob('*0322*'));paths.update((B/'tests').glob('*0322*'))
 return {str(p.resolve()):sha(p)for p in sorted(paths,key=str)if p.is_file()}

def focused():
 compile_proof();gate_proof();before=inputs();runs=[];reports={}
 for tool,report in FOCUSED:
  r=subprocess.run([sys.executable,str(B/tool)],cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace');runs.append(dict(tool=tool,exit_code=r.returncode,stdout=r.stdout,stderr=r.stderr));assert r.returncode==0,(tool,r.stdout,r.stderr)
  path=O/report;assert load(path)['status']=='PASS';reports[str(path)]=sha(path)
 assert inputs()==before;gate_proof();dump(O/'tests/release_verification.json',dict(status='PASS',version=VERSION,assembly_sha256=compile_proof()['assembly_sha256'],inputs=before,runs=runs,reports=reports,native_game_tested=False))
 print('PASS: three frozen focused repair suites; native TS3 rendering/performance pending.')
def focused_proof():
 m=load(O/'tests/release_verification.json');assert m['status']=='PASS'and m['inputs']==inputs()and m['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 assert all(sha(p)==h for p,h in m['reports'].items());return m
def package():
 c=compile_proof();gate_proof();focused_proof();base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH
 entries=read_index(base);original={e[:3]:e for e in entries};assert len(entries)==len(original)==4850
 patches={}
 scriptkey,=[k for k in original if k[0]==0x073faa07];script=O/'Script_0.32.2.bin';script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches[scriptkey]=script
 added=set();replaced=set(patches);assert len(replaced)==1

 output=O/'candidate/Elanvr_OpenForBusiness_TS3.package';output.parent.mkdir(exist_ok=True);assert not output.exists(),'Retain already reviewed candidate'
 pending=output.with_suffix('.pending');assert not pending.exists();rows=[]
 with pending.open('wb')as f:
  f.write(bytes(96))
  for k in list(original)+sorted(added):
   raw=patches[k].read_bytes()if k in patches else read_resource(base,original[k]);f.write(bytes((-f.tell())%4));offset=f.tell();f.write(raw);rows.append((k,offset,len(raw)))
  f.write(bytes((-f.tell())%4));offset=f.tell();index=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);f.write(index)
  h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for pos,val in [(36,len(rows)),(44,len(index)),(60,3),(64,offset)]:struct.pack_into('<I',h,pos,val)
  f.seek(0);f.write(h)
 actual={e[:3]:e for e in read_index(pending)};assert len(actual)==4850 and set(actual)==set(original)|added
 for k,e in actual.items():assert read_resource(pending,e)==(patches[k].read_bytes()if k in patches else read_resource(base,original[k])),k
 compile_proof();gate_proof();focused_proof();pending.rename(output)
 for rel,h in c['sources'].items():
  dest=O/'sources'/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/rel,dest);assert sha(dest)==h
 for name in ['compile_manifest.json','Elanvr_OpenForBusiness.dll']:shutil.copyfile(B/'build'/name,O/name)
 for name in ['ticket_0_21_2_stamp.json','ticket_0_21_2_tests.json']:shutil.copyfile(B/'build'/name,O/'tests'/name)
 proof=O/'tests/release_verification.json';gate=O/'tests/ticket_0_21_2_tests.json'
 m=dict(version=VERSION,status='PASS',assembly_version=VERSION+'.0',assembly_sha256=c['assembly_sha256'],package_sha256=sha(output),baseline_sha256=BASEHASH,sources=202,resources=4850,changed_existing_resources=1,added_resources=0,unchanged_resources=4849,locale_tables_preserved=23,regression_suites=59,focused_suites=3,changed_sources=sorted(CHANGED),verification_report=str(proof),verification_sha256=sha(proof),regression_report=str(gate),regression_report_sha256=sha(gate),native_game_tested=False,saves_changed=False,patches=[dict(type=k[0],group=k[1],instance=k[2],file=p.relative_to(O).as_posix(),size=p.stat().st_size,sha256=sha(p))for k,p in patches.items()])
 dump(O/'candidate/manifest.json',m);shutil.copyfile(B/'docs/PET_PURCHASES_0_32_2.md',O/'candidate/LEEME.md');print('PASS:0.32.2 candidate,4850 resources;4849 original resources and23STBL byte-identical.')
if __name__=='__main__':
 parser=argparse.ArgumentParser();parser.add_argument('--verify',action='store_true');args=parser.parse_args();focused()if args.verify else package()
