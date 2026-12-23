from pathlib import Path
import subprocess,json,sys,hashlib
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/perks_0_33_0/tests/runtime');O.mkdir(parents=True,exist_ok=True)
CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def run(args):
 r=subprocess.run(list(map(str,args)),capture_output=True,text=True,encoding='utf8',errors='replace');print(r.stdout,r.stderr)
 if r.returncode:raise SystemExit(r.returncode)
 return r.stdout
def main():
 boundary=O/'PerkNativeBoundary0330.dll';exe=O/'PerksRuntimeTests0330.exe'
 run([CSC,'/nologo','/target:library','/out:'+str(boundary),B/'tests/PerkNativeBoundary0330.cs'])
 source=(B/'modules/shared/socials/BusinessSocial.cs').read_text(encoding='utf8');a=source.index('            protected override bool Test(Sim a,Sim t,');brace=source.index('{',a);depth=1;z=brace+1
 while depth:depth+=(source[z]=='{')-(source[z]=='}');z+=1
 definition=O/'PerkSocialTest.cs';definition.write_text('using System;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Socializing;using Sims3.UI;namespace Elanvr.OpenForBusiness{public partial class BusinessSocial{public class Definition:SocialInteractionA.Definition{private bool mBound;public Mode Action;public Definition():base("Chat",null,null,false){}public Definition(Mode m):this(){mBound=true;Action=m;}public bool Check(Sim a,Sim t){GreyedOutTooltipCallback tip=null;return Test(a,t,false,ref tip);}'+source[a:z]+'}}}',encoding='utf8')
 sources=[B/p for p in ['tests/PerksRuntimeTests0330.cs','modules/core/business/BusinessModel.cs','modules/shared/perks/BusinessPerkRuntime.cs','modules/shared/perks/BusinessInfluence.cs']]+[definition]
 run([CSC,'/nologo','/out:'+str(exe),'/reference:'+str(boundary)]+sources)
 output=run([exe]);mutations=[]
 # Negative controls change production rules, not expected values or doubles.
 for label,path,old,new in [('network_bonus','modules/core/business/BusinessModel.cs','connections>=5?15','connections>=5?8'),('permanent_badge','modules/shared/perks/BusinessPerkRuntime.cs','state.BadgeBoostUntil=Bootstrap.Now+180;','state.BadgeBoostUntil=Bootstrap.Now+180;state.Experience[0]+=333;'),('double_wish','modules/shared/perks/BusinessPerkRuntime.cs','||SeenWish(dream.ActiveDreamNode)',''),('influence_cost','modules/shared/perks/BusinessInfluence.cs','Costs={2500,2000','Costs={500,2000')]:
  text=(B/path).read_text(encoding='utf8');assert old in text
  altered=O/(label+'.cs');altered.write_text(text.replace(old,new),encoding='utf8')
  target=O/(label+'.exe');run([CSC,'/nologo','/out:'+str(target),'/reference:'+str(boundary)]+[altered if p==B/path else p for p in sources])
  r=subprocess.run([str(target)],capture_output=True,text=True);assert r.returncode!=0,label
  mutations.append(dict(name=label,rejected=True,stderr=r.stderr))
 report=dict(status='PASS',output=output,mutations=mutations,native_game_executed=False,sources={str(p):hashlib.sha256(p.read_bytes()).hexdigest()for p in sources})
 (O/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8')
if __name__=='__main__':main()
