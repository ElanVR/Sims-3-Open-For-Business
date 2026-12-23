"""Stage the original native viewer controls against the stable 0.26.1 layouts."""
from pathlib import Path
import json,hashlib,sys,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
O=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_2');OLD=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_0')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def key(r):return r['type'],r['group'],r['instance']
def main():
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text());assert lock['version']=='0.26.1'
 (O/'after').mkdir(exist_ok=True);resources=[]
 for r in json.loads((OLD/'manifest.json').read_text())['resources']:
  current=next(x for x in lock['resources']if key(x)==key(r));p=B/current['path'];assert sha(p)==current['sha256']
  baseline=O/'baseline'/p.name;shutil.copyfile(p,baseline);after=O/'after'/p.name;shutil.copyfile(OLD/r['file'],after)
  resources.append(dict(type=r['type'],group=r['group'],instance=r['instance'],label=r['label'],file='after/'+p.name,before='baseline/'+p.name,previous_path=current['path'],previous_sha256=current['sha256'],sha256=sha(after)))
 manifest=dict(version='0.26.2',candidate=True,baseline_sha256=lock['package_sha256'],resources=resources,native_control_id='03961F14',catalog_thumbnails_preserved=True,native_proxy_class='Sims3.Gameplay.Objects.ElanvrBusiness.ClothingPreviewModel',native_namespace_probe_sha256=sha(O/'namespace_probe.json'),in_game_tested=False)
 (O/'manifest.json').write_text(json.dumps(manifest,indent=2));print('Three native 3D layouts staged with corrected proxy and phase diagnostics')
if __name__=='__main__':main()
