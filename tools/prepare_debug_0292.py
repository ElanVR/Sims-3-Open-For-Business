"""Paths and hashes for unified debug over the frozen 0.29.1 release."""
from pathlib import Path
import hashlib

B = Path(__file__).resolve().parents[1]
O = Path('D:/TS3_Modding_Build/OFB/debug_0_29_2')
VERSION = '0.29.2'
ASSEMBLY_VERSION = VERSION + '.0'
BASELINE_VERSION = '0.29.1'
BASELINE_SHA256 = 'ad0077fa7efe7b09913d044770ca27465ff9092d11a831e945d90440c9ca7854'

def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()
