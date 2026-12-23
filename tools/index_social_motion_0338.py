"""Index a verified installation without changing prior resource views."""
from pathlib import Path
import sys,copy,shutil,subprocess
B=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(B/'tools'),str(B)]
from package_social_motion_0338 import O,VERSION,BASEHASH,sha,load,dump,proofs
from dbpf import read_index,read_resource
from index_pet_shops_0320 import junction


def main():
    m=load(O/'candidate/manifest.json');installed=load(O/'candidate/installation.json')
    assert installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])
    assert sha(installed['backup'])==BASEHASH and m['status']=='PASS'
    proofs()
    backup=O/'metadata_before';assert not backup.exists();backup.mkdir()
    for name in ('current_release.json','current_resource_lock.json','asset_views.json'):
        shutil.copyfile(B/'.project'/name,backup/name)
    lock=load(B/'.project/current_resource_lock.json')
    assert lock['version']=='0.33.7' and lock['package_sha256']==BASEHASH
    old={tuple(r[k] for k in ('type','group','instance')):r for r in lock['resources']}
    patches={tuple(r[k] for k in ('type','group','instance')):r for r in m['patches']}
    assert len(old)==5128 and len(patches)==10 and set(patches)<set(old)
    views=load(B/'.project/asset_views.json')
    prefix='resources/generated/overlays/social_motion_0_33_8/'
    junction(B/prefix,O,views)
    rows=[]
    for e in read_index(O/'candidate/Elanvr_OpenForBusiness_TS3.package'):
        k=e[:3];raw=read_resource(O/'candidate/Elanvr_OpenForBusiness_TS3.package',e)
        row=copy.deepcopy(old[k])
        if k in patches:
            p=patches[k]
            assert raw==(O/p['file']).read_bytes() and sha(O/p['file'])==p['sha256']
            row.update(path=prefix+p['file'],sha256=p['sha256'],size=len(raw))
        else:
            assert row['sha256']==sha(B/row['path']) and row['size']==len(raw)
        rows.append(row)
    lock.update(version=VERSION,package_sha256=m['package_sha256'],resources=rows)
    current=load(B/'.project/current_release.json');assert current['version']=='0.33.7'
    current.update(version=VERSION,assembly_version=VERSION+'.0',candidate=True,
        package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],
        asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=5128,sources=210,
        in_game_tested=False,rally_pose_status='explicit_tangent_7DOF_feet_and_chain_weight_corrected_pending_native_visual_test',
        hiring_pose_status='four_original_clips_same_format_and_leg_correction_pending_native_visual_test',
        social_motion_evidence=prefix+'tests/focused_verification.json',
        social_motion_previous_status='0.33.7_rejected_by_user_videos_2026_11_09',
        localization_status='23_STBL_byte_identical_to0.33.7_no_new_visible_text')
    dump(B/'.project/current_release.json',current)
    dump(B/'.project/current_resource_lock.json',lock)
    dump(B/'.project/asset_views.json',views)
    dump(O/'indexed.json',dict(status='PASS',version=VERSION,resources=5128,package_sha256=m['package_sha256'],native_game_tested=False,saves_changed=False))
    p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a)
    s=s[:a]+'Entrega actual: **0.33.8 candidata instalada**, [animaciones de contratar y ¡Somos una piña!](docs/ANIMACIONES_CONTRATAR_PINYA_0_33_8.md). Corrige el formato de tangentes y la reconstrucción de piernas, brazos y pesos IK en nueve clips originales. Conserva la lógica, los grafos y los 23 idiomas. 5128 recursos/210 fuentes; comprobación visual TS3 pendiente.'+s[z:]
    p.write_text(s,encoding='utf8')
    with (B/'AGENTS.md').open('a',encoding='utf8') as stream:
        stream.write('\n- Desde0.33.8 queda invalidada la indicación0.33.6 de omitir pies cuando root_trans.ContactIk=0 y conservar pies FK: estas animaciones no contienen rotaciones de muslos/pantorrillas. Usar social_motion_source_0338 y los nueve CLIP corregidos. ANIM tangent usa signo+mantisa explícita10bits*2^(exponente-31), NO binary16 ni fixed5.10; pendiente por ms y tangente continua de salida de clave ACTUAL. Claves baked usan int(i*1000/30+1/6), no duración/(N-1). WeightIk mezcla q locales FK/IK; cero conserva FK. ContactIk selecciona objetivo, no sustituye WeightIk. Resolver plano de bisagra, reparto bíceps0.65/muñeca0.75 y calibración reposo de pies. Decoder histórico sigue predeterminado; componente nuevo explícito solo para Hire/Rally, no regenerar otros assets.0.33.7 rechazada visualmente por usuario.0.33.8 solo9CLIP+versiónS3SA:5118recursos y23STBL idénticos; lógica/JAZZ/modelos/eventos intactos. Ver docs/ANIMACIONES_CONTRATAR_PINYA_0_33_8.md; lectura1183frames y controles negativos no prueban render/morphs/blend nativos.\n')
    print('Indexed0.33.8; native visual validation remains pending.')


if __name__=='__main__':main()
