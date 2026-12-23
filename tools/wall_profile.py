"""Read the placement plane from an actual base-game painting proxy."""
from pathlib import Path
import subprocess,re,hashlib
B=Path(__file__).resolve().parents[1]
DONOR=B/'research/open_closed/native_painting'
PROXY=DONOR/'736884F1_00000001_00000000000E0F3C.bin'
def profile():
    text=subprocess.check_output([str(B/'build/object_tools/RestockMeshTool.exe'),'dump',str(PROXY)],text=True)
    match=re.search(r'Bounds:.*?Min:.*?\{\s*([-\d.]+);\s*([-\d.]+);\s*([-\d.]+)',text)
    if not match:raise ValueError('Missing native painting bounds')
    return dict(donor='PaintingHomeSweetHome',wall_plane_z=float(match[3]),vpxy_sha256=hashlib.sha256(PROXY.read_bytes()).hexdigest(),footprint=0xBCB855426D3CA668,rig=0x9F62100C49647016)
