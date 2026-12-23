"""Record the installed script-only Servo correction and frozen source."""
from pathlib import Path
import sys,json,hashlib,shutil
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT));import project
S=Path('D:/TS3_Modding_Build/OFB/servo_fix_0_35_29');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.29');C=S/'checkpoint'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def write(p,d):p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 i=read(S/'installation.json');m=read(R/'Elanvr_OpenForBusiness_TS3.manifest.json');assert i['installed_sha256']==m['package_sha256']and i['game_was_closed']and not i['saves_changed']
 for n,h in read(S/'frozen_inputs.json').items():assert sha(ROOT/n)==h,n
 p=ROOT/'.project/current_release.json';d=read(p);d.update(version='0.35.29',candidate=True,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(R/'Elanvr_OpenForBusiness_TS3.manifest.json'),assembly_version='0.35.29.0',resources=7046,sources=282,installation=i,in_game_tested=False,servo_water_status='028 native regressions corrected; 029 awaiting native test',servo_water_report=str(S/'verification.json'),servo_trace_audit=str(S/'trace_audit.json'),servo_rollback_package=m['base'],servo_rollback_sha256=m['base_sha256']);write(p,d)
 p=ROOT/'README.md';lines=p.read_text(encoding='utf8').splitlines();n=next(i for i,l in enumerate(lines)if l.startswith('Entrega actual:'));lines[n]='Entrega actual: **0.35.29 candidata instalada**, [recarga y errores de Servo](docs/SERVO_RECARGA_ERRORES_0_35_29.md). Corrige bloqueo de recarga por descontrol pendiente y 15 errores de limpieza de escenas detectados en 028. Cierre explícito fuera de finally, cola de energía protegida y diagnóstico ampliado. Todos los 7045 recursos ajenos a DLL permanecen idénticos. Pruebas dirigidas, nueve gates de robots/talleres y 59 suites pasaron; falta validación nativa.';p.write_text('\n'.join(lines)+'\n',encoding='utf8')
 p=ROOT/'AGENTS.md';text=p.read_text(encoding='utf8');rule='- 0.35.29 corrige sesión5024A912: Servo19264 queda recharging=True/power=-100 por continue de MalfunctionPending antes de fisiología; eliminarlo y conservar reloj/idempotencia. No admitir descontrol nuevo detrás de órdenes de energía actuales/pendientes. Servo19968 tiene15 NotSupportedException por Idle/RequestState en WorkbenchSecondaryScene.Dispose desde using/finally; NRaas reinicia objeto y cambiaObjectId, no identidad. Dispose debe ser SIEMPRE no-yield; Finish explícito hace Idle/Exit desde Run. Actualizar descontrol, reparación y espectadores, también fallos/cancelación. No volver a pedir animación desde limpieza. Fuentes exactas028 reproducen ambos fallos; frontera de cleanup debe prohibir Idle/RequestState, no limitarse a mocks permisivos. Conservar gatillo original por ánimo bajo; 028 no registraba su valor en esta sesión y no hubo agua para Servo19968. Añadir ánimo/pending/malfunctioning/POWER_TICK al diagnóstico. Solo6fuentes productivas/DLL;7045recursos ajenos idénticos,282fuentes. Tests/59suites no prueban render/guardado/rutas nativos. Respaldo028 y alternativa027. Ver docs/SERVO_RECARGA_ERRORES_0_35_29.md.\n\n';assert rule not in text;p.write_text(text.replace('# Trabajo en este proyecto\n\n','# Trabajo en este proyecto\n\n'+rule,1),encoding='utf8')
 sources={}
 for row in project.current_sources():
  n=row['new'];assert sha(ROOT/n)==m['production_source_hashes'][n]==sha(C/'sources'/n);sources[n]=sha(ROOT/n)
 files=['AGENTS.md','README.md','.project/current_release.json','.project/current_sources.json','docs/SERVO_RECARGA_ERRORES_0_35_29.md','build/Elanvr_OpenForBusiness.dll','build/compile_manifest.json','build/ticket_0_21_2_stamp.json','build/ticket_0_21_2_tests.json','tests/WorkbenchServo0350Tests.cs','tests/SecondaryScene0352Tests.cs','tools/verify_secondary_scene_0352.py','tests/ServoWater03528Boundary.cs','tests/ServoWater03528Tests.cs',*[str(p.relative_to(ROOT))for folder in ['tools','tests']for p in(ROOT/folder).glob('*03529*')]];extra={}
 for n in files:
  dest=C/n;dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(ROOT/n,dest);extra[n]=sha(dest)
 for n in ['verification.json','regression.json','trace_audit.json','installation.json','frozen_inputs.json']:
  shutil.copy2(S/n,C/n);shutil.copy2(S/n,R/n)
 shutil.copy2(ROOT/'docs/SERVO_RECARGA_ERRORES_0_35_29.md',R/'PRUEBA_Y_REVERSION.md')
 write(C/'checkpoint.json',dict(version='0.35.29',sources=sources,files=extra,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),package_sha256=m['package_sha256'],native_game_executed=False))
 write(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/checkpoints/current_development.json'),dict(version='0.35.29',checkpoint=str(C),installed_package=i['installed_package'],sha256=i['installed_sha256']))
 print('Installed 03529 candidate recorded; 282 canonical sources match checkpoint.')
if __name__=='__main__':main()
