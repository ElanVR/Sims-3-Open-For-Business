"""Index one changed script resource without reclassifying existing UI artwork."""
from pathlib import Path
import json,os,subprocess
from prepare_sim_preview_0264 import B,O,sha
def main():
 r=O/'candidate';release=json.loads((r/'manifest.json').read_text());assert sha(r/'Elanvr_OpenForBusiness_TS3.package')==release['package_sha256']
 prefix='resources/generated/overlays/sim_preview_0_26_4/';p=B/prefix;p.parent.mkdir(parents=True,exist_ok=True)
 if not p.exists():subprocess.run(['cmd','/c','mklink','/J',str(p),str(O)],capture_output=True,check=True)
 assert os.path.samefile(p,O)
 views=json.loads((B/'.project/asset_views.json').read_text());entry=dict(path=p.relative_to(B).as_posix(),target=str(O))
 if entry not in views['junctions']:views['junctions'].append(entry)
 (B/'.project/asset_views.json').write_text(json.dumps(views,indent=2),encoding='utf8')
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text());patch=release['script_resource'];changes=0
 for row in lock['resources']:
  if all(row[k]==patch[k]for k in ['type','group','instance']):row.update(path=prefix+patch['file'],size=(O/patch['file']).stat().st_size,sha256=patch['sha256']);changes+=1
 assert changes==1 and len(lock['resources'])==3942
 lock.update(version='0.26.4',package_sha256=release['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2),encoding='utf8')
 current=dict(version='0.26.4',candidate=True,package=str(r/'Elanvr_OpenForBusiness_TS3.package'),sha256=release['package_sha256'],asset_manifest=str(O/'manifest.json'),assembly_version='0.26.4.0',embedded_3d_enabled=True,native_render_status='awaiting_visual_validation',in_game_tested=False)
 if(r/'installation.json').exists():current['installation']=json.loads((r/'installation.json').read_text(encoding='utf-8-sig'))
 (B/'.project/current_release.json').write_text(json.dumps(current,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start)
 p.write_text(s[:start]+'Entrega actual: **0.26.4 candidata**, [visor de ropa con modelo e iluminación de CAS](docs/PREVIEWS_3D_0_26_4.md). `.project/current_release.json` registra instalación y validación visual.'+s[end:],encoding='utf8')
 print('0.26.4 indexed: one changed S3SA, all 3941 non-script resources retain accepted bytes')
if __name__=='__main__':main()
