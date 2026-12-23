from pathlib import Path
import json,sys,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import fnv
from build_localization_stbl_0300 import read_table,write_table
O=Path('D:/TS3_Modding_Build/OFB/catalog_identity_0_32_0')
PREFIX={'en-US':'The Sims 3','zh-CHS':'模拟人生3','zh-TW':'模擬市民3','cs-CZ':'The Sims 3','da-DK':'The Sims 3','nl-NL':'De Sims 3','fi-FI':'The Sims 3','fr-FR':'Les Sims 3','de-DE':'Die Sims 3','el-GR':'The Sims 3','hu-HU':'The Sims 3','it-IT':'The Sims 3','ja-JP':'ザ・シムズ3','ko-KR':'심즈 3','no-NO':'The Sims 3','pl-PL':'The Sims 3','pt-PT':'Os Sims 3','pt-BR':'The Sims 3','ru-RU':'The Sims 3','es-ES':'Los Sims 3','es-MX':'Los Sims 3','sv-SE':'The Sims 3','th-TH':'เดอะซิมส์ 3'}
def main():
 manifest=O/'localization_manifest.json';assert not manifest.exists(),'Preserve the applied localization stage'
 source='Los Sims 3™ Abren Negocios';identifier='%016X'%fnv(source);private='Elanvr/OpenForBusiness/Localization:'+identifier;key=fnv(private)
 cpath=B/'resources/localization/catalog.json';catalog=json.loads(cpath.read_text(encoding='utf8'));assert not any(m['source']==source for m in catalog['messages'])
 title=next(m for m in catalog['messages']if m['source']=='Abren Negocios');subtitle=title['id']
 catalog['messages'].append(dict(id=identifier,source=source,aliases=[],context=[dict(boundary='catalog-origin-brand',policy='Original TS2 localized expansion subtitle; localized TS3 brand prefix adaptation')],private_key=private,private_stbl_key='%016X'%key,stbl_keys=[],format_signature=[]))
 before=O/'before/localization';before.mkdir(parents=True,exist_ok=True);(before/'catalog.json').write_bytes(cpath.read_bytes());cpath.write_text(json.dumps(catalog,ensure_ascii=False,indent=2),encoding='utf8')
 pet=O.parent/'pet_shops_0_32_0';prior=json.loads((pet/'localization_manifest.json').read_text(encoding='utf8'));bylang={r['instance']>>56:r for r in prior['resources']};resources=[];values={}
 out=O/'strings';out.mkdir(exist_ok=True)
 for loc in catalog['locales']:
  code=loc['locale'];p=B/'resources/localization/locales'/(code+'.json');d=json.loads(p.read_text(encoding='utf8'));value=PREFIX[code]+'™ '+d['translations'][subtitle];values[code]=value;(before/p.name).write_bytes(p.read_bytes());d['translations'][identifier]=value;p.write_text(json.dumps(d,ensure_ascii=False,indent=2),encoding='utf8')
  row=bylang[loc['stbl']];data=(pet/row['file']).read_bytes();old=read_table(data);assert key not in old;new=dict(old);new[key]=value;raw=write_table(new);assert read_table(raw)==new;dest=out/('%02x.stbl'%loc['stbl']);dest.write_bytes(raw);resources.append(dict(type=row['type'],group=row['group'],instance=row['instance'],file=dest.relative_to(O).as_posix(),size=len(raw),sha256=hashlib.sha256(raw).hexdigest(),preserved=len(old),added=1))
 path=B/'tools/generate_localization_keys_0303.py';code=path.read_text(encoding='utf8');code=code[:code.index('# Record actual successful native experiment')];start=code.index("p=B/'src/Bootstrap.cs';");end=code.index("(O/'key_manifest.json')",start);code=code[:start]+code[end:];code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',O.as_posix()).replace("version='0.30.3'","version='0.32.0'")
 os.chdir(B);target=B/'src/OFBLocalization.cs';old=target.read_text(encoding='utf8');prefix=old[:old.index('  private static ulong Key(string source)')];exec(compile(code,str(path),'exec'),{'__name__':'catalog_identity_numeric_keys'});assert target.read_text(encoding='utf8').startswith(prefix)
 m=dict(version='0.32.0',source=source,id=identifier,private_stbl_key='%016X'%key,subtitle_source='existing TS2-derived Abren Negocios localization entry '+subtitle,brand_prefix='explicit TS3 adaptation; original TS2 expansion subtitle preserved',values=values,resources=resources,native_helper_prefix_preserved=True)
 manifest.write_text(json.dumps(m,ensure_ascii=False,indent=2),encoding='utf8');(B/'resources/localization/extensions/catalog_identity_0_32_0.json').write_text(json.dumps(m,ensure_ascii=False,indent=2),encoding='utf8');print('Catalog origin brand localized in',len(values),'languages; existing tables and numeric helpers preserved.')
if __name__=='__main__':main()
