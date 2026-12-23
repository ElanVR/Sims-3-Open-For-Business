"""Record the full installed candidate and exact source checkpoint."""
from pathlib import Path
import sys,json,hashlib,shutil
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT));import project
S=Path('D:/TS3_Modding_Build/OFB/servo_handoff_0_35_33');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.33');C=S/'checkpoint'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def write(p,d):p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 i=read(S/'installation.json');m=read(R/'Elanvr_OpenForBusiness_TS3.manifest.json');assert i['installed_sha256']==m['package_sha256']and i['game_was_closed']and not i['saves_changed']
 for n,h in read(S/'frozen_inputs.json').items():assert sha(ROOT/n)==h,n
 p=ROOT/'.project/current_release.json';d=read(p);d.update(version='0.35.33',candidate=True,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(R/'Elanvr_OpenForBusiness_TS3.manifest.json'),assembly_version='0.35.33.0',resources=7046,sources=282,installation=i,in_game_tested=False,servo_water_status='Retained broken pose enters repair directly; completed repair stays on without extra wake; native visual test pending',servo_water_report=str(S/'verification.json'),servo_trace_audit=str(S/'trace_audit.json'),servo_rollback_package=m['base'],servo_rollback_sha256=m['base_sha256']);write(p,d)
 p=ROOT/'README.md';lines=p.read_text(encoding='utf8').splitlines();n=next(i for i,l in enumerate(lines)if l.startswith('Entrega actual:'));lines[n]='Entrega actual: **0.35.33 candidata instalada**, [entrada y salida de reparación de Servo](docs/SERVO_REPARACION_0_35_33.md). Mantiene pose averiada hasta completar Start de la reparación, omite idle explícito del receptor, y completa reparación encendida sin QueueBoot ni despertar otra vez desde Wait. Conserva corrección de prioridad32 confirmada por el usuario. Solo DLL/cuatro fuentes;7045 recursos intactos. Pruebas específicas, nueve gates y59 suites pasaron; transición visual33 pendiente';p.write_text('\n'.join(lines)+'\n',encoding='utf8')
 p=ROOT/'AGENTS.md';t=p.read_text(encoding='utf8');rule='- 0.35.33: usuario confirma que32 eliminó los cortes; conservar íntegros sus cinco JAZZ y prioridades. Entrada de reparación retenía mal: TakeExternalPose liberaba pose antes de preparar escena y Start/Finish pedían Idle al Servo. Sobrecarga retain=true solo para ServoRepair; mantener pose mientras factory/acquire/Start ceden, retirar únicamente con lease propietario tras Start terminado. No Idle del receptor durante Start/Finish de reparación. Fallar antes de Start conserva driver original; después de retirarlo, Wait recupera pose averiada como31 si se cancela. CompleteRepair de escena exige finished/Live y lease propio, marca solo comando actual para omitir despertar; luego Fault compromete Broken=false/PoweredDown=false. Retirar QueueBoot del finally de Repair: Stop ya completa la incorporación. Éxito no añade ni reproduce PowerOn; apagado/recarga/encendido manual/remoto e inicialización conservan rutas anteriores. Dispose/finally siempre no-yield. Contexto/generación/cancelación/rechazo final no conceden reparación. Cuatro fuentes Bootstrap/Command/Secondary/Fault, solo DLL cambia; todos los7045 recursos no-DLL son idénticos a32,7046total/282fuentes. Fronteras simuladas/59 suites no prueban render nativo; respaldo32. Ver docs/SERVO_REPARACION_0_35_33.md.\n\n';assert rule not in t;p.write_text(t.replace('# Trabajo en este proyecto\n\n','# Trabajo en este proyecto\n\n'+rule,1),encoding='utf8')
 sources={}
 for row in project.current_sources():
  n=row['new'];assert sha(ROOT/n)==m['production_source_hashes'][n]==sha(C/'sources'/n);sources[n]=sha(ROOT/n)
 files=['AGENTS.md','README.md','.project/current_release.json','.project/current_sources.json','docs/SERVO_REPARACION_0_35_33.md','build/Elanvr_OpenForBusiness.dll','build/compile_manifest.json','build/ticket_0_21_2_stamp.json','build/ticket_0_21_2_tests.json',*[str(p.relative_to(ROOT))for folder in ['tools','tests']for p in(ROOT/folder).glob('*03533*')]];extra={}
 for n in files:
  dest=C/n;dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(ROOT/n,dest);extra[n]=sha(dest)
 for n in ['verification.json','regression.json','trace_audit.json','installation.json','frozen_inputs.json','assets_manifest.json']:
  shutil.copy2(S/n,C/n);shutil.copy2(S/n,R/n)
 shutil.copy2(ROOT/'docs/SERVO_REPARACION_0_35_33.md',R/'PRUEBA_Y_REVERSION.md')
 write(C/'checkpoint.json',dict(version='0.35.33',sources=sources,files=extra,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),package_sha256=m['package_sha256'],native_game_executed=False))
 write(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/checkpoints/current_development.json'),dict(version='0.35.33',checkpoint=str(C),installed_package=i['installed_package'],sha256=i['installed_sha256']))
 print('Installed 03533 candidate recorded; 282 canonical sources match checkpoint.')
if __name__=='__main__':main()
