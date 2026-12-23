"""Paths and immutable baseline for the salon interaction revision."""
from pathlib import Path
import hashlib
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/salon_interactions_0_28_6')
def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
