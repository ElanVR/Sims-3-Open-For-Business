"""Record the full installed candidate and exact source checkpoint."""
from pathlib import Path
import sys,json,hashlib,shutil
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT));import project
S=Path('D:/TS3_Modding_Build/OFB/animation_cycles_0_35_31');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.31');C=S/'checkpoint'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def write(p,d):p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 i=read(S/'installation.json');m=read(R/'Elanvr_OpenForBusiness_TS3.manifest.json');assert i['installed_sha256']==m['package_sha256']and i['game_was_closed']and not i['saves_changed']
 for n,h in read(S/'frozen_inputs.json').items():assert sha(ROOT/n)==h,n
 p=ROOT/'.project/current_release.json';d=read(p);d.update(version='0.35.31',candidate=True,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(R/'Elanvr_OpenForBusiness_TS3.manifest.json'),assembly_version='0.35.31.0',resources=7046,sources=282,installation=i,in_game_tested=False,servo_water_status='Full body phase completion, low-skill repair progress, closer contact and borrowed pose recovery; native visual test pending',servo_water_report=str(S/'verification.json'),servo_trace_audit=str(S/'trace_audit.json'),servo_rollback_package=m['base'],servo_rollback_sha256=m['base_sha256']);write(p,d)
 p=ROOT/'README.md';lines=p.read_text(encoding='utf8').splitlines();n=next(i for i,l in enumerate(lines)if l.startswith('Entrega actual:'));lines[n]='Entrega actual: **0.35.31 candidata instalada**, [ciclos y reparación de Servo](docs/SERVO_REPARACION_0_35_31.md). Finales corporales explícitos y poses sostenidas en descontrol/reparación/mesas; reparación manual progresa desde Destreza cero con indicador propio; contacto a 0,7 m y recuperación de postura tras reparación interrumpida. 6994 recursos idénticos, 51 recursos de animación existentes y DLL actualizados, 282 fuentes. Pruebas dirigidas, nueve gates y 59 suites pasaron; falta validación visual nativa';p.write_text('\n'.join(lines)+'\n',encoding='utf8')
 p=ROOT/'AGENTS.md';t=p.read_text(encoding='utf8');rule='- 0.35.31: A410D43C muestra 34 ciclos de reparación manual step=0 frente a dos técnicos step=200. Usar StartSkillGain(5f)/StopSkillGain(5f) solo de la propia interacción y medidor propio en Servo, conservando Handiness nativa y decremento original. Contacto Position-Forward*.7f con tres clips x rebakeados al mismo marco. WorkbenchSecondaryScene espera eventos terminales de x e y para reparar, solo x en descontrol; WorkbenchAnimation espera x. Los 46 CLIP agregan solo EventTable terminal, salvo tres contactos; cinco grafos privados mantienen HoldPose y quitan Interruptible. No avanzar por eventos de props ni volver al RequestState bloqueante genérico para fases corporales. Handlers acotados por ID, validar mundo/modo/owner durante espera y Dispose siempre no-yield. Wait recupera en su propio task la pose cancelada tras devolver un préstamo externo; nunca animar desde GiveBack/finally. 52 reemplazos, 6994 recursos idénticos, 7046 total/282 fuentes, respaldo completo30. Modelos reales animados fuera del motor y todos los 2573 cuadros del video revisados; pruebas simuladas/59 suites NO certifican render nativo. Ver docs/SERVO_REPARACION_0_35_31.md.\n\n';assert rule not in t;p.write_text(t.replace('# Trabajo en este proyecto\n\n','# Trabajo en este proyecto\n\n'+rule,1),encoding='utf8')
 sources={}
 for row in project.current_sources():
  n=row['new'];assert sha(ROOT/n)==m['production_source_hashes'][n]==sha(C/'sources'/n);sources[n]=sha(ROOT/n)
 files=['AGENTS.md','README.md','.project/current_release.json','.project/current_sources.json','docs/SERVO_REPARACION_0_35_31.md','build/Elanvr_OpenForBusiness.dll','build/compile_manifest.json','build/ticket_0_21_2_stamp.json','build/ticket_0_21_2_tests.json',*[str(p.relative_to(ROOT))for folder in ['tools','tests']for p in(ROOT/folder).glob('*03531*')]];extra={}
 for n in files:
  dest=C/n;dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(ROOT/n,dest);extra[n]=sha(dest)
 for n in ['verification.json','regression.json','trace_audit.json','installation.json','frozen_inputs.json','assets_manifest.json']:
  shutil.copy2(S/n,C/n);shutil.copy2(S/n,R/n)
 shutil.copy2(ROOT/'docs/SERVO_REPARACION_0_35_31.md',R/'PRUEBA_Y_REVERSION.md')
 write(C/'checkpoint.json',dict(version='0.35.31',sources=sources,files=extra,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),package_sha256=m['package_sha256'],native_game_executed=False))
 write(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/checkpoints/current_development.json'),dict(version='0.35.31',checkpoint=str(C),installed_package=i['installed_package'],sha256=i['installed_sha256']))
 print('Installed 03531 candidate recorded; 282 canonical sources match checkpoint.')
if __name__=='__main__':main()
