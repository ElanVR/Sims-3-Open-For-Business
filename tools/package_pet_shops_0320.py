"""Build the pet-shop overlay only after the frozen regression/focused gates."""
from pathlib import Path
import hashlib,json,shutil,struct,sys

B=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(B),str(B/'tools'),str(B/'tests')]
from dbpf import read_index,read_resource
from package_mod import script_resource
from build_localization_stbl_0300 import read_table
import verify_ticket_0_21_2 as gate

O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0')
IDENTITY=O.parent/'catalog_identity_0_32_0'
BASEHASH='b0ae07b4c2fb77966105348f401e402c2aff92fb4efef863b0783fc0543b4e73'
VERSION='0.32.0'
MANIFESTS=('assets/manifest.json','animations/manifest.json','ui/manifest.json','localization_manifest.json')
IDENTITY_MANIFESTS=('assets_manifest.json','localization_manifest.json')
EXPECTED_ADDED={'PetOwnership.cs','PetShopModel.cs','PetShop.cs','PetSelectionDialog.cs','PetShopInteraction.cs','PetShopDisplay.cs','PetShopCheckout.cs','PetPriceDialog.cs','BusinessCatalogIdentity.cs','BusinessCatalogProducts.cs','CatalogToolProxy.cs'}
ALLOWED_CHANGED={'Bootstrap.cs','BusinessSession.cs','ClothingCommunity.cs','ClothingSimPreview.cs','CommercialBusiness.cs','CustomerBehaviour.cs','Market.cs','ModRemoval.cs','OFBLocalization.cs','PublicRetail.cs','Registry.cs','Interactions.cs','BusinessCatalogCollection.cs','BusinessUI.cs'}

def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def load(path):return json.loads(Path(path).read_text(encoding='utf-8-sig'))

def verified_compile():
 c=load(B/'build/compile_manifest.json')
 assert c['version']==VERSION+'.0' and len(c['sources'])==202
 assert c['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for path,digest in c['sources'].items():assert sha(B/path)==digest,('stale compilation',path)
 old=load(O/'baseline/compile_manifest.json')['sources']
 assert not set(old)-set(c['sources']),'Existing source removed'
 changed={Path(p).name for p,h in c['sources'].items()if p in old and old[p]!=h}
 added={Path(p).name for p in set(c['sources'])-set(old)}
 assert added==EXPECTED_ADDED,('unexpected added sources',added)
 assert changed<=ALLOWED_CHANGED,('unexpected changed sources',changed-ALLOWED_CHANGED)
 return c,changed,added

def verified_gate():
 stamp=load(B/'build/ticket_0_21_2_stamp.json');report=B/'build/ticket_0_21_2_tests.json';rows=load(report)
 assert stamp['status']=='PASS' and stamp['test_suites']==len(rows)==59
 assert all(r['exit_code']==0 for r in rows)
 assert stamp['report_sha256']==sha(report) and stamp['inputs']==gate.inputs()
 assert stamp['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 return stamp

def verified_identity_ready():
 ready=load(IDENTITY/'READY_FOR_COMBINED.json')
 assert ready['status']in('READY_FOR_COMBINED','READY'),ready.get('status')
 assert ready.get('target_version',ready.get('version'))==VERSION
 if 'production_sources'in ready:assert ready['production_sources']==202
 for field in('sources','inputs'):
  for name,digest in ready.get(field,{}).items():
   path=Path(name);path=path if path.is_absolute()else B/path
   assert sha(path)==digest,('identity ready evidence stale',path)
 return ready

def manifest_resources(manifest):
 m=load(manifest);assert m['version']==VERSION
 for row in m['resources']:
  path=manifest.parent/row['file'];assert sha(path)==row['sha256'],('resource hash mismatch',path)
  if 'size'in row:assert path.stat().st_size==row['size'],path
  yield tuple(row[k]for k in('type','group','instance')),path

def overlay_resources():
 result={};counts=[]
 for rel in MANIFESTS:
  manifest=O/rel;m=load(manifest);assert m['version']==VERSION
  counts.append(len(m['resources']))
  for key,path in manifest_resources(manifest):
   assert key not in result,('duplicate TGI',key)
   result[key]=path
 assert counts==[63,4,1,23],counts
 # The independent catalog work contributes ten assets and one additive title
 # per locale. Only that reviewed STBL overlap is allowed to replace pet rows.
 identity_assets=dict(manifest_resources(IDENTITY/'assets_manifest.json'))
 assert len(identity_assets)==10 and not set(identity_assets)&set(result)
 result.update(identity_assets)
 title=load(IDENTITY/'localization_manifest.json');identity_strings=dict(manifest_resources(IDENTITY/'localization_manifest.json'))
 expected={k for k in result if k[0]==0x220557DA};assert set(identity_strings)==expected and len(expected)==23
 locales={loc['stbl']:loc['locale']for loc in load(B/'resources/localization/catalog.json')['locales']}
 titlekey=int(title['private_stbl_key'],16)
 for key,path in identity_strings.items():
  prior=read_table(result[key].read_bytes());final=read_table(path.read_bytes())
  assert len(final)==len(prior)+1 and set(final)-set(prior)=={titlekey}
  assert all(final[k]==v for k,v in prior.items()),('catalog stage lost pet text',key)
  assert final[titlekey]==title['values'][locales[key[2]>>56]]
  result[key]=path
 assert len(result)==101
 return result

def release_inputs():
 c,_,_=verified_compile();paths={B/'build/compile_manifest.json',B/'build/Elanvr_OpenForBusiness.dll'}
 paths.update(B/p for p in c['sources'])
 paths.update((B/'tools').glob('*pet*0320*'))
 paths.update((B/'tests').glob('*Pet*0320*'))
 paths.update((B/'tools').glob('*Pet*0320*'))
 paths.update((B/'tools').glob('*catalog*0320*'))
 paths.update((B/'tools').glob('*Catalog*0320*'))
 paths.update((B/'tests').glob('*Catalog*0320*'))
 paths.update(O/rel for rel in MANIFESTS)
 paths.update(IDENTITY/rel for rel in IDENTITY_MANIFESTS)
 paths.add(IDENTITY/'READY_FOR_COMBINED.json');verified_identity_ready()
 for manifest in[*(O/rel for rel in MANIFESTS),*(IDENTITY/rel for rel in IDENTITY_MANIFESTS)]:paths.update(path for _,path in manifest_resources(manifest))
 paths.update(overlay_resources().values())
 paths.update(p for p in (B/'resources/localization').rglob('*.json'))
 paths.add(O/'key_manifest.json')
 return {str(p.resolve()):sha(p)for p in sorted(paths,key=str)if p.is_file()}

def verified_focused():
 proof=load(O/'tests/release_verification.json')
 assert proof['status']=='PASS' and proof['version']==VERSION
 assert proof['inputs']==release_inputs(),'Focused proof is stale'
 assert proof['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for path,digest in proof['reports'].items():assert sha(path)==digest,('changed focused report',path)
 return proof

def main():
 c,changed,added_sources=verified_compile();verified_identity_ready();verified_gate();proof=verified_focused()
 base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH
 entries=read_index(base);assert len(entries)==4735
 existing={e[:3]:e for e in entries};assert len(existing)==len(entries)
 scriptkey,=[e[:3]for e in entries if e[0]==0x073FAA07]
 patches=overlay_resources();assert scriptkey not in patches
 assert {k for k in patches if k in existing}=={k for k in existing if k[0]==0x220557DA}
 assert len({k for k in patches if k in existing})==23
 script=O/'Script_0.32.0.bin';script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches[scriptkey]=script
 added=set(patches)-set(existing);assert len(added)==78 and len(patches)==102
 candidate=O/'candidate';candidate.mkdir(exist_ok=True)
 output=candidate/'Elanvr_OpenForBusiness_TS3.package';pending=candidate/'Elanvr_OpenForBusiness_TS3.package.pending'
 assert not output.exists()and not pending.exists(),'Preserve existing candidate; review it before rebuilding'
 rows=[]
 with pending.open('wb')as f:
  f.write(bytes(96))
  for key in list(existing)+sorted(added):
   raw=patches[key].read_bytes()if key in patches else read_resource(base,existing[key])
   f.write(bytes((-f.tell())%4));offset=f.tell();f.write(raw);rows.append((key,offset,len(raw)))
  f.write(bytes((-f.tell())%4));offset=f.tell()
  raw=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);f.write(raw)
  header=bytearray(96);header[:4]=b'DBPF';struct.pack_into('<II',header,4,2,0)
  for pos,value in[(36,len(rows)),(44,len(raw)),(60,3),(64,offset)]:struct.pack_into('<I',header,pos,value)
  f.seek(0);f.write(header)
 index=read_index(pending);actual={e[:3]:e for e in index};assert len(actual)==len(index)==4813
 assert set(actual)==set(existing)|added
 for key,entry in actual.items():
  expected=patches[key].read_bytes()if key in patches else read_resource(base,existing[key])
  assert read_resource(pending,entry)==expected,('packaged resource mismatch',key)
 verified_compile();verified_gate();verified_focused()
 pending.rename(output)
 for name,digest in c['sources'].items():
  assert sha(B/name)==digest;dest=O/'sources'/name;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/name,dest)
 for name in('compile_manifest.json','Elanvr_OpenForBusiness.dll'):shutil.copyfile(B/'build'/name,O/name)
 manifest=dict(version=VERSION,assembly_version=VERSION+'.0',status='PREPARED_AWAITING_FINALIZATION',package_sha256=sha(output),baseline_sha256=BASEHASH,assembly_sha256=c['assembly_sha256'],sources=202,resources=4813,changed_existing_resources=24,added_resources=78,unchanged_resources=4711,locale_tables_extended=23,changed_sources=sorted(changed),added_sources=sorted(added_sources),combined_catalog_identity=True,identity_ready=str(IDENTITY/'READY_FOR_COMBINED.json'),identity_ready_sha256=sha(IDENTITY/'READY_FOR_COMBINED.json'),native_game_tested=False,saves_changed=False,focused_proof=str(O/'tests/release_verification.json'),focused_proof_sha256=sha(O/'tests/release_verification.json'),patches=[dict(type=k[0],group=k[1],instance=k[2],file=p.relative_to(O).as_posix()if p.is_relative_to(O)else str(p),size=p.stat().st_size,sha256=sha(p))for k,p in patches.items()])
 (candidate/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
 print(json.dumps({k:v for k,v in manifest.items()if k!='patches'},indent=2))

if __name__=='__main__':main()
