from pathlib import Path
import hashlib,json,os,subprocess
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/awning_input_0_22_2');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.22.2');PREFIX='resources/generated/overlays/awning_input_0_22_2/'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
    manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'));release=json.loads((R/'manifest.json').read_text(encoding='utf8'));views=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'))
    for path,target in [(B/PREFIX,O),(B/'ui/awning_tool/layouts/revisions/0.22.2/packaged',O/'ui_views/layouts'),(B/'ui/awning_tool/textures/revisions/0.22.2/ported',O/'ui_views/textures')]:
        path.parent.mkdir(parents=True,exist_ok=True);target.mkdir(parents=True,exist_ok=True)
        if not path.exists():subprocess.run(['cmd','/c','mklink','/J',str(path),str(target)],capture_output=True,check=True)
        assert os.path.samefile(path,target);row=dict(path=path.relative_to(B).as_posix(),target=str(target))
        if row not in views['junctions']:views['junctions'].append(row)
    for r in manifest['resources']:
        source=O/r['file'];target=O/'ui_views'/('layouts'if r['type']==0x025c95b6 else'textures')/source.name
        if not target.exists():os.link(source,target)
        assert os.path.samefile(source,target);row=dict(path=str(target),target=str(source),sha256=sha(source))
        if row not in views['files']:views['files'].append(row)
    ui=json.loads((B/'ui/awning_tool/assets.json').read_text(encoding='utf8'));labels={r['label']for r in manifest['resources']};ui['resources']=[r for r in ui['resources']if r['label']not in labels]+manifest['resources']
    ui.update(version='0.22.2',scripts=['scripts/AwningToolUI.cs','scripts/AwningSceneInput.cs','scripts/AwningMarker.cs'],marker_layout='layouts/Elanvr.OpenForBusiness.Awning.Marker.xml',marker_resources='textures/revisions/0.22.2/ported/',documentation='../../docs/TOLDOS_0_22_2.md')
    (B/'ui/awning_tool/assets.json').write_text(json.dumps(ui,indent=2),encoding='utf8')
    lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'))
    for row in lock['resources']:
        if row['type']==0x073faa07:row.update(path=PREFIX+'Script_0.22.2.bin',sha256=sha(O/'Script_0.22.2.bin'),size=(O/'Script_0.22.2.bin').stat().st_size)
    for row in manifest['resources']:lock['resources'].append(dict(type=row['type'],group=row['group'],instance=row['instance'],path=PREFIX+row['file'],sha256=row['sha256'],size=(O/row['file']).stat().st_size))
    assert len(lock['resources'])==3684;lock.update(version='0.22.2',package_sha256=release['package_sha256'])
    (B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2),encoding='utf8')
    current=dict(version='0.22.2',package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=release['package_sha256'],asset_manifest=str(B/PREFIX/'manifest.json'),in_game_tested=False)
    if(R/'installation.json').exists():current['installation']=json.loads((R/'installation.json').read_text(encoding='utf-8-sig'))
    else:current['installed_version']='0.22.1'
    (B/'.project/current_release.json').write_text(json.dumps(current,indent=2),encoding='utf8');(B/'.project/asset_views.json').write_text(json.dumps(views,indent=2),encoding='utf8')
    p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start);p.write_text(s[:start]+'Entrega actual: **0.22.2 candidata**, [entrada, captura y marcador de toldos](docs/TOLDOS_0_22_2.md). `.project/current_release.json` distingue la candidata de la versión instalada. Los assets anteriores se conservan; `resource_lock.json` sigue identificando el snapshot 0.21.4.'+s[end:],encoding='utf8')
    (B/'ui/awning_tool/README.md').write_text('# Herramienta de toldos\n\n[Entrada, marcador y verificación 0.22.2](../../docs/TOLDOS_0_22_2.md).\n\n- `scripts/AwningToolUI.cs`: catálogo y coordinación.\n- `scripts/AwningSceneInput.cs`: captura y restauración de eventos nativos.\n- `scripts/AwningMarker.cs`: proyección del poste y contorno.\n- `layouts/Elanvr.OpenForBusiness.Awning.Catalog.xml`: catálogo actual 0.22.1, conservado.\n- `layouts/Elanvr.OpenForBusiness.Awning.Marker.xml`: marcador.\n- `layouts/revisions/0.22.2/packaged/`: layout empaquetado, sin mezclar texturas.\n- `textures/revisions/0.22.2/ported/`: icono original de cimientos convertido a PNG.\n- `layouts/packaged/` y `Awning.Palette.xml`: evidencia histórica; la paleta ya no se empaqueta.\n',encoding='utf8')
    print('Indexed 0.22.2; 3684 resources; existing object revisions preserved')
if __name__=='__main__':main()
