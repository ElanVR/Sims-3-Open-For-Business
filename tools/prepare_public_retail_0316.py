from pathlib import Path
import hashlib,json,shutil
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/public_retail_0_30_16')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 for folder in ['baseline','research','candidate','tests','assets']:(O/folder).mkdir(parents=True,exist_ok=True)
 previous=Path('D:/TS3_Modding_Build/OFB/employee_yield_0_30_15')
 for src,dst in [(previous/'candidate/Elanvr_OpenForBusiness_TS3.package',O/'baseline/Elanvr_OpenForBusiness_TS3.package'),(previous/'compile_manifest.json',O/'baseline/compile_manifest.json')]+[(B/'.project'/n,O/'baseline'/n)for n in ['current_release.json','current_resource_lock.json','asset_views.json']]:
  if dst.exists():assert sha(src)==sha(dst)
  else:shutil.copyfile(src,dst)
 for name in ['elanvr-clipboard-759adf58-1f32-46ff-8041-801d7bd8b541.png','elanvr-clipboard-78e11121-7e5b-420a-a47c-4f9be87360b6.png']:
  src=Path('C:/Users/adaf2/AppData/Local/Temp')/name;shutil.copyfile(src,O/'research'/name)
 print('0.30.15 frozen; screenshots archived; native yielding user confirmed')
if __name__=='__main__':main()
