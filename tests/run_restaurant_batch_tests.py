from pathlib import Path
import subprocess,sys,json
B=Path(__file__).resolve().parents[1];O=B/'build'
def method(text,name):
 start=text.index(name);brace=text.index('{',start);end=brace+1;depth=1
 while depth:
  depth+=(text[end]=='{')-(text[end]=='}');end+=1
 return text[start:end]
text=(B/'src/RestaurantService.cs').read_text();names=['public static bool Handles','private static void FailedService','public static bool Complete','public static bool CoursePlaced','public static void SetStage','public static RestaurantTray CreateTray','public static void ReturnToKitchen','public static void DiscardTray','public static void Recover']
host=O/'RestaurantBatchProductionHost.cs';host.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public static partial class RestaurantService{'+''.join(method(text,n)for n in names)+'}}')
exe=O/'RestaurantBatchTests.exe';args=[r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(exe)]+[str(p)for p in [B/'tests/RestaurantBatchTests.cs',B/'src/RestaurantModel.cs',B/'src/RestaurantBatchRules.cs',host]]
p=subprocess.run(args,capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:raise SystemExit(p.returncode)
p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr);raise SystemExit(p.returncode)
