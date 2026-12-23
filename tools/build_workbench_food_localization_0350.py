"""Separate private food labels, strictly decoded from original TS2 tables."""
import json,hashlib
from research_workbenches_0350 import B,O,GAME,dump
from ts2_reader import Package
from workbench_text_0350 import decode_table
from build_localization_stbl_0300 import write_table,read_table
from package_mod import fnv

def main():
 out=O/'food_localization';out.mkdir(exist_ok=True);p=Package(GAME/'EP3/TSData/Res/Objects/objects.package');index={e[:3]:e for e in p.entries};locales=json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'))['locales'];manifest=json.loads((O/'food_assets/manifest.json').read_text(encoding='utf8'));records=[]
 for obj in manifest['objects']:
  label=obj['label'];group=0x7f7c2d30 if label=='WorkbenchPizzaCarry'else 0x7f095b41 if label=='WorkbenchChineseBox'else 0x7f63a28c;raw=p.read(index[0x43545353,group,0x7d0]);table=decode_table(raw)
  for field,ix in [('Name',0),('Description',1)]:
   greek=('Κουτί πίτσας'if label=='WorkbenchPizzaCarry'else'Κινέζικο φαγητό')if ix==0 else('Πίτσα σε κουτί για παράδοση.'if label=='WorkbenchPizzaCarry'else'Ένας δίσκος με λαχταριστό κινέζικο φαγητό σε πακέτο.')
   records.append(dict(key=obj['keys'][field],table=table,index=ix,greek=greek,source=[0x43545353,group,0x7d0]))
 grab=fnv('Elanvr.OFB0350.Food.GrabBox');table=decode_table(p.read(index[0x54544173,0x7f63a28c,0x80]));records.append(dict(key=grab,table=table,index=1,greek='Πάρε ένα κουτί',source=[0x54544173,0x7f63a28c,0x80]));resources=[];root=fnv('Elanvr.OFB0350.Food.Strings')&0x00ffffffffffffff
 for locale in locales:
  values={r['key']:r['greek']if locale['locale']=='el-GR'else r['table']['strings'][str(locale['ts2_language'])][r['index']]for r in records}
  assert all(v and '\ufffd'not in v for v in values.values()),locale['locale'];raw=write_table(values);assert read_table(raw)==values;file=out/('Food_'+locale['locale']+'.stbl');file.write_bytes(raw);resources.append(dict(type=0x220557da,group=0,instance=(locale['stbl']<<56)|root,file=file.name,sha256=hashlib.sha256(raw).hexdigest(),locale=locale['locale'],entries=len(values)))
 dump(out/'manifest.json',dict(version='0.35.0',resources=resources,records=[{k:v for k,v in r.items()if k!='table'}for r in records],original_decoder_proof=[r['table']for r in records],native_game_tested=False,greek_authored=True))
 code='namespace Elanvr.OpenForBusiness{internal static class WorkbenchFoodText{internal const ulong GrabBox=0x%016XUL;}}\n'%grab;(B/'modules/services/crafting/WorkbenchFoodText.cs').write_text(code,encoding='utf8')
 print('Original food localization:',len(records),'keys;',len(resources),'languages')

if __name__=='__main__':main()
