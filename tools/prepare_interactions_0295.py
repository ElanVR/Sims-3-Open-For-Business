"""Freeze 0.29.4 before the interaction registration/menu correction."""
from pathlib import Path
import hashlib,json,shutil
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/interactions_0_29_5')
PREVIOUS=Path('D:/TS3_Modding_Build/OFB/attendance_0_29_4')
VERSION='0.29.5'
ASSEMBLY_VERSION=VERSION+'.0'
BASELINE_VERSION='0.29.4'
BASELINE_SHA256='053baf2e52242453ba6bded53b204e81518bd1833379de5a23105a55b1742228'
DOCUMENT=B/'docs/INTERACCIONES_0_29_5.md'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def freeze(src,dst,digest=None):
 src,dst=Path(src),Path(dst);digest=digest or sha(src);assert sha(src)==digest,src
 if dst.exists():assert sha(dst)==digest,dst
 else:dst.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(src,dst)
def main():
 baseline=O/'baseline'
 for name,source in [('current_release.json',B/'.project/current_release.json'),('current_resource_lock.json',B/'.project/current_resource_lock.json'),('compile_manifest.json',B/'build/compile_manifest.json')]:freeze(source,baseline/name)
 release=json.loads((baseline/'current_release.json').read_text(encoding='utf8'));compiled=json.loads((baseline/'compile_manifest.json').read_text(encoding='utf8'))
 assert release['version']==BASELINE_VERSION and compiled['version']==BASELINE_VERSION+'.0'
 freeze(release['package'],baseline/'Elanvr_OpenForBusiness_TS3.package',BASELINE_SHA256)
 for name,digest in compiled['sources'].items():freeze(PREVIOUS/'sources'/name,baseline/'sources'/name,digest)
 freeze(PREVIOUS/'research/native_log_contract.json',O/'research/native_log_contract.json')
 manifest=dict(version=VERSION,candidate=True,baseline=dict(version=BASELINE_VERSION,package=str(baseline/'Elanvr_OpenForBusiness_TS3.package'),sha256=BASELINE_SHA256),resources=[])
 target=O/'manifest.json'
 if target.exists():assert json.loads(target.read_text(encoding='utf8'))['baseline']==manifest['baseline']
 else:target.write_text(json.dumps(manifest,indent=2),encoding='utf8')
 print('0.29.4 package and 172 production sources frozen.')
if __name__=='__main__':main()
