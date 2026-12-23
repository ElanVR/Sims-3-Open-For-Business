from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_staff_arrivals_0312 import O,sha
from index_awning_0271 import junction
def main():
 m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));assert m['status']=='PASS'and m['regression_suites']==59 and m['directed_checks']==110
 installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'));assert installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package']) and sha(installed['backup'])==m['baseline_sha256']
 backup=O/'metadata_before';backup.mkdir(exist_ok=True)
 for n in ['current_release.json','current_resource_lock.json','asset_views.json']:
  assert not(backup/n).exists();shutil.copyfile(B/'.project'/n,backup/n)
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/staff_arrivals_0_31_2/';junction(B/prefix,O,plan)
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));assert lock['version']=='0.31.1';patches={(p['type'],p['group'],p['instance']):p for p in m['patches']};changed=0
 for row in lock['resources']:
  k=row['type'],row['group'],row['instance']
  if k in patches:
   p=patches.pop(k);row.update(path=prefix+p['file'],size=(O/p['file']).stat().st_size,sha256=p['sha256']);changed+=1
 assert changed==1 and not patches and len(lock['resources'])==4735
 lock.update(version='0.31.2',package_sha256=m['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8');(B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'));assert current['version']=='0.31.1'
 current.update(version='0.31.2',assembly_version='0.31.2.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,in_game_tested=False,localization_status='23_STBL_byte_identical_to_0.31.1_existing_localized_pending_purchase_tooltip',arrival_status='public_staff_reserved_routable_row_pending_native_test',idle_status='native_per_sim_unique_idle_suppression_with_original_value_restoration_pending_native_test',checkout_entry_status='browsing_customer_can_enter_native_checkout_flow_pending_native_test',restaurant_menu_status='unpaid_purchase_condition_has_localized_tooltip',native_crash_status='2026_11_02_095728_access_violation_0x41_exact_managed_cause_unidentified',arrivals_evidence=prefix+'tests/verification.json')
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.31.2 candidata**, [llegadas, espera y acceso al pago](docs/LLEGADAS_Y_PAGO_0_31_2.md). Personal público generado en posiciones reservadas y separadas; gestos especiales de espera suprimidos durante sus roles; Pagar compra permite entrar a la cola desde Browsing y Pedir mesa explica las compras pendientes. Conserva 4734 recursos y 23 idiomas. Pasan 59 suites, 110 comprobaciones y tres controles negativos. El cierre nativo del 2 de noviembre sigue sin causa exacta identificada. Pendiente la prueba del usuario en TS3.'+s[z:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md';s=p.read_text(encoding='utf8')
 if 'Desde 0.31.2'not in s:
  with p.open('a',encoding='utf8')as f:f.write('\n- Desde 0.31.2 StaffArrival reserva antes de Instantiate(Vector3) posiciones routables separadas, fila1.8m/distancia minima1.25m con FGLmax.6, y libera en finally; sin hueco difiere. No vuelvas a Instantiate(Lot) para personal publico ni muevas actores ya creados. Road orientations es Quaternion[], usa VRotate. BusinessIdlePolicy conserva/restaura DisallowUniqueIdleAnimations por Sim del rol; nada global, respeta seleccionables/descansos/cierre. PayAtRegister.Available permite Browsing con impagados para entrar a cola: CanCheckout exige WaitingForCheckout y sigue siendo solo guardia del cobro real. Revalida en Test y Run, conserva caja/recibo/contabilidad. Pedir mesa da tooltip localizado existente ante compra pendiente; no ignores el bloqueo. Crash20261102 09:57:28 es lectura nativa0x41, sin metodo administrado demostrado: no lo presentes como corregido ni lo atribuyas a memoria/bolsa sin evidencia. Solo S3SA cambia;4734recursos y23STBL identicos,59suites/110checks/3negativos con limites nativos simulados. Ver docs/LLEGADAS_Y_PAGO_0_31_2.md.\n')
 shutil.copyfile(B/'docs/LLEGADAS_Y_PAGO_0_31_2.md',O/'candidate/LEEME.md');shutil.copyfile(B/'tools/install_staff_arrivals_0312.ps1',O/'candidate/install_0.31.2.ps1')
 print('Installed 0.31.2 indexed; only S3SA replaced. Native gameplay test pending; native crash cause unproven.')
if __name__=='__main__':main()
