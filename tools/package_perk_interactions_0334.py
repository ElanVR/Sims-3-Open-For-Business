"""Frozen additive overlay: original perk scenes, lesson runtime and localized captions."""
from pathlib import Path
import sys,json,hashlib,subprocess,struct,shutil,argparse
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
import verify_ticket_0_21_2 as regression
O=Path('D:/TS3_Modding_Build/OFB/perk_interactions_0_33_4');VERSION='0.33.4';BASEHASH='019e14ddae94a45b45fd894c67f1212b4f2f68823c5e87d0b25357f86ca2e5f4'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf8')
def compile_proof():
 m=load(B/'build/compile_manifest.json');assert m['version']==VERSION+'.0'and len(m['sources'])==208;assert m['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')and all(sha(B/p)==h for p,h in m['sources'].items());old=load(O/'baseline/compile_manifest.json')['sources'];assert len(old)==206 and set(old)<=set(m['sources'])
 changed={Path(p).stem for p,h in m['sources'].items()if old.get(p)!=h};assert changed==set('Bootstrap BusinessInfluence BusinessModel BusinessPerkInteractions BusinessPerkLesson BusinessPerkRallyScene BusinessPerkRuntime BusinessSocial CustomerBehaviour CustomerRules OFBDebug OFBLocalization'.split()),changed;return m
def gate_proof():
 m=load(B/'build/ticket_0_21_2_stamp.json');rows=load(B/'build/ticket_0_21_2_tests.json');assert m['status']=='PASS'and m['test_suites']==len(rows)==59 and all(r['exit_code']==0 for r in rows);assert m['inputs']==regression.inputs()and m['assembly_sha256']==compile_proof()['assembly_sha256']and m['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json');return m
def inputs():
 m=compile_proof();paths={B/p for p in m['sources']}|{B/'build/compile_manifest.json',B/'build/Elanvr_OpenForBusiness.dll',B/'docs/INTERACCIONES_EXTRAS_0_33_4.md',O/'localization_manifest.json',O/'scene/manifest.json',O/'research/scene/assets.json',B/'tests/PerkNativeBoundary0330.cs',B/'tests/PerksRuntimeTests0330.cs',B/'tests/run_perks_runtime_0330.py',B/'tools/verify_perks_bags_0332.py',B/'tools/verify_social_sync_0333.py',B/'tests/SalesRetestTests0333.cs'}
 paths.update((B/'tools').glob('*0334*'));paths.update((B/'tests').glob('*0334*'));paths.update((B/'resources/localization/locales').glob('*.json'));paths.add(B/'resources/localization/catalog.json')
 paths.update(O/'scene'/r['file']for r in load(O/'scene/manifest.json')['resources']);paths.update(O/r['file']for r in load(O/'localization_manifest.json')['resources']);paths.update(O/'research/scene'/r['file']for r in load(O/'research/scene/assets.json'))
 return {str(p.resolve()):sha(p)for p in sorted(paths,key=str)if p.is_file()}
def focused():
 before=inputs();r=subprocess.run([sys.executable,str(B/'tools/verify_perk_interactions_0334.py')],cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace');assert r.returncode==0,r.stdout+r.stderr;assert inputs()==before;proof=load(O/'tests/focused_verification.json');assert proof['status']=='PASS'and all(sha(p)==h for p,h in proof['reports'].items());reports=dict(proof['reports']);reports[str(O/'tests/focused_verification.json')]=sha(O/'tests/focused_verification.json');dump(O/'tests/release_verification.json',dict(status='PASS',version=VERSION,assembly_sha256=compile_proof()['assembly_sha256'],inputs=before,reports=reports,native_game_tested=False));print(r.stdout)
def focused_proof():
 m=load(O/'tests/release_verification.json');assert m['status']=='PASS'and m['inputs']==inputs()and all(sha(p)==h for p,h in m['reports'].items());return m
def package():
 c=compile_proof();gate_proof();focused_proof();base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH;entries=read_index(base);prior={e[:3]:e for e in entries};assert len(prior)==5094
 patches={};key,=[k for k in prior if k[0]==0x073faa07];p=O/'Script_0.33.4.bin';p.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches[key]=p
 for r in load(O/'localization_manifest.json')['resources']:patches[r['type'],r['group'],r['instance']]=O/r['file']
 assert len(patches)==24 and set(patches)<=set(prior)
 additions={(r['type'],r['group'],r['instance']):O/'scene'/r['file']for r in load(O/'scene/manifest.json')['resources']};assert len(additions)==28 and not set(additions)&set(prior);patches.update(additions)
 out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';out.parent.mkdir(exist_ok=True);pending=out.with_suffix('.pending');assert not out.exists()and not pending.exists();rows=[]
 with pending.open('wb')as f:
  f.write(bytes(96))
  for k in list(prior)+list(additions):
   raw=patches[k].read_bytes()if k in patches else read_resource(base,prior[k]);f.write(bytes((-f.tell())%4));offset=f.tell();f.write(raw);rows.append((k,offset,len(raw)))
  f.write(bytes((-f.tell())%4));offset=f.tell();index=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);f.write(index);h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for p,n in [(36,len(rows)),(44,len(index)),(60,3),(64,offset)]:struct.pack_into('<I',h,p,n)
  f.seek(0);f.write(h)
 actual={e[:3]:e for e in read_index(pending)};assert len(actual)==5122 and set(actual)==set(prior)|set(additions)
 for k,e in actual.items():assert read_resource(pending,e)==(patches[k].read_bytes()if k in patches else read_resource(base,prior[k])),k
 compile_proof();gate_proof();focused_proof();pending.rename(out)
 for rel,h in c['sources'].items():
  dest=O/'sources'/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/rel,dest);assert sha(dest)==h
 for name in ['compile_manifest.json','Elanvr_OpenForBusiness.dll']:shutil.copyfile(B/'build'/name,O/name)
 for name in ['ticket_0_21_2_stamp.json','ticket_0_21_2_tests.json']:shutil.copyfile(B/'build'/name,O/'tests'/name)
 proof=O/'tests/release_verification.json';gate=O/'tests/ticket_0_21_2_tests.json';dump(O/'candidate/manifest.json',dict(status='PASS',version=VERSION,assembly_version=VERSION+'.0',assembly_sha256=c['assembly_sha256'],package_sha256=sha(out),baseline_sha256=BASEHASH,sources=208,resources=5122,changed_existing_resources=24,added_resources=28,unchanged_resources=5070,locale_tables=23,regression_suites=59,focused_suites=7,verification_report=str(proof),verification_sha256=sha(proof),regression_report=str(gate),regression_report_sha256=sha(gate),native_game_tested=False,saves_changed=False,patches=[dict(type=k[0],group=k[1],instance=k[2],file=p.relative_to(O).as_posix(),size=p.stat().st_size,sha256=sha(p))for k,p in patches.items()]));shutil.copyfile(B/'docs/INTERACCIONES_EXTRAS_0_33_4.md',O/'candidate/LEEME.md');print('PASS:5122 resources;24 replaced,28 private additions,5070 unchanged;23 locales; no saves changed.')
if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('--verify',action='store_true');a=p.parse_args();focused()if a.verify else package()
