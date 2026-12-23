"""Frozen compatibility overlay over the exact accepted 0.32.3 package."""
from pathlib import Path
import sys,json,struct,shutil,argparse,subprocess,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from prepare_compat_0324 import O,BASEHASH,sha,dump
from dbpf import read_index,read_resource
from package_mod import script_resource
import verify_ticket_0_21_2 as regression
VERSION='0.32.4'
CHANGED=set('AwningMarker AwningToolUI BadgeHeadlines BadgeSkillsPanel Bootstrap BusinessDialog BusinessHud BusinessPerksDialog BusinessUniformDialog BusinessUseRules ClothingCollectionDialog CustomerLoyaltyHeadlines PetPriceDialog PetSelectionDialog RestaurantMenuDialog SaleUse SalonAppearanceDialog TicketPriceDialog UiFontGuard'.split())
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def compile_proof():
 m=load(B/'build/compile_manifest.json');assert m['version']==VERSION+'.0'and len(m['sources'])==202
 assert sha(B/'build/Elanvr_OpenForBusiness.dll')==m['assembly_sha256']and all(sha(B/p)==h for p,h in m['sources'].items())
 prior=load(O/'baseline/compile_manifest.json')['sources'];assert set(prior)==set(m['sources'])
 changed={Path(p).stem for p,h in m['sources'].items()if h!=prior[p]};assert changed==CHANGED,changed
 return m
def gate_proof():
 m=load(B/'build/ticket_0_21_2_stamp.json');rows=load(B/'build/ticket_0_21_2_tests.json')
 assert m['status']=='PASS'and m['test_suites']==len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert m['inputs']==regression.inputs()and m['assembly_sha256']==compile_proof()['assembly_sha256']and m['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json');return m
def inputs():
 c=compile_proof();paths={B/p for p in c['sources']}|{B/'build/compile_manifest.json',B/'build/Elanvr_OpenForBusiness.dll',O/'ui/manifest.json',B/'docs/COMPATIBILIDAD_0_32_4.md'}
 paths.update((B/'tools').glob('*0324*'));paths.update((B/'tests').glob('*0324*'))
 paths.update(B/'tests'/p for p in ['SaleUseNativeBoundary.cs','SaleUseTests.cs','BusinessUseRulesTests.cs','ClothingUiNativeDoubles.cs','AwningRuntimeBoundary.cs'])
 paths.update(O/r['file']for r in load(O/'ui/manifest.json')['resources']);paths.add(O/'third_party/S3DBG_CatalogueLagMemoryLeakFix_min.package')
 return {str(p.resolve()):sha(p)for p in sorted(paths,key=str)if p.is_file()}
def focused():
 compile_proof();gate_proof();before=inputs();r=subprocess.run([sys.executable,str(B/'tools/verify_compat_0324.py')],cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace');assert r.returncode==0,(r.stdout,r.stderr)
 assert inputs()==before;gate_proof();reports={str(p):sha(p)for p in [O/'tests/compat_verification.json',O/'tests/geometry/verification.json',O/'tests/guards/verification.json',O/'tests/resources.json']};assert all(load(p)['status']=='PASS'for p in reports)
 dump(O/'tests/release_verification.json',dict(status='PASS',version=VERSION,inputs=before,assembly_sha256=compile_proof()['assembly_sha256'],reports=reports,stdout=r.stdout,native_game_tested=False));print(r.stdout)
def focused_proof():
 m=load(O/'tests/release_verification.json');assert m['status']=='PASS'and m['inputs']==inputs()and all(sha(p)==h for p,h in m['reports'].items());return m
def package():
 c=compile_proof();gate_proof();focused_proof();base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH;entries=read_index(base);prior={e[:3]:e for e in entries};assert len(prior)==5102
 ui=load(O/'ui/manifest.json');removed={tuple(r[k]for k in ['type','group','instance'])for r in ui['removed']};patches={tuple(r[k]for k in ['type','group','instance']):O/r['file']for r in ui['resources']}
 key,=[k for k in prior if k[0]==0x073faa07];script=O/'Script_0.32.4.bin';script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches[key]=script
 assert len(removed)==8 and len(patches)==7 and set(patches)<=set(prior)and not removed&set(patches)
 out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';out.parent.mkdir(exist_ok=True);assert not out.exists();pending=out.with_suffix('.pending');assert not pending.exists();rows=[]
 with pending.open('wb')as f:
  f.write(bytes(96))
  for e in entries:
   k=e[:3]
   if k in removed:continue
   raw=patches[k].read_bytes()if k in patches else read_resource(base,e);f.write(bytes((-f.tell())%4));offset=f.tell();f.write(raw);rows.append((k,offset,len(raw)))
  f.write(bytes((-f.tell())%4));offset=f.tell();index=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);f.write(index);h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for p,n in [(36,len(rows)),(44,len(index)),(60,3),(64,offset)]:struct.pack_into('<I',h,p,n)
  f.seek(0);f.write(h)
 actual={e[:3]:e for e in read_index(pending)};assert len(actual)==5094 and set(actual)==set(prior)-removed
 for k,e in actual.items():assert read_resource(pending,e)==(patches[k].read_bytes()if k in patches else read_resource(base,prior[k])),k
 assert all(k[0]!=0x025c90a6 for k in actual)and sum(k[0]==0x220557da for k in actual)==23
 compile_proof();gate_proof();focused_proof();pending.rename(out)
 for rel,h in c['sources'].items():
  dest=O/'sources'/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/rel,dest);assert sha(dest)==h
 for name in ['compile_manifest.json','Elanvr_OpenForBusiness.dll']:shutil.copyfile(B/'build'/name,O/name)
 for name in ['ticket_0_21_2_stamp.json','ticket_0_21_2_tests.json']:shutil.copyfile(B/'build'/name,O/'tests'/name)
 proof=O/'tests/release_verification.json';gate=O/'tests/ticket_0_21_2_tests.json'
 m=dict(status='PASS',version=VERSION,assembly_version=VERSION+'.0',assembly_sha256=c['assembly_sha256'],package_sha256=sha(out),baseline_sha256=BASEHASH,sources=202,resources=5094,changed_existing_resources=7,removed_resources=ui['removed'],unchanged_resources=5087,locale_tables_preserved=23,regression_suites=59,focused_suites=1,changed_sources=sorted(CHANGED),verification_report=str(proof),verification_sha256=sha(proof),regression_report=str(gate),regression_report_sha256=sha(gate),native_game_tested=False,saves_changed=False,catalogue_failure_reproduced=False,patches=[dict(type=k[0],group=k[1],instance=k[2],file=p.relative_to(O).as_posix(),size=p.stat().st_size,sha256=sha(p))for k,p in patches.items()])
 dump(O/'candidate/manifest.json',m);shutil.copyfile(B/'docs/COMPATIBILIDAD_0_32_4.md',O/'candidate/LEEME.md');print('PASS: compatibility candidate;5094resources;5087 byte-identical,23 STBL unchanged;8 global font resources removed.')
if __name__=='__main__':
 parser=argparse.ArgumentParser();parser.add_argument('--verify',action='store_true');args=parser.parse_args();focused()if args.verify else package()
