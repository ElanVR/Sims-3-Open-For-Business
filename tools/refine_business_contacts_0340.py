"""Rebuild only new clips with multiple contact frames, preserving a negative control."""
from build_business_scenes_0340 import *
import shutil
def rebuild(task):return convert(task,force=True)
def main():
 manifest=json.loads((OUT/'manifest.json').read_text());old={r['name']:r for r in manifest['resources']};recipes=json.loads((O/'research/recipes.json').read_text());tasks={}
 for recipe in recipes:
  for a in recipe['actors']:
   anim=read_anim(A/(a['source']+'_anim.bin'))
   if not any(len(c['targets'])>1 for c in anim['targets'][0]['ik']):continue
   other=next((b for b in recipe['actors']if a!=b),None);key=json.dumps([a,other],sort_keys=True);tasks[key]=(a,other)
 backup=O/'tests/pre_contact_fix'
 if not backup.exists():
  backup.mkdir();shutil.copyfile(OUT/'manifest.json',backup/'manifest.json')
  for name,r in old.items():
   if r['type']==0x6b20c4f3 and 'c2a_soc_shakeHands_shakee' in name:shutil.copyfile(OUT/r['file'],backup/r['file'])
  with concurrent.futures.ProcessPoolExecutor(max_workers=4)as pool:rows=list(pool.map(rebuild,tasks.values()))
 else:
  rows=[]
  for a,other in tasks.values():
   name=('c'if a['target_age']=='c'else'a')+'_elanvrOFB0340_'+a['source'].replace('-','_')+'_'+a['role']
   if other:name+='_'+hashlib.sha256(other['source'].encode()).hexdigest()[:8]
   r=json.loads((OUT/(name+'.json')).read_text());assert r['conversion']==sha(B/'tools/build_business_scenes_0340.py')+sha(B/'tools/social_motion_source_0338.py');assert sha(OUT/r['file'])==r['sha256'];rows.append(r)
 patches={}
 for r in rows:
  if r['instance']in patches:assert patches[r['instance']]['sha256']==r['sha256']
  patches[r['instance']]=r
 manifest['resources']=[patches.get(r['instance'],r)if r['type']==0x6b20c4f3 else r for r in manifest['resources']]
 dump(OUT/'manifest.json',manifest);dump(O/'tests/contact_refinement.json',dict(status='PASS',rebuilt_clips=len(patches),preserved_resources=len(old)-len(patches),old_manifest_sha256=sha(backup/'manifest.json'),new_manifest_sha256=sha(OUT/'manifest.json'),native_game_executed=False));print('Refined',len(patches),'contact clips')
if __name__=='__main__':main()
