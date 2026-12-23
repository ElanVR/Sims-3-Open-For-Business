"""Scoped repair from the immutable 0.17.1 baseline; no retail conversion."""
import json,hashlib,inspect,struct
from pathlib import Path
import build_restaurant_completion_assets as build
from build_business_animations import rcol_chunks
from package_mod import fnv
B=build.B;O=build.O

def main():
 manifest=json.loads((O/'manifest.json').read_text())
 # Use precisely the same isolated configuration as the complete exporter.
 setup=inspect.getsource(build.main)
 setup=setup[setup.index(' motion.OUT='):setup.index(' for v in [1,2,3]:')]
 exec(inspect.cleandoc(setup),build.__dict__)
 changes=[]
 def replace(file,raw):
  p=O/file;before=hashlib.sha256(p.read_bytes()).hexdigest();p.write_bytes(raw)
  after=hashlib.sha256(raw).hexdigest()
  if before!=after:changes.append(dict(file=file,before=before,after=after))
 for r in manifest['resources']:
  if r['file'].startswith('ElanvrOFBRestaurantSeated')and r['file'].endswith('.jazz'):replace(r['file'],build.finite_graph((O/r['file']).read_bytes()))
 # Version one really holds its original condiment prop in the left hand,
 # while the wooden spoon remains in the right hand at the same frame.
 r=build.object_clip('o-industrialStove-spiceShaker-lh','RestaurantShaker','shaker','l_hand_grip',duration=build.animation('a2o-industrialStove-cook-version1')['duration_ms'],variant='Cook1')
 g=bytearray((O/'ElanvrOFBRestaurantCook1.jazz').read_bytes())
 from s3py.helpers import FNV32
 actor_ids={}
 for p,n in rcol_chunks(g):
  if g[p:p+4]==b'S_AD':actor_ids[struct.unpack_from('<I',g,p+8)[0]]=0x10000000+len(actor_ids)+1
 actor=actor_ids[FNV32.hash('shaker')]
 for p,n in rcol_chunks(g):
  if g[p:p+4]==b'Play'and struct.unpack_from('<I',g,p+120)[0]==actor:struct.pack_into('<Q',g,p+8,r['instance'])
 replace('ElanvrOFBRestaurantCook1.jazz',bytes(g))
 for v in (1,2,3):
  name='a2o-industrialStove-cook-version'+str(v);build.motion.body_clip(name,'x',duration=build.animation(name)['duration_ms'])
 new={r['instance']:r for r in build.motion.CLIPS}
 manifest['clips']=[new.pop(c['instance'],c)for c in manifest['clips']]+list(new.values())
 additions={r['instance']:r for r in build.motion.RESOURCES}
 manifest['resources']=[additions.pop(r['instance'],r)for r in manifest['resources']]+list(additions.values())
 for r in manifest['resources']:r['sha256']=build.sha(O/r['file'])
 for c in manifest['clips']:c['sha256']=build.sha(O/c['file'])
 manifest['service_cycle_fix']=dict(version='0.17.2',finite_seated_graphs=8,original_left_shaker=True,external_grip_contact='Native hand slot plus canonical CAS BOND, weighted by original object contacts',in_game_tested=False)
 (O/'manifest.json').write_text(json.dumps(manifest,indent=2))
 print(json.dumps(dict(resources=len(manifest['resources']),clips=len(manifest['clips']),finite_graphs=changes,new_clip_files=[r['file']for r in build.motion.RESOURCES if 'spiceShaker_lh'in r['file']]),indent=2))
if __name__=='__main__':main()
