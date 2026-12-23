"""Snapshot 0.26.4 before replacing the world Sim renderer with the CAS builder."""
from pathlib import Path
import json,shutil,hashlib
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_5')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 d=O/'baseline';d.mkdir(exist_ok=True)
 for name in ['current_release.json','current_resource_lock.json','current_sources.json']:
  assert not(d/name).exists();shutil.copyfile(B/'.project'/name,d/name)
 for file in ['ui/shared/sim_preview/scripts/ClothingSimPreview.cs','modules/core/lifecycle/Bootstrap.cs']:
  p=B/file;assert not(d/p.name).exists();shutil.copyfile(p,d/p.name)
 current=json.loads((d/'current_release.json').read_text());assert current['version']=='0.26.4'
 assert sha(Path(current['package']))==current['sha256']
 (O/'manifest.json').write_text(json.dumps(dict(version='0.26.5',candidate=True,baseline=current,resources=[],native_render_status='pending',in_game_tested=False),indent=2))
 print('0.26.3 sources and resource lock preserved; 0.26.5 changes only the preview renderer and version')
if __name__=='__main__':main()
