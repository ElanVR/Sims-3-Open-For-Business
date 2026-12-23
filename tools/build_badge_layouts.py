"""Private controls built from the installed TS3 Skills panel's native styles."""
from pathlib import Path
import copy,json,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];O=B/'assets';BASE=0xd0fb6000
import sys
sys.path.insert(0,str(B));from package_mod import fnv
def prop(o,n,v,typ='uint32',pid=None):
 p=o.find("prop[@name='"+n+"']")
 if p is None:p=E.SubElement(o,'prop',name=n,propid=pid or n,type=typ)
 p.set('value',str(v));return p
def window(id,area,cls='Window',clsid='0x4ec1b8d8'):
 o=E.Element('object',cls=cls,clsid=clsid)
 for n,v,t,p in [('WindowFlags','0x00002003','uint32','0xeec1b000'),('ControlID',hex(id),'uint32','0xeec1b001'),('Area',area,'rectf','0xeec1b005'),('FillColor','0x00000000','uint32','0xeec1b006'),('ShadeColor','0xffffffff','uint32','0xeec1b004')]:prop(o,n,v,t,p)
 return o
def children(o,items):
 p=E.SubElement(o,'prop',name='Children',propid='0xeec1b00b',type='object',count=str(len(items)));p.extend(items)
def save(name,root):
 root.set('id','0x00000001');g=E.Element('graph',{'class':'Layout','type':'Layout'});g.append(root);E.indent(g);E.ElementTree(g).write(O/(name+'.xml'),encoding='utf-8',xml_declaration=True)
def main():
 native=E.parse(B/'research/badges/HUDSkillsPanel.xml').getroot();entry=E.parse(B/'research/badges/HUDSmallSkillEntry.xml').getroot()
 def control(root,id):return next(o for o in root.iter('object') if any(p.attrib.get('name')=='ControlID' and p.attrib.get('value')==id for p in o.findall('prop')))
 tracker=E.parse(B/'assets/Elanvr.OpenForBusiness.Tracker.xml').getroot();text=control(native,'0x2fa51a05')
 tabs=window(BASE,'0,0,34,76');items=[]
 for n in range(2):
  b=copy.deepcopy(control(tracker,'0xd0fb1171'if n==0 else'0xd0fb1172'));prop(b,'ControlID',hex(BASE+1+n));prop(b,'Area',f'0,{n*36},32,{n*36+28}','rectf');
  for p in list(b.findall("prop[@name='WinProcs']")):b.remove(p)
  prop(b,'ButtonType','1');prop(b,'ButtonGroupID',str(BASE+99),pid='0xeec1d005');items.append(b)
 children(tabs,items);save('Elanvr.OpenForBusiness.TalentTabs',tabs)
 scroll=copy.deepcopy(control(native,'0x2fa51a02'));prop(scroll,'ControlID',hex(BASE+10));prop(scroll,'Area','0,0,220,120','rectf')
 content=scroll.find("prop[@name='Children']/object");prop(content,'ControlID',hex(BASE+11));
 save('Elanvr.OpenForBusiness.TalentScroll',scroll)
 row=window(BASE+20,'0,0,216,42');items=[]
 icon=copy.deepcopy(control(entry,'0x064a80a0'));prop(icon,'ControlID',hex(BASE+21));prop(icon,'Area','4,3,40,39','rectf');prop(icon,'ShadeColor','0xffffffff');items.append(icon)
 for n,area in [(22,'45,3,208,20'),(23,'45,21,208,39')]:
  t=copy.deepcopy(text);prop(t,'ControlID',hex(BASE+n));prop(t,'Area',area,'rectf');caption=prop(t,'Caption','','string');caption.attrib.pop('key',None);items.append(t)
 children(row,items);save('Elanvr.OpenForBusiness.TalentRow',row)
 empty=copy.deepcopy(text);prop(empty,'ControlID',hex(BASE+24));prop(empty,'Area','45,5,208,100','rectf');caption=prop(empty,'Caption','Este Sim todavía no tiene insignias de talento.','string');caption.attrib.pop('key',None);save('Elanvr.OpenForBusiness.TalentEmpty',empty)
 sprite=window(BASE+30,'0,0,72,72');icon=copy.deepcopy(control(entry,'0x064a80a0'));prop(icon,'ControlID',hex(BASE+31));prop(icon,'Area','0,0,72,72','rectf');prop(icon,'ShadeColor','0xffffffff');children(sprite,[icon]);save('Elanvr.OpenForBusiness.TalentHeadline',sprite)
 print('Five private layouts: native TS3 controls, scroll bar, fonts and button style')
if __name__=='__main__':main()
