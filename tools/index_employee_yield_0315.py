from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_employee_yield_0315 import O,sha
from index_awning_0271 import junction
def main():
 m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));assert m['status']=='PASS'
 installation=O/'candidate/installation.json';installed=json.loads(installation.read_text(encoding='utf-8-sig'))if installation.exists()else None
 if installed:assert installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])
 backup=O/'metadata_before';backup.mkdir(exist_ok=True)
 for n in ['current_release.json','current_resource_lock.json','asset_views.json']:
  dst=backup/n
  if not dst.exists():shutil.copyfile(B/'.project'/n,dst)
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/employee_yield_0_30_15/';junction(B/prefix,O,plan)
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));assert lock['version']in['0.30.14','0.30.15'];patch,=m['patches'];changed=0
 for row in lock['resources']:
  if (row['type'],row['group'],row['instance'])==(patch['type'],patch['group'],patch['instance']):row.update(path=prefix+patch['file'],size=patch['size'],sha256=patch['sha256']);changed+=1
 assert changed==1 and len(lock['resources'])==4716;lock.update(version='0.30.15',package_sha256=m['package_sha256'])
 (B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8');(B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'));assert current['version']in['0.30.14','0.30.15']
 current.update(version='0.30.15',assembly_version='0.30.15.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),in_game_tested=False,employee_yield_status='native_push_protocol_integrated_pending_user_route_validation',employee_yield_evidence=prefix+'yield_verification.json')
 if installed:current['installation']=installed
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.30.15 candidata**, [empleados que ceden el paso](docs/EMPLEADOS_CEDER_PASO_0_30_15.md). Integra el protocolo nativo de TS3 para despejar rutas y sillas, respeta los servicios reservados y reanuda los puestos tras el movimiento. Conserva íntegros los objetos, interfaces y 23 idiomas de 0.30.14. Verificación local completada; pendiente la prueba de rutas en TS3.'+s[z:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md';s=p.read_text(encoding='utf8')
 if 'Desde 0.30.15'not in s:
  with p.open('a',encoding='utf8')as f:f.write('\n- Desde 0.30.15 los cuatro idles de puesto y la espera del recepcionista tras llegar implementan IBePushedCanCancel. Devuelve Allow, no AllowForHigherPriority: las huellas de las sillas usan prioridad Zero. Conserva BePushed/RouteAway tipados en EmployeeDuty; no abras la autonomía general ni canceles servicios activos de caja/salón/cocina. YieldIdle termina por StageComplete solo cuando el motor ha encolado el movimiento. EmployeeRouting reanuda el mismo puesto después de salir el movimiento de la cola, revalidando generación, asignación, cierre, retirada y órdenes nuevas; Stop libera sus intenciones efímeras. Al ceder el recepcionista, HostCompleted confirma acompañamiento, no asiento: difiere ReturnToPodium tanto en Completed como Tick mientras Pending, o su prioridad CriticalNPCBehavior cancela BePushed. Los 59 casos dirigidos ejecutan métodos reales y el despachador nativo PushSimsStatic con rutas/colas simuladas; cuatro negativos incluyen la espera anterior. Las 59 suites y 72 casos del coordinador no prueban locomoción nativa. Solo S3SA cambia: 4715 recursos restantes y 23 STBL idénticos. Ver docs/EMPLEADOS_CEDER_PASO_0_30_15.md y tools/verify_employee_yield_0315.py.\n')
 print('Indexed employee yield 0.30.15; installed='+str(installed is not None))
if __name__=='__main__':main()
