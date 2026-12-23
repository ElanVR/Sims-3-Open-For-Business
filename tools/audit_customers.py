from pathlib import Path
import sys,json,hashlib
b=Path('work/ofb_port');sys.path.insert(0,str(b/'tools'))
from ts2_reader import Package,BHAV,BCON,disassemble,constants,PRIMITIVES
out=b/'research/customer_audit';out.mkdir(exist_ok=True)
groups={0x7F028F29,0x7FD90EDB,0x7FDE81DC,0x7F7BD09B,0x7F7C9489,0x7F4A60B2,0x7F8FA832,
0x7FF9F0DE,0x7F78AA04,0x7F99DBCC,0x7F7D6EBB,0x7F416494,0x7FBCBEED,0x7FE986F2,
0x7F4F3C58,0x7F7C4C6E,0x7FED29A2,0x7F53EAC7,0x7FAFBCC0,0x7F862133,0x7FF1DF47,0x7FC25194,0x7F582072}
globalids={0x4B6,0x4B7,0x157,0x167,0x169,0x16B,0x217,0x4CF,0x4D8,0x4D9,0x4EB,0x4F7,0x4F8,0x516,0x51E,0x51F}
versions={}
for ep in ['EP3','EP9']:
 path=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')/ep/'TSData/Res/Objects/objects.package';p=Package(path)
 names={}
 for line in (b/f'research/ts2/{ep}_Objects_index.tsv').read_text(encoding='utf8').splitlines():
  key,label=line.split('\t',1);t,g,i=map(lambda x:int(x,16),key.split(':'))
  if t==BHAV:names[g,i]=label
 records=[];lines=[]
 for e in p.entries:
  if e[0]not in(BHAV,BCON)or not(e[1]in groups or e[1]==0x7FD46CD0 and e[2]in globalids):continue
  raw=p.read(e);r=disassemble(raw)if e[0]==BHAV else constants(raw);r.update(type=f'{e[0]:08X}',group=f'{e[1]:08X}',instance=f'{e[2]:X}',sha256=hashlib.sha256(raw).hexdigest());records.append(r)
  lines+=['\n## '+r['name'],r['type']+':'+r['group']+':'+r['instance']]
  if 'values'in r:lines+=['BCON '+repr(r['values'])];continue
  for n in r['nodes']:
   op=n['opcode'];grp=e[1]if op>=0x1000 else 0x7FD46CD0;label=PRIMITIVES.get(op,'primitive undecoded')if op<0x100 else names.get((grp,op),'external/unresolved')
   lines.append(f"{n['index']:03d} {op:04X} {label} T:{n['true']} F:{n['false']} operands:{n['operands']}")
 (out/(ep+'_customers.json')).write_text(json.dumps(records,indent=2),encoding='utf8');(out/(ep+'_customers.txt')).write_text('\n'.join(lines),encoding='utf8')
 versions[ep]={(r['type'],r['group'],r['instance']):r for r in records}
 print(ep,len(records),'customer-controller/register resources',flush=True)
 del p
changed=[dict(tgi=':'.join(k),name=r['name'])for k,r in versions['EP3'].items()if k in versions['EP9']and r['sha256']!=versions['EP9'][k]['sha256']]
(out/'EP9_changes.json').write_text(json.dumps(changed,indent=2),encoding='utf8');print(len(changed),'changed in EP9')
lua=json.loads((b/'research/ts2/EP9_Lua_disassembly.json').read_text(encoding='utf8'))
wanted={'CustomerInterestLevel','CustomerInterestTuning','Shopping - Find Something Better','Shopping - Get Rand Available Obj For Sale','Shopping - Is User Created Sim Allowed','ShoppingInventory','ShoppingBargain','ShoppingBargainGet','Shop2ShoppingMoitve','STRtoBuyBar','GetShoppingCount','GetLoyaltyGainFromProfit','Shopping - Get Random Purchased Object','Shopping - Get Object Price Markup'}
selected=[r for r in lua if r['name']in wanted];(out/'EP9_customer_Lua.json').write_text(json.dumps(selected,indent=2),encoding='utf8')
for r in selected:
 f=r['function'];print('\nLUA',r['name']);print('CONSTANTS:',f.get('constants'))
