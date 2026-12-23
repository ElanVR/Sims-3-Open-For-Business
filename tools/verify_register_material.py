"""Independent texel, packed UV and material check for the TS2 register port."""
import argparse,io,json,struct,subprocess
from pathlib import Path
import numpy as np
from PIL import Image
from build_trade_objects import BASE,dds,texture,original,load_resource

def mip_images(raw):
    height,width=struct.unpack_from('<II',raw,12);count=struct.unpack_from('<I',raw,28)[0]
    assert raw[84:88]==b'DXT1'
    p=128;result=[]
    for level in range(count):
        w,h=max(1,width>>level),max(1,height>>level)
        n=max(1,(w+3)//4)*max(1,(h+3)//4)*8;payload=raw[p:p+n];p+=n
        result.append(np.array(Image.open(io.BytesIO(dds(w,h,[payload],4))).convert('RGBA')))
    assert p==len(raw)
    return result

def verify(folder):
    original_mips=mip_images(texture('cashregister-colors_txtr'))
    actual_mips=mip_images((folder/'Register.dds').read_bytes())
    assert len(actual_mips)==11
    compared=0
    for level,actual in enumerate(actual_mips):
        source=original_mips[min(level,8)];h,w=actual.shape[:2];sh,sw=source.shape[:2]
        expected=source[np.arange(h)[:,None]%sh,np.arange(w)[None,:]%sw]
        assert np.array_equal(actual,expected),'Original tiled texels changed in mip '+str(level)
        compared+=h*w
    source=json.loads((folder/'Register.json').read_text())
    original_material=dict(load_resource(str(original('cashregister_colors_txmt')),0).nodes[0].Mat_properties)
    for lod in ('modl','mlod'):
        meshes=json.loads(subprocess.check_output([str(BASE/'build/object_tools/RestockMeshTool.exe'),'geometry',str(folder/('Register.'+lod))],text=True))
        assert len(meshes)==len(source)==1
        for mesh,group in zip(meshes,source):
            assert np.isclose(mesh['uv_scale'],1/32767,atol=1e-10),'Register uses default TS3 UV quantization'
            uv=np.array([v['uv'][0]for v in mesh['vertices']]);source_uv=np.array(group['source_uv'])
            assert np.all((uv>=0)&(uv<=1)),'Packed UV escaped the bounded atlas'
            restored=uv*np.array([4,2])-1
            assert np.all(np.abs(restored-source_uv)<np.array([4,2])/32767*.6),'UV affine transform changed source interpolation'
            parameters={p['field']:p.get('data')for p in mesh['parameters']}
            for field,property_name in (('Diffuse','stdMatDiffCoef'),('Specular','stdMatSpecCoef'),('Shininess','stdMatSpecPower')):
                expected=[float(x)for x in original_material[property_name].split(',')]
                assert np.allclose(parameters[field][:len(expected)],expected),'Material does not match original '+property_name
            assert parameters['FresnelOffset']==[0],'Donor Fresnel bias remains'
    return dict(compared_original_texels=compared,mip_levels=len(actual_mips),packed_uvs_bounded=True,original_material_coefficients=True,in_game_tested=False)

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('folder',type=Path,nargs='?',default=BASE/'local_ts3_trade_objects');args=parser.parse_args()
    print(json.dumps(verify(args.folder),indent=2))
