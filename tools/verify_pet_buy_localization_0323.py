"""Read23 actual STBLs, original TS2 cells and compiled safe numeric lookups."""
from pathlib import Path
import base64,copy,hashlib,json,re,subprocess,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from build_localization_stbl_0300 import read_table
from localize_pet_buy_ui_0323 import O,ORIGINAL,EXTRA,load,find_message,signature
T=O/'tests/localization'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 T.mkdir(parents=True,exist_ok=True);manifest=load(O/'localization_manifest.json');catalog=load(B/'resources/localization/catalog.json');oldcatalog=load(O/'baseline/localization/catalog.json');keys=load(O/'key_manifest.json')
 old_by_id={m['id']:m for m in oldcatalog['messages']};by_id={m['id']:m for m in catalog['messages']}
 assert len(by_id)==len(old_by_id)+manifest['new_messages']==len(catalog['messages'])
 for key,old in old_by_id.items():
  now=by_id[key];assert {k:v for k,v in old.items()if k!='aliases'}=={k:v for k,v in now.items()if k!='aliases'} and set(old.get('aliases',[]))<=set(now.get('aliases',[]))
 active={}
 for m in catalog['messages']:
  for source in[m['source']]+m.get('aliases',[]):assert source not in active or active[source]==m['private_stbl_key'];active[source]=m['private_stbl_key']
 assert active==keys['keys']
 baseline=O/'baseline/Elanvr_OpenForBusiness_TS3.package';old={e[:3]:e for e in read_index(baseline)}
 originals=list(load(ORIGINAL).values())+list(load(EXTRA).values());originals={(t['tgi'],t['resource_sha256']):t for t in originals}
 loc_by_code={loc['stbl']:loc for loc in catalog['locales']};tables={};preserved=original_cells=existing_cells=0;locale_rows=[]
 enc=lambda s:base64.b64encode(s.encode('utf8')).decode('ascii')
 def validate(rows,prior,code):
  assert len(rows)==len(prior)+manifest['new_messages'] and all(rows[k]==v for k,v in prior.items())
  for source,record in manifest['messages'].items():assert rows[int(record['private_stbl_key'],16)]==record['values'][code],(code,source)
 for resource in manifest['resources']:
  p=O/resource['file'];assert sha(p)==resource['sha256'];rows=read_table(p.read_bytes());prior=read_table(read_resource(baseline,old[resource['type'],resource['group'],resource['instance']]))
  loc=loc_by_code[resource['instance']>>56];code=loc['locale'];validate(rows,prior,code);preserved+=len(prior);tables[code]=(rows,prior)
  locale=load(B/'resources/localization/locales'/(code+'.json'));before=load(O/'baseline/localization/locales'/(code+'.json'))
  assert all(locale['translations'][k]==v for k,v in before['translations'].items());existing_cells+=len(before['translations'])
  for source,record in manifest['messages'].items():
   value=rows[int(record['private_stbl_key'],16)];assert value==locale['translations'][record['id']] and value.strip() and signature(value)==by_id[record['id']]['format_signature']
   provenance=record['provenance']
   if record['new']and provenance['boundary']=='original-ts2-pet-buy-ui'and loc['ts2_language']is not None:
    native=originals[provenance['tgi'],provenance['resource_sha256']]['strings'][str(loc['ts2_language'])][provenance['index']];assert value==native,(code,source,'original text changed');original_cells+=1
  path=T/(code+'.tsv');path.write_text('\n'.join(format(key,'016X')+'\t'+enc(value)for key,value in rows.items()),encoding='ascii');locale_rows.append(code+'\t'+rows[keys['locale_key']]+'\t'+str(path))
 assert len(locale_rows)==23
 (T/'locales.tsv').write_text('\n'.join(locale_rows),encoding='ascii');cases=[]
 for source,key in active.items():
  indexes=[int(n)for n in re.findall(r'(?<!\{)\{(\d+)',source)];cases.append(enc(source)+'\t'+key+'\t'+str(max(indexes)+1 if indexes else 0))
 (T/'cases.tsv').write_text('\n'.join(cases),encoding='ascii')
 runtime=B/'modules/shared/localization/OFBLocalization.cs';before=O/'baseline/localization/OFBLocalization.cs';assert runtime.read_text(encoding='utf8').split('  private static ulong Key(')[0]==before.read_text(encoding='utf8').split('  private static ulong Key(')[0]
 # These source keys are the controller contract. Canonical originals and all
 # compact aliases must resolve through the numeric production implementation.
 required=['Crear un perro','Crear un gato','Colores y marcas del pelaje','Cambiar cuerpo y cara','Personalidad','Genio','Bobo','Híper','Perezoso','Independiente','Cariñoso','Agresivo','Cobarde','Cochino','Delicado','Cambiar cuerpo','Cabeza','Ojos','Orejas','Hocico','Cola','Agregar capa','Eliminar capa','Subir capa','Bajar capa','Pelaje base','Ayuda de capas del pelaje','Opacidad','Aries','Tauro','Géminis','Cáncer','Leo','Virgo','Libra','Escorpio','Sagitario','Capricornio','Acuario','Piscis']
 assert all(s in active for s in required)
 missing=[]
 for path in (B/'ui/pets').rglob('*.cs'):
  for literal in re.findall(r'OFBLocalization.Text\("((?:\\.|[^"\\])*)"',path.read_text(encoding='utf8')):
   source=json.loads('"'+literal+'"')
   if source not in active:missing.append([str(path),source])
 assert not missing,missing
 files=[runtime,B/'tests/LocalizationNumericBoundary0303.cs',B/'tests/LocalizationNumericTests0303.cs'];exe=T/'PetBuyNumericTests.exe';built=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),*files],capture_output=True,text=True);assert built.returncode==0,built.stdout+built.stderr
 result=subprocess.run([str(exe),str(T/'locales.tsv'),str(T/'cases.tsv')],capture_output=True,text=True);assert result.returncode==0,result.stdout+result.stderr
 controls=[];code='en-US';rows,prior=tables[code];newkey=next(int(r['private_stbl_key'],16)for r in manifest['messages'].values()if r['new']);oldkey=next(iter(prior))
 for name,key,value in [('missing_new_caption',newkey,None),('old_translation_changed',oldkey,'BROKEN'),('original_caption_corrupted',newkey,'BROKEN')]:
  changed=dict(rows)
  if value is None:changed.pop(key)
  else:changed[key]=value
  try:validate(changed,prior,code)
  except AssertionError:controls.append(dict(name=name,rejected=True))
  else:raise AssertionError(name)
 paths=[runtime,before,Path(__file__),O/'localization_manifest.json',B/'resources/localization/catalog.json',ORIGINAL,EXTRA,*files];report=dict(status='PASS',version='0.32.3',numeric_output=result.stdout,locales=23,added_rows_per_locale=manifest['new_messages'],prior_stbl_cells_preserved=preserved,prior_locale_translation_cells_preserved=existing_cells,original_new_cells_verified=original_cells,runtime_prefix_unchanged=True,controller_sources_covered=True,negative_controls=controls,inputs={str(p):sha(p)for p in paths},native_game_tested=False,limits='Original TS2 table cells, actual STBL readback and compiled production numeric formatter with numeric-only StringTable boundary. No native rendering, keyboard or game-load claim.')
 (T/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(result.stdout.strip());print('PASS:23locale tables,74additive rows each;alloldtranslations/provenruntimeprefixpreserved;original22languages andcontroller aliases verified.')
if __name__=='__main__':main()
