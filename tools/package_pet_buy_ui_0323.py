"""Frozen 0.32.3 repair overlay; preserve all other 0.32.0 resource bytes."""
from pathlib import Path
import sys,json,hashlib,struct,subprocess,shutil,argparse,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools'),str(B/'tests')]
from dbpf import read_index,read_resource
from package_mod import script_resource
import verify_ticket_0_21_2 as regression
O=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3');VERSION='0.32.3';BASEHASH='6e7bf93416e15e32102c0b960cdf50e947fb1419376e35837cdd503b52f1f73d'
CHANGED={'Bootstrap.cs','PetSelectionDialog.cs','ClothingSimPreview.cs','PetOwnership.cs','PetShop.cs','OFBLocalization.cs'}
FOCUSED=[('tools/verify_pet_arrival_0323.py','tests/spawn/verification.json'),('tools/verify_pet_customization_0323.py','tests/customization/verification.json'),('tools/verify_pet_buyer_ui_0323.py','tests/buyer_ui/verification.json'),('tools/verify_pet_buy_localization_0323.py','tests/localization/verification.json'),('tools/verify_pet_fur_resource_contract_0323.py','research/marking_names/fur_resource_contract.json')]

def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,value):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(value,indent=2,ensure_ascii=False),encoding='utf8')
def compile_proof():
 c=load(B/'build/compile_manifest.json');assert c['version']==VERSION+'.0'and len(c['sources'])==202
 assert c['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 assert all(sha(B/p)==h for p,h in c['sources'].items())
 old=load(O/'baseline/compile_manifest.json')['sources'];assert set(old)==set(c['sources'])
 changed={Path(p).name for p,h in c['sources'].items()if h!=old[p]};assert changed==CHANGED,changed
 # Keep the accepted human renderer and private merchant selector intact.
 paths={Path(p).name:p for p in c['sources']}
 preview=(B/paths['ClothingSimPreview.cs']).read_text(encoding='utf8');before=(O/'baseline'/paths['ClothingSimPreview.cs']).read_text(encoding='utf8')
 a=preview.index('  // The imported pet camera widget');z=preview.index('  public void Camera(int mode)',a);assert preview[:a]+preview[z:]==before
 selector=(B/paths['PetSelectionDialog.cs']).read_text(encoding='utf8');prior=(O/'baseline'/paths['PetSelectionDialog.cs']).read_text(encoding='utf8');marker=' public sealed class PetBreedDialog:';assert selector[selector.index(marker):]==prior[prior.index(marker):]
 return c
def gate_proof():
 m=load(B/'build/ticket_0_21_2_stamp.json');rows=load(B/'build/ticket_0_21_2_tests.json')
 assert m['status']=='PASS'and m['test_suites']==len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert m['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')and m['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')and m['inputs']==regression.inputs()
 return m
def inputs():
 c=compile_proof();paths={B/'build/compile_manifest.json',B/'build/Elanvr_OpenForBusiness.dll',B/'docs/PET_BUY_UI_0_32_3.md',O/'ui/manifest.json',O/'ui/contract.json',O/'localization_manifest.json',O/'key_manifest.json'}|{B/p for p in c['sources']}
 paths.update((B/'tools').glob('*0323*'));paths.update((B/'tests').glob('*0323*'));paths.update((B/'resources/localization').rglob('*.json'))
 for manifest,folder in [(O/'ui/manifest.json',O/'ui'),(O/'localization_manifest.json',O)]:paths.update(folder/r['file']for r in load(manifest)['resources'])
 return {str(p.resolve()):sha(p)for p in sorted(paths,key=str)if p.is_file()}

def focused():
 compile_proof();gate_proof();before=inputs();runs=[];reports={}
 for tool,report in FOCUSED:
  r=subprocess.run([sys.executable,str(B/tool)],cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace');runs.append(dict(tool=tool,exit_code=r.returncode,stdout=r.stdout,stderr=r.stderr));assert r.returncode==0,(tool,r.stdout,r.stderr)
  path=O/report;assert load(path)['status']=='PASS';reports[str(path)]=sha(path)
 assert inputs()==before;gate_proof();dump(O/'tests/release_verification.json',dict(status='PASS',version=VERSION,assembly_sha256=compile_proof()['assembly_sha256'],inputs=before,runs=runs,reports=reports,native_game_tested=False))
 print('PASS: five frozen focused repair suites; native TS3 rendering/performance pending.')
def focused_proof():
 m=load(O/'tests/release_verification.json');assert m['status']=='PASS'and m['inputs']==inputs()and m['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 assert all(sha(p)==h for p,h in m['reports'].items());return m
def package():
 c=compile_proof();gate_proof();focused_proof();base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH
 entries=read_index(base);original={e[:3]:e for e in entries};assert len(entries)==len(original)==4850
 patches={}
 for manifest,folder in [(O/'ui/manifest.json',O/'ui'),(O/'localization_manifest.json',O)]:
  for r in load(manifest)['resources']:
   k=tuple(r[n]for n in ['type','group','instance']);p=folder/r['file'];assert k not in patches and sha(p)==r['sha256'];patches[k]=p
 scriptkey,=[k for k in original if k[0]==0x073faa07];script=O/'Script_0.32.3.bin';script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches[scriptkey]=script
 added=set(patches)-set(original);replaced=set(patches)&set(original);assert len(replaced)==25 and len(added)==len(load(O/'ui/manifest.json')['resources'])-1
 assert sum(k[0]==0x220557da for k in replaced)==23 and all(k[0]==0x2f7d0004 for k in added)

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
 actual={e[:3]:e for e in read_index(pending)};assert len(actual)==4850+len(added) and set(actual)==set(original)|added
 for k,e in actual.items():assert read_resource(pending,e)==(patches[k].read_bytes()if k in patches else read_resource(base,original[k])),k
 compile_proof();gate_proof();focused_proof();pending.rename(output)
 for rel,h in c['sources'].items():
  dest=O/'sources'/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/rel,dest);assert sha(dest)==h
 for name in ['compile_manifest.json','Elanvr_OpenForBusiness.dll']:shutil.copyfile(B/'build'/name,O/name)
 for name in ['ticket_0_21_2_stamp.json','ticket_0_21_2_tests.json']:shutil.copyfile(B/'build'/name,O/'tests'/name)
 proof=O/'tests/release_verification.json';gate=O/'tests/ticket_0_21_2_tests.json'
 m=dict(version=VERSION,status='PASS',assembly_version=VERSION+'.0',assembly_sha256=c['assembly_sha256'],package_sha256=sha(output),baseline_sha256=BASEHASH,sources=202,resources=4850+len(added),changed_existing_resources=25,added_resources=len(added),unchanged_resources=4825,locale_tables_preserved=23,locale_tables_extended=23,regression_suites=59,focused_suites=5,changed_sources=sorted(CHANGED),verification_report=str(proof),verification_sha256=sha(proof),regression_report=str(gate),regression_report_sha256=sha(gate),native_game_tested=False,saves_changed=False,patches=[dict(type=k[0],group=k[1],instance=k[2],file=p.relative_to(O).as_posix(),size=p.stat().st_size,sha256=sha(p))for k,p in patches.items()])
 dump(O/'candidate/manifest.json',m);shutil.copyfile(B/'docs/PET_BUY_UI_0_32_3.md',O/'candidate/LEEME.md');print('PASS:0.32.3 integrated candidate;',4850+len(added),'resources;4825 original resources unchanged;23 additive locale tables.')
if __name__=='__main__':
 parser=argparse.ArgumentParser();parser.add_argument('--verify',action='store_true');args=parser.parse_args();focused()if args.verify else package()
