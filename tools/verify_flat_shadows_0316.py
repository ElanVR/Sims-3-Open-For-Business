from pathlib import Path
import hashlib,json,subprocess
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/public_retail_0_30_16')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 source=B/'tools/ShadowRuntimeAudit0310.cs';exe=O/'research/ShadowRuntimeAudit.exe';refs=B/'infrastructure/references/ts3'
 subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/r:System.Web.Extensions.dll','/out:'+str(exe),str(source)],check=True,capture_output=True)
 results={}
 for label,dll in [('current',B/'build/Elanvr_OpenForBusiness.dll'),('baseline',Path('D:/TS3_Modding_Build/OFB/employee_yield_0_30_15/Elanvr_OpenForBusiness.dll'))]:
  r=subprocess.run([str(exe),str(dll),str(refs),'baseline'],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  result=json.loads(r.stdout);results[label]=result;(O/'research'/('flat_shadows_'+label+'.json')).write_text(json.dumps(result,indent=2),encoding='utf8')
 assert results['current']['world_enabled']==0 and results['current']['world_disabled']==26 and results['current']['ui_disabled']==2
 assert results['baseline']['world_enabled']==25 and results['baseline']['world_disabled']==0
 assert any(r['type'].endswith('.Bootstrap')and r['method']=='ClearFlatShadow'and not r['enabled']for r in results['current']['calls'])
 manifest=dict(status='PASS',physical_disable_calls=26,ui_disable_calls=2,physical_enable_calls=0,previous_release_rejected=True,native_render_executed=False,scope='Metadata/IL inspection of actual production DLL; native hand-tool placement reenables drop shadows, so Bootstrap.Bind clears only ElanvrBusiness object shadows again after deferred placement. Solar geometry and shadow streams remain untouched in the package.',inputs={str(p):sha(p)for p in [B/'build/Elanvr_OpenForBusiness.dll',source,Path(__file__)]})
 (O/'shadow_verification.json').write_text(json.dumps(manifest,indent=2),encoding='utf8');print('Flat-shadow IL audit PASS: 26 world disables, zero enables; old DLL rejected; solar resources preserved by package gate')
if __name__=='__main__':main()
