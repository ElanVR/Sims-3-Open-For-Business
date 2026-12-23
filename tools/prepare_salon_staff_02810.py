from pathlib import Path
import hashlib
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/salon_staff_0_28_10')
BASELINE_SHA256='98ef08294743a540b2a2c93cc20e0cf22fe58b3aa35134d5e3bd6ebc8e26df24'
def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def diagnostic_sources():
 folder=Path('D:/TS3_Modding_Build/OFB/salon_browse_0_28_9/candidate')
 return {name:folder/name for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']}
