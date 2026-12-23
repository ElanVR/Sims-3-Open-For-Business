from pathlib import Path
import json,sys,hashlib,shutil
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/awning_rules_0_30_8');sys.path[:0]=[str(B),str(B/'tools')]
from index_awning_0271 import junction
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'))
 assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])
 (O/'metadata_before').mkdir(exist_ok=True)
 for n in ['current_release.json','current_resource_lock.json']:shutil.copyfile(B/'.project'/n,O/'metadata_before'/n)
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/awning_rules_0_30_8/'
 junction(B/prefix,O,plan);junction(B/'ui/awning_tool/layouts/revisions/0.30.8/packaged',O/'ui',plan)
 (B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));assert lock['version']=='0.30.7'
 patch={(r['type'],r['group'],r['instance']):r for r in m['patches']};n=0
 for row in lock['resources']:
  r=patch.get((row['type'],row['group'],row['instance']))
  if r:
   p=O/r['file'];assert sha(p)==r['sha256'];row.update(path=prefix+p.relative_to(O).as_posix(),size=p.stat().st_size,sha256=sha(p));n+=1
 assert n==2 and len(lock['resources'])==4166
 lock.update(version='0.30.8',package_sha256=m['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'));assert current['version']=='0.30.7'
 current.update(version='0.30.8',assembly_version='0.30.8.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,in_game_tested=False,awning_status='wall_mount_visibility_ctrl_only_candidate',awning_ui_status='ctrl_only_erase_preserves_0.30.6_lifecycle',awning_support_status='user_confirmed_0.30.7_anchors_wall_suppression_candidate',awning_visibility_status='shared_hud_walls_up_only_pending_native_test',last_user_confirmed_working='0.30.3')
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start);s=s[:start]+'Entrega actual: **0.30.8 candidata**, [toldos adosados, visibilidad y borrado con Ctrl](docs/TOLDOS_REGLAS_0_30_8.md). Conserva los anclajes 0.30.7 confirmados por el usuario; requiere comprobación visual en TS3. Conserva geometría y localización.'+s[end:];p.write_text(s,encoding='utf8')
 p=B/'ui/awning_tool/README.md';s=p.read_text(encoding='utf8');s+='\n## Revisión 0.30.8\n\n[Toldos adosados, paredes completas y herramienta con Ctrl](../../docs/TOLDOS_REGLAS_0_30_8.md). Catálogo empaquetado en `layouts/revisions/0.30.8/packaged/`. Botón y marcador permanecen en sus revisiones anteriores.\n';p.write_text(s,encoding='utf8')
 print('Indexed 0.30.8: catalog and script patched; 4164 resources preserved; visual game validation pending.')
if __name__=='__main__':main()
