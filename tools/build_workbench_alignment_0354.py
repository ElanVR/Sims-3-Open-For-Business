"""Subtract the station center omitted from the exported actor's scene frame.

Only the root translation encoding changes. Reuse the accepted bounded curve
writer; never re-encode hands, rotations, events, objects or historical files.
"""
from pathlib import Path
import hashlib,json,sys
ROOT=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import numpy as np
from animation_retarget import COORDINATES,rotate,inverse
from build_salon_alignment_0282 import patch_root
from clip_verify import read_clip
from native_animation_slots import read_slots,slot_local
from s3py.helpers import FNV32
from dbpf import read_index,read_resource
from research_workbenches_0350 import O,dump

OUT=Path('D:/TS3_Modding_Build/OFB/workbench_alignment_0_35_4')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.3/Elanvr_OpenForBusiness_TS3.package')
BASE_HASH='79824dc6eb7d6d0c73a08c320bffce44bb575d6777866a034401c95f21454aa6'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
    assert sha(BASE)==BASE_HASH
    OUT.mkdir(exist_ok=True)
    index={e[:3]:e for e in read_index(BASE)}
    original=json.loads((O/'animations/manifest.json').read_text(encoding='utf8'))
    objects=json.loads((O/'assets/manifest.json').read_text(encoding='utf8'))['objects']
    labels={'Toys':'ToyWorkbench','Flowers':'FlowerWorkbench','Robotics':'RobotWorkbench'}
    rows=[]
    for row in original['resources']:
        if not row['name'].startswith('a_elanvrOFB0350_'):continue
        obj=next(o for o in objects if o['label']==labels[row['kind']])
        key=tuple(row[k] for k in ['type','group','instance']);raw=read_resource(BASE,index[key])
        assert hashlib.sha256(raw).hexdigest()==row['sha256']
        slots_raw=read_resource(BASE,index[0xd3044521,0,obj['keys']['Slots']])
        slot=next(s for s in read_slots(slots_raw) if s['name']==FNV32.hash('RoutingSlot_0'))
        position,heading=slot_local(slot)
        center=np.array(obj['source_center']);world_bias=rotate(COORDINATES,center)
        correction=rotate(inverse(heading),-world_bias)
        clip=read_clip(raw);root=clip['curves'][FNV32.hash('b__ROOT_bind__'),1]
        desired=np.array([p for _,p in root])+correction
        fixed,encoding=patch_root(raw,desired)
        path=OUT/row['file'];path.write_bytes(fixed)
        rows.append(dict(row,file=str(path),sha256=sha(path),previous_file=str(O/'animations'/row['file']),
            previous_sha256=row['sha256'],world_bias_m=world_bias.tolist(),root_local_correction_m=correction.tolist(),
            source_center=center.tolist(),native_route_position=position.tolist(),native_route_heading=heading.tolist(),encoding=encoding))
    assert len(rows)==36
    dump(OUT/'assets_manifest.json',dict(version='0.35.4',base=str(BASE),base_sha256=BASE_HASH,resources=rows,
        native_game_executed=False,scope='Station actor root translations only; all other bytes preserved'))
    print('36 workshop actor clips centered; world lateral bias removed: 0.5 m')
if __name__=='__main__':main()
