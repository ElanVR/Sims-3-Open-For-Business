"""Record installed pursuit candidate while preserving confirmed discharge/flight."""
from pathlib import Path
import sys,json,hashlib,shutil
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT));import project
S=Path('D:/TS3_Modding_Build/OFB/sentry_tracking_0_35_24');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.24');C=S/'checkpoint'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def write(p,d):p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 i=read(S/'installation.json');m=read(R/'Elanvr_OpenForBusiness_TS3.manifest.json');assert i['installed_sha256']==m['package_sha256']and i['game_was_closed']and not i['saves_changed']
 p=ROOT/'.project/current_release.json';d=read(p);d.update(version='0.35.24',candidate=True,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(R/'Elanvr_OpenForBusiness_TS3.manifest.json'),assembly_version='0.35.24.0',resources=7042,sources=278,installation=i,in_game_tested=False,sentry_shock_status='user_accepted_0.35.23_with_two_native_completions',sentry_shock_user_evidence='.project/sentry_feedback_03523.json',sentry_tracking_status='awaiting_native_test',sentry_tracking_report=str(S/'tracking_verification.json'),robot_task_evidence=str(S/'controller_verification.json'),robot_recovery_report=str(S/'recovery_verification.json'),robot_regression_report=str(S/'regression.json'),hover_profiles_report=str(S/'profile_verification.json'),robot_presentation_status='User accepted flight and discharge; resources unchanged; moving-target pursuit 03524 awaits native test',robot_rollback_package=m['base'],robot_rollback_sha256=m['base_sha256']);write(p,d)
 p=ROOT/'README.md';lines=p.read_text(encoding='utf8').splitlines();index=next(n for n,line in enumerate(lines)if line.startswith('Entrega actual:'));lines[index]='Entrega actual: **0.35.24 candidata instalada**, [seguimiento del Centinela](docs/SEGUIMIENTO_CENTINELA_0_35_24.md). Conserva el objetivo y actualiza su ruta durante la misma salida cuando la amenaza se desplaza. Solo cambian el seguimiento y la versión; los 7041 recursos anteriores ajenos a la DLL siguen idénticos. Pasaron las pruebas dirigidas y las 59 suites. Falta comprobar la persecución nueva en TS3; respaldo completo 0.35.23.';p.write_text('\n'.join(lines)+'\n',encoding='utf8')
 p=ROOT/'AGENTS.md';text=p.read_text(encoding='utf8');lines=text.splitlines()
 for n,line in enumerate(lines):
  if line.startswith('- 0.35.23 ')and 'Ã'in line:
   try:lines[n]=line.encode('latin1').decode('utf8')
   except (UnicodeEncodeError,UnicodeDecodeError):pass
 text='\n'.join(lines)+'\n';rule='- 0.35.24 corrige seguimiento de objetivo móvil, no locomoción: E891191F tiene dos rutas Success seguidas de SENTRY_END False a 13.185/17.224 m; las salidas posteriores sí completan la descarga. WorkbenchSentry.Approach conserva Target/Reserved y repite To sobre la posición actual sin volver a Home ni relanzar. Revalidar contexto, encendido, avería, cuerpo/base, solar/piso y amenaza antes/después de cada tramo. No límite pequeño para un objetivo que se mueve; cortar fallo real o tres éxitos sin progreso, con Sleep(0) cooperativo. No perseguir otro solar/piso, una situación de robo terminada ni una acción de vandalismo ya cambiada. Solo Bootstrap y WorkbenchSentry.cs cambian; todos los 7041 recursos ajenos a DLL, la descarga 23 y los vuelos 21/22 se conservan. 40 casos de controlador real, baseline 23 rechazado, 5 negativos/115 IL y 59 suites no prueban persecución nativa. Usuario acepta descarga 23; traza registra dos completadas, no todos los casos de lifecycle. 7042 recursos/278 fuentes; respaldo completo 0.35.23. Ver docs/SEGUIMIENTO_CENTINELA_0_35_24.md.\n\n';p.write_text(text.replace('# Trabajo en este proyecto\n\n','# Trabajo en este proyecto\n\n'+rule,1),encoding='utf8')
 sources={}
 for row in project.current_sources():
  n=row['new'];assert sha(ROOT/n)==m['production_source_hashes'][n]==sha(C/'sources'/n);sources[n]=sha(ROOT/n)
 files=['AGENTS.md','README.md','.project/current_release.json','.project/current_sources.json','.project/sentry_feedback_03523.json','docs/SEGUIMIENTO_CENTINELA_0_35_24.md','build/Elanvr_OpenForBusiness.dll','build/compile_manifest.json','build/ticket_0_21_2_stamp.json','build/ticket_0_21_2_tests.json',*[str(p.relative_to(ROOT))for p in(ROOT/'tools').glob('*03524*')],*[str(p.relative_to(ROOT))for p in(ROOT/'tests').glob('*03524*')]];extra={}
 for n in files:
  dest=C/n;dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(ROOT/n,dest);extra[n]=sha(dest)
 for n in ['tracking_verification.json','shock_verification.json','profile_verification.json','recovery_verification.json','controller_verification.json','regression.json','native_trace_audit.json','installation.json','frozen_inputs.json']:
  shutil.copy2(S/n,C/n);shutil.copy2(S/n,R/n)
 shutil.copy2(ROOT/'docs/SEGUIMIENTO_CENTINELA_0_35_24.md',R/'PRUEBA_Y_REVERSION.md')
 write(C/'checkpoint.json',dict(version='0.35.24',sources=sources,files=extra,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),package_sha256=m['package_sha256'],native_game_executed=False))
 write(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/checkpoints/current_development.json'),dict(version='0.35.24',checkpoint=str(C),installed_package=i['installed_package'],sha256=i['installed_sha256']))
 print('Installed pursuit candidate recorded; 278 source hashes match checkpoint.')
if __name__=='__main__':main()
