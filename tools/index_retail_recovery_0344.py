"""Index the installed DLL; preserve every existing generated resource view."""
from package_retail_recovery_0344 import *
from index_pet_shops_0320 import junction
import copy,hashlib
def main():
 m=load(O/'candidate/manifest.json');installed=load(O/'candidate/installation.json');assert sha(installed['installed_package'])==m['package_sha256']==installed['installed_sha256']and sha(installed['backup'])==BASEHASH;proofs()
 lock=load(B/'.project/current_resource_lock.json');current=load(B/'.project/current_release.json');assert lock['version']==current['version']=='0.34.3'and lock['package_sha256']==BASEHASH
 old={tuple(r[k]for k in ('type','group','instance')):r for r in lock['resources']};patches={tuple(r[k]for k in ('type','group','instance')):r for r in m['patches']};assert len(old)==5575 and len(patches)==1 and set(patches)<set(old)
 backup=O/'metadata_before';assert not backup.exists();backup.mkdir()
 for name in ('current_release.json','current_resource_lock.json','asset_views.json'):shutil.copyfile(B/'.project'/name,backup/name)
 views=load(B/'.project/asset_views.json');prefix='resources/generated/overlays/retail_recovery_0_34_4/';junction(B/prefix,O,views);rows=[]
 for entry in read_index(O/'candidate/Elanvr_OpenForBusiness_TS3.package'):
  key=entry[:3];raw=read_resource(O/'candidate/Elanvr_OpenForBusiness_TS3.package',entry);row=copy.deepcopy(old[key])
  if key in patches:
   patch=patches[key];assert raw==(O/patch['file']).read_bytes()and sha(O/patch['file'])==patch['sha256'];row.update(path=prefix+patch['file'],sha256=patch['sha256'],size=len(raw))
  else:assert row['sha256']==sha(B/row['path'])==hashlib.sha256(raw).hexdigest()and row['size']==len(raw)
  rows.append(row)
 lock.update(version=VERSION,package_sha256=m['package_sha256'],resources=rows)
 current.update(version=VERSION,assembly_version=VERSION+'.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=5575,sources=218,in_game_tested=False,small_pet_retail_status='per_item_life_native_activation_and_pending_restock_corrected_pending_game_validation',interaction_binding_status='all_stock_control_variants_removed_before_binding_pending_visual_test',bag_abandonment_status='two_latest_abandons_confirmed_queue_patience_zero_rules_preserved',small_pet_retail_evidence=prefix+'tests/focused.json',localization_status='23_STBL_byte_identical_to0.34.3_existing_native_and_mod_text_reused')
 for name,obj in [('current_resource_lock.json',lock),('current_release.json',current),('asset_views.json',views)]:dump(B/'.project'/name,obj)
 dump(O/'indexed.json',dict(status='PASS',version=VERSION,resources=5575,sources=218,package_sha256=m['package_sha256'],native_game_tested=False,saves_changed=False));print('Indexed0.34.4; native game validation pending')
if __name__=='__main__':main()
