"""Restore stable modal previews after the native 0.26.0 crash. One-time preparation."""
from pathlib import Path
import json,hashlib,shutil
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_1')
PREVIOUS=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_0')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 (O/'baseline').mkdir(exist_ok=True);(O/'after').mkdir(exist_ok=True)
 for n in ['current_resource_lock.json','current_release.json']:
  assert not(O/'baseline'/n).exists();shutil.copyfile(B/'.project'/n,O/'baseline'/n)
 paths=['modules/core/lifecycle/Bootstrap.cs','ui/clothing/scripts/ClothingCollectionDialog.cs','ui/employees/uniforms/scripts/BusinessUniformDialog.cs']
 for f in paths:
  p=B/f;shutil.copyfile(p,O/'baseline'/p.name)
  data=(PREVIOUS/'baseline'/p.name).read_bytes()
  if p.name=='Bootstrap.cs':data=data.replace(b'0.25.3',b'0.26.1')
  # Preserve source hardlinks.
  with p.open('wb')as out:out.write(data)
 # Keep the failed renderer for research, outside compilation/discovery.
 source=B/'ui/shared/sim_preview/scripts/ClothingSimPreview.cs';archive=B/'research/sim_preview_3d_20261022/withdrawn_0_26_0';archive.mkdir(exist_ok=True)
 shutil.copyfile(source,archive/source.name)
 rows=json.loads((B/'.project/current_sources.json').read_text());row=next(r for r in rows if r['new']==source.relative_to(B).as_posix())
 (B/row['old']).unlink();source.unlink();rows.remove(row)
 (B/'.project/current_sources.json').write_text(json.dumps(rows,indent=2))
 resources=[];old=json.loads((PREVIOUS/'manifest.json').read_text())
 for r in old['resources']:
  p=O/'after'/Path(r['file']).name;shutil.copyfile(PREVIOUS/r['before'],p)
  resources.append(dict(type=r['type'],group=r['group'],instance=r['instance'],label=r['label'],file='after/'+p.name,sha256=sha(p),previous_path='resources/generated/overlays/sim_preview_0_26_0/'+r['file']))
 (O/'manifest.json').write_text(json.dumps(dict(version='0.26.1',baseline_sha256='85a66071ca169f13c5da615c1c921e6eaaea89de714d6cad1472dfc386655012',resources=resources,embedded_3d_enabled=False,restored_layout_version='0.25.4',in_game_tested=False),indent=2))
 print('Restored three stable dialog sources/layouts; failed renderer archived outside production')
if __name__=='__main__':main()
