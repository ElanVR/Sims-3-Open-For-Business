from pathlib import Path
import json,hashlib,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/public_retail_0_30_16')
def main():
 p=B/'ui/pricing/ticket/layouts/source/Elanvr.OpenForBusiness.TicketPrice.xml';g=E.parse(p);edit=next(n for n in g.findall('.//object')if n.find("prop[@name='ControlID']")is not None and n.find("prop[@name='ControlID']").get('value')=='0xd0fbf00a')
 edit.find("prop[@name='TextFont']").set('value','0x062eae00');edit.find("prop[@name='Area']").set('value','169,230,249,255');edit.find("prop[@name='TextEditFlags']").set('value','0x00000054')
 for name,pid,values in [('BorderWidth','0x0ff11732',[3,1,3,1]),('ClipBorders','0x0ff1173f',[0,0,0,0])]:
  old=edit.find("prop[@name='%s']"%name)
  if old is not None:edit.remove(old)
  prop=E.SubElement(edit,'prop',name=name,propid=pid,type='struct');s=E.SubElement(prop,'struct',cls='Borders',clsid='Borders')
  for index,(side,value)in enumerate(zip(['Left','Top','Right','Bottom'],values),1):E.SubElement(s,'prop',name=side,propid=str(index),type='float',value=str(value))
 E.indent(g);g.write(p,encoding='utf-8',xml_declaration=True);out=O/'assets'/p.name;out.write_bytes(p.read_bytes())
 old=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));row=next(r for r in old['resources']if r['type']==0x025c95b6 and Path(r['path']).name==p.name)
 manifest=dict(version='0.30.16',resources=[dict(type=row['type'],group=row['group'],instance=row['instance'],file=out.relative_to(O).as_posix(),sha256=hashlib.sha256(out.read_bytes()).hexdigest(),size=out.stat().st_size)],native_game_tested=False)
 (O/'ui_manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8');print('Numeric field: native TS3 font, explicit borders, 25px height; original panel/art unchanged')
if __name__=='__main__':main()
