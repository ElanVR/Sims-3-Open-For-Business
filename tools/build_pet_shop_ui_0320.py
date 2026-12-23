"""Isolated pet purchase modal, sharing only the accepted original TS2 skin.

All captions are assigned from localization by PetShopDialog. No accepted layout
is changed, and scene properties are copied from the visible 0.26.5 pipeline.
"""
from pathlib import Path
import copy,json,hashlib,sys,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0/ui')
ROOT=0xD0FCB000
NAME='Elanvr.OpenForBusiness.PetShop.Select'
SOURCE=B/'resources/generated/overlays/sim_preview_0_26_2/after/Elanvr.OpenForBusiness.Uniform.xml'

def main():
 O.mkdir(parents=True,exist_ok=True);source=E.parse(SOURCE);oldroot=source.getroot().find('object');oldchildren=oldroot.find("prop[@name='Children']")
 def clone(old,new,area):
  o=copy.deepcopy(next(o for o in oldchildren if int(o.find("prop[@name='ControlID']").get('value'),0)==0xD0FBA000+old))
  ui.prop(o,'ControlID','0xeec1b001','uint32',hex(ROOT+new));ui.prop(o,'Area','0xeec1b005','rectf',','.join(map(str,area)))
  if o.find("prop[@name='Caption']")is not None:o.find("prop[@name='Caption']").set('value','')
  c.append(o);return o
 graph=E.Element('graph',{'class':'Layout','type':'Layout'});root=copy.deepcopy(oldroot)
 for p in list(root):
  if p.get('name')=='Children':root.remove(p)
 ui.prop(root,'ControlID','0xeec1b001','uint32',hex(ROOT));ui.prop(root,'Area','0xeec1b005','rectf','0,0,765,615');graph.append(root);c=E.SubElement(root,'prop',name='Children',propid='0xeec1b00b',type='object',count='0')
 # Native skin stays behind controls, as in the accepted uniform selector.
 clone(0x700,0x700,(25,40,733,563));clone(0x702,0x702,(333,56,719,549));clone(0x701,0x701,(0,0,765,615))
 scene=clone(0x50,0x50,(34,70,320,490));ui.prop(scene,'Comment','Comment','string','OFB temporary pet model')
 clone(0x58,0x58,(34,70,320,490));clone(8,8,(37,16,711,44));clone(1,1,(320,562,360,602));clone(2,2,(400,562,440,602))
 prior=ui.ROOT;ui.ROOT=ROOT
 try:
  for i in range(3):ui.node(c,'Button',0x20+i,(347+i*119,65,460+i*119,98))
  for i in range(2):ui.node(c,'Button',0x30+i,(347+i*179,105,519+i*179,137))
  ui.node(c,'Text',0x42,(347,144,704,166))
  for i in range(9):
   x=347+(i%3)*119;y=172+(i//3)*82;b=ui.node(c,'Button',0x100+i,(x,y,x+113,y+74))
   ui.prop(b,'TextFont','0xeec1b00e','uint32','0x062eae00');ui.prop(b,'CaptionOverflow','0xeec1d00f','uint32',3)
  ui.node(c,'Button',3,(347,423,389,451),'‹');ui.node(c,'Text',5,(397,428,654,450));ui.node(c,'Button',4,(662,423,704,451),'›')
  ui.node(c,'Text',0x41,(347,462,704,482))
  nativeedit=E.parse(B/'ui/pricing/ticket/layouts/source/Elanvr.OpenForBusiness.TicketPrice.xml').find(".//object[@cls='TextEdit']")
  edit=copy.deepcopy(nativeedit);c.append(edit)
  ui.prop(edit,'ControlID','0xeec1b001','uint32',hex(ROOT+0x40));ui.prop(edit,'Area','0xeec1b005','rectf','347,486,704,514');ui.prop(edit,'Max Text Length','0x0ff11735','int32',32)
  ui.node(c,'Text',6,(347,522,704,545))
 finally:ui.ROOT=prior
 c.set('count',str(len(c)));E.indent(graph);p=O/(NAME+'.xml');E.ElementTree(graph).write(p,encoding='utf-8',xml_declaration=True)
 controls=[]
 for o in graph.findall('.//object'):
  cp=o.find("prop[@name='ControlID']")
  if cp is not None:controls.append(dict(id=int(cp.get('value'),0),relative_id=int(cp.get('value'),0)-ROOT,cls=o.get('cls'),area=[float(v)for v in o.find("prop[@name='Area']").get('value').split(',')]))
 r=dict(type=0x025c95b6,group=0,instance=fnv(NAME),file=p.name,sha256=hashlib.sha256(p.read_bytes()).hexdigest(),size=p.stat().st_size)
 m=dict(version='0.32.0',resources=[r],layout=NAME,root_id=ROOT,dimensions=[765,615],source_skin=str(SOURCE),source_skin_sha256=hashlib.sha256(SOURCE.read_bytes()).hexdigest(),controls=controls,captions_assigned_by_controller=True,original_artwork_reused=True,native_game_render_verified=False)
 (O/'manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8');print(json.dumps(dict(layout=NAME,resource=r,controls=len(controls))))
if __name__=='__main__':main()
