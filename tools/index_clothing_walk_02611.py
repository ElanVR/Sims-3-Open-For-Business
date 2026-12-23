"""Index one changed script resource without reclassifying existing UI artwork."""
from pathlib import Path
import json,os,subprocess
from prepare_clothing_walk_02611 import B,O,sha
def main():
 r=O/'candidate';release=json.loads((r/'manifest.json').read_text());assert sha(r/'Elanvr_OpenForBusiness_TS3.package')==release['package_sha256']
 prefix='resources/generated/overlays/clothing_walk_0_26_11/';p=B/prefix;p.parent.mkdir(parents=True,exist_ok=True)
 if not p.exists():subprocess.run(['cmd','/c','mklink','/J',str(p),str(O)],capture_output=True,check=True)
 assert os.path.samefile(p,O)
 views=json.loads((B/'.project/asset_views.json').read_text());entry=dict(path=p.relative_to(B).as_posix(),target=str(O))
 if entry not in views['junctions']:views['junctions'].append(entry)
 (B/'.project/asset_views.json').write_text(json.dumps(views,indent=2),encoding='utf8')
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text());patch=release['script_resource'];changes=0
 for row in lock['resources']:
  if all(row[k]==patch[k]for k in ['type','group','instance']):row.update(path=prefix+patch['file'],size=(O/patch['file']).stat().st_size,sha256=patch['sha256']);changes+=1
 assert changes==1 and len(lock['resources'])==3942
 lock.update(version='0.26.11',package_sha256=release['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2),encoding='utf8')
 current=json.loads((O/'baseline/current_release.json').read_text());current.pop('installation',None);current.update(version='0.26.11',candidate=True,package=str(r/'Elanvr_OpenForBusiness_TS3.package'),sha256=release['package_sha256'],asset_manifest=str(O/'manifest.json'),assembly_version='0.26.11.0',embedded_3d_enabled=True,native_render_status='user_confirmed_0.26.5_renderer_unchanged',user_testing_preferred=True,carry_mask_status='awaiting_user_visual_validation',in_game_tested=False)
 current['video_audit']='D:/TS3_Modding_Build/OFB/clothing_review_0_26_9_133212/review.json';current['handoff_status']='user_confirmed_0.26.10_other_transitions_fixed';current['carry_mask_status']='awaiting_user_walking_validation'
 if(r/'installation.json').exists():current['installation']=json.loads((r/'installation.json').read_text(encoding='utf-8-sig'))
 (B/'.project/current_release.json').write_text(json.dumps(current,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start)
 p.write_text(s[:start]+'Entrega actual: **0.26.11 candidata**, [brazo de transporte al caminar](docs/CAMINATA_ROPA_0_26_11.md). `.project/current_release.json` registra la instalacion y la validacion visual.'+s[end:],encoding='utf8')
 print('0.26.11 indexed: one changed S3SA, all 3941 non-script resources retain accepted bytes')
if __name__=='__main__':main()
