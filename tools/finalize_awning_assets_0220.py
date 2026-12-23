"""Complete private model dependencies, mipmaps and independent material names."""
from pathlib import Path
import sys,json,subprocess,io
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_orientation_0_21_5 import digest
from build_catalog_render_0_21_7 import fnv32,fnv64
from compress_commercial_dds import encode
from PIL import Image
O=Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0')
def main():
    m=json.loads((O/'manifest.json').read_text(encoding='utf8'));resources=m['resources'];models=O/'models';models.mkdir(exist_ok=True);recipes=O/'recipes';recipes.mkdir(exist_ok=True);commands=[];textures=[]
    for obj in m['additional_parts']:
        label=obj['label'];groups=json.loads((O/'objects'/(label+'.json')).read_text(encoding='utf8'));png=O/'objects'/(label+'.png');im=Image.open(png).convert('RGBA');w,h=im.size
        rows=[dict(part='ofbToolPart.'+label+'.'+str(n),mesh='ofbToolDraw.'+label+'.'+str(n),id=f'{fnv64("Elanvr.OFB.Awning.0220."+label+"."+str(n)):016X}',width=w,height=h,mutable=False)for n,g in enumerate(groups)]
        recipe=recipes/(label+'.json');recipe.write_text(json.dumps(rows),encoding='utf8')
        for r in resources:
            if r.get('label')!=label:continue
            if r['type']in[0x01661233,0x01d10f34]:
                source=O/'objects'/Path(r['file']).name;target=models/source.name;commands.append(['model',str(source),str(target),str(recipe)]);r['file']=target.relative_to(O).as_posix()
            elif r['type']==0x00b2d882:
                raw=encode(im);target=O/r['file'];target.write_bytes(raw);decoded=Image.open(io.BytesIO(raw));assert decoded.size==im.size
                textures.append(dict(label=label,bytes=len(raw),dimensions=im.size,full_mips=True))
        # MODL and VPXY refer to the original private rig. They must all exist,
        # even though all new meshes bind to a single static transform bone.
        for r in obj['resources']:
            if r['type']not in[0x8eaf13de,0x736884f1,0xd3044521,0xd382bf57]:continue
            added=dict(r,file='objects/'+r['file'],label=label)
            if r['type']==0x736884f1:
                source=O/added['file'];target=models/source.name
                subprocess.run([str(B/'build/object_tools/OrientationResourceTool0215.exe'),'rotate',str(source),str(target)],stdout=subprocess.DEVNULL,check=True);added['file']=target.relative_to(O).as_posix()
            resources.append(added)
    plan=O/'material_commands.json';plan.write_text(json.dumps(commands),encoding='utf8')
    with(O/'native_model_bindings.jsonl').open('w',encoding='utf8')as log:subprocess.run([str(B/'build/object_tools/RenderBindingTool0217.exe'),'batch',str(plan)],stdout=log,check=True)
    for r in resources:r['sha256']=digest(O/r['file'])
    assert len({(r['type'],r['group'],r['instance'])for r in resources})==len(resources)
    m.update(private_tool_materials='Static original per-style atlases, independent draw/part names, outside catalog compositors',full_model_dependencies=True,texture_encoding='BC3/DXT5, full mip chains',texture_report=textures)
    (O/'manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
    import build_clothing_objects as C
    C.compile_tool('AwningAssetAudit0220',['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks','s3pi.CatalogResource'])
    audit=[['catalog',*row]for row in json.loads((O/'hide_commands.json').read_text(encoding='utf8'))]+[['model',str(O/r['file'])]for r in resources if r['type']==0x01661233]
    command=O/'native_asset_audit_commands.json';command.write_text(json.dumps(audit),encoding='utf8')
    with(O/'native_asset_audit.jsonl').open('w',encoding='utf8')as log:subprocess.run([str(B/'build/object_tools/AwningAssetAudit0220.exe'),str(command)],stdout=log,check=True)
    print('Final assets:',len(resources),'new full models:',len(m['additional_parts']))
if __name__=='__main__':main()
