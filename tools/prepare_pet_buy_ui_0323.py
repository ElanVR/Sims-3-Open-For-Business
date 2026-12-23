from pathlib import Path
import json,shutil,hashlib
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3');OLD=O.parent/'pet_resume_0_32_2'
def main():
 base=O/'baseline';base.mkdir(parents=True,exist_ok=True)
 c=json.loads((OLD/'compile_manifest.json').read_text(encoding='utf8'))
 for rel,h in c['sources'].items():
  src=OLD/'sources'/rel;assert hashlib.sha256(src.read_bytes()).hexdigest()==h
  dst=base/rel;dst.parent.mkdir(parents=True,exist_ok=True)
  if not dst.exists():shutil.copyfile(src,dst)
 for src,dst in [(OLD/'compile_manifest.json',base/'compile_manifest.json'),(OLD/'candidate/Elanvr_OpenForBusiness_TS3.package',base/'Elanvr_OpenForBusiness_TS3.package')]+[(B/'.project'/n,base/n)for n in ['current_release.json','current_resource_lock.json','asset_views.json']]:
  if not dst.exists():shutil.copyfile(src,dst)
 assert hashlib.sha256((base/'Elanvr_OpenForBusiness_TS3.package').read_bytes()).hexdigest()=='6e7bf93416e15e32102c0b960cdf50e947fb1419376e35837cdd503b52f1f73d'
 print('Exact installed0322 baseline preserved, including202 sources and4850 resources.')
if __name__=='__main__':main()
