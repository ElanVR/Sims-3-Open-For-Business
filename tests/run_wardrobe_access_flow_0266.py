"""Run the real plan/change interaction against explicit engine/UI boundaries."""
from pathlib import Path
import subprocess,json,sys
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/wardrobe_0_26_6')
def member(text,label):
 p=text.index(label);a=text.index('{',p);z=a+1;depth=1
 while depth:depth+=(text[z]=='{')-(text[z]=='}');z+=1
 return text[p:z]
source=(B/'src/ClothingAccess.cs').read_text(encoding='utf8')
interaction=source[source.index('    public sealed class CollectionWardrobeAccess:'):source.rfind('}')]
# The generic definition in the host has no non-generic native base conversion.
interaction=interaction.replace('public static readonly InteractionDefinition Singleton=new Definition();','public static readonly object Singleton=new Definition();')
helpers=''.join(member(source,label)for label in ['public static int Install(','public static int DefaultIndex('])
native=member((B/'src/ClothingOutfits.cs').read_text(encoding='utf8'),'public static OutfitCategories NativeCategory(')
host=O/'WardrobeAccessProduction.cs';host.write_text('using System;using System.Collections;using System.Collections.Generic;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ShelvesStorage;using Sims3.SimIFace;using Sims3.SimIFace.CAS;namespace Elanvr.OpenForBusiness{public static class ClothingAccess{'+helpers+'}public static partial class ClothingOutfits{'+native+'}'+interaction+'}',encoding='utf8')
exe=O/'WardrobeAccessFlowTests.exe';p=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(host),str(B/'tests/ClothingWardrobeAccessFlowTests.cs')],capture_output=True,text=True)
print(p.stdout,p.stderr)
if not p.returncode:p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr)
(O/'wardrobe_flow_tests.json').write_text(json.dumps(dict(status='PASS'if p.returncode==0 else'FAIL',exit_code=p.returncode,stdout=p.stdout,stderr=p.stderr,native_game_executed=False),indent=2),encoding='utf8')
sys.exit(p.returncode)
