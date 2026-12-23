"""Adapt the installed foundation catalog, without replacing the game's Build layout."""
from pathlib import Path
import copy, hashlib, json, sys, xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from package_mod import fnv
from build_business_layouts import node, prop
O=Path('D:/TS3_Modding_Build/OFB/awning_foundation_0_22_1')
NATIVE=Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0/api/Build.xml')
BASE=0xd0fb9000

def find(root, cid):
    return next(o for o in root.iter('object') if (p:=o.find("prop[@name='ControlID']")) is not None and int(p.get('value'),0)==cid)

def main():
    root=E.parse(NATIVE).getroot();catalog=copy.deepcopy(find(root,697088))
    catalog.set('id','0x00000001')
    prop(catalog,'ControlID','0xeec1b001','uint32',hex(BASE+0x10))
    prop(catalog,'WindowFlags','0xeec1b000','uint32','0x00002003')
    prop(catalog,'Comment','Comment','string','Awning catalog, adapted from native foundation catalog')
    children=catalog.find("prop[@name='Children']")
    # Keep the native background, stretch anchors, expandable grid and rectangle tab.
    rectangle=find(catalog,697093)
    prop(rectangle,'ControlID','0xeec1b001','uint32',hex(BASE+0x23))
    tip=prop(rectangle,'TooltipText','0xeec1b00f','string','Construir toldos · arrastra un rectángulo')
    tip.attrib.pop('key',None)
    for cid in [697094,697095]:children.remove(find(catalog,cid))
    grid=find(catalog,697090);prop(grid,'ControlID','0xeec1b001','uint32',hex(BASE+0x12))
    # Use the real game's tool artwork for erase and history, with private IDs.
    for native,cid,area,tip in [(741,0x24,'43,52,97,95','Borrar toldos · arrastra o mantén Ctrl'),(738,0x20,'31,106,66,134','Deshacer toldos'),(739,0x21,'66,106,101,134','Rehacer toldos')]:
        button=copy.deepcopy(find(root,native))
        prop(button,'ControlID','0xeec1b001','uint32',hex(BASE+cid));prop(button,'Area','0xeec1b005','rectf',area)
        prop(button,'ButtonType','0xeec1d003','uint32',1);prop(button,'ButtonGroupID','0xeec1d005','uint32',0)
        p=prop(button,'TooltipText','0xeec1b00f','string',tip);p.attrib.pop('key',None)
        winprocs=button.find("prop[@name='WinProcs']")
        if winprocs is not None:button.remove(winprocs)
        children.append(button)
    status=node(children,'Text',BASE+0x11,(111,139,513,158),'Toldos · selecciona un estilo y arrastra')
    # Stretch the status along the same bottom bar at any supported resolution.
    wp=E.SubElement(status,'prop',name='WinProcs',propid='0xeec1b00c',type='object',count='1')
    layout=E.SubElement(wp,'object',cls='SimpleLayout',clsid='0x2f418d72');prop(layout,'Anchor','0x0f3d0000','uint8',11)
    children.set('count',str(len(children)))
    graph=E.Element('graph',{'class':'Layout','type':'Layout'});graph.append(catalog);E.indent(graph)
    name='Elanvr.OpenForBusiness.Awning.Catalog';out=O/'ui';out.mkdir(parents=True,exist_ok=True)
    path=out/(name+'.xml');E.ElementTree(graph).write(path,encoding='utf-8',xml_declaration=True)
    target=B/'ui/awning_tool/layouts'/(name+'.xml');target.write_bytes(path.read_bytes())
    record=dict(type=0x025c95b6,group=0,instance=fnv(name),file='ui/'+path.name,label=name,sha256=hashlib.sha256(path.read_bytes()).hexdigest())
    manifest=dict(version='0.22.1',resources=[record],native_source=str(NATIVE),native_source_sha256=hashlib.sha256(NATIVE.read_bytes()).hexdigest(),native_build_layout_overwritten=False)
    (O/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
    print(json.dumps(manifest,indent=2))

if __name__=='__main__':main()
