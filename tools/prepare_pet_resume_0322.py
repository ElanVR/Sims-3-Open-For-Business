from pathlib import Path
import json,shutil
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/pet_resume_0_32_2')
def main():
 base=O/'baseline';base.mkdir(parents=True,exist_ok=True)
 for src,name in [(O.parent/'pet_fixes_0_32_1/candidate/Elanvr_OpenForBusiness_TS3.package','Elanvr_OpenForBusiness_TS3.package'),(B/'build/compile_manifest.json','compile_manifest.json')]:
  if not(base/name).exists():shutil.copyfile(src,base/name)
 for rel in json.loads((base/'compile_manifest.json').read_text())['sources']:
  dest=base/rel;dest.parent.mkdir(parents=True,exist_ok=True)
  if not dest.exists():shutil.copyfile(B/rel,dest)
 for name in ['current_release.json','current_resource_lock.json','asset_views.json']:
  dest=base/name
  if not dest.exists():shutil.copyfile(B/'.project'/name,dest)
 print('Exact0.32.1 source,package andmetadata baseline preserved.')
if __name__=='__main__':main()
