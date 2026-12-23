from pathlib import Path
import hashlib
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/salon_browse_0_28_9')
BASELINE_SHA256='918e7dc32fa0e9c342f5197fe8ba1d14337573f9ba380dfc00addcc16eefbdd5'
def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def diagnostic_sources():
 folder=Path('D:/TS3_Modding_Build/OFB/salon_video_0_28_7/candidate')
 return {name:folder/name for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']}
