"""Shared paths for the manager candidate over the frozen 0.28.10 release."""
from pathlib import Path
import hashlib

B = Path(__file__).resolve().parents[1]
O = Path('D:/TS3_Modding_Build/OFB/manager_0_29_0')
VERSION = '0.29.0'
ASSEMBLY_VERSION = VERSION + '.0'
BASELINE_VERSION = '0.28.10'
BASELINE_SHA256 = 'c27166828b8b95ba82811e4f3a506f88f6ce1a57cd3b0f7b77905738a74d034a'

def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()

def diagnostic_sources():
    folder = Path('D:/TS3_Modding_Build/OFB/salon_staff_0_28_10/candidate')
    return {name: folder / name for name in ('Recoger_diagnostico.cmd', 'Recoger_diagnostico.ps1')}
