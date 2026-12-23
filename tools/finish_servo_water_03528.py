"""Record the installed Servo candidate and preserve its exact checkpoint."""
from pathlib import Path
import sys,json,hashlib,shutil
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT));import project
S=Path('D:/TS3_Modding_Build/OFB/servo_water_0_35_28');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.28');C=S/'checkpoint'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def write(p,d):p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 i=read(S/'installation.json');m=read(R/'Elanvr_OpenForBusiness_TS3.manifest.json');assert i['installed_sha256']==m['package_sha256']and i['game_was_closed']and not i['saves_changed']
 for n,h in read(S/'frozen_inputs.json').items():assert sha(ROOT/n)==h,n
 p=ROOT/'.project/current_release.json';d=read(p);d.update(version='0.35.28',candidate=True,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(R/'Elanvr_OpenForBusiness_TS3.manifest.json'),assembly_version='0.35.28.0',resources=7046,sources=282,installation=i,in_game_tested=False,servo_water_status='awaiting_native_test',servo_water_report=str(S/'verification.json'),servo_rollback_package=m['base'],servo_rollback_sha256=m['base_sha256']);write(p,d)
 p=ROOT/'README.md';lines=p.read_text(encoding='utf8').splitlines();n=next(i for i,l in enumerate(lines)if l.startswith('Entrega actual:'));lines[n]='Entrega actual: **0.35.28 candidata instalada**, [agua, descontrol y reparación de Servo](docs/SERVO_AGUA_Y_AVERIAS_0_35_28.md). Reconoce ocupación real del agua, descontrol por minuto, descarga original sin muerte directa, pose averiada sostenida, reparación y técnico nativo autorizado. Conserva apariencia y robots de servicio. Pruebas dirigidas, nueve gates de robots/talleres y 59 suites pasaron; falta validación nativa. Respaldo completo 0.35.27.';p.write_text('\n'.join(lines)+'\n',encoding='utf8')
 p=ROOT/'AGENTS.md';text=p.read_text(encoding='utf8');rule='- 0.35.28 ServoWater usa ocupación nativa, no buff Soaked/lluvia aislado: piscina/mar, HotTubPosture, Wade, IShowerable.SimInShower, lectura protegida mSimInBath y juego activo con agua; Bath/ducha en cola no dañan. Descontrol por minuto, no hora; instancia privada Test override ligada a estado/generación y reserva MalfunctionPending persistida antes de AddNext; Malfunctioning transitorio. Salida nativa del agua, sin teleport. Conservar excepción comunitaria original y predecremento70. Descarga Social7FC4C8E6 llama global022B tipo2: usuario confirmó SIN muerte directa ni fuego; NO Kill/SimShockedBy/FireManager. Receptor propio, bindings x/y propios, tres ciclos de daño, omitir solo Comodidad; nuevo Servo receptor queda pendiente de descontrol. Pose averiada sostenida también al cancelar; reparación usa escenas originales y programa Boot tras liberar escena. Técnico autorizado usa Service.MakeServiceRequest y tarifas de EA: RepairVisit solo para técnico asignado en Fixing/HangAround e inactivo, devuelve estado nativo al terminar/fallar, timeout4h/reintento30min. No cobro propio, creación NPC ni override global. Limpiar alarmas/acción en Stop; recuperar child guardado sin lease y convertir también esos children al retirar el mod. Cuatro recursos nuevos privados;7041 anteriores idénticos;282fuentes. Tests y59 suites no prueban render/ruta/servicio/guardado nativos. Respaldo27. Ver docs/SERVO_AGUA_Y_AVERIAS_0_35_28.md.\n\n';assert rule not in text;p.write_text(text.replace('# Trabajo en este proyecto\n\n','# Trabajo en este proyecto\n\n'+rule,1),encoding='utf8')
 sources={}
 for row in project.current_sources():
  n=row['new'];assert sha(ROOT/n)==m['production_source_hashes'][n]==sha(C/'sources'/n);sources[n]=sha(ROOT/n)
 files=['AGENTS.md','README.md','.project/current_release.json','.project/current_sources.json','docs/SERVO_AGUA_Y_AVERIAS_0_35_28.md','build/Elanvr_OpenForBusiness.dll','build/compile_manifest.json','build/ticket_0_21_2_stamp.json','build/ticket_0_21_2_tests.json','tests/WorkbenchServo0350Tests.cs','tests/ServoOff03510Tests.cs',*[str(p.relative_to(ROOT))for folder in ['tools','tests']for p in(ROOT/folder).glob('*03528*')]];extra={}
 for n in files:
  dest=C/n;dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(ROOT/n,dest);extra[n]=sha(dest)
 for n in ['verification.json','regression.json','assets_manifest.json','original_servo.json','original_electrocution.json','installation.json','frozen_inputs.json']:
  shutil.copy2(S/n,C/n);shutil.copy2(S/n,R/n)
 shutil.copy2(ROOT/'docs/SERVO_AGUA_Y_AVERIAS_0_35_28.md',R/'PRUEBA_Y_REVERSION.md')
 write(C/'checkpoint.json',dict(version='0.35.28',sources=sources,files=extra,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),package_sha256=m['package_sha256'],native_game_executed=False))
 write(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/checkpoints/current_development.json'),dict(version='0.35.28',checkpoint=str(C),installed_package=i['installed_package'],sha256=i['installed_sha256']))
 print('Installed 03528 candidate recorded; 282 canonical sources match frozen checkpoint.')
if __name__=='__main__':main()
