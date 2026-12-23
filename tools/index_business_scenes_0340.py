"""Record the verified installed overlay and preserve prior per-object views."""
from package_business_scenes_0340 import *
from index_pet_shops_0320 import junction
import copy
def main():
 m=load(O/'candidate/manifest.json');installed=load(O/'candidate/installation.json');assert installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package']);assert sha(installed['backup'])==BASEHASH;proofs()
 backup=O/'metadata_before';assert not backup.exists();backup.mkdir()
 for n in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/n,backup/n)
 lock=load(B/'.project/current_resource_lock.json');assert lock['version']=='0.33.8'and lock['package_sha256']==BASEHASH
 old={tuple(r[k]for k in ['type','group','instance']):r for r in lock['resources']};patches={tuple(r[k]for k in ['type','group','instance']):r for r in m['patches']};assert len(old)==5128 and len(patches)==352 and len(set(patches)&set(old))==1
 views=load(B/'.project/asset_views.json');prefix='resources/generated/overlays/business_scenes_0_34_0/';junction(B/prefix,O,views);rows=[]
 for e in read_index(O/'candidate/Elanvr_OpenForBusiness_TS3.package'):
  k=e[:3];raw=read_resource(O/'candidate/Elanvr_OpenForBusiness_TS3.package',e);row=copy.deepcopy(old[k])if k in old else dict(type=k[0],group=k[1],instance=k[2],original_path=None)
  if k in patches:
   p=patches[k];assert raw==(O/p['file']).read_bytes()and sha(O/p['file'])==p['sha256'];row.update(path=prefix+p['file'],sha256=p['sha256'],size=len(raw))
  else:assert row['sha256']==sha(B/row['path'])and row['size']==len(raw)
  rows.append(row)
 lock.update(version=VERSION,package_sha256=m['package_sha256'],resources=rows);current=load(B/'.project/current_release.json');assert current['version']=='0.33.8'
 current.update(version=VERSION,assembly_version=VERSION+'.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=5479,sources=216,in_game_tested=False,rally_pose_status='user_confirmed_0.33.8_preserved_byte_for_byte',hiring_pose_status='user_confirmed_0.33.8_preserved_byte_for_byte',business_scenes_status='original_finite_scenes_and_native_devices_pending_TS3_visual_test',business_scenes_evidence=prefix+'tests/focused_verification.json',localization_status='23_STBL_byte_identical_to0.33.8_existing_translations_reused')
 dump(B/'.project/current_release.json',current);dump(B/'.project/current_resource_lock.json',lock);dump(B/'.project/asset_views.json',views);dump(O/'indexed.json',dict(status='PASS',version=VERSION,resources=5479,sources=216,package_sha256=m['package_sha256'],native_game_tested=False,saves_changed=False))
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.34.0 candidata instalada**, [escenas de empleados, ventas, extras y dispositivos](docs/ESCENAS_NEGOCIOS_0_34_0.md). Añade 204 clips originales y 147 grafos; llamadas y computadora usan el controlador nativo. Conserva Contratar/¡Somos una piña! confirmados y los 23 idiomas. 5479 recursos/216 fuentes; comprobación visual de las escenas nuevas pendiente.'+s[z:];p.write_text(s,encoding='utf8')
 with (B/'AGENTS.md').open('a',encoding='utf8')as f:f.write('\n- Desde0.34.0 OriginalBusinessSocial conserva SocialInteractionA para compatibilidad pero sustituye Chat por BeginSocialInteraction, receptor propio y grafo original finito; un finish y sync, sin alarma Chat de cinco minutos. Decidir ventas una vez, aplicar efectos después de escena y revalidar cancelación/mundo/receptor/recibo. EmployeeManagement inmediato solo despacha EmployeeOrder; proteger servicios reservados y conservar su Apply compartido. Renuncia conserva decisión y liquidación si no hay interlocutor o se cancela. BusinessDeviceAction encola Phone.Call o Computer.ComputerInteraction reales; no volver a abrir trámites de dispositivo desde el menú inmediato. Usar build_business_scenes_0340/complete_business_graphs_0340: curvas/IK0338, Lookup cabeza, esqueleto infantil, contactos con hemisferio continuo. Conservar los nueve clips Hire/Rally0338 confirmados por usuario. Los grafos compuestos Show/Network enlazan LoopFollow finito sin liberar el driver; no añadir Chat antes. Añadir inicio de browse ANTES de activar consideración y revalidar después. No suavizar claves FK rápidas originales para encubrir fallos de mezcla. Ver docs/ESCENAS_NEGOCIOS_0_34_0.md y pruebas versionadas; 59 suites y lectura binaria no son render TS3.23STBL anteriores idénticos.\n')
 print('Indexed0.34.0; native validation pending')
if __name__=='__main__':main()
