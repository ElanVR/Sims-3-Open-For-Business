"""Record the full installed candidate and exact source checkpoint."""
from pathlib import Path
import sys,json,hashlib,shutil
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT));import project
S=Path('D:/TS3_Modding_Build/OFB/servo_cancel_0_35_34');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.34');C=S/'checkpoint'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def write(p,d):p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 i=read(S/'installation.json');m=read(R/'Elanvr_OpenForBusiness_TS3.manifest.json');assert i['installed_sha256']==m['package_sha256']and i['game_was_closed']and not i['saves_changed']
 for n,h in read(S/'frozen_inputs.json').items():assert sha(ROOT/n)==h,n
 p=ROOT/'.project/current_release.json';d=read(p);d.update(version='0.35.34',candidate=True,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(R/'Elanvr_OpenForBusiness_TS3.manifest.json'),assembly_version='0.35.34.0',resources=7049,sources=282,installation=i,in_game_tested=False,servo_water_status='Animated user-cancel exit with acknowledged broken-pose return; native visual test pending',servo_water_report=str(S/'verification.json'),servo_trace_audit=str(S/'trace_audit.json'),servo_rollback_package=m['base'],servo_rollback_sha256=m['base_sha256']);write(p,d)
 p=ROOT/'README.md';lines=p.read_text(encoding='utf8').splitlines();n=next(i for i,l in enumerate(lines)if l.startswith('Entrega actual:'));lines[n]='Entrega actual: **0.35.34 candidata instalada**, [cancelación animada de reparación](docs/SERVO_REPARACION_0_35_34.md). Cancelar reproduce salida original del reparador con Servo averiado y devuelve la pose al task de Servo antes de cerrar la escena. Solo UserCanceled se drena; causas graves conservan limpieza inmediata. Conserva reparación terminada sin segundo encendido y prioridad32. Cuatro fuentes,7049 recursos;7044 anteriores idénticos. Pruebas dirigidas, nueve gates y59 suites pasaron; render nativo34 pendiente';p.write_text('\n'.join(lines)+'\n',encoding='utf8')
 p=ROOT/'AGENTS.md';t=p.read_text(encoding='utf8');rule='- 0.35.34 añade CancelRepair explícito en Run, nunca finally. Native InteractionQueue usa UserCanceled0x20; Canceled0xA20 también incluye script/posture: no ignorar el agregado. Drenar únicamente UserCanceled mientras dueño/generación/solar/modo siguen válidos; parar aprendizaje antes de salida. Usar stop original del reparador rebakeado contra repairee-loop averiado a0.7m, privado; Cancel en grafoRepair usa ese x y loopY existente, sin StopY exitoso. Retorno pide al task de Servo Wait privado NormalPlus, señal síncrona one-shot59990 más4ticks de mezcla; escena sigue cubriendo cuerpo hasta BrokenPoseReturned. Si no hay Wait se encola uno por lease propio. Acquire del retorno omite Idle; carrier privado conserva estados normales y cuerpo con prioridad heredada15000. GiveBack/Stop limpian ReturningPoses; no animar desde Dispose. Cancel no CompleteRepair/Boot ni curación; severe/world/reset no fuerzan salida; tiempo de salida acotado y diagnósticoCANCEL_BEGIN/MOTION_END/POSE_READY/END/ABORTED. Reparación exitosa33 y cortes32 intactos. Cuatro fuentes Bootstrap/Secondary/Command/Fault,282 total; modifica DLL y grafoRepair y añade3 recursos privados (stopX, poseAlias exacta+marker, carrierReturn);7049total/7044 previos idénticos, todos los CLIP anteriores idénticos. Comparación de mallas fuera del motor y pruebas no certifican mezcla C++; respaldo33. Ver docs/SERVO_REPARACION_0_35_34.md.\n\n';assert rule not in t;p.write_text(t.replace('# Trabajo en este proyecto\n\n','# Trabajo en este proyecto\n\n'+rule,1),encoding='utf8')
 sources={}
 for row in project.current_sources():
  n=row['new'];assert sha(ROOT/n)==m['production_source_hashes'][n]==sha(C/'sources'/n);sources[n]=sha(ROOT/n)
 files=['AGENTS.md','README.md','.project/current_release.json','.project/current_sources.json','docs/SERVO_REPARACION_0_35_34.md','build/Elanvr_OpenForBusiness.dll','build/compile_manifest.json','build/ticket_0_21_2_stamp.json','build/ticket_0_21_2_tests.json',*[str(p.relative_to(ROOT))for folder in ['tools','tests']for p in(ROOT/folder).glob('*03534*')]];extra={}
 for n in files:
  dest=C/n;dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(ROOT/n,dest);extra[n]=sha(dest)
 for n in ['verification.json','regression.json','trace_audit.json','installation.json','frozen_inputs.json','assets_manifest.json']:
  shutil.copy2(S/n,C/n);shutil.copy2(S/n,R/n)
 shutil.copy2(ROOT/'docs/SERVO_REPARACION_0_35_34.md',R/'PRUEBA_Y_REVERSION.md')
 write(C/'checkpoint.json',dict(version='0.35.34',sources=sources,files=extra,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),package_sha256=m['package_sha256'],native_game_executed=False))
 write(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/checkpoints/current_development.json'),dict(version='0.35.34',checkpoint=str(C),installed_package=i['installed_package'],sha256=i['installed_sha256']))
 print('Installed 03534 candidate recorded; 282 canonical sources match checkpoint.')
if __name__=='__main__':main()
