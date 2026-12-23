"""Compare original Lua instructions and the current C# clothing cost helper."""
from pathlib import Path
import json,sys,math,subprocess,hashlib
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from customer_lua_oracle import execute
from ts2_reader import Package,BHAV,BCON,disassemble,constants
code='using System;using Elanvr.OpenForBusiness;class ClothingCostProbe{static void Main(){foreach(int discount in new int[]{10,12,15,19,24,30})Console.WriteLine(ClothingRules.WholesaleUnitCost(1-discount/100.0));}}'
probe=B/'build/ClothingCostProbe.cs';probe.write_text(code,encoding='utf8');exe=probe.with_suffix('.exe')
p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/target:exe',f'/out:{exe}',str(probe),str(B/'src/ClothingRules.cs')],capture_output=True,text=True);assert p.returncode==0,p.stdout+p.stderr
actual=list(map(int,subprocess.check_output([str(exe)],text=True).split()))
report={'native_game_executed':False,'unit_value':200,'method':'Original EP3/EP9 Lua bytecode in existing read-only VM, explicit native business multiplier/constant inputs; current C# helper executed separately','versions':[]}
for pack in ['EP3','EP9']:
 rows=json.loads((B/'research/ts2'/(pack+'_Lua_disassembly.json')).read_text(encoding='utf8'));function=next(x for x in rows if x['name']=='Business - Calculate Restock From Value')
 package=Package(Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')/pack/'TSData/Res/Objects/objects.package');index={e[:3]:e for e in package.entries}
 scripts=Package(package.path.parents[1]/'ObjectScripts/ObjectScripts.package');script_index={e[:3]:e for e in scripts.entries}
 tgi=tuple(int(s,16)for s in function['tgi'].split(':'));raw=scripts.read(script_index[tgi]);assert hashlib.sha256(raw).hexdigest()==function['sha256']
 global506=disassemble(package.read(index[BHAV,0x7fd46cd0,0x506]));assert global506['nodes'][0]['true']=='2'
 global4c3=disassemble(package.read(index[BHAV,0x7fd46cd0,0x4c3]));assert global4c3['nodes'][0]['true']=='TRUE'
 base_discount=constants(package.read(index[BCON,0x7fd46cd0,0x159]))['values'][0];values=[]
 for level,(discount,cost)in enumerate(zip([10,12,15,19,24,30],actual)):
  result={};multiplier=1-discount/100.0
  env={'GetPrimitiveParameter':lambda n:0 if n==0 else 200,'GetConstant':lambda table,entry:base_discount,'GetSimulatorGlobal':lambda n:1,'SimulatorGlobal':{'Current House':0},'nBusiness':{'LotHasBusiness':lambda lot:True},'BusinessInfo':{'new':lambda lot:{'getWholesaleMultiplier':lambda self:multiplier}},'SetTemp':lambda n,value:result.__setitem__(int(n),int(value)),'math':{'round':lambda x:math.floor(x+.5),'mod':math.fmod}}
  execute(function['function'],env);original=result[0]*10000+result[1];values.append({'perk_level':level,'business_wholesale_multiplier':multiplier,'original_unit_cost':original,'mod_unit_cost':cost,'difference':cost-original})
 report['versions'].append({'version':pack,'lua_tgi':function['tgi'],'lua_sha256':function['sha256'],'base_wholesale_discount':base_discount,'results':values})
out=B/'research/clothing/audit_0_18_0_restock.json';out.write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(report,indent=2))
