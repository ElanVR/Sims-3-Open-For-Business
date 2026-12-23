"""Replay the complete production boot controller with hidden-pose assertions."""
from pathlib import Path
import sys,json,subprocess,struct,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
from dbpf import read_index,read_resource
STAGE=Path('D:/TS3_Modding_Build/OFB/servo_activation_0_35_9')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.8/Elanvr_OpenForBusiness_TS3.package')
HASH='d15e0b1485a148cbb3c51f3099dda9af7aedd01fd8c12c425e100fa22bd00e30'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 assert sha(BASE)==HASH;out=STAGE/'tests';out.mkdir(exist_ok=True);source=ROOT/'modules/services/crafting/WorkbenchServoCommand.cs';test=ROOT/'tests/ServoActivation0359Tests.cs';csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 def run(path,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),str(path),str(test)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True,timeout=15)
 result=run(source,'Production');assert result.returncode==0,result.stdout+result.stderr
 previous=Path('D:/TS3_Modding_Build/OFB/runtime_0_35_8/checkpoint/sources/modules/services/crafting/WorkbenchServoCommand.cs');negative=run(previous,'Previous');assert negative.returncode!=0 and 'FAIL:' in negative.stdout+negative.stderr
 creation=ROOT/'modules/services/crafting/WorkbenchServoCreation.cs';text=creation.read_text();helper=text.split('private static Sim InstantiateHidden',1)[1].split('private static bool Contains',1)[0]
 assert helper.index('init.HiddenFlags=HiddenFlags.Model')<helper.index('GlobalFunctions.CreateObjectWithOverrides')
 assert 'init.AddToObjectManager=true' in helper and 'point,0,forward,overrides,init' in helper
 assert 'description.Instantiate(point)' not in text
 assert 'state.BootPending&&!poseReady' in text
 assert 'if(!bootQueued){state.BootPending=false;' in text
 frames=json.loads((STAGE/'all_frames/manifest.json').read_text());assert [x['frames'] for x in frames]==[4626,1025] and all(x['all_frames_decoded'] for x in frames)
 paths=[source,test,creation,ROOT/'modules/services/crafting/WorkbenchServoNeeds.cs',ROOT/'modules/core/lifecycle/Bootstrap.cs',Path(__file__)]
 report=dict(status='PASS',version='0.35.9',result=result.stdout.strip(),previous_0358_rejected=True,hidden_factory_contract_checks=6,video_frames=[4626,1025],native_game_executed=False,
 sources={str(p.relative_to(ROOT)):sha(p) for p in paths},limitations='Actual Run/CheckBoot/finally with native SACS/queue/factory boundaries simulated. Fresh adult hidden factory contract inspected; native rendering still requires game validation.')
 (STAGE/'verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print(result.stdout.strip());print('Previous 0.35.8 boot rejected; hidden creation and full video-frame census PASS')
if __name__=='__main__':main()
