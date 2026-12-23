"""Freeze the installed 0.29.5 release before localization work."""
from pathlib import Path
import json,hashlib,shutil
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/localization_0_30_0')
PREVIOUS=Path('D:/TS3_Modding_Build/OFB/interactions_0_29_5')
VERSION='0.30.0'
BASELINE_VERSION='0.29.5'
BASELINE_SHA256='ebe68081794d4941ec0c944926945a0d8c5e7f9bc06c0334489bf40dab399bfb'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def freeze(source,target,digest=None):
 source,target=Path(source),Path(target);digest=digest or sha(source);assert sha(source)==digest,source
 if target.exists():assert sha(target)==digest,target
 else:target.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(source,target)
def main():
 baseline=O/'baseline'
 for name,source in [('current_release.json',B/'.project/current_release.json'),('current_resource_lock.json',B/'.project/current_resource_lock.json'),('compile_manifest.json',B/'build/compile_manifest.json')]:freeze(source,baseline/name)
 release=json.loads((baseline/'current_release.json').read_text(encoding='utf8'));compiled=json.loads((baseline/'compile_manifest.json').read_text(encoding='utf8'))
 assert release['version']==BASELINE_VERSION and compiled['version']==BASELINE_VERSION+'.0'
 freeze(release['package'],baseline/'Elanvr_OpenForBusiness_TS3.package',BASELINE_SHA256)
 for name,digest in compiled['sources'].items():freeze(PREVIOUS/'sources'/name,baseline/'sources'/name,digest)
 print('0.29.5 baseline frozen; package and 172 production sources.')
if __name__=='__main__':main()
