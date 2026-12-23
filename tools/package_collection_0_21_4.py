"""Replace only S3SA; preserve every verified 0.21.3 object/UI/animation byte."""
from pathlib import Path
import sys,json,hashlib,shutil,struct
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_commercial_objects
from dbpf import read_index,read_resource
from package_mod import script_resource,write_dbpf
from verify_collection_0_21_4 import inputs
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.3/Elanvr_OpenForBusiness_TS3.package')
OUT=OLD.parent.parent/'Abren_Negocios_TS3_0.21.4'
BASELINE='30f258667b0adc70a095d8398950fbc6d3f1c7eb2050535fed8d850740a56754'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def normalize(x):return{k.replace(chr(92),'/'):v for k,v in x.items()}
def package(p):return{e[:3]:read_resource(p,e)for e in read_index(p)}
def backup_collections():
 folder=Path('D:/Sims 3 Saves/Los Sims 3/Collections');target=OUT/'Collections_before_0.21.4';target.mkdir(exist_ok=True);records=[]
 for p in (folder/'User').glob('*.package'):
  resources=[(e,read_resource(p,e))for e in read_index(p)if e[0]==0x0c07456d]
  if len(resources)!=1:continue
  e,raw=resources[0];n=struct.unpack_from('<I',raw,4)[0]
  if raw[8:8+n*2].decode('utf-16le')!='Open For Business':continue
  q=target/p.name
  if q.exists():assert sha(q)==sha(p),'Existing backup differs; preserve it'
  else:shutil.copyfile(p,q)
  records.append(dict(file=p.name,sha256=sha(p),collection_resource_sha256=hashlib.sha256(raw).hexdigest()))
 order=folder/'collectionOrder.package';q=target/order.name
 if order.exists()and not q.exists():shutil.copyfile(order,q)
 (target/'manifest.json').write_text(json.dumps(dict(collections=records,originals_modified=False),indent=2));return records
def main():
 assert sha(OLD)==BASELINE
 compiled=json.loads((B/'build/compile_manifest.json').read_text());sources={p.relative_to(B).as_posix():sha(p)for p in(B/'src').glob('*.cs')}
 assert compiled['version']=='0.21.4.0'and normalize(compiled['sources'])==sources and compiled['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 previous=normalize(json.loads((OLD.parent/'compile_manifest.json').read_text())['sources']);changed={k for k in sources if sources[k]!=previous.get(k)}
 assert set(previous)==set(sources)and changed=={'src/Bootstrap.cs','src/ClothingDiagnostics.cs','src/BusinessCatalogCollection.cs'}
 for file in ['src/Bootstrap.cs','src/ClothingDiagnostics.cs']:assert hashlib.sha256((B/file).read_bytes().replace(b'0.21.4',b'0.21.3')).hexdigest()==previous[file]
 gate=json.loads((B/'build/collection_0_21_4_tests.json').read_text());assert gate['status']=='PASS'and gate['inputs']==inputs()and gate['assembly_sha256']==compiled['assembly_sha256']
 old=package(OLD);script=next(k for k in old if k[0]==0x073faa07);new=dict(old);new[script]=script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes());OUT.mkdir(exist_ok=True)
 p=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(p,[(*k,v)for k,v in new.items()]);actual=package(p);assert actual==new and set(actual)==set(old)
 assert all(old[k]==actual[k]for k in old if k!=script)
 collections=backup_collections()
 report=dict(version='0.21.4',candidate=True,package_sha256=sha(p),baseline_sha256=BASELINE,resources=len(actual),changed_resources=1,unchanged_resources=len(actual)-1,only_script_resource_changed=True,source_changes=sorted(changed),asset_audit_pending=False,asset_audit=dict(status='PASS',all_non_script_resources_byte_identical=True),collection_backups=len(collections),saves_changed=False,caches_changed=False,in_game_tested=False,game_controlled=False)
 (OUT/'manifest.json').write_text(json.dumps(report,indent=2))
 for f in ['compile_manifest.json','collection_0_21_4_tests.json']:shutil.copyfile(B/'build'/f,OUT/f)
 print(json.dumps(report,indent=2))
if __name__=='__main__':main()
