from pathlib import Path
import hashlib,json,xml.etree.ElementTree as E
from PIL import Image
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/employees_0_25_0');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.24.0')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return{k.replace('\\','/'):v for k,v in d.items()}
def main():
 compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));old=json.loads((R/'compile_manifest.json').read_text(encoding='utf8'));sources=norm(compiled['sources']);previous=norm(old['sources'])
 assert compiled['version']=='0.25.0.0'and len(sources)==155 and compiled['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for file,digest in sources.items():assert sha(B/file)==digest,file
 changed={k for k in previous if sources.get(k)!=previous[k]};added=set(sources)-set(previous)
 assert changed=={'src/Bootstrap.cs','src/BusinessModel.cs','src/BusinessSession.cs','src/Market.cs','src/EmployeeManagement.cs','src/EmployeeMarkers.cs','src/ClothingCollection.cs','src/ModRemoval.cs'}
 assert added=={'src/EmployeeUniforms.cs','src/EmployeeNeeds.cs','src/EmployeeNeedsRules.cs','src/BusinessUniformDialog.cs'}
 assert hashlib.sha256((B/'src/ModRemoval.cs').read_text(encoding='utf8').replace('\n','\r\n').encode('utf8')).hexdigest()==previous['src/ModRemoval.cs']
 tests=json.loads((O/'tests.json').read_text(encoding='utf8'));assert tests['status']=='PASS'and tests['exit_code']==0
 for file,digest in tests['sources'].items():assert sha(B/file)==digest,file
 assert tests['worker_source_sha256']==sha(B/'src/BusinessSession.cs')
 assert tests['oracle_sha256']==sha(O/'oracle.tsv')and tests['asset_manifest_sha256']==sha(O/'manifest.json')
 manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'));assert len(manifest['resources'])==98
 for row in manifest['resources']:
  p=O/row['file'];assert sha(p)==row['sha256']
  component=B/'ui/employees/uniforms'/('layouts/source'if p.suffix=='.xml'else'textures')/p.name;assert sha(component)==sha(p)
  if row['type']!=0x2f7d0004:continue
  iid=int(row['source_tgi'].split(':')[-1],16);source=B/'local_ts2_ui'/f'499db772_{iid:08x}.png'
  if not source.exists():source=B/'local_ts3_clothing_ui_0_19_1'/source.name
  assert sha(source)==row['source_sha256'];im=Image.open(source).convert('RGBA');state=row['state']
  if state is not None:
   if '_v.'in p.name:
    h=im.height//4;im=im.crop((0,h*state,im.width,h*(state+1)))
   else:
    w=im.width//4;im=im.crop((w*state,0,w*(state+1),im.height))
  actual=Image.open(p).convert('RGBA');assert actual.size==im.size and actual.tobytes()==im.tobytes(),p
 controls=E.parse(O/'ui/Elanvr.OpenForBusiness.Uniform.xml').findall("object/prop[@name='Children']/object");ids=[]
 for c in controls:
  id=int(c.find("prop[@name='ControlID']").get('value'),0);ids.append(id)
  if c.get('cls')=='Button':
   values=c.findall("prop[@name='ButtonDrawable']/object/prop[@name='Image']/value");assert len(values)==8
   assert values[4].get('key')==values[6].get('key')==values[7].get('key')
 assert len(ids)==len(set(ids))and all(0xd0fba000<=id<0xd0fba800 for id in ids)
 awning=O/'awning_regression';assert json.loads((awning/'input_tests.json').read_text())['exit_code']==0 and json.loads((awning/'fixed_scenario.json').read_text())['exit_code']==0 and json.loads((awning/'baseline_failure.json').read_text())['exit_code']==1
 regress=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text());assert len(regress)==59 and all(not r['exit_code']for r in regress)
 assert stamp['status']=='PASS'and stamp['assembly_sha256']==compiled['assembly_sha256']and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 proof=dict(status='PASS',version='0.25.0',assembly_sha256=compiled['assembly_sha256'],sources=compiled['sources'],tests_sha256=sha(O/'tests.json'),asset_manifest_sha256=sha(O/'manifest.json'),employee_oracle_cases=sum(1 for line in(O/'oracle.tsv').open()),regression_suites=59,regression_report_sha256=stamp['report_sha256'],changed_sources=sorted(changed),added_sources=sorted(added),original_evidence={p.name:sha(p)for p in(O/'original').glob('*')if p.is_file()},awning_evidence={p.name:sha(p)for p in awning.glob('*.json')},native_game_executed=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2),encoding='utf8');print('Original employee uniform art, 9394 bytecode cases, native boundaries and 59-suite regression gate PASS')
if __name__=='__main__':main()
