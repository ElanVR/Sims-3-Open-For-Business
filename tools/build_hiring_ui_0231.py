"""Widen the seven skill labels in a private versioned hiring layout."""
from pathlib import Path
import hashlib,json,sys,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/hiring_0_23_1')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 source=B/'ui/employees/hiring/layouts/source/Elanvr.OpenForBusiness.Hire.xml';tree=E.parse(source);count=0
 for control in tree.getroot().iter('object'):
  key=control.find("prop[@name='ControlID']")
  if key is None:continue
  id=int(key.get('value'),0)
  if 0xd0fb1560<=id<=0xd0fb1566:
   area=control.find("prop[@name='Area']");values=area.get('value').split(',');values[0]='256';area.set('value',','.join(values));control.find("prop[@name='WordWrap']").set('value','0');count+=1
 assert count==7
 folder=O/'ui';folder.mkdir(exist_ok=True);out=folder/source.name;tree.write(out,encoding='utf-8',xml_declaration=True)
 row=dict(type=0x025c95b6,group=0,instance=fnv('Elanvr.OpenForBusiness.Hire'),file='ui/'+out.name,sha256=sha(out),label='Hire')
 (O/'manifest.json').write_text(json.dumps(dict(version='0.23.1',resources=[row],baseline_layout_sha256=sha(source),skill_rows=7,skill_label_width=165),indent=2),encoding='utf8')
 # Inspect exact shipped art and font without invoking the game.
 import preview_ts2_layouts as preview
 labels={0x550:'Candidata de ejemplo',0x551:'Salario solicitado: Â§25/h',0x554:'Sin empleo Â· Oferta de hoy'}
 for n,name in enumerate(['Molly French','Pablo MartÃ­nez','Victoria Andrews','Hank Goddard','Gwen Glover']):labels[0x530+n]=name
 hidden={0x506,0x50b,0x5b0,0x5b1,0x5b2,0x5b3,0x5b4}|{0x680+n for n in range(21)if n!=1}
 for n,name in enumerate(['Cocina','Carisma','Destreza manual','Atletismo','LÃ³gica','Pintura','Guitarra']):
  labels[0x560+n]=name;hidden|={0x600+n*10+c for c in range(10)if c>=7-n}
 (O/'assets').mkdir(exist_ok=True);(O/'assets'/out.name).write_bytes(out.read_bytes());preview.BASE=O
 preview.render('Hire',hidden,labels,portraits={0x552}).save(O/'hiring_preview.png')
 print('Seven single-line skill labels, 165 px wide, original seven rows and private Hire TGI')
if __name__=='__main__':main()
