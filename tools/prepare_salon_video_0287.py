"""Paths for the immutable 0.28.6 baseline and isolated 0.28.7 revision."""
from pathlib import Path
import hashlib,json

B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/salon_video_0_28_7')
BASELINE_SHA256='f97c8e9f95aa693332db3ba9bc553dd194519b9829ea4fff0d7df2ff297dc1ac'

def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()

def diagnostic_sources():
 release=json.loads((O/"baseline/current_release.json").read_text(encoding="utf8"))
 return {name:Path(release["package"]).parent/name for name in ["Recoger_diagnostico.cmd","Recoger_diagnostico.ps1"]}
