"""Record the full installed candidate and exact source checkpoint."""

from pathlib import Path

import sys,json,hashlib,shutil

ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT));import project

S=Path('D:/TS3_Modding_Build/OFB/servo_running_0_35_37');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.37');C=S/'checkpoint'

def read(p):return json.loads(p.read_text(encoding='utf8'))

def write(p,d):p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')

def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()

def main():

 i=read(S/'installation.json');m=read(R/'Elanvr_OpenForBusiness_TS3.manifest.json');assert i['installed_sha256']==m['package_sha256']and i['game_was_closed']and not i['saves_changed']

 for n,h in read(S/'frozen_inputs.json').items():assert sha(ROOT/n)==h,n

 p=ROOT/'.project/current_release.json';d=read(p);d.update(version='0.35.37',candidate=True,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(R/'Elanvr_OpenForBusiness_TS3.manifest.json'),assembly_version='0.35.37.0',resources=7059,sources=283,installation=i,in_game_tested=False,servo_water_status='Bounded nonblocking run overlay exit, closed sampled cycles and single combined clock; native visual validation pending',servo_water_report=str(S/'verification.json'),servo_trace_audit=str(S/'audit.json'),servo_rollback_package=m['base'],servo_rollback_sha256=m['base_sha256']);write(p,d)

 p=ROOT/'README.md';lines=p.read_text(encoding='utf8').splitlines();n=next(i for i,l in enumerate(lines)if l.startswith('Entrega actual:'));lines[n]='Entrega actual: **0.35.37 candidata instalada**, [gestos y bloqueo de Servo al correr](docs/SERVO_DESCONTROL_0_35_37.md). Revisados los 6.329 cuadros del video del 27nov; cierre no bloqueante y acotado, ciclos cerrados y un solo reloj combinado.283fuentes,7059recursos;59suites y nueve gates pasaron. Validación visual en TS3 pendiente';p.write_text('\n'.join(lines)+'\n',encoding='utf8')

 p=ROOT/'AGENTS.md';t=p.read_text(encoding='utf8');rule='- 0.35.37: sesión4399768A y6329cuadros27nov muestran Servo retenido; BEGIN17/END16 no separaba ruta de Finish. SACS EmulateEdith renueva espera con AnimationDone: no bloquear Exit de overlays en bucle. Solicitar no-wait, observar estado Exit, seis ticks de mezcla y plazo exterior75ticks; timeout retira solo driver propio, conserva episodio y contexto, Dispose no-yield/sinIdle. Nuevo RETURN entre ruta y cierre. EstadoBoth usa un solo clip/reloj (Flail sin cuello/cabeza más Spin), no dos Play concurrentes. Exit vacío sinStop. TresCLIPprivados preservan16muestras exactas y añaden primera pose como17 para interpolación del wrap; período convertido0.533s frente0.5s anterior, no afirmar relojTS2idéntico. Reutilizar máscaras34/2 sin raíz/pelvis/piernas. Mantener reglas originales, reparación35 y grafos32/modelos/robots intactos. TresfuentesBootstrap/Fault/RunOverlay;283total, DLLmás4adiciones/7059total/7054anteriores idénticos.158casosGAME y controles exact36 más9gates/59suites no ejecutan mezclador/rutasC++; visualpendiente y respaldo36. Ver docs/SERVO_DESCONTROL_0_35_37.md.\n\n';assert rule not in t;p.write_text(t.replace('# Trabajo en este proyecto\n\n','# Trabajo en este proyecto\n\n'+rule,1),encoding='utf8')

 sources={}

 for row in project.current_sources():

  n=row['new'];assert sha(ROOT/n)==m['production_source_hashes'][n]==sha(C/'sources'/n);sources[n]=sha(ROOT/n)

 files=['AGENTS.md','README.md','.project/current_release.json','.project/current_sources.json','docs/SERVO_DESCONTROL_0_35_37.md','build/Elanvr_OpenForBusiness.dll','build/compile_manifest.json','build/ticket_0_21_2_stamp.json','build/ticket_0_21_2_tests.json',*[str(p.relative_to(ROOT))for folder in ['tools','tests']for p in(ROOT/folder).glob('*03537*')]];extra={}

 for n in files:

  dest=C/n;dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(ROOT/n,dest);extra[n]=sha(dest)

 for n in ['verification.json','regression.json','audit.json','installation.json','frozen_inputs.json','assets_manifest.json','video/frames.json']:

  (C/n).parent.mkdir(parents=True,exist_ok=True);shutil.copy2(S/n,C/n);shutil.copy2(S/n,R/Path(n).name)

 shutil.copy2(ROOT/'docs/SERVO_DESCONTROL_0_35_37.md',R/'PRUEBA_Y_REVERSION.md')

 write(C/'checkpoint.json',dict(version='0.35.37',sources=sources,files=extra,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),package_sha256=m['package_sha256'],native_game_executed=False))

 write(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/checkpoints/current_development.json'),dict(version='0.35.37',checkpoint=str(C),installed_package=i['installed_package'],sha256=i['installed_sha256']))

 print('Installed 03537 candidate recorded; 283 canonical sources match checkpoint.')

if __name__=='__main__':main()

