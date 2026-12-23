from pathlib import Path
import hashlib,json,os,subprocess
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/awning_foundation_0_22_1');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.22.1');PREFIX='resources/generated/overlays/awning_foundation_0_22_1/'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
    manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'));release=json.loads((R/'manifest.json').read_text(encoding='utf8'))
    views=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'))
    for path,target in [(B/PREFIX,O),(B/'ui/awning_tool/layouts/revisions/0.22.1/packaged',O/'ui')]:
        path.parent.mkdir(parents=True,exist_ok=True)
        if not path.exists():subprocess.run(['cmd','/c','mklink','/J',str(path),str(target)],capture_output=True,check=True)
        assert os.path.samefile(path,target)
        row=dict(path=path.relative_to(B).as_posix(),target=str(target))
        if row not in views['junctions']:views['junctions'].append(row)
    ui=json.loads((B/'ui/awning_tool/assets.json').read_text(encoding='utf8'))
    ui['resources']=[r for r in ui['resources']if r['label']not in ['Elanvr.OpenForBusiness.Awning.Palette','Elanvr.OpenForBusiness.Awning.Catalog']]+manifest['resources']
    ui.update(version='0.22.1',active_catalog='layouts/Elanvr.OpenForBusiness.Awning.Catalog.xml',historical_palette='layouts/Elanvr.OpenForBusiness.Awning.Palette.xml',packaged_catalog='layouts/revisions/0.22.1/packaged/',notes='The previous palette is retained as a historical source file; it is absent from the current package.')
    (B/'ui/awning_tool/assets.json').write_text(json.dumps(ui,indent=2),encoding='utf8')
    lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'))
    removed=release['removed_resources'][0];lock['resources']=[r for r in lock['resources']if (r['type'],r['group'],r['instance'])!=(removed['type'],removed['group'],removed['instance'])]
    for row in lock['resources']:
        if row['type']==0x073faa07:row.update(path=PREFIX+'Script_0.22.1.bin',sha256=sha(O/'Script_0.22.1.bin'),size=(O/'Script_0.22.1.bin').stat().st_size)
    for row in manifest['resources']:lock['resources'].append(dict(type=row['type'],group=row['group'],instance=row['instance'],path=PREFIX+row['file'],sha256=row['sha256'],size=(O/row['file']).stat().st_size))
    assert len(lock['resources'])==3682;lock.update(version='0.22.1',package_sha256=release['package_sha256'])
    (B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2),encoding='utf8')
    current=dict(version='0.22.1',package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=release['package_sha256'],asset_manifest=str(B/PREFIX/'manifest.json'),in_game_tested=False)
    if(R/'installation.json').exists():current['installation']=json.loads((R/'installation.json').read_text(encoding='utf-8-sig'))
    else:current['installed_version']='0.22.0'
    (B/'.project/current_release.json').write_text(json.dumps(current,indent=2),encoding='utf8')
    (B/'.project/asset_views.json').write_text(json.dumps(views,indent=2),encoding='utf8')
    p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start)
    s=s[:start]+'Entrega actual: **0.22.1 candidata**, [toldos con catálogo de cimientos](docs/TOLDOS_0_22_1.md). La paleta flotante se sustituye por controles nativos de catálogo. Los modelos, materiales, otras funciones y módulos ya colocados se conservan. `.project/current_release.json` registra por separado la instalación; `resource_lock.json` conserva el snapshot 0.21.4.'+s[end:];p.write_text(s,encoding='utf8')
    (B/'ui/awning_tool/README.md').write_text('# Herramienta de toldos\n\n[Catálogo inferior derivado de cimientos, 0.22.1](../../docs/TOLDOS_0_22_1.md). Usa la cuadrícula expandible y las celdas de catálogo nativas de TS3.\n\n- `scripts/`: controlador.\n- `layouts/Elanvr.OpenForBusiness.Awning.Catalog.xml`: catálogo actual.\n- `layouts/revisions/0.22.1/packaged/`: recurso empaquetado en el staging versionado.\n- `layouts/packaged/` y `Awning.Palette.xml`: evidencia histórica 0.22.0; la paleta ya no está en el paquete.\n- `textures/ported/`: estados del icono original de TS2, conservados.\n',encoding='utf8')
    print('Indexed 0.22.1: 3682 resources; native-derived catalog; existing object views preserved')
if __name__=='__main__':main()
