from pathlib import Path
import subprocess,sys
B=Path(__file__).resolve().parents[1]
def method(text,label):
 p=text.index(label);a=text.index('{',p);z=a+1;depth=1
 while depth:depth+=(text[z]=='{')-(text[z]=='}');z+=1
 return text[p:z]
text=(B/'src/ClothingCommunity.cs').read_text(encoding='utf8')
host=B/'build/ClothingCommunityProductionHost.cs'
host.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.RealEstate;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.UI;namespace Elanvr.OpenForBusiness{public static class ClothingCommunity{'+''.join(method(text,name)for name in ['public static bool Unowned(','public static bool SelectPurchase(Sim actor,SimDescription recipient,ClothingParcel parcel,int budget)', 'public static bool SelectPurchase(Sim actor,SimDescription recipient,ClothingParcel parcel,int budget,ClothingCategory category)','public static int Price('])+'}}',encoding='utf8')
exe=B/'build/ClothingCommunityTests.exe';p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo',f'/out:{exe}',str(host),str(B/'tests/ClothingCommunityTests.cs'),str(B/'src/ClothingRules.cs')],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:sys.exit(p.returncode)
sys.exit(subprocess.call([str(exe)]))
