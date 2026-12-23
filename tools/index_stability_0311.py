from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_stability_0311 import O,sha
from index_awning_0271 import junction

def main():
 m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));assert m['status']=='PASS'and m['regression_suites']==59 and m['directed_checks']==226
 installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'));assert installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])
 assert sha(installed['backup'])==m['baseline_sha256']
 backup=O/'metadata_before';backup.mkdir(exist_ok=True)
 for n in ['current_release.json','current_resource_lock.json','asset_views.json']:
  assert not(backup/n).exists();shutil.copyfile(B/'.project'/n,backup/n)
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/stability_0_31_1/';junction(B/prefix,O,plan)
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));assert lock['version']=='0.31.0'
 patches={(p['type'],p['group'],p['instance']):p for p in m['patches']};changed=0
 for row in lock['resources']:
  k=row['type'],row['group'],row['instance']
  if k in patches:
   p=patches.pop(k);row.update(path=prefix+p['file'],size=(O/p['file']).stat().st_size,sha256=p['sha256']);changed+=1
 assert changed==1 and not patches and len(lock['resources'])==4735
 lock.update(version='0.31.1',package_sha256=m['package_sha256'])
 (B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8')
 (B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'));assert current['version']=='0.31.0'
 current.update(version='0.31.1',assembly_version='0.31.1.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,in_game_tested=False,localization_status='23_STBL_byte_identical_to_0.31.0_no_new_visible_text',public_staff_status='native_uniform_fallbacks_and_bounded_retries_pending_native_test',business_use_status='persistable_queue_callback_and_legacy_listener_cleanup_pending_native_test',visit_recovery_status='failed_arrivals_and_orphan_diners_released_other_business_protected_pending_native_test',employment_recovery_status='existing_private_contracts_native_resignation_pending_native_test',employee_break_status='original_thresholds_preserved_home_recovery_after_60m_no_progress_pending_native_test',stability_evidence=prefix+'tests/verification.json')
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a)
 s=s[:a]+'Entrega actual: **0.31.1 candidata**, [recuperación de sesiones y empleados](docs/RECUPERACION_0_31_1.md). Corrige callbacks de colas al cargar, uniformes públicos sin plantilla, visitas abandonadas, carreras nativas reasignadas y descansos sin progreso. Conserva precios, fórmulas de necesidades y los 4734 recursos ajenos a la DLL, incluidas las 23 traducciones. Pasan 59 suites, 226 comprobaciones dirigidas y seis controles negativos. Pendiente la prueba nativa del usuario.'+s[z:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md';s=p.read_text(encoding='utf8')
 if 'Desde 0.31.1'not in s:
  with p.open('a',encoding='utf8')as f:f.write('\n- Desde 0.31.1 BusinessUseRules.Watch es persistible; Sim/Queue/Callback/Busy/Generation y diccionario runtime son transitorios. El callback real es Changed, con guardias de identidad/generacion; conserva la asignacion anonima no suscrita y la identidad IL <>c__DisplayClass2.<WatchSim>b__1 para saves0.31.0. Retira solo listeners propios restaurados, conservando terceros. CommunityStaff usa fallbacks nativos reales: PTGroceryStoreClerk y PTDaySpaReceptionist NO tienen uniformes en Careers.xml; no vuelvas a inventarlos en dobles. Conserva uniformes validos y servicios reservados, retries10/30/120/360min sin reiniciar badges/skills. VisitLifecycle libera viajes finalizados y enlaces dining huerfanos antes de CustomerDuty, conserva viajes nativos vivos y acciones en otro negocio; reutiliza liquidacion/retorno existente. EmployeeEmployment aplica ReleaseOccupation virtual a contratos privados existentes, sin teletransportar ni borrar carrera; respeta salida diferida de madriguera. EmployeeBreaks no cambia MustStop/Modifier ni descanso/renuncia: tras60min sin progreso y sin accion restaurativa usa SendEmployeeHome; conserva minimos, mejora real y ordenes del jugador. Observadores transitorios se limpian en Bootstrap. Excepciones ordinarias de Instantiate se contienen por trabajador, ResetException se propaga. No rebalancees perdidas contables sin evidencia. Solo S3SA cambia,4734recursos/23STBL identicos;59suites,226checks y6negativos con motor simulado. Falta prueba nativa del usuario. Ver docs/RECUPERACION_0_31_1.md y tools/finalize_stability_0311.py.\n')
 shutil.copyfile(B/'docs/RECUPERACION_0_31_1.md',O/'candidate/LEEME.md')
 shutil.copyfile(B/'tools/install_stability_0311.ps1',O/'candidate/install_0.31.1.ps1')
 print('Installed 0.31.1 indexed: one S3SA replacement, 4734 preserved resources; native game verification pending.')
if __name__=='__main__':main()
