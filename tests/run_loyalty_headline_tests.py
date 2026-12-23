"""Exercise production post-commit event and UI with explicit native boundary."""
from pathlib import Path
import subprocess,sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tests'))
from badge_native_fixture import generate
O=Path('D:/TS3_Modding_Build/OFB/loyalty_headlines_0_23_0');O.mkdir(parents=True,exist_ok=True)
boundary=(B/'tests/BadgeRuntimeTests.cs').read_text()
boundary=boundary.replace('else if(key.Name.EndsWith("TalentHeadline"))','else if(key.Name.EndsWith("LoyaltyHeadline")){w.Add(new Window{ID=0xd0fb611f});}\n   else if(key.Name.EndsWith("TalentHeadline"))')
boundary=boundary.replace('public static Scene GetSceneWindow(){return new Scene();}public static bool IsModal(){return false;}','public static Scene Scene=new Scene();public static bool Modal;public static Scene GetSceneWindow(){return Scene;}public static bool IsModal(){return Modal;}')
fixture=O/'LoyaltyNativeBoundary.cs';fixture.write_text(boundary,encoding='utf8')
sources=[B/'tests/CustomerLoyaltyHeadlineTests.cs',fixture,generate()]+[B/'src'/(s+'.cs')for s in ['BusinessModel','TalentBadges','BadgeHeadlines','BadgeSkillsPanel','CustomerLoyaltyFeedback','CustomerLoyaltyHeadlines']]
exe=O/'CustomerLoyaltyHeadlineTests.exe'
p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/optimize+','/target:exe','/main:CustomerLoyaltyHeadlineTests','/out:'+str(exe)]+list(map(str,sources)),capture_output=True,text=True)
print(p.stdout,p.stderr);assert p.returncode==0
p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr)
report=dict(exit_code=p.returncode,stdout=p.stdout,stderr=p.stderr,native_game_executed=False,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in sources if p.is_relative_to(B)})
(O/'tests.json').write_text(json.dumps(report,indent=2),encoding='utf8');assert p.returncode==0
