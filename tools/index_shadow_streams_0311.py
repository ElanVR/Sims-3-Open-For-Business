from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from prepare_shadow_streams_0311 import O,sha
from index_awning_0271 import junction
def main():
 m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'));assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])
 (O/'metadata_before').mkdir(exist_ok=True)
 for n in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/n,O/'metadata_before'/n)
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/shadow_streams_0_30_11/';junction(B/prefix,O,plan)
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));assert lock['version']=='0.30.10'
 patches={(r['type'],r['group'],r['instance']):r for r in m['patches']};oldkeys=set();changed=0
 for row in lock['resources']:
  k=(row['type'],row['group'],row['instance']);oldkeys.add(k);r=patches.get(k)
  if r:row.update(path=prefix+r['file'].replace('\\','/'),size=r['size'],sha256=r['sha256']);changed+=1
 added=0
 for k,r in patches.items():
  if k not in oldkeys:lock['resources'].append(dict(type=k[0],group=k[1],instance=k[2],path=prefix+r['file'].replace('\\','/'),size=r['size'],sha256=r['sha256'],original_path=None));added+=1
 assert changed==491 and added==0 and len(lock['resources'])==4656
 lock.update(version='0.30.11',package_sha256=m['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8')
 (B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'));assert current['version']=='0.30.10'
 current.update(version='0.30.11',assembly_version='0.30.11.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,in_game_tested=False,shadow_status='native_shadow_stream_resource_aliases_corrected_pending_user_render_validation',shadow_assets_manifest=prefix+'assets_manifest.json',last_user_confirmed_working='0.30.8')
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start);s=s[:start]+'Entrega actual: **0.30.11 candidata**, [tipos nativos de buffers de sombra](docs/SOMBRAS_STREAMS_0_30_11.md). Corrige 980 tipos de recurso en las 490 sombras sin cambiar sus cuerpos ni las mallas visibles. Pendiente de comprobar en TS3.'+s[end:];p.write_text(s,encoding='utf8')
 print('Indexed 0.30.11: 490 shadow resources with 980 native buffer types; all render bodies, visible models and prior corrections preserved.')
if __name__=='__main__':main()
