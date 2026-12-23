from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_service_staff_0310 import O,sha
from index_awning_0271 import junction
def main():
 m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));assert m['status']=='PASS'and m['regression_suites']==59
 installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'));assert installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])
 backup=O/'metadata_before';backup.mkdir(exist_ok=True)
 for n in['current_release.json','current_resource_lock.json','asset_views.json']:
  if not(backup/n).exists():shutil.copyfile(B/'.project'/n,backup/n)
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/service_staff_0_31_0/';junction(B/prefix,O,plan)
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));assert lock['version']=='0.30.16';patches={(p['type'],p['group'],p['instance']):p for p in m['patches']};changed=0
 for row in lock['resources']:
  k=row['type'],row['group'],row['instance']
  if k in patches:
   p=patches.pop(k);row.update(path=prefix+p['file'],size=(O/p['file']).stat().st_size,sha256=p['sha256']);changed+=1
 assert changed==24 and len(patches)==19
 for k,p in sorted(patches.items()):lock['resources'].append(dict(type=k[0],group=k[1],instance=k[2],path=prefix+p['file'],size=(O/p['file']).stat().st_size,sha256=p['sha256'],original_path=None))
 assert len(lock['resources'])==4735;lock.update(version='0.31.0',package_sha256=m['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8');(B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'));assert current['version']=='0.30.16'
 current.update(version='0.31.0',assembly_version='0.31.0.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,in_game_tested=False,localization_status='safe_numeric_algorithm_preserved_four_new_phrases_in_23_STBL',public_staff_status='job_uniforms_silver_badges_high_skills_no_status_sphere_pending_native_test',employee_marker_status='original_TS2_3d_mesh_nonoccupying_nonbinding_head_attachment_pending_native_test',business_use_status='native_menu_commodity_map_and_queue_restrictions_pending_native_test',business_opening_status='confirmed_registration_and_owned_community_picker_under_native_real_estate_pending_native_test',owner_return_home_status='last_active_household_owner_without_manager_autonomous_return_guard_pending_native_test',service_staff_evidence=prefix+'candidate/manifest.json')
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.31.0 candidata**, [empleados, autonomía y apertura de negocios](docs/EMPLEADOS_NEGOCIOS_0_31_0.md). NPC públicos con uniformes de trabajo, insignias de plata y habilidades altas; indicadores 3D para empleados privados, restricciones de uso y protección del último propietario. Aperturas confirmadas y selector de solares comunitarios propios desde Bienes Inmuebles en cualquier computadora. Conserva 23 idiomas y los recursos anteriores. Pendiente la prueba nativa del usuario.'+s[z:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md';s=p.read_text(encoding='utf8')
 if 'Desde 0.31.0'not in s:
  with p.open('a',encoding='utf8')as f:f.write('\n- Desde 0.31.0 CommunityStaff prepara solo empleados humanos generados del hogar NPC en negocios PublicCommunity sin propietario pleno. Conserva la inicializacion persistente: siete insignias plata666 y habilidades legales al80%, sin rebajar progreso posterior; compone uniformes nativos por tarea sin asignar carreras. Revalida tras construir ropa y libera fuentes temporales. EmployeeMarkers usa la malla original plumbobEmployee con cuatro colores, ochoLOD y fabrica Sims3.Gameplay.Objects.ElanvrBusiness.EmployeeStatusSphere. Enlaza por ISlots.AttachToBone con occupySlot=false y forceBindPose=false: la sobrecarga publica Slots.AttachToBone fuerza bind pose. No crees controladores del actor ni reutilices el sprite. UI Tick solo encola al simulador; Stop y recuperacion retiran geometria. PublicCommunity no muestra marcadores. BusinessUseRules envuelve menu y mapa de autonomia, observa colas y restaura antes de SaleUse; conserva compras y servicios propios. Bloquea guitarra/computadora/lectura/tareas en negocios abiertos salvo orden dirigida del hogar activo. Protege el regreso autonomo del ultimo propietario operativo en su negocio comunitario sin gerente; conserva orden manual. Confirma todas las rutas de registro; la computadora usa el arbol nativo Bienes Inmuebles y ofrece solo solares comunitarios plenamente propios del mundo actual, sin compra ni cobro, revalidando tras modales. Registro remoto no elimina la supervision existente. Cuatro frases nuevas en23STBL; pregunta de casa original EP9 STR#7FB06133:12D index0 en22idiomas. Formateador seguro0.30.3 identico. 59suites,196casos,50514checks numericos,4negativos y8LOD son evidencia local con limites nativos simulados; falta prueba TS3. 4692recursos0.30.16 identicos,24reemplazados y19nuevos. Ver docs/EMPLEADOS_NEGOCIOS_0_31_0.md.\n')
 shutil.copyfile(B/'docs/EMPLEADOS_NEGOCIOS_0_31_0.md',O/'candidate/LEEME.md')
 p=B/'docs/PROGRESO_0_31_0.md';p.write_text('# Entrega 0.31.0\n\nCandidata empaquetada, verificada e instalada con copia de respaldo. Las 59 suites, los 196 casos dirigidos y las comprobaciones de los 23 idiomas pasan. La prueba nativa queda a cargo del usuario.\n\nConsulta [el informe completo](EMPLEADOS_NEGOCIOS_0_31_0.md).\n',encoding='utf8')
 print('Installed 0.31.0 indexed: 4735 resources; original assets preserved; native game verification pending')
if __name__=='__main__':main()
