from pathlib import Path
import hashlib,json,shutil
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/service_staff_0_31_0')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 for n in ['baseline','research','assets','candidate','tests','strings']:(O/n).mkdir(exist_ok=True,parents=True)
 previous=Path('D:/TS3_Modding_Build/OFB/public_retail_0_30_16')
 for src,dst in [(previous/'candidate/Elanvr_OpenForBusiness_TS3.package',O/'baseline/Elanvr_OpenForBusiness_TS3.package'),(previous/'compile_manifest.json',O/'baseline/compile_manifest.json')]+[(B/'.project'/n,O/'baseline'/n)for n in ['current_release.json','current_resource_lock.json','asset_views.json']]:
  if dst.exists():assert sha(src)==sha(dst)
  else:shutil.copyfile(src,dst)
 assert sha(O/'baseline/Elanvr_OpenForBusiness_TS3.package')=='ec82c6918434d51cc206e811820343a7f6a569f13c8c840956593ebf6babd88c'
 if not (O/'baseline/localization').exists():shutil.copytree(B/'resources/localization',O/'baseline/localization')
 print('0.30.16 baseline and all localization sources frozen')
if __name__=='__main__':main()
