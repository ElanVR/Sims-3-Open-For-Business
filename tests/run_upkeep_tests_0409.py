"""0.40.9: production Upkeep (cleaner/repair choice), washer choice and the player's order rule, on doubled native boundaries."""
from pathlib import Path
import subprocess
B=Path(__file__).resolve().parents[1]
def member(file,label):
 s=(B/'src'/file).read_text(encoding='utf8');a=s.index(label);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
N='RestaurantNative.cs'
uses='using System;using System.Collections.Generic;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Interfaces;using Sims3.Gameplay.ObjectComponents;using Sims3.Gameplay.Objects;using Sims3.Gameplay.Objects.Appliances;using Sims3.Gameplay.Objects.CookingObjects;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{'
code=uses+member('Crafting.cs','public static class Upkeep')
code+='public static class NativeProbe{'+member(N,'internal static GameObject FindWasher(').replace('internal','public',1)+member(N,'private static int WasherOrder(')+member(N,'internal static bool PlayerOrder(').replace('internal','public',1)+'}}'
host=B/'build/UpkeepProductionHost0409.cs';host.write_text(code,encoding='utf8')
exe=B/'build/UpkeepTests0409.exe'
p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/nowarn:0649,0169,0414','/out:'+str(exe),str(host),str(B/'tests/UpkeepTests0409.cs')],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:raise SystemExit(p.returncode)
p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr);raise SystemExit(p.returncode)
