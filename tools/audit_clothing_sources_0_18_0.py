"""Read-only provenance audit of the extracted clothing rules and installed mod."""
from pathlib import Path
import hashlib,json,sys
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from ts2_reader import Package
def sha(raw):return hashlib.sha256(raw).hexdigest()
result={'scope':'Selected clothing groups from EP3 and EP9, not whole executable behavior','original':[],'native_game_executed':False}
for version in ['EP3','EP9']:
 source=B/'research/clothing'/(version+'_logic.json');data=json.loads(source.read_text(encoding='utf8'));package=Package(Path(data['package']));index={e[:3]:e for e in package.entries};mismatches=[];count=0
 for row in data['resources']+data['objects']+data['other']:
  key=tuple(int(value,16)for value in row['tgi'].split(':'));entry=index.get(key);digest=sha(package.read(entry))if entry else None;count+=1
  if digest!=row['sha256']:mismatches.append({'tgi':row['tgi'],'expected':row['sha256'],'actual':digest})
 result['original'].append({'version':version,'package':data['package'],'extracted_manifest_sha256':sha(source.read_bytes()),'resources_checked':count,'mismatches':mismatches})
release=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.18.0');manifest=json.loads((release/'manifest.json').read_text(encoding='utf8'));compiled=json.loads((release/'compile_manifest.json').read_text(encoding='utf8'));installed=Path('D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package')
changed=[name for name,digest in compiled['sources'].items()if sha((B/name).read_bytes())!=digest]
result['mod']={'version':manifest['version'],'installed':str(installed),'installed_sha256':sha(installed.read_bytes()),'release_sha256':manifest['sha256'],'source_mismatches':changed,'in_game_tested':manifest['in_game_tested']}
result['status']='PASS'if result['mod']['installed_sha256']==manifest['sha256']and not changed and all(not p['mismatches']for p in result['original'])else'FAIL'
out=B/'research/clothing/audit_0_18_0_sources.json';out.write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
print(json.dumps(result,indent=2,ensure_ascii=False));sys.exit(result['status']!='PASS')
