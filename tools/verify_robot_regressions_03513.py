"""Run original robot production gates in isolated release staging."""
from pathlib import Path
import sys,json,shutil,importlib,concurrent.futures
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT/'tools'))
STAGE=Path('D:/TS3_Modding_Build/OFB/robot_debug_0_35_13');ORIGINAL=STAGE.parent/'workbenches_0_35_0'
def main():
 isolated=STAGE/'regression';isolated.mkdir(exist_ok=True)
 for name in ['remote_pound_motion/manifest.json','robot_repair_motion/manifest.json','research/original/EP3_logic.json','research/original/EP9_logic.json']:
  dest=isolated/name;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(ORIGINAL/name,dest)
 names=['work','poses','command','puddles','repair','wear','malfunctions']
 def run(name):
  m=importlib.import_module('verify_workbench_robot_'+name+'_0350');m.O=isolated;m.main();return name
 with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:
  futures=[pool.submit(run,n) for n in names]
  for future in concurrent.futures.as_completed(futures):print('Completed:',future.result(),flush=True)
 reports=[json.loads(p.read_text()) for p in (isolated/'tests').glob('*verification.json')];assert len(reports)==7 and all(r['status']=='PASS' for r in reports)
 (STAGE/'regression.json').write_text(json.dumps(dict(status='PASS',gates=7,results=[r['result'] for r in reports],negative_controls=sum(len(r['negative_controls']) for r in reports),native_game_executed=False),indent=2)+'\n',encoding='utf8')
if __name__=='__main__':main()
