"""Verified additive direct-hiring/menu/marker release over immutable0.33.6."""
from pathlib import Path
import sys,json,hashlib,subprocess,struct,shutil,argparse
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
import verify_ticket_0_21_2 as regression
O=Path('D:/TS3_Modding_Build/OFB/direct_business_0_33_7');VERSION='0.33.7';BASEHASH='0ab4e3fcc2afc5a23d44f1653d9109beb266c0c4e7b00ad1542ccc859be506b7'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf8')
def compile_proof():
 m=load(B/'build/compile_manifest.json');assert m['version']==VERSION+'.0'and len(m['sources'])==210 and m['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')and all(sha(B/p)==h for p,h in m['sources'].items());old=load(O/'baseline/compile_manifest.json')['sources'];assert len(old)==209 and set(old)<set(m['sources'])and {Path(p).stem for p in set(m['sources'])-set(old)}=={'EmployeeHire'};changed={Path(p).stem for p,h in m['sources'].items()if old.get(p)!=h};assert changed==set('Bootstrap BusinessDialog BusinessUI EmployeeHire EmployeeMarkers EmployeeRecruitment Interactions OFBLocalization PetPriceDialog PetShopInteraction TicketPriceRules'.split()),changed;return m
def gate_proof():
 m=load(B/'build/ticket_0_21_2_stamp.json');rows=load(B/'build/ticket_0_21_2_tests.json');assert m['status']=='PASS'and m['test_suites']==len(rows)==59 and all(r['exit_code']==0 for r in rows);assert m['inputs']==regression.inputs()and m['assembly_sha256']==compile_proof()['assembly_sha256']and m['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json');return m
def inputs():
 m=compile_proof();paths={B/p for p in m['sources']}|{B/'build/compile_manifest.json',B/'build/Elanvr_OpenForBusiness.dll',B/'docs/CONTRATAR_MERCANCIA_INDICADORES_0_33_7.md',B/'tests/EmployeeSphereTests.cs',B/'tests/HiringNativeBoundary.cs',B/'tests/HiringCareerTests.cs',B/'tests/run_hiring_career_tests.py',B/'tests/BootstrapTests.cs',B/'tools/build_rally_pose_0336.py',B/'tools/build_trade_animations.py',B/'tools/animation_retarget.py',B/'tools/ts2_anim.py',O/'scene/manifest.json',O/'localization_manifest.json'}
 paths.update((B/'tools').glob('*0337*'));paths.update((B/'tests').glob('*0337*'));paths.update((B/'resources/localization/locales').glob('*.json'));paths.add(B/'resources/localization/catalog.json');paths.update((O/'research').glob('*'));paths.update((O/'research/scene').glob('*'));paths.update(O/'scene'/r['file']for r in load(O/'scene/manifest.json')['resources']);paths.update(O/r['file']for r in load(O/'localization_manifest.json')['resources']);return {str(p.resolve()):sha(p)for p in sorted(paths,key=str)if p.is_file()}
def focused():
 before=inputs();r=subprocess.run([sys.executable,str(B/'tools/verify_direct_business_0337.py')],cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace');assert r.returncode==0,r.stdout+r.stderr;assert inputs()==before;proof=load(O/'tests/focused_verification.json');assert proof['status']=='PASS'and len(proof['reports'])==5 and all(sha(p)==h for p,h in proof['reports'].items());reports=dict(proof['reports']);reports[str(O/'tests/focused_verification.json')]=sha(O/'tests/focused_verification.json');dump(O/'tests/release_verification.json',dict(status='PASS',version=VERSION,assembly_sha256=compile_proof()['assembly_sha256'],inputs=before,reports=reports,native_game_tested=False));print(r.stdout)
def focused_proof():
 m=load(O/'tests/release_verification.json');assert m['status']=='PASS'and m['inputs']==inputs()and all(sha(p)==h for p,h in m['reports'].items());return m
def package():
 c=compile_proof();gate_proof();focused_proof();base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH==load(O/'baseline/manifest.json')['package_sha256'];entries=read_index(base);prior={e[:3]:e for e in entries};assert len(prior)==5122;patches={};key,=[k for k in prior if k[0]==0x073faa07];p=O/'Script_0.33.7.bin';p.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches[key]=p
 for r in load(O/'localization_manifest.json')['resources']:patches[r['type'],r['group'],r['instance']]=O/r['file']
 for r in load(O/'scene/manifest.json')['resources']:patches[r['type'],r['group'],r['instance']]=O/'scene'/r['file']
 assert len(patches)==30 and len(set(patches)&set(prior))==24 and len(set(patches)-set(prior))==6;out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.pending');assert not out.exists()and not pending.exists();rows=[]
 with pending.open('wb')as f:
  f.write(bytes(96))
  for k in list(prior)+sorted(set(patches)-set(prior)):
   raw=patches[k].read_bytes()if k in patches else read_resource(base,prior[k]);f.write(bytes((-f.tell())%4));offset=f.tell();f.write(raw);rows.append((k,offset,len(raw)))
  f.write(bytes((-f.tell())%4));offset=f.tell();index=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);f.write(index);h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for p,n in [(36,len(rows)),(44,len(index)),(60,3),(64,offset)]:struct.pack_into('<I',h,p,n)
  f.seek(0);f.write(h)
 actual={e[:3]:e for e in read_index(pending)};assert len(actual)==5128 and set(actual)==set(prior)|set(patches)
 for k,e in actual.items():assert read_resource(pending,e)==(patches[k].read_bytes()if k in patches else read_resource(base,prior[k])),k
 compile_proof();gate_proof();focused_proof();pending.rename(out)
 for rel,h in c['sources'].items():
  dest=O/'sources'/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/rel,dest);assert sha(dest)==h
 for name in ['compile_manifest.json','Elanvr_OpenForBusiness.dll']:shutil.copyfile(B/'build'/name,O/name)
 for name in ['ticket_0_21_2_stamp.json','ticket_0_21_2_tests.json']:shutil.copyfile(B/'build'/name,O/'tests'/name)
 proof=O/'tests/release_verification.json';gate=O/'tests/ticket_0_21_2_tests.json';dump(O/'candidate/manifest.json',dict(status='PASS',version=VERSION,assembly_version=VERSION+'.0',assembly_sha256=c['assembly_sha256'],package_sha256=sha(out),baseline_sha256=BASEHASH,installed_baseline_sha256=BASEHASH,baseline_version='0.33.6',sources=210,resources=5128,changed_existing_resources=24,added_resources=6,unchanged_resources=5098,locale_tables=23,regression_suites=59,focused_suites=5,verification_report=str(proof),verification_sha256=sha(proof),regression_report=str(gate),regression_report_sha256=sha(gate),native_game_tested=False,saves_changed=False,patches=[dict(type=k[0],group=k[1],instance=k[2],file=p.relative_to(O).as_posix(),size=p.stat().st_size,sha256=sha(p))for k,p in patches.items()]));shutil.copyfile(B/'docs/CONTRATAR_MERCANCIA_INDICADORES_0_33_7.md',O/'candidate/LEEME.md');print('PASS:5128 resources;S3SA+23STBL replaced;4CLIP+2JAZZ added;5098 old resources unchanged.')
if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('--verify',action='store_true');a=p.parse_args();focused()if a.verify else package()
