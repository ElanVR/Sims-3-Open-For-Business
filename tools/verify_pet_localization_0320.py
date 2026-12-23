"""Verify additive STBL, original CTSS and compiled numeric runtime lookups."""
from pathlib import Path
import base64,hashlib,json,re,subprocess,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from build_localization_stbl_0300 import read_table
O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0');T=O/'tests/localization'
def main():
 T.mkdir(parents=True,exist_ok=True);enc=lambda s:base64.b64encode(s.encode('utf8')).decode('ascii')
 manifest=json.loads((O/'localization_manifest.json').read_text(encoding='utf8'));keys=json.loads((O/'key_manifest.json').read_text(encoding='utf8'));catalog=json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'));original=json.loads((O/'research/original/pet_original_strings.json').read_text(encoding='utf8'));bycode={l['stbl']:l for l in catalog['locales']};base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';old={e[:3]:e for e in read_index(base)};locales=[];preserved=0;original_cells=0;action_cells=0;stage_cells=0
 identity_path=O.parent/'catalog_identity_0_32_0/localization_manifest.json';identity=json.loads(identity_path.read_text(encoding='utf8'))if identity_path.exists()else None;identity_resources={}if identity is None else{(r['type'],r['group'],r['instance']):r for r in identity['resources']}
 activekeys={}
 for message in catalog['messages']:
  for source in [message['source']]+message.get('aliases',[]):
   assert source not in activekeys or activekeys[source]==message['private_stbl_key'];activekeys[source]=message['private_stbl_key']
 keys['keys']=activekeys
 for resource in manifest['resources']:
  data=(O/resource['file']).read_bytes();assert hashlib.sha256(data).hexdigest()==resource['sha256'];rows=read_table(data);prior=read_table(read_resource(base,old[resource['type'],resource['group'],resource['instance']]));assert len(rows)==len(prior)+37 and all(rows[k]==v for k,v in prior.items());preserved+=len(prior)
  locale=bycode[resource['instance']>>56];code=locale['locale'];lang=locale['ts2_language']
  for key,entry in manifest['catalog_keys'].items():
   if entry.get('adapted'):
    identifier=manifest['messages'][entry['source']]['private_stbl_key'];assert rows[int(key)]==rows[int(identifier,16)]
   elif lang is not None:
    table=original['catalog_cat'if entry['asset']=='PetShopCatDisplay'else'catalog_dog'];assert rows[int(key)]==table['strings'][str(lang)][entry['index']];original_cells+=1
  for source,index in [('Ajustar precio para este tipo de artículo',5),('Mostrar objeto',6)]:
   entry=manifest['messages'][source];value=rows[int(entry['private_stbl_key'],16)]
   if lang is not None:assert value==original['interactions']['strings'][str(lang)][index];action_cells+=1
  before_stage=read_table((O/'baseline/localization_actions_before/strings'/Path(resource['file']).name).read_bytes());assert len(rows)==len(before_stage)+2 and all(rows[k]==v for k,v in before_stage.items());stage_cells+=len(before_stage)
  for source,entry in manifest['messages'].items():
   value=rows[int(entry['private_stbl_key'],16)];assert value.strip();assert re.findall(r'\{\d+\}',value)==re.findall(r'\{\d+\}',source),(code,source,value)
  effective=rows
  if identity is not None:
   final=identity_resources[resource['type'],resource['group'],resource['instance']];raw=(identity_path.parent/final['file']).read_bytes();assert hashlib.sha256(raw).hexdigest()==final['sha256'];effective=read_table(raw);titlekey=int(identity['private_stbl_key'],16)
   assert len(effective)==len(rows)+1 and set(effective)-set(rows)=={titlekey} and all(effective[k]==v for k,v in rows.items());assert effective[titlekey]==identity['values'][code]
  path=T/(code+'.tsv');path.write_text('\n'.join(format(k,'016X')+'\t'+enc(v)for k,v in effective.items()),encoding='ascii');locales.append(code+'\t'+effective[keys['locale_key']]+'\t'+str(path))
 assert len(locales)==23 and original_cells==88 and action_cells==44
 (T/'locales.tsv').write_text('\n'.join(locales),encoding='ascii');cases=[]
 for source,key in keys['keys'].items():
  indexes=[int(i)for i in re.findall(r'(?<!\{)\{(\d+)',source)];cases.append(enc(source)+'\t'+key+'\t'+str(max(indexes)+1 if indexes else 0))
 (T/'cases.tsv').write_text('\n'.join(cases),encoding='ascii')
 production=B/'modules/shared/localization/OFBLocalization.cs';before=(O/'baseline/src/OFBLocalization.cs').read_text(encoding='utf8');assert production.read_text(encoding='utf8').split('  private static ulong Key(')[0]==before.split('  private static ulong Key(')[0]
 missing=[]
 for path in [*Path(B/'modules/pets').rglob('*.cs'),*Path(B/'ui/pets').rglob('*.cs')]:
  for source in re.findall(r'(?:OFBLocalization.Text|new LedgerText)\("([^"]+)"',path.read_text(encoding='utf8')):
   if source not in keys['keys']:missing.append([str(path),source])
 assert not missing,missing
 files=[production,B/'tests/LocalizationNumericBoundary0303.cs',B/'tests/LocalizationNumericTests0303.cs'];exe=T/'PetLocalizationNumericTests.exe'
 for args in [['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe)]+list(map(str,files)),[str(exe),str(T/'locales.tsv'),str(T/'cases.tsv')]]:
  result=subprocess.run(args,capture_output=True,text=True);assert result.returncode==0,result.stdout+result.stderr
 report=dict(result='PASS',version='0.32.0',numeric_output=result.stdout,locales=23,added_rows_per_locale=37,new_messages=31,preserved_cells=preserved,original_ctss_cells_verified=original_cells,original_action_cells_verified=action_cells,prior_stage_cells_preserved=stage_cells,safe_methods_unchanged=True,new_sources_all_covered=True,combined_identity=identity is not None,effective_added_rows_per_locale=38 if identity else 37,total_new_messages=32 if identity else 31,native_game_tested=False,limits='Original resources and real STBL with compiled production formatter; native UI/render/keyboard require TS3.')
 (T/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(result.stdout.strip());print('23 additive STBL, 88 exact original CTSS cells, 44 original action cells and all pet runtime sources verified.')
if __name__=='__main__':main()
