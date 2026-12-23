"""Execute production discovery, visit dispatch, dining admission/release and cash guards.
Only the native engine, object inventories and unrelated controllers are doubled.
"""
from pathlib import Path
import subprocess,sys,json
B=Path(__file__).resolve().parents[1]
def method(file,decl):
 t=(B/'src'/file).read_text(encoding='utf8');start=t.index(decl);body=t.index('{',start);end=body+1;depth=1
 while depth:depth+=(t[end]=='{')-(t[end]=='}');end+=1
 return t[start:end]
parts=[]
for file,cls,decls in [('BusinessSession.cs','BusinessSession',['public void Tick(','private void ChargeAdmission(']),('CustomerBehaviour.cs','CustomerBehaviour',['public static bool ResumeShopping(']),('RestaurantFlow.cs','RestaurantFlow',['public static RestaurantParty Join(','public static void Release(']),('Market.cs','Market',['public static bool PayService(VisitData v,string service,int loyalty)', 'public static bool PayService(VisitData v,string service,int loyalty,int price)']),('BusinessUI.cs','BusinessUI',['public static void Prices(','public static void RestaurantPrices('])]:
 parts.append(('public partial class 'if cls=='BusinessSession'else'public static partial class ')+cls+'{'+''.join(method(file,d)for d in decls)+'}')
host=B/'build/MixedBusinessProductionHost.cs';host.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Objects.ElanvrBusiness;namespace Elanvr.OpenForBusiness{'+''.join(parts)+'}',encoding='utf8')
sources=[B/'tests/MixedBusinessRuntimeTests.cs',host]+[B/'src'/name for name in ['MixedBusiness.cs','MixedBusinessRules.cs','Transaction.cs']]
exe=B/'build/MixedBusinessRuntimeTests.exe'
p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/optimize+','/target:exe',f'/out:{exe}']+list(map(str,sources)),capture_output=True,text=True)
if p.returncode:print(p.stdout,p.stderr);sys.exit(p.returncode)
p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr)
(B/'build/mixed_business_runtime_tests.json').write_text(json.dumps(dict(exit_code=p.returncode,output=p.stdout,stderr=p.stderr,native_game_executed=False),indent=2))
sys.exit(p.returncode)
