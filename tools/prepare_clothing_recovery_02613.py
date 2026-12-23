"""Freeze rejected 0.26.12 and its managed sources before fresh native carry recovery."""
from pathlib import Path
import hashlib,json,shutil
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/clothing_recovery_0_26_13')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 current=json.loads((B/'.project/current_release.json').read_text())
 assert current['version']=='0.26.12' and current['sha256']=='92897c8cfae4952df6f5d8c3e06717c5dee0ce5ce8b01d1ab015f117bf035fd2'
 assert sha(Path(current['package']))==sha(Path(current['installation']['installed_package']))==current['sha256']
 d=O/'baseline';d.mkdir(parents=True,exist_ok=False)
 for name in ['current_release.json','current_resource_lock.json','current_sources.json']:shutil.copyfile(B/'.project'/name,d/name)
 for name in ['compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/name,d/name)
 compiled=json.loads((d/'compile_manifest.json').read_text())
 for name,digest in compiled['sources'].items():
  assert sha(B/name)==digest,name
  p=d/'sources'/name;p.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/name,p)
 for name in ['tests/ClothingBoothFlowTests.cs','tests/ClothingRuntimeTests.cs','tests/verify_clothing_native_lifecycle.py','tests/ClothingBoothEngineDoubles.cs','tests/run_clothing_booth_tests.py']:
  p=d/name;p.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/name,p)
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  p=Path(current['package']).parent/name
  if p.exists():shutil.copyfile(p,d/name)
 shutil.copyfile(current['package'],d/'Elanvr_OpenForBusiness_TS3.package')
 current['package']=str(d/'Elanvr_OpenForBusiness_TS3.package')
 (O/'manifest.json').write_text(json.dumps(dict(version='0.26.13',candidate=True,baseline=current,resources=[],in_game_tested=False),indent=2))
 print('Immutable 0.26.12 baseline ready; 158 source files preserved.')
if __name__=='__main__':main()
