"""Original TS2 contact side and serialized TS3 routing aliases, all racks."""
from pathlib import Path
import sys,io,json,hashlib
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_clothing_animations import original
from build_trade_objects import skeleton,D
from animation_retarget import source_skeleton,source_pose,rotate
from ts2_anim import decode
from s3py.animation.rig import SkeletonRig
from dbpf import read_index,read_resource
checks=0
def check(ok,why):
 global checks
 if not ok:raise AssertionError(why)
 checks+=1
m=json.loads((B/'local_ts3_clothing_objects/manifest.json').read_text(encoding='utf8'));old=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.1/Elanvr_OpenForBusiness_TS3.package');packed={e[:3]:e for e in read_index(old)};resources={r['file']:r for r in m['resources']}
for obj in m['objects']:
 label=obj['label']
 if label not in ['ClothingRack','ClothingRackPremium','ClothingDressRack','ClothingDressRackPremium']:continue
 src,_=skeleton(Path(obj['source_cres']));world=src.world(src.bind());r=resources[label+'.rig'];raw=read_resource(old,packed[r['type'],r['group'],r['instance']]);check(hashlib.sha256(raw).hexdigest()==r['sha256'],'Audit the rig actually included in the approved package')
 rig=SkeletonRig();rig.read(io.BytesIO(raw));bones={b.name:b for b in rig.bones}
 for index,name in [(1,'route_clothingrack_1_s'),(3,'route_clothingrack_0_s_c')]:
  check(np.allclose(bones['RoutingSlot_'+str(index)].position,rotate(D,world[name][0]),atol=1e-5),'Adult/child south aliases preserve original contact location in '+label)
  check(world[name][0][1]<0,'Selected route is on the garment pull side')
src,_=skeleton(original('ClothingRackValue_cres'));body=source_skeleton('auSkel_controls.cres');folder=B/'research/clothing/animations/sources';ba=decode((folder/'a2o-clothingRack-browse-compareSelf_anim.bin').read_bytes());oa=decode((folder/'o2a-clothingRack-browse-compareSelf_anim.bin').read_bytes());bind=src.world(src.bind());metrics=[]
for time in [2000,2500,3000]:
 shirt=src.world(source_pose(src,oa,time,False)[0])['shirt_2_trans'][0];hand=body.world(source_pose(body,ba,time)[0])['r_hand_grip'][0]
 south=bind['route_clothingrack_1_s'][0]+hand;north=bind['route_clothingrack_0_n'][0]+hand*np.array([-1,-1,1]);good=float(np.linalg.norm(south-shirt));bad=float(np.linalg.norm(north-shirt))
 check(good<.25 and bad>.8 and good<bad*.25,'Original hand/garment are on the same side only at the south slot')
 metrics.append(dict(time_ms=time,south_grip_to_shirt_bone_m=good,previous_north_grip_to_shirt_bone_m=bad))
report=dict(status='PASS',checks=checks,rack_variants=4,original_compare_metrics=metrics,native_game_executed=False,scope='Original authored contact side; bone-origin distances are not TS3 in-game contact measurements')
(B/'build/clothing_rack_contacts_tests.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(report))
