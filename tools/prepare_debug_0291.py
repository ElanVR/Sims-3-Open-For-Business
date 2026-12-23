"""Paths and hashes for unified debug over the frozen 0.29.0 release."""
from pathlib import Path
import hashlib

B = Path(__file__).resolve().parents[1]
O = Path('D:/TS3_Modding_Build/OFB/debug_0_29_1')
VERSION = '0.29.1'
ASSEMBLY_VERSION = VERSION + '.0'
BASELINE_VERSION = '0.29.0'
BASELINE_SHA256 = 'c33cbcb472ff6e79c1cdf1d866c036f427d5a5a4ce1439e5c1731674d6b45554'

def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()
