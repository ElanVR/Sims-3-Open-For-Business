"""Correct native TS3 button states on the three existing clothing layouts.

No image is changed: each state continues to use an exact original TS2 crop.
"""
from pathlib import Path
import sys,json,hashlib,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import fnv
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.4/Elanvr_OpenForBusiness_TS3.package')
SHA='1afbdd7bded2da2475484dfc3e8d22b1e60d23c0d1a19b853e6e88fd489ffe4f'
O=B/'local_ts3_clothing_ui_0_19_5';STATES=[1,0,3,2,2,0,2,2]
def setprop(node,name,id,value):
 p=node.find("prop[@name='%s']"%name)
 if p is None:p=E.SubElement(node,'prop',name=name,propid=id,type='uint32')
 p.set('value',str(value))
def main():
 assert hashlib.sha256(OLD.read_bytes()).hexdigest()==SHA
 ix={e[:3]:e for e in read_index(OLD)};art=json.loads((B/'local_ts3_clothing_ui_0_19_1/manifest.json').read_text(encoding='utf8'));bykey={r['instance']:r for r in art['resources']};byfile={r['file']:r for r in art['resources']};rows=[];O.mkdir(exist_ok=True)
 for kind in ['ClothingTry','ClothingBuy','ClothingStyle']:
  name='Elanvr.OpenForBusiness.'+kind;key=0x025c95b6,0,fnv(name);old=read_resource(OLD,ix[key]);root=E.fromstring(old);buttons=0;toggles=0
  for node in root.find('object/prop[@name="Children"]'):
   off=int(node.find('prop[@name="ControlID"]').attrib['value'],16)-0xd0fb9000
   if node.attrib['cls']in ['Window','Text']:
    flags=node.find('prop[@name="WindowFlags"]');flags.set('value',hex(int(flags.attrib['value'],0)|0x10))
   if node.attrib['cls']!='Button':continue
   setprop(node,'ButtonStateFlags','0xeec1d001',1)
   selectable=off in [0x20,0x21,0x22,0x30,0x31]or 0x40<=off<=0x46 or 0x100<=off<=0x107 or 0x200<=off<=0x207
   setprop(node,'ButtonType','0xeec1d003',2 if selectable else 1);toggles+=selectable
   images=node.find('prop[@name="ButtonDrawable"]/object/prop[@name="Image"]')
   if images is None or not images[0].attrib.get('key'):continue
   iid=art['images'][bykey[int(images[0].attrib['key'].split(':')[-1],16)]['file']]['iid']
   for image,state in zip(images,STATES):image.set('key','2f7d0004:00000000:'+format(byfile[f'{iid:08x}_state{state}.png']['instance'],'016x'))
   buttons+=1
  E.indent(root);raw=E.tostring(root,encoding='utf-8',xml_declaration=True);file=name+'.xml';(O/file).write_bytes(raw);(B/'assets'/file).write_bytes(raw)
  rows.append(dict(type=key[0],group=key[1],instance=key[2],file=file,previous_sha256=hashlib.sha256(old).hexdigest(),sha256=hashlib.sha256(raw).hexdigest(),button_drawables=buttons,toggles=toggles))
 (O/'manifest.json').write_text(json.dumps(dict(version='0.19.5',baseline_sha256=SHA,resources=rows,ts3_control_order=['Normal','Disabled','Highlighted','Active','CheckedNormal','CheckedDisabled','CheckedHighlighted','CheckedActive'],ts2_states=STATES,changed_images=0,native_game_executed=False),indent=2),encoding='utf8');print('Corrected existing clothing layouts:',len(rows))
if __name__=='__main__':main()
