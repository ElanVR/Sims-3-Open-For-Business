from pathlib import Path
import sys,subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/service_staff_0_31_0/tests');C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def member(text,decl):
 a=text.index(decl);b=text.index('{',a);z=b+1;depth=1
 while depth:depth+=(text[z]=='{')-(text[z]=='}');z+=1
 return text[a:z]
def main():
 s=(B/'ui/business_hud/scripts/BusinessUI.cs').read_text(encoding='utf8');m=(B/'modules/core/business/Market.cs').read_text(encoding='utf8')
 code='using System;using System.Collections.Generic;using Sims3.Gameplay.Core;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Utilities;using Sims3.Gameplay.RealEstate;using Sims3.UI;namespace Elanvr.OpenForBusiness{public static partial class BusinessUI{'+''.join(member(s,d)for d in['public static bool CanCreate(','public static bool ConfirmCreation(','public static bool OpenOwnedCommunity(','public static bool StartBusiness('])+'}public static partial class Market{'+member(m,'public static bool OwnsLot(')+'}}'
 p=O/'OwnedBusinessProduction.cs';p.write_text(code,encoding='utf8');exe=O/'OwnedBusinessTests.exe';files=[p,B/'tests/OwnedBusinessTests.cs',B/'modules/shared/localization/OFBLocalization.cs']
 for args in[[C,'/nologo','/out:'+str(exe)]+[str(f)for f in files],[str(exe)]]:
  result=subprocess.run(args,capture_output=True,text=True);print(result.stdout,result.stderr);assert result.returncode==0
 (O/'owned_business.json').write_text(json.dumps(dict(result='PASS',output=result.stdout,native_game_tested=False,sources={str(f.relative_to(B)):hashlib.sha256(f.read_bytes()).hexdigest()for f in[B/'ui/business_hud/scripts/BusinessUI.cs',B/'modules/core/business/Market.cs',B/'tests/OwnedBusinessTests.cs',B/'modules/shared/localization/OFBLocalization.cs']}),indent=2),encoding='utf8')
if __name__=='__main__':main()
