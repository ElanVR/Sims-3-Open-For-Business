"""Fresh exporters: retain the accepted frame and the corrected material path."""
from pathlib import Path
import sys,json,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_materials_0_21_6 import O
import verify_orientation_factories_0215 as orientation

def main():
    orientation.OUT=O/'factory_check';orientation.OUT.mkdir(exist_ok=True)
    # Comparison inputs remain the frozen orientation evidence. All new writes
    # go to this release's private folder, including source atlas/geometry.
    orientation.main()
    deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.CatalogResource','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks']
    orientation.c.clothing.compile_tool('CatalogRepairTool',deps)
    target=orientation.OUT/'FactoryDecra.catalog.modl'
    subprocess.run([str(B/'build/object_tools/CatalogRepairTool.exe'),'model',str(orientation.OUT/'FactoryDecra.modl'),str(target),str(orientation.OUT/'FactoryDecra.json'),'presets','unused-native-glass-donor','ofbAtlas.FactoryDecra'],check=True)
    data=json.loads(subprocess.check_output([str(B/'build/object_tools/MaterialRepair0216.exe'),'dump',str(target)],text=True))
    assert [m['body']['shader']for m in data['materials']]==['Phong','Phong','PhongAlpha','PhongAlpha']
    for m in data['materials'][2:]:
        fields={f['field']:f['value']for f in m['body']['fields']}
        assert fields['AlphaMap']['key']==fields['DiffuseMap']['key']
        assert fields['AlphaMaskThreshold']==[0]
    report=json.loads((orientation.OUT/'result.json').read_text())
    report['catalog_material_path']='PASS: cutout Phong; glass atlas PhongAlpha'
    (orientation.OUT/'result.json').write_text(json.dumps(report,indent=2))
    print('Catalog material path PASS')

if __name__=='__main__':main()
