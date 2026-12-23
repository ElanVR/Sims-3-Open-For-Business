from pathlib import Path
import sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from package_mod import fnv
from build_localization_stbl_0300 import read_table,write_table
O=Path('D:/TS3_Modding_Build/OFB/ticket_price_0_30_14')
def main():
 p=B/'resources/localization/catalog.json';c=json.loads(p.read_text(encoding='utf8'));source='Precio';assert not any(m['source']==source for m in c['messages']);id='%016X'%fnv(source);private='Elanvr/OpenForBusiness/Localization:'+id;key=fnv(private)
 message=dict(id=id,source=source,aliases=[],context=[dict(boundary='ticket-price-custom-label',reference='user TS2 screenshot: short price label; authored UI translation')],private_key=private,private_stbl_key='%016X'%key,stbl_keys=[],format_signature=[]);c['messages'].append(message);c['messages'].sort(key=lambda m:m['id']);p.write_text(json.dumps(c,ensure_ascii=False,indent=2),encoding='utf8')
 labels=['Price','价格','價格','Cena','Pris','Prijs','Hinta','Prix','Preis','Τιμή','Ár','Prezzo','価格','가격','Pris','Cena','Preço','Preço','Цена','Precio','Precio','Pris','ราคา'];assert len(labels)==len(c['locales'])==23
 lm=json.loads((O/'localization_manifest.json').read_text(encoding='utf8'))
 for locale,label in zip(c['locales'],labels):
  p=B/'resources/localization/locales'/(locale['locale']+'.json');d=json.loads(p.read_text(encoding='utf8'));d['translations'][id]=label;p.write_text(json.dumps(d,ensure_ascii=False,indent=2),encoding='utf8')
  row=next(r for r in lm['resources']if r['instance']>>56==locale['stbl']);p=O/row['file'];table=read_table(p.read_bytes());assert key not in table;table[key]=label;p.write_bytes(write_table(table));row.update(sha256=hashlib.sha256(p.read_bytes()).hexdigest(),added=row['added']+1)
 lm['messages'].append(message);lm['short_label_translations']=dict(zip([l['locale']for l in c['locales']],labels));(O/'localization_manifest.json').write_text(json.dumps(lm,ensure_ascii=False,indent=2),encoding='utf8')
 code=(B/'tools/generate_localization_keys_0303.py').read_text(encoding='utf8');code=code[:code.index('# Record actual successful native experiment')];a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:];code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',O.as_posix()).replace("version='0.30.3'","version='0.30.14'").replace("(O/'before/OFBLocalization.cs').write_bytes(p.read_bytes());",'')
 exec(compile(code,'numeric_tree_0314','exec'),{'__name__':'numeric_tree_0314'})
 p=B/'ui/pricing/ticket/scripts/TicketPriceDialog.cs';s=p.read_text(encoding='utf8').replace('Set(9,OFBLocalization.Text("Precio personalizado:"))','Set(9,OFBLocalization.Text("Precio"))');p.write_text(s,encoding='utf8')
 p=B/'tools/render_ticket_price_0314.py';s=p.read_text(encoding='utf8').replace("9:'Precio personalizado:'","9:'Precio'");p.write_text(s,encoding='utf8')
 print('Short custom-price label matches TS2 reference; localized in all 23 languages')
if __name__=='__main__':main()
