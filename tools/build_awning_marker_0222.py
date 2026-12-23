"""Private construction marker using the installed foundation cursor artwork."""
from pathlib import Path
import hashlib,json,sys,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_business_layouts import node,picture,prop
from package_mod import fnv
from PIL import Image
O=Path('D:/TS3_Modding_Build/OFB/awning_input_0_22_2');BASE=0xd0fba000
def main():
    out=O/'ui';out.mkdir(exist_ok=True)
    source=O/'api/post_cursor_decks_i_0x5db66b92c81e9e13_0xb2d882.bin'
    image_name='Elanvr.OpenForBusiness.Awning.FoundationPost';image=out/(image_name+'.png')
    original=Image.open(source).convert('RGBA');original.save(image)
    assert Image.open(image).convert('RGBA').tobytes()==original.tobytes()
    graph=E.Element('graph',{'class':'Layout','type':'Layout'});root=node(graph,'Window',BASE,(0,0,1024,768));root.set('id','0x00000001')
    children=E.SubElement(root,'prop',name='Children',propid='0xeec1b00b',type='object',count='0')
    picture(children,BASE+1,(0,0,44,44),f'{fnv(image_name):016x}')
    for i in list(range(100,196))+list(range(200,232)):
        dot=node(children,'Window',BASE+i,(0,0,2,2));prop(dot,'FillColor','0xeec1b006','uint32','0xffe5ffff')
    for obj in graph.iter('object'):
        flags=obj.find("prop[@name='WindowFlags']")
        if flags is not None:flags.set('value',hex(int(flags.get('value'),0)|0x10))
    children.set('count',str(len(children)));E.indent(graph)
    name='Elanvr.OpenForBusiness.Awning.Marker';layout=out/(name+'.xml');E.ElementTree(graph).write(layout,encoding='utf-8',xml_declaration=True)
    (B/'ui/awning_tool/layouts'/layout.name).write_bytes(layout.read_bytes())
    rows=[]
    for typ,path,label in [(0x2f7d0004,image,image_name),(0x025c95b6,layout,name)]:
        rows.append(dict(type=typ,group=0,instance=fnv(label),file='ui/'+path.name,label=label,sha256=hashlib.sha256(path.read_bytes()).hexdigest()))
    manifest=dict(version='0.22.2',resources=rows,source_asset=dict(file=str(source),type=0x00b2d882,group=0,instance=0x5db66b92c81e9e13,sha256=hashlib.sha256(source.read_bytes()).hexdigest(),rgba_pixels_preserved=True),global_build_resources_changed=False)
    (O/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8');print('Marker: native foundation icon, post and projected construction outline; all windows ignore mouse')
if __name__=='__main__':main()
