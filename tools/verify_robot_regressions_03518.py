"""All robot gates plus actual twirl and output inventory controller gates."""
from pathlib import Path
import sys,shutil,json,concurrent.futures
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT/'tools'));STAGE=Path('D:/TS3_Modding_Build/OFB/robot_regression_0_35_18')
def main():
 import verify_robot_body_poses_03515 as poses
 sys.modules['verify_workbench_robot_poses_0350']=poses
 import verify_robot_regressions_03513 as robots
 import verify_workbench_service_0350 as service
 import verify_workbench_twirl_0350 as twirl
 robots.STAGE=STAGE;service.O=STAGE/'extras';twirl.O=service.O
 target=twirl.O/'toy_motion';target.mkdir(exist_ok=True,parents=True)
 for p in (robots.ORIGINAL/'toy_motion').glob('*.jazz'):shutil.copy2(p,target/p.name)
 with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:
  futures=[pool.submit(fn) for fn in [robots.main,service.main,twirl.main]]
  for f in concurrent.futures.as_completed(futures):f.result()
 r=json.loads((STAGE/'regression.json').read_text());r['extra_results']=[json.loads((service.O/'tests'/name).read_text())['result'] for name in ['service_verification.json','twirl_verification.json']];r['gates']=9
 (STAGE/'regression.json').write_text(json.dumps(r,indent=2)+'\n',encoding='utf8')
if __name__=='__main__':main()
