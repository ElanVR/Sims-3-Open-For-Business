"""Focused checks for UI-only repair; unrelated 0.17.2 resources stay immutable."""
from pathlib import Path
import sys,subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tests'),str(B/'tools'),str(B)]
from badge_native_fixture import generate
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def inputs():return{p.relative_to(B).as_posix():sha(p)for folder in['tests','src']for p in sorted((B/folder).glob('*'))if p.suffix in('.cs','.py','.tsv')}
def main():
 initial=inputs();reports=[]
 for name,models in[('BadgeRulesTests',['BusinessModel']),('BadgeRuntimeTests',['BusinessModel','TalentBadges','BadgeHeadlines','BadgeSkillsPanel']),('MetadataChecks',[])]:
  sources=[B/'tests'/(name+'.cs')]+[B/'src'/(n+'.cs')for n in models]
  if name=='BadgeRuntimeTests':sources.append(generate())
  exe=B/'build'/(name+'.exe');p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(exe)]+list(map(str,sources)),capture_output=True,text=True)
  if p.returncode:print(p.stdout,p.stderr);raise SystemExit(p.returncode)
  args=[str(exe)]
  if name=='BadgeRulesTests':args.append(str(B/'tests/badge_oracle.tsv'))
  if name=='MetadataChecks':args.extend([str(B/'build/Elanvr_OpenForBusiness.dll'),str(B/'local_refs')])
  p=subprocess.run(args,capture_output=True,text=True);reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr));print(name,p.returncode,p.stdout,p.stderr,flush=True)
 p=subprocess.run([sys.executable,str(B/'tests/badge_asset_audit.py')],capture_output=True,text=True);reports.append(dict(name='BadgeAssetAudit',exit_code=p.returncode,output=p.stdout,stderr=p.stderr));print('BadgeAssetAudit',p.returncode,p.stdout,p.stderr,flush=True)
 if any(p['exit_code']for p in reports)or inputs()!=initial:raise ValueError('Failed checks or changed inputs')
 path=B/'build/badge_ui_0_17_3_tests.json';path.write_text(json.dumps(reports,indent=2))
 layouts={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'assets').glob('Elanvr.OpenForBusiness.Talent*.xml'))}
 stamp=dict(status='PASS',assembly_sha256=sha(B/'build/Elanvr_OpenForBusiness.dll'),inputs=initial,layouts=layouts,report_sha256=sha(path),test_suites=len(reports),native_game_executed=False)
 (B/'build/badge_ui_0_17_3_stamp.json').write_text(json.dumps(stamp,indent=2));print('Focused UI verification PASS; suites=',len(reports))
if __name__=='__main__':main()
