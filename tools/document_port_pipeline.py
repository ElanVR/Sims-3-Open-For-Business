"""Snapshot documentation evidence; reads sources/packages, writes docs JSON only."""
from pathlib import Path
import hashlib,json,re
B=Path(__file__).resolve().parents[1]
DOC=B/'docs/GUIA_TECNICA_PORT_TS2_TS3.md'
OUT=B/'docs/PORT_TS2_TS3_EVIDENCIA.json'
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 text=DOC.read_text(encoding='utf8')
 if text.count('```')%2:raise ValueError('Unclosed Markdown fence')
 paths={Path(v)for v in re.findall(r'\]\(<([A-Za-z]:/[^>]+)>\)',text)}
 missing=[str(p)for p in paths if not p.exists()and p!=OUT]
 if missing:raise ValueError('Missing documentation targets: '+str(missing))
 sources=[]
 for p in sorted(paths,key=str):
  if p in (DOC,OUT):continue
  try:name=p.relative_to(B).as_posix()
  except ValueError:name=p.as_posix()
  raw=p.read_bytes();row=dict(path=name,sha256=hashlib.sha256(raw).hexdigest(),bytes=len(raw))
  if p.suffix in ('.cs','.py'):
   body=raw.decode('utf-8-sig')
   if p.suffix=='.py':symbols=[dict(name=m.group(1),line=body[:m.start()].count('\n')+1)for m in re.finditer(r'(?m)^(?:class|def)\s+([\w]+)',body)]
   else:symbols=[dict(name=m.group(1),line=body[:m.start()].count('\n')+1)for m in re.finditer(r'(?m)^\s*(?:(?:public|internal|private|protected|static|sealed|override|virtual|abstract|readonly|partial)\s+)*(?:class|struct|enum)\s+(\w+)',body)]
   row['symbols']=symbols
  sources.append(row)
 release=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.0')
 manifest=release/'manifest.json';installed=Path('D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package')
 state={}
 if manifest.exists():
  m=json.loads(manifest.read_text(encoding='utf-8-sig'));state=dict(manifest_path=manifest.as_posix(),manifest_sha256=digest(manifest),version=m['version'],package_sha256=m['sha256'],test_suites=m['test_suites'],in_game_tested=m['in_game_tested'],runtime_pass=m['runtime_pass'])
 if installed.exists():
  state['installed_package_sha256']=digest(installed)
  if state.get('package_sha256')and state['installed_package_sha256']!=state['package_sha256']:raise ValueError('Installed package differs from documentation baseline')
 web=sorted(set(re.findall(r'\]\((https://[^\s)]+)\)',text)))
 result=dict(document='docs/GUIA_TECNICA_PORT_TS2_TS3.md',document_sha256=digest(DOC),review_date='2026-10-15',timezone='America/Guatemala',baseline=state,local_targets_checked=len(paths),missing_local_targets=[],sources=sources,web_sources=web,new_game_tests_executed=False,new_asset_exports_executed=False,installed_package_modified=False,scope='Read-only investigation of converters, production interactions and existing verification reports; documentation outputs only')
 OUT.write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
 print(json.dumps(dict(status='PASS',local_targets=len(paths),source_snapshots=len(sources),web_sources=len(web),document_bytes=DOC.stat().st_size,installed_package_modified=False),ensure_ascii=False))
if __name__=='__main__':main()
