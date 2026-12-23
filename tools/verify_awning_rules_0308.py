"""Wall-supported strips, HUD visibility, Ctrl erase and native catalog lifecycle."""
from pathlib import Path
import sys,subprocess,json,hashlib,importlib.util,os,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from localization_test_support_0300 import compiler_args
O=Path('D:/TS3_Modding_Build/OFB/awning_rules_0_30_8');T=O/'tests'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def run(name,sources,args=(),env=None):
 exe=T/(name+'.exe');r=subprocess.run(compiler_args(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/r:System.Xml.dll','/out:'+str(exe),*map(str,sources)]),capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 r=subprocess.run([str(exe),*args],capture_output=True,text=True,env=env);return dict(exit_code=r.returncode,stdout=r.stdout,stderr=r.stderr,inputs={str(p):sha(p)for p in sources})
def main():
 results={};bad={};src=[B/'tests/AwningRuntimeBoundary.cs']+[B/('src/'+n+'.cs')for n in ['AwningGrid','AwningBuilder','AwningCatalog']]
 r=run('WallRules',src+[B/'tests/AwningWallRulesTests0308.cs']);assert r['exit_code']==0,r;results['walls']=r;print(r['stdout'].strip())
 old=list(src);old[2]=O/'baseline/src/AwningBuilder.cs';r=run('OldWallRules',old+[B/'tests/AwningWallRulesTests0308.cs']);assert r['exit_code']!=0 and 'wall-mounted strip'in r['stderr'],r;bad['wall_supports']=r
 r=run('Visibility',[B/'src/AwningVisibility.cs',B/'tests/AwningVisibilityTests0308.cs']);assert r['exit_code']==0,r;results['visibility']=r;print(r['stdout'].strip())
 for n,test in [('runtime','tests/AwningRuntimeTests.cs'),('support_recovery','tests/AwningSupportTests0307.cs')]:
  r=run(n,src+[B/test],[str(T/(n+'.csv'))]);assert r['exit_code']==0,r;results[n]=r;print(r['stdout'].strip())
 spec=importlib.util.spec_from_file_location('awning0270',B/'tests/run_awning_tool_0270.py');m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m);boundary=T/'Boundary.cs';boundary.write_text(m.boundary_source(),encoding='utf8')
 ui=[B/('src/'+n+'.cs')for n in ['AwningDrag','AwningGrid','AwningBuilder','AwningCatalog','AwningToolUI','AwningSceneInput','AwningMarker']]+[boundary,B/'tests/AwningInputBoundary.cs']
 env={**os.environ,'OFB_AWNING_LAYOUT_ROOT':str(B/'ui/awning_tool/layouts')}
 r=run('Input',ui+[B/'tests/AwningInputTests.cs'],env=env);assert r['exit_code']==0,r;results['input']=r;print(r['stdout'].strip())
 for case in ['back','ownership','queue','controls','layers','navigation','modes','cleanup']:
  r=run('Lifecycle_'+case,ui+[B/'tests/AwningUiLifecycleTests0308.cs'],[case],env);assert r['exit_code']==0,r;results[case]=r;print(r['stdout'].strip())
 old=list(ui);old[4]=O/'baseline/src/AwningToolUI.cs';old[5]=O/'baseline/src/AwningSceneInput.cs'
 r=run('OldEraseButton',old+[B/'tests/AwningUiLifecycleTests0308.cs'],['controls'],{**os.environ,'OFB_AWNING_LAYOUT_ROOT':str(O/'baseline/layouts')});assert r['exit_code']!=0 and 'single draw tool'in r['stderr'],r;bad['erase_button']=r
 # Only existing text keys remain, the accepted profile data and input lease are unchanged.
 pattern=r'OFBLocalization\.Text\("((?:\\.|[^"\\])*)"'
 assert set(re.findall(pattern,(B/'src/AwningToolUI.cs').read_text(encoding='utf8')))<=set(re.findall(pattern,(O/'baseline/src/AwningToolUI.cs').read_text(encoding='utf8')))
 for n in ['AwningGrid','AwningSceneInput','AwningMarker','OFBLocalization','OFBLayoutLocalization','AwningCatalog']:
  assert (B/'src'/(n+'.cs')).read_bytes()==(O/'baseline/src'/(n+'.cs')).read_bytes(),n
 source=(B/'src/AwningVisibility.cs').read_text(encoding='utf8');assert 'WallModeChanged+=Changed'in source and 'Hud.WallMode==WallMode.WallsUp'in source and 'ObjectGetHiddenFlags'in source and 'ObjectSetOpacity'not in source
 report=dict(status='PASS',version='0.30.8',cases=results,negative_controls=bad,layouts={str(p):sha(p)for p in (B/'ui/awning_tool/layouts').glob('*.xml')},inputs={str(p):sha(p)for p in [Path(__file__),B/'tools/audit_awning_original_rules_0308.py',B/'tools/measure_awning_supports_0307.py',O/'original_rules.json',O/'research/HiddenFlags.cs',O/'research/WallMode.cs',O/'research/IHudModel.cs']},native_game_executed=False)
 (O/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('PASS wall rules, visibility, Ctrl erase and catalog lifecycle; native renderer not executed')
if __name__=='__main__':main()
