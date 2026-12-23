from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_ticket_lifecycle_0313 import O,sha
from index_awning_0271 import junction

def main():
 m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'));assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])
 (O/'metadata_before').mkdir(exist_ok=True)
 for n in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/n,O/'metadata_before'/n)
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/ticket_lifecycle_0_30_13/';junction(B/prefix,O,plan)
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));assert lock['version']=='0.30.12';patch,=m['patches'];changed=0
 for row in lock['resources']:
  if (row['type'],row['group'],row['instance'])==(patch['type'],patch['group'],patch['instance']):row.update(path=prefix+patch['file'],size=patch['size'],sha256=patch['sha256']);changed+=1
 assert changed==1 and len(lock['resources'])==4656;lock.update(version='0.30.13',package_sha256=m['package_sha256'])
 (B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8');(B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'));assert current['version']=='0.30.12'
 current.update(version='0.30.13',assembly_version='0.30.13.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,in_game_tested=False,ticket_status='shared_immediate_start_and_terminal_decline_pending_native_validation',ticket_evidence=prefix+'lifecycle_verification.json')
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.30.13 candidata**, [Electrón-Ticket: apertura y rechazo](docs/ELECTRON_TICKET_0_30_13.md). La máquina y el teléfono comparten la apertura completa; el rechazo se conserva hasta abandonar el solar. Mantiene los 23 idiomas y todos los recursos de objetos. Pendiente de probar en TS3.'+s[z:];p.write_text(s,encoding='utf8')
 with (B/'AGENTS.md').open('a',encoding='utf8')as f:
  f.write('\n- Desde 0.30.13 la creación inmediata del teléfono y Electrón-Ticket usa BusinessUI.StartBusiness: Market.Create neutro Retail, precio normal, SetOpen y HUD. No abras automáticamente negocios antiguos cerrados ni cambies el contrato neutral de Market.Create usado por otros registros. AdmissionRefusals persiste el rechazo de clientes no seleccionables hasta que dejen físicamente el solar; compruébalo en Observe, Admit, Recruit, Gate y Queue. RefreshFreeList limpia ambas listas al salir incluso sin máquinas presentes, inicializa el campo ausente de partidas antiguas y conserva una visita posterior sin cooldown arbitrario. Refuse es idempotente para no repetir fidelidad; respeta liquidación de compras/comida, acceso gratuito y control de Sims seleccionables. El finally de TicketUse modifica reintento solo si conserva AdmissionAction después de la salida nativa; nunca borra AdmissionLeaving del sucesor. Conserva todo el flujo 0.30.12. Las 59 suites, 45 casos de flujo y 29 de ciclo de vida y cinco negativos son pruebas locales con motor simulado; no prueban rutas o autonomía nativas. Solo S3SA cambia, 4655 recursos y 23 STBL idénticos. Ver docs/ELECTRON_TICKET_0_30_13.md y tools/verify_ticket_lifecycle_0313.py.\n')
 print('Indexed ticket lifecycle 0.30.13; 1 script resource changed, 4655 resources preserved')
if __name__=='__main__':main()
