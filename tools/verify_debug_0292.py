"""Unified debug controller and transport tests; no game process is controlled."""
from pathlib import Path
import argparse,hashlib,json,re,subprocess
B=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 p=argparse.ArgumentParser();p.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/debug_0_29_2'));a=p.parse_args();out=a.stage/'log_tests';out.mkdir(parents=True,exist_ok=True)
 production=B/'modules/core/diagnostics/OFBDebug.cs';boundary=B/'tests/DebugLogBoundary0291.cs';test=B/'tests/DebugLogTests0291.cs';source=production.read_text(encoding='utf8')
 def run(name,text):
  cs=out/(name+'.cs');cs.write_text(text,encoding='utf8');exe=out/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(cs),str(boundary),str(test)],capture_output=True,text=True);assert not r.returncode,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True)
 r=run('unified',source);print(r.stdout+r.stderr);assert not r.returncode
 controls=[]
 for name,before,after in [('native_boolean_rejected','(arg is bool?((bool)arg?"on":"off"):Convert.ToString(arg,CultureInfo.InvariantCulture))','Convert.ToString(arg,CultureInfo.InvariantCulture)'),('off_writes','if(!Enabled)return;\n            try{','if(!Active)return;\n            try{'),('repeat_on_new_file','if(Active){Suppress=false;Write("CONTROL","DEBUG_ALREADY_ON");return true;}','if(false){return true;}'),('command_native_io','Pending=request;RequestGeneration=Bootstrap.Generation;','if(request==1)Enable();Pending=request;RequestGeneration=Bootstrap.Generation;'),('quit_leaks_handle','{Pending=0;Disable("world quit");}','{Pending=0;}'),('missing_unicode_transport','if(code>126){','if(code>999999){')]:
  assert before in source,name;result=run(name,source.replace(before,after));assert result.returncode,name;controls.append(dict(name=name,rejected=True,output=result.stdout+result.stderr))
 native_parser=B/'research/animations/CommandSystem.cs';native_text=native_parser.read_text(encoding='utf8');assert 'parameters[1] is bool' in native_text
 paths=[production,boundary,test,Path(__file__),B/'modules/core/lifecycle/Bootstrap.cs',B/'modules/core/lifecycle/ModRemoval.cs',B/'modules/shared/badges/TalentBadges.cs']
 paths.append(native_parser)
 registration=[]
 for folder in ['modules','ui']:
  for f in (B/folder).rglob('*.cs'):
   if f.is_symlink():continue
   text=f.read_text(encoding='utf8')
   for name in re.findall(r'CommandSystem\.RegisterCommand\("([^"]+)"',text):registration.append((str(f),name))
 assert len(registration)==1 and registration[0][1]=='ofbdebug',registration
 boot=paths[4].read_text(encoding='utf8');assert 'CreateScriptErrorFile' not in boot and 'CustomXmlWriter' not in boot
 assert 'OFBDebug.WorldQuit();Registry.Clear();' in boot and 'DebugSimInteractions.Bind((Sim)obj);' in boot
 for name in ['CheckoutDiagnostics','RestaurantDiagnostics','ClothingDiagnostics']:
  f=next((B/'modules').rglob(name+'.cs'));text=f.read_text(encoding='utf8');assert 'OFBDebug.Enabled' in text and 'CommandSystem' not in text and 'RegisterCommand' not in text;paths.append(f)
 for name in ['modules/restaurant/diagnostics/RestaurantTableDiagnostics.cs','ui/purchase_interest/diagnostics/PurchaseInterestDiagnostics.cs','modules/retail/logic/checkout/CheckoutDiagnosticCommand.cs']:paths.append(B/name)
 dll=B/'build/Elanvr_OpenForBusiness.dll';data=dll.read_bytes();paths.append(dll)
 for legacy in ['ofbtest','ofbdine','ofbcloth','ofbbadge','ofbuninstall']:assert legacy.encode('utf-16-le') not in data,legacy
 native=a.stage/'research/native_log_contract.json';report=json.loads(native.read_text(encoding='utf8'));assert report['status']=='PASS_STATIC_CONTRACT',report.get('status');paths.append(native)
 result=dict(status='PASS',version='0.29.2',output=r.stdout,negative_controls=controls,inputs={str(q):sha(q)for q in paths},only_console_command='ofbdebug',native_game_executed=False,boundaries='Exact OFBDebug controller compiled without GAME. Native export/append/close and command callbacks use explicit native doubles. Runtime snapshots compile against actual game APIs in production; no native rendering or live TS3 execution. Native append/path/retention contract independently audited against installed executable. XML readback verifies all records, timestamps and payload after close; native test file contents remain live-visible before close.')
 (a.stage/'debug_verification.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf8');print('unified logger PASS; '+str(len(controls))+' behavior-negative controls rejected; only ofbdebug registered')
if __name__=='__main__':main()
