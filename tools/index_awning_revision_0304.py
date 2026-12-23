"""Index a verified, installed 0.30.4 package; preserve earlier asset snapshots."""
from pathlib import Path
import json,sys,hashlib,shutil
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/awning_revision_0_30_4');sys.path[:0]=[str(B),str(B/'tools')]
from index_awning_0271 import junction
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 m=json.loads((O/'candidate/manifest.json').read_text());installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'))
 assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])
 (O/'metadata_before').mkdir(exist_ok=True)
 for n in ['current_release.json','current_resource_lock.json']:shutil.copyfile(B/'.project'/n,O/'metadata_before'/n)
 plan=json.loads((B/'.project/asset_views.json').read_text());prefix='resources/generated/overlays/awning_revision_0_30_4/'
 junction(B/prefix,O,plan);junction(B/'ui/awning_tool/layouts/revisions/0.30.4/packaged',O/'ui',plan)
 (B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 lock=json.loads((B/'.project/current_resource_lock.json').read_text());assert lock['version']=='0.30.3'
 patch={(r['type'],r['group'],r['instance']):r for r in m['patches']};n=0
 for row in lock['resources']:
  r=patch.get((row['type'],row['group'],row['instance']))
  if r:
   p=O/r['file'];assert sha(p)==r['sha256'];row.update(path=prefix+p.relative_to(O).as_posix(),size=p.stat().st_size,sha256=sha(p));n+=1
 assert n==3 and len(lock['resources'])==4166
 lock.update(version='0.30.4',package_sha256=m['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text());assert current['version']=='0.30.3'
 current.update(version='0.30.4',assembly_version='0.30.4.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,in_game_tested=False,awning_status='native_catalog_context_bounded_layout_wall_reflow_candidate',awning_orientation_status='original_broad_junction_masks_corrected_visual_validation_pending',last_user_confirmed_working='0.30.3',game_locale='es-ES',localization_policy='all_future_visible_text_localized_TS2_terms_preferred',localization_status='proven_0.30.3_numeric_helper_and_23_STBL_preserved')
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start)
 s=s[:start]+'Entrega actual: **0.30.4 candidata**, [toldos e integración con Construir](docs/TOLDOS_0_30_4.md). Juego restaurado al español. La localización 0.30.3 confirmada se conserva; la interfaz y las uniones nuevas esperan comprobación visual.'+s[end:];p.write_text(s,encoding='utf8')
 p=B/'ui/awning_tool/README.md';s=p.read_text(encoding='utf8');s+='\n## Revisión 0.30.4\n\n[Integración con el estado de Construir, catálogo estable y actualización tras paredes](../../docs/TOLDOS_0_30_4.md). Los dos layouts empaquetados actuales están en `layouts/revisions/0.30.4/packaged/`.\n';p.write_text(s,encoding='utf8')
 print('Indexed 0.30.4: three resources patched, 4163 preserved, Spanish restored; native visual validation pending.')
if __name__=='__main__':main()
