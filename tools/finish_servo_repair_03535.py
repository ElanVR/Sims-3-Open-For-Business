"""Record the full installed candidate and exact source checkpoint."""
from pathlib import Path
import sys,json,hashlib,shutil
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT));import project
S=Path('D:/TS3_Modding_Build/OFB/servo_cancel_sync_0_35_35');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.35');C=S/'checkpoint'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def write(p,d):p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 i=read(S/'installation.json');m=read(R/'Elanvr_OpenForBusiness_TS3.manifest.json');assert i['installed_sha256']==m['package_sha256']and i['game_was_closed']and not i['saves_changed']
 for n,h in read(S/'frozen_inputs.json').items():assert sha(ROOT/n)==h,n
 p=ROOT/'.project/current_release.json';d=read(p);d.update(version='0.35.35',candidate=True,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(R/'Elanvr_OpenForBusiness_TS3.manifest.json'),assembly_version='0.35.35.0',resources=7049,sources=282,installation=i,in_game_tested=False,servo_water_status='Cancellation pose return overlaps exit; redundant post-motion idle removed; native visual timing pending',servo_water_report=str(S/'verification.json'),servo_trace_audit=str(S/'trace_audit.json'),servo_rollback_package=m['base'],servo_rollback_sha256=m['base_sha256']);write(p,d)
 p=ROOT/'README.md';lines=p.read_text(encoding='utf8').splitlines();n=next(i for i,l in enumerate(lines)if l.startswith('Entrega actual:'));lines[n]='Entrega actual: **0.35.35 candidata instalada**, [sincronización de cancelación](docs/SERVO_REPARACION_0_35_35.md). El retorno de pose de Servo se prepara durante la salida del reparador, sin espera serial ni idle redundante después. Conserva barrera de reconocimiento, salidas graves, animación original34 y reparaciones exitosas33. Dos fuentes, solo DLL,7048 recursos idénticos de7049. Pruebas específicas, nueve gates y59 suites pasaron; temporización visual35 pendiente';p.write_text('\n'.join(lines)+'\n',encoding='utf8')
 p=ROOT/'AGENTS.md';t=p.read_text(encoding='utf8');rule='- 0.35.35: usuario confirma cancelación34 se ve bien, pero reparador queda retenido al terminar mientras Servo sigue en postura de reparación. Confirma que sucede SOLO al cancelar. CancelRepair pedía RequestBrokenPoseReturn DESPUÉS de WaitMotionCancel, serializando latencia del task de Servo. Pedir retorno antes de comenzar salida, mantener cuerpo cubierto y barrera de BrokenPoseReturned, y quitar Idle redundante del reparador antes de Exit. Reintentar petición solo si la temprana falló; mantener plazo/contexto de fallback, sin soltar Servo antes de reconocer pose. No recortar clips ni tocar grafos, marcadores, Queue/Command o éxito. Prueba temporal de controladores: salida10ticks, retorno5ticks, cierre total10 y cero idle posterior; exact34 falla con15ticks/idle. Dos fuentes Bootstrap/Secondary,282 total; solo DLL cambia,7048 recursos íntegros/7049total. Fronteras simuladas no prueban temporización C++; respaldo34. Ver docs/SERVO_REPARACION_0_35_35.md.\n\n';assert rule not in t;p.write_text(t.replace('# Trabajo en este proyecto\n\n','# Trabajo en este proyecto\n\n'+rule,1),encoding='utf8')
 sources={}
 for row in project.current_sources():
  n=row['new'];assert sha(ROOT/n)==m['production_source_hashes'][n]==sha(C/'sources'/n);sources[n]=sha(ROOT/n)
 files=['AGENTS.md','README.md','.project/current_release.json','.project/current_sources.json','docs/SERVO_REPARACION_0_35_35.md','build/Elanvr_OpenForBusiness.dll','build/compile_manifest.json','build/ticket_0_21_2_stamp.json','build/ticket_0_21_2_tests.json',*[str(p.relative_to(ROOT))for folder in ['tools','tests']for p in(ROOT/folder).glob('*03535*')]];extra={}
 for n in files:
  dest=C/n;dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(ROOT/n,dest);extra[n]=sha(dest)
 for n in ['verification.json','regression.json','trace_audit.json','installation.json','frozen_inputs.json','assets_manifest.json']:
  shutil.copy2(S/n,C/n);shutil.copy2(S/n,R/n)
 shutil.copy2(ROOT/'docs/SERVO_REPARACION_0_35_35.md',R/'PRUEBA_Y_REVERSION.md')
 write(C/'checkpoint.json',dict(version='0.35.35',sources=sources,files=extra,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),package_sha256=m['package_sha256'],native_game_executed=False))
 write(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/checkpoints/current_development.json'),dict(version='0.35.35',checkpoint=str(C),installed_package=i['installed_package'],sha256=i['installed_sha256']))
 print('Installed 03535 candidate recorded; 282 canonical sources match checkpoint.')
if __name__=='__main__':main()
