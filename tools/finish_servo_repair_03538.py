"""Record the full installed candidate and exact source checkpoint."""

from pathlib import Path

import sys,json,hashlib,shutil

ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT));import project

S=Path('D:/TS3_Modding_Build/OFB/servo_arms_0_35_38');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.38');C=S/'checkpoint'

def read(p):return json.loads(p.read_text(encoding='utf8'))

def write(p,d):p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')

def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()

def main():

 i=read(S/'installation.json');m=read(R/'Elanvr_OpenForBusiness_TS3.manifest.json');assert i['installed_sha256']==m['package_sha256']and i['game_was_closed']and not i['saves_changed']

 for n,h in read(S/'frozen_inputs.json').items():assert sha(ROOT/n)==h,n

 p=ROOT/'.project/current_release.json';d=read(p);d.update(version='0.35.38',candidate=True,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(R/'Elanvr_OpenForBusiness_TS3.manifest.json'),assembly_version='0.35.38.0',resources=7063,sources=283,installation=i,in_game_tested=False,servo_water_status='Native hand IK overrides added to original FK arm gesture; visual validation pending',servo_water_report=str(S/'verification.json'),servo_trace_audit=str(S/'audit.json'),servo_rollback_package=m['base'],servo_rollback_sha256=m['base_sha256']);write(p,d)

 p=ROOT/'README.md';lines=p.read_text(encoding='utf8').splitlines();n=next(i for i,l in enumerate(lines)if l.startswith('Entrega actual:'));lines[n]='Entrega actual: **0.35.38 candidata instalada**, [brazos de Servo e IK nativo](docs/SERVO_BRAZOS_0_35_38.md). Revisados1307cuadros; Flail/Both controlan22pistas de manos y conservan68curvas originales exactas.283fuentes,7063recursos;59suites y nueve gates pasaron. Validación visual en TS3 pendiente';p.write_text('\n'.join(lines)+'\n',encoding='utf8')

 p=ROOT/'AGENTS.md';t=p.read_text(encoding='utf8');rule='- 0.35.38: usuario rechaza37 por manos bajas. Comparados102cuadrosTS2+1205TS3. FKserializado37 ya eleva manos2.08m; no alterar sus rotaciones. Native auRig tiene10Info por mano+slotInfo; idle shiftWeight activa Info1.z=1 y la capa34rotaciones omitía esos controles. Flail/Both nuevos conservan68curvas exactas y añaden22pistasPOS0 con claves0/16; máscara56huesos, sinrootWorld/pies/pelvis/piernas. Spin solo conserva clip/máscara37. Mantener relojBoth,wrap17yExitacotado37; modelos/CAS/BOND/reparación/mesas/robots intactos. DiagnósticoServo añadehasta16clips activos@prioridad, handleusing/noacciones. No había log08:07nuevo:4399768A00:18 no prueba37. TresfuentesBootstrap/RunOverlay/RobotDiagnostics,283total; DLLmás4adiciones/7063total/7058anteriores idénticos. ReplayIKnativo/controles exact37 y9gates/59suites no ejecutan C++; validar elevación enTS3, respaldo37. Ver docs/SERVO_BRAZOS_0_35_38.md.\n\n';assert rule not in t;p.write_text(t.replace('# Trabajo en este proyecto\n\n','# Trabajo en este proyecto\n\n'+rule,1),encoding='utf8')

 sources={}

 for row in project.current_sources():

  n=row['new'];assert sha(ROOT/n)==m['production_source_hashes'][n]==sha(C/'sources'/n);sources[n]=sha(ROOT/n)

 files=['AGENTS.md','README.md','.project/current_release.json','.project/current_sources.json','docs/SERVO_DESCONTROL_0_35_37.md','build/Elanvr_OpenForBusiness.dll','build/compile_manifest.json','build/ticket_0_21_2_stamp.json','build/ticket_0_21_2_tests.json',*[str(p.relative_to(ROOT))for folder in ['tools','tests']for p in(ROOT/folder).glob('*03538*')]];extra={}

 for n in files:

  dest=C/n;dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(ROOT/n,dest);extra[n]=sha(dest)

 for n in ['verification.json','regression.json','audit.json','installation.json','frozen_inputs.json','assets_manifest.json','video/current_frames.json','video/reference_frames.json']:

  (C/n).parent.mkdir(parents=True,exist_ok=True);shutil.copy2(S/n,C/n);shutil.copy2(S/n,R/Path(n).name)

 shutil.copy2(ROOT/'docs/SERVO_DESCONTROL_0_35_37.md',R/'PRUEBA_Y_REVERSION.md')

 write(C/'checkpoint.json',dict(version='0.35.38',sources=sources,files=extra,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),package_sha256=m['package_sha256'],native_game_executed=False))

 write(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/checkpoints/current_development.json'),dict(version='0.35.38',checkpoint=str(C),installed_package=i['installed_package'],sha256=i['installed_sha256']))

 print('Installed 03538 candidate recorded; 283 canonical sources match checkpoint.')

if __name__=='__main__':main()

