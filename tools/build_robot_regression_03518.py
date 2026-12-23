"""Restore byte-exact known-working scenes; preserve native Steering resources."""
from pathlib import Path
import sys,json,hashlib,subprocess
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
from dbpf import read_index,read_resource
from package_mod import fnv
S=Path('D:/TS3_Modding_Build/OFB/robot_regression_0_35_18');BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.17/Elanvr_OpenForBusiness_TS3.package');HASH='3f79eaae7ccdf6e81d5e5c15ce54a48fc6913cf3604ab7f75cc5ad190436b925';WORKING=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.16/Elanvr_OpenForBusiness_TS3.package');WORKING_HASH='4eff07c5025b92788b2a79c659d1b827d696082c65fda052e7d65497d20b73b4'
def sha(p):
 h=hashlib.sha256()
 with Path(p).open('rb')as f:
  for b in iter(lambda:f.read(1<<20),b''):h.update(b)
 return h.hexdigest()
def main():
 S.mkdir(exist_ok=True);assert sha(BASE)==HASH and sha(WORKING)==WORKING_HASH;a={e[:3]:e for e in read_index(BASE)};b={e[:3]:e for e in read_index(WORKING)};rows=[]
 for name in [*['ElanvrOFB0350Robot'+str(n)for n in range(14,18)],'ElanvrOFB0350Munchie']:
  key=(0x02d5df13,0,fnv(name));failed=read_resource(BASE,a[key]);good=read_resource(WORKING,b[key]);assert failed!=good;path=S/(name+'.jazz');path.write_bytes(good);assert path.read_bytes()==good
  rows.append(dict(type=key[0],group=key[1],instance=key[2],file=str(path),sha256=sha(path),known_working_sha256=hashlib.sha256(good).hexdigest()))
 r=subprocess.run([str(ROOT/'build/object_tools/TradeJazzCheck.exe'),*[r['file']for r in rows]],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 proof=dict(status='PASS',graphs=5,known_working_version='0.35.16',byte_exact_known_working_graphs=5,failed_03517_graphs_rejected=5,independent_reader=r.stdout.strip(),native_game_executed=False,unresolved='Hover height still needs a separate solution; do not raise priorities on travelling actors',sources={'tools/build_robot_regression_03518.py':sha(ROOT/'tools/build_robot_regression_03518.py')})
 (S/'presentation_verification.json').write_text(json.dumps(proof,indent=2)+'\n',encoding='utf8');(S/'assets_manifest.json').write_text(json.dumps(dict(base=str(BASE),base_sha256=HASH,resources=rows),indent=2)+'\n',encoding='utf8');print(r.stdout.strip());print('Restored five exact 0.35.16 scenes; all five differing 0.35.17 scenes rejected.')
if __name__=='__main__':main()
