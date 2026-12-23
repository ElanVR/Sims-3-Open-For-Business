"""Replace only the three large portrait controls with the native 3D viewer."""
from pathlib import Path
import json,hashlib,copy,sys,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import build_business_layouts as ui
O=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_0')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def key(r):return r['type'],r['group'],r['instance']
def main():
    lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));assert lock['version']=='0.25.4'
    native=E.parse(B/'research/sim_preview_3d_20261022/native/GeneticsPreviewControl.layout.xml').getroot()
    (O/'after').mkdir(exist_ok=True);resources=[]
    for name,base in [('ClothingBuy',0xd0fb9000),('ClothingStyle',0xd0fb9000),('Uniform',0xd0fba000)]:
        row=next(r for r in lock['resources']if r['path'].endswith('/Elanvr.OpenForBusiness.'+name+'.xml'));p=B/row['path'];assert sha(p)==row['sha256']
        before=O/'baseline'/p.name
        if not before.exists():before.write_bytes(p.read_bytes())
        graph=E.parse(p).getroot();children=graph.find("object/prop[@name='Children']")
        old=next(o for o in children.findall('object')if int(o.find("prop[@name='ControlID']").get('value'),0)==base+0x50)
        area=old.find("prop[@name='Area']").get('value');replacement=copy.deepcopy(native)
        replacement.find("prop[@name='ControlID']").set('value',f'0x{base+0x50:08x}');replacement.find("prop[@name='Area']").set('value',area)
        replacement.find("prop[@name='Comment']").set('value','OFB temporary clothing model')
        index=list(children).index(old);children.remove(old);children.insert(index,replacement)
        ui.ROOT=base;status=ui.node(children,'Text',0x58,tuple(map(float,area.split(','))),'Cargando vista 3D...')
        flags=status.find("prop[@name='WindowFlags']");flags.set('value',hex(int(flags.get('value'),0)|0x10))
        children.set('count',str(len(children.findall('object'))));E.indent(graph,space='  ')
        out=O/'after'/p.name;E.ElementTree(graph).write(out,encoding='utf-8',xml_declaration=True)
        resources.append(dict(type=row['type'],group=row['group'],instance=row['instance'],label=name,file='after/'+p.name,before='baseline/'+p.name,previous_path=row['path'],previous_sha256=row['sha256'],sha256=sha(out)))
    manifest=dict(version='0.26.0',baseline_sha256=lock['package_sha256'],resources=resources,native_control_id='03961F14',catalog_thumbnails_preserved=True,in_game_tested=False)
    (O/'manifest.json').write_text(json.dumps(manifest,indent=2));print('3 native preview layouts built; original frames, buttons and catalog images retained')
if __name__=='__main__':main()
