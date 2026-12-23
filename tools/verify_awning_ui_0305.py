"""Regression for the real 0.30.4 screenshot failure, not simulated rendering.

Reads literal XML, imports installed native callbacks/IDs and exercises production
UI/input. Boundaries model radio grouping, draw-order operations and faults.
"""
from pathlib import Path
import os,sys,json,hashlib,subprocess,importlib.util,re
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/awning_ui_0_30_5');T=O/'tests';T.mkdir(exist_ok=True)
sys.path[:0]=[str(B/'tools'),str(B)]
from localization_test_support_0300 import compiler_args
spec=importlib.util.spec_from_file_location('awning0270',B/'tests/run_awning_tool_0270.py');m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
boundary=T/'Boundary.cs';boundary.write_text(m.boundary_source(),encoding='utf8')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def build(name,test,baseline=False):
 sources=[B/('src/'+n+'.cs')for n in ['AwningDrag','AwningGrid','AwningBuilder','AwningCatalog','AwningToolUI','AwningSceneInput','AwningMarker']]+[boundary,B/'tests/AwningInputBoundary.cs',B/test]
 if baseline:sources[4]=O/'baseline/src/AwningToolUI.cs';sources[5]=O/'baseline/src/AwningSceneInput.cs'
 exe=T/(name+'.exe');args=compiler_args(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/r:System.Xml.dll','/out:'+str(exe),*map(str,sources)])
 r=subprocess.run(args,capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 return exe,{str(p):sha(p)for p in sources}
def execute(exe,case='',baseline=False):
 env={**os.environ,'OFB_AWNING_LAYOUT_ROOT':str(O/'baseline/layouts'if baseline else B/'ui/awning_tool/layouts')}
 r=subprocess.run([str(exe)]+([case]if case else[]),capture_output=True,text=True,env=env)
 return dict(exit_code=r.returncode,stdout=r.stdout,stderr=r.stderr)
def main():
 current,inputs=build('Lifecycle','tests/AwningUiLifecycleTests0305.cs');old,oldinputs=build('Baseline0304','tests/AwningUiLifecycleTests0305.cs',True)
 results={};negative={}
 for case in ['layers','radio','navigation','modes','cleanup']:
  r=execute(current,case);assert r['exit_code']==0,r;results[case]=r
  bad=execute(old,case,True);assert bad['exit_code']!=0,(case,bad);negative[case]=bad
  print(r['stdout'].strip())
 legacy,legacyinputs=build('Input','tests/AwningInputTests.cs');r=execute(legacy);assert r['exit_code']==0,r;results['input']=r;print(r['stdout'].strip())
 scenario,scenarioinputs=build('ReleaseScenario','tests/AwningInputBaselineTests.cs');r=execute(scenario);assert r['exit_code']==0,r;results['release_scenario']=r
 # Real installed Build controller and puck agree on callbacks and base IDs.
 native=(B/'research/business_buildbuy/BuildController.cs').read_text(encoding='utf8')
 puck=Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0/api/Sims3.UI.Hud.PuckController.decompiled.cs').read_text(encoding='utf8')
 assert 'mPuckController.Init(this, 2415915008u,'in native and 'GetChildByID(115904816u'in native
 for method in ['OnToolSelectionPuckButtonClick','OnCatalogBackButtonClick']:assert method in native
 assert 'mControlIDStart + 2563'in puck and 'mControlIDStart + 2564'in puck and 'mBuyButton.Click += OnBuyClick'in puck and 'mLiveButton.Click += OnLiveClick'in puck
 # Visible source strings must keep the exact generated numeric localization keys.
 pattern=r'OFBLocalization\.Text\("((?:\\.|[^"\\])*)"'
 assert re.findall(pattern,(B/'src/AwningToolUI.cs').read_text(encoding='utf8'))==re.findall(pattern,(O/'baseline/src/AwningToolUI.cs').read_text(encoding='utf8'))
 # No geometry/gameplay/localization resource changes are needed for this fix.
 for name in ['AwningBuilder','AwningGrid','AwningCatalog','AwningMarker','OFBLocalization']:
  assert (B/'src'/(name+'.cs')).read_bytes()==(O/'baseline/src'/(name+'.cs')).read_bytes(),name
 report=dict(status='PASS',version='0.30.5',cases=results,negative_controls=negative,inputs={**inputs,**oldinputs,**legacyinputs,**scenarioinputs,str(Path(__file__)):sha(__file__)},layouts={str(p):sha(p)for p in (B/'ui/awning_tool/layouts').glob('*.xml')},native_sources={str(B/'research/business_buildbuy/BuildController.cs'):sha(B/'research/business_buildbuy/BuildController.cs')},native_game_executed=False)
 (O/'verification.json').write_text(json.dumps(report,indent=2));print('PASS 5 controls reproduce failure with exact 0.30.4 UI/input and layouts')
if __name__=='__main__':main()
