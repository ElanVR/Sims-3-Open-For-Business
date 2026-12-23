from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_ticket_flow_0312 import O,sha
from index_awning_0271 import junction
def main():
 m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'));assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])
 (O/'metadata_before').mkdir(exist_ok=True)
 for n in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/n,O/'metadata_before'/n)
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/ticket_flow_0_30_12/';junction(B/prefix,O,plan)
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));assert lock['version']=='0.30.11';patch,=m['patches'];changed=0
 for row in lock['resources']:
  if (row['type'],row['group'],row['instance'])==(patch['type'],patch['group'],patch['instance']):row.update(path=prefix+patch['file'],size=patch['size'],sha256=patch['sha256']);changed+=1
 assert changed==1 and len(lock['resources'])==4656;lock.update(version='0.30.12',package_sha256=m['package_sha256'])
 (B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8');(B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'));assert current['version']=='0.30.11'
 current.update(version='0.30.12',assembly_version='0.30.12.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,in_game_tested=False,ticket_status='original_admission_browse_subscription_sales_and_date_flow_pending_native_validation',ticket_evidence=prefix+'flow_verification.json')
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.30.12 candidata**, [Electrón-Ticket y flujo de clientes](docs/ELECTRON_TICKET_0_30_12.md). Integra visitantes, consideración junto a la máquina, ventas y entrada de la pareja. Conserva los recursos y los 23 idiomas. Pendiente de probar en TS3.'+s[z:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md'
 with p.open('a',encoding='utf8')as f:f.write('\n- Desde 0.30.12 Electrón-Ticket descubre visitantes del solar mediante TicketVisitors antes del despacho normal, solo si está encendido. No esperes a que toda la cola esté vacía: cede autonomía ordinaria y VisitCommunityLot ya llegado, preservando órdenes dirigidas, trabajo, escuela, necesidades y emergencias. TicketBrowsing posee visita/recibo/máquina/generación y la consideración solo empieza tras acercarse; la impresión reserva después. Los relevos de ventas conservan barra y tarifa: al continuar, separa únicamente el TicketUse predecesor conocido, porque CancelInteraction puede tardar en retirarlo; su Cleanup no libera al sucesor. Mantén precio negociado en renovaciones, fidelidad original y TicketDates para la pareja de un comprador seleccionable. Usa prioridad UserDirected como Browse y las protecciones de CustomerDuty; no restaures CriticalNPCBehavior bloqueando las ventas. Los 45 casos ejecutan los cuatro controladores y los dos métodos sociales reales, con cuatro negativos incluidos los controladores 0.30.11; las llamadas nativas son dobles y falta prueba en TS3. Solo S3SA cambia; conserva los 4655 recursos restantes y las 23 STBL. El rótulo de evaluación usa la clave existente Boleto Electrón-Ticket. Ver docs/ELECTRON_TICKET_0_30_12.md.\n')
 print('Indexed ticket flow 0.30.12; 1 script resource changed, 4655 resources preserved')
if __name__=='__main__':main()
