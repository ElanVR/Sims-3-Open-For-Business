"""Differential service effects, original resource evidence and packed graph contracts."""
from pathlib import Path
import sys,json,hashlib,struct,subprocess,io
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import badge_oracle
from badge_oracle import vm
from ts2_anim import decode
from verify_trade_synchronization import inspect
from build_badge_effects_0240 import raw,phases,play_offset,rcol_chunks,ClipResource
O=Path('D:/TS3_Modding_Build/OFB/badge_effects_0_24_0')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 original={v:json.loads((O/'original'/(v+'_logic.json')).read_text(encoding='utf8'))['resources']for v in ['EP3','EP9']}
 def resource(v,g,i,field):return next(r for r in original[v]if r['group']==g and r['instance']==i and field in r)
 rows=[];proof=[]
 # TTAB format 0x50, read according to the bundled SimPE TtabWrapper.
 table=O/'original/person_sales.ttab';ttab=table.read_bytes();assert struct.unpack_from('<I',ttab,68)[0]==0x50
 cursor=78;actions={};selected=[]
 for index in range(struct.unpack_from('<H',ttab,76)[0]):
  action,guard=struct.unpack_from('<HH',ttab,cursor);cursor+=4;counts=struct.unpack_from('<7i',ttab,cursor);cursor+=28
  label=struct.unpack_from('<I',ttab,cursor+4)[0];cursor+=24+18+sum(counts)*6
  if label in [383,398,399,400,403]:selected.append(dict(index=index,action=action,guard=guard,label=label))
  if action in [0x235a,0x2384,0x2385,0x2387]:actions[label]={0x235a:3,0x2384:0,0x2385:1,0x2387:4}[action]
 assert len(actions)==4 and len(selected)==5
 (O/'original/sales_action_mapping.json').write_text(json.dumps(dict(sha256=sha(table),format=0x50,selected=selected),indent=2))
 proof.append(dict(original_ttab=table.name,sha256=sha(table)))
 for version in ['EP3','EP9']:
  badge_oracle.R=[dict(r,tgi=[0x42434f4e,int(r['group'],16),int(r['instance'],16)])for r in original[version]if'values'in r]
  tree=resource(version,'7FDE81DC','2016','nodes');budgets=resource(version,'7FDE81DC','2004','values');restock=resource(version,'7F905E60','1000','values')
  proof.extend(dict(version=version,tgi=r['tgi'],sha256=r['sha256'])for r in [tree,budgets,restock,resource(version,'7FDE81DC','2017','nodes')])
  # Execute ORIGINAL selection expressions, starting after the native random call.
  for level in range(4):
   rows.extend([('B',level,budgets['values'][level]),('R',level,restock['values'][level])])
   fixture=dict(tree,tgi=[0x42484156,0x7fde81dc,0x2016])
   for roll in range(12345):
    values=vm(fixture,{(5,3):level,(25,0):roll},start=4,stop=2)
    rows.append(('C',level,roll,values[5,4]))
  for roll in range(12345):
   t=resource(version,'7F905E60','100A','nodes');fixture=dict(t,tgi=[0x42484156,0x7f905e60,0x100a])
   result=vm(fixture,{(25,0):roll},start=3,stop=12);rows.append(('V',0,roll,result[9,0]-1))
  automatic=resource(version,'7F4A60B2','1041','nodes');fixture=dict(automatic,tgi=[0x42484156,0x7f4a60b2,0x1041])
  for level in range(4):
   for roll in range(100):
    values=vm(fixture,{(9,1):level,(25,2):roll,(25,1):0},start=11)
    rows.append(('A',level,roll,actions[values[8,0]]))
  proof.append(dict(version=version,tgi=automatic['tgi'],sha256=automatic['sha256']))
  groups=['7F862133','7FAFBCC0','7FF1DF47','7FC25194','7F582072','7F9D77CB','7F53EAC7']
  for n,g in enumerate(groups):
   if n==5:continue # Perception perk, not a badge-unlocked sales technique.
   for tag,label in [('L','Tuning - Customer Loyalty'),('I','Tuning - Buy Bar')]:
    t=next(r for r in original[version]if r['group']==g and r['name']==label and'values'in r);rows.append((tag,n,*t['values']));proof.append(dict(version=version,tgi=t['tgi'],sha256=t['sha256']))
 for variant,(tier,suffix) in enumerate([('Low','loopEnterItems1'),('Low','loopEnterItems2'),('High','loopEnterItems1'),('High','loopEnterItems2')]):
  durations=[]
  for actor in ['ringer','ringee']:
   original_file=B/'research/register_port'/('a2a-cashRegister-ringUp-'+actor+tier+'-'+suffix+'_anim.bin')
   durations.append(decode(original_file.read_bytes())['duration_ms']);proof.append(dict(original_anim=original_file.name,sha256=sha(original_file)))
  rows.append(('T',variant,round(max(durations)*30/1000)))
 original_file=B/'research/register_port/a2a-cashRegister-ringUp-ringerLow-start_anim.bin';rows.append(('T',-1,round(decode(original_file.read_bytes())['duration_ms']*30/1000)))
 path=O/'oracle.tsv';path.write_text(''.join('\t'.join(map(str,row))+'\n'for row in rows))
 sources=[B/'tests/BadgeServiceRulesTests.cs',B/'src/BadgeServiceRules.cs',B/'src/CustomerSalesRules.cs',B/'src/CustomerRules.cs',B/'src/OriginalCustomerTuning.cs',B/'src/BusinessModel.cs'];exe=O/'BadgeServiceRulesTests.exe'
 p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(exe),*map(str,sources)],capture_output=True,text=True);print(p.stdout,p.stderr);assert not p.returncode
 p=subprocess.run([str(exe),str(path)],capture_output=True,text=True);print(p.stdout,p.stderr);assert not p.returncode
 manifest=json.loads((O/'manifest.json').read_text());checks=0
 generated={r['instance']:r for r in manifest['resources']if r['type']==0x6b20c4f3}
 for r in manifest['resources']:
  assert sha(O/r['file'])==r['sha256'];checks+=1
  if r['type']==0x02d5df13:
   data=(O/r['file']).read_bytes()
   for state in inspect(data).values():
    clocks=[]
    for play in state['plays']:
     k=play['instance'];c=ClipResource();c.read(io.BytesIO((O/generated[k]['file']).read_bytes()if k in generated else raw((0x6b20c4f3,0,k))))
     clocks.append((c.clip.max_frame_count,c.clip.frame_duration));checks+=1
    if clocks:assert len(set(clocks))==1,'Every actor in a shared phase has the same clock'
   for off,n in rcol_chunks(data):
    node=data[off:off+n]
    if node[:4]==b'Play':
     flags=struct.unpack_from('<I',node,play_offset(node))[0];assert not flags&0x82 and flags&0x100;checks+=1
    elif node[:4]==b'S_St':assert not struct.unpack_from('<I',node,12)[0]&8;checks+=1
  elif 'source_key'in r:
   source=ClipResource();source.read(io.BytesIO(raw((0x6b20c4f3,0,r['source_key']))));held=ClipResource();held.read(io.BytesIO((O/r['file']).read_bytes()))
   assert[(e.id,e.time_code)for e in source.event_table.events]==[(e.id,e.time_code)for e in held.event_table.events]
   assert held.clip.max_frame_count>=source.clip.max_frame_count
   for ta,tb in zip(source.clip.tracks,held.clip.tracks):
    assert ta.track_key==tb.track_key
    for ca,cb in zip(ta,tb):
     assert len(cb.frames)>=len(ca.frames)
     for fa,fb in zip(ca.frames,cb.frames):assert fa.frame_index==fb.frame_index and all(abs(a-b)<0.0006 for a,b in zip(fa.data,fb.data));checks+=1
     if ca.frames:assert cb.frames[-1].frame_index==held.clip.max_frame_count-1
 assert 'CustomerSalesRules.Automatic('in (B/'src/BusinessSession.cs').read_text(encoding='utf8')
 # Existing sale gates remain connected to actual social availability.
 social=(B/'src/BusinessSocial.cs').read_text(encoding='utf8');assert all(s in social for s in ['Mode.Discount)return badge>=1','Mode.HardSell)return badge>=2','Mode.Dazzle)return badge>=3'])
 # TS2 PatronBuy stops the wait loop when cashier sets interaction field #1.
 patron=resource('EP3','7FDE81DC','2007','nodes');assert patron['nodes'][7]['expression'].endswith('== 1')and patron['nodes'][7]['true']=='28'
 current=(B/'src/CustomerBehaviour.cs').read_text(encoding='utf8');assert current.index('if(v.Pending){session.TryCheckout(v);return;}')<current.index('brain.QueuePatience-=2')
 result=dict(status='PASS',oracle_cases=len(rows),output=p.stdout,asset_checks=checks,original_resources=proof,sources={str(p.relative_to(B)):sha(p)for p in sources},oracle_sha256=sha(path),asset_manifest_sha256=sha(O/'manifest.json'),native_game_executed=False)
 (O/'tests.json').write_text(json.dumps(result,indent=2),encoding='utf8');print('Service assets and original sales/queue contracts PASS;',checks,'checks')
if __name__=='__main__':main()
