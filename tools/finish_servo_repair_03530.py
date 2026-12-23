"""Record the full installed candidate and exact source checkpoint."""
from pathlib import Path
import sys,json,hashlib,shutil
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT));import project
S=Path('D:/TS3_Modding_Build/OFB/servo_repair_0_35_30');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.30');C=S/'checkpoint'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def write(p,d):p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 i=read(S/'installation.json');m=read(R/'Elanvr_OpenForBusiness_TS3.manifest.json');assert i['installed_sha256']==m['package_sha256']and i['game_was_closed']and not i['saves_changed']
 for n,h in read(S/'frozen_inputs.json').items():assert sha(ROOT/n)==h,n
 p=ROOT/'.project/current_release.json';d=read(p);d.update(version='0.35.30',candidate=True,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(R/'Elanvr_OpenForBusiness_TS3.manifest.json'),assembly_version='0.35.30.0',resources=7046,sources=282,installation=i,in_game_tested=False,servo_water_status='Repair behind Servo and original repair effects restored; native visual test pending',servo_water_report=str(S/'verification.json'),servo_trace_audit=str(S/'trace_audit.json'),servo_rollback_package=m['base'],servo_rollback_sha256=m['base_sha256']);write(p,d)
 p=ROOT/'README.md';lines=p.read_text(encoding='utf8').splitlines();n=next(i for i,l in enumerate(lines)if l.startswith('Entrega actual:'));lines[n]='Entrega actual: **0.35.30 candidata instalada**, [reparación de Servo](docs/SERVO_REPARACION_0_35_30.md). Reparador detrás del receptor y contactos en el mismo marco; recuperación original de Diversión, Social y carga. La traza 96B0CB6E muestra reparación terminada seguida de un nuevo descontrol por ánimo negativo. Conserva 7042 recursos, cambia solo DLL y tres clips. Pruebas dirigidas, nueve gates y 59 suites pasaron; falta validación visual nativa.';p.write_text('\n'.join(lines)+'\n',encoding='utf8')
 p=ROOT/'AGENTS.md';t=p.read_text(encoding='utf8');rule='- 0.35.30: reparación usa Position-ForwardVector, reparador mira a Servo y ambos comparten orientación. Tres clips x de ServoRepair conservan TGI con peerAnchor +Z/IDENTITY, no giro180; no modificar y, grafo, herramientas, CAS ni rigs aceptados. EP3 Social-ServoRepair 7FD47F19:100B/1005 recupera Fun/Social +100 por hora; 100C suma +5 carga por ciclo. Contabilizar tiempo real simulado tras cada yield y cancelar efectos en contexto inválido. Traza96B0CB6E: SERVO_REPAIRED21387.521 borraBroken, PowerOn termina21390.934; nueva admisión21391.787 ánimo-25 sin agua. No fingir reparación fallida ni añadir inmunidad/mood reset sin adaptación autorizada. REPAIR_START/PROGRESS/INTERRUPTED amplían diagnóstico. Mantener Dispose no-yield de29, robots y demás recursos aceptados. Solo Bootstrap/Fault y3CLIPs cambian;7042 recursos intactos,282fuentes. 580frames serializados y controles de regresión/59suites no prueban render nativo. Respaldo completo29. Ver docs/SERVO_REPARACION_0_35_30.md.\n\n';assert rule not in t;p.write_text(t.replace('# Trabajo en este proyecto\n\n','# Trabajo en este proyecto\n\n'+rule,1),encoding='utf8')
 sources={}
 for row in project.current_sources():
  n=row['new'];assert sha(ROOT/n)==m['production_source_hashes'][n]==sha(C/'sources'/n);sources[n]=sha(ROOT/n)
 files=['AGENTS.md','README.md','.project/current_release.json','.project/current_sources.json','docs/SERVO_REPARACION_0_35_30.md','build/Elanvr_OpenForBusiness.dll','build/compile_manifest.json','build/ticket_0_21_2_stamp.json','build/ticket_0_21_2_tests.json',*[str(p.relative_to(ROOT))for folder in ['tools','tests']for p in(ROOT/folder).glob('*03530*')]];extra={}
 for n in files:
  dest=C/n;dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(ROOT/n,dest);extra[n]=sha(dest)
 for n in ['verification.json','regression.json','trace_audit.json','installation.json','frozen_inputs.json','assets_manifest.json','original_repair.json']:
  shutil.copy2(S/n,C/n);shutil.copy2(S/n,R/n)
 shutil.copy2(ROOT/'docs/SERVO_REPARACION_0_35_30.md',R/'PRUEBA_Y_REVERSION.md')
 write(C/'checkpoint.json',dict(version='0.35.30',sources=sources,files=extra,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),package_sha256=m['package_sha256'],native_game_executed=False))
 write(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/checkpoints/current_development.json'),dict(version='0.35.30',checkpoint=str(C),installed_package=i['installed_package'],sha256=i['installed_sha256']))
 print('Installed 03530 candidate recorded; 282 canonical sources match checkpoint.')
if __name__=='__main__':main()
