from pathlib import Path
import sys,json,hashlib
B=Path.cwd();sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from build_localization_stbl_0300 import read_table,write_table
O=Path('D:/TS3_Modding_Build/OFB/localization_load_0_30_3');(O/'strings').mkdir(exist_ok=True)
c=json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'));key=json.loads((O/'key_manifest.json').read_text())['locale_key'];codes={r['stbl']:r['locale']for r in c['locales']}
p=Path('D:/TS3_Modding_Build/OFB/load_crash_0_30_3/diagnostic_A/Elanvr_OpenForBusiness_TS3.package');resources=[]
for e in read_index(p):
 if e[0]!=0x220557da:continue
 locale=codes[e[2]>>56];old=read_table(read_resource(p,e));assert key not in old
 canonical='zh-cn' if locale=='zh-CHS'else locale.lower();rows=dict(old);rows[key]=canonical
 raw=write_table(rows);assert read_table(raw)==rows
 target=O/'strings'/('Strings_'+locale+'.stbl');target.write_bytes(raw)
 resources.append(dict(type=e[0],group=e[1],instance=e[2],locale=locale,marker=canonical,file=str(target),sha256=hashlib.sha256(raw).hexdigest(),unchanged_entries=len(old),added_entries=1))
assert len(resources)==23
(O/'strings_manifest.json').write_text(json.dumps(dict(status='PASS',version='0.30.3',locale_key=key,resources=resources,translations_changed=0),indent=2));print('23 STBL tables: all original entries identical; one locale marker added per table.')
