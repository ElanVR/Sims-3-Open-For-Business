"""Original tuning/translation evidence plus production behavior tests.

Original resources are read directly. Undecoded BHAV operands are retained,
not labelled proof of an engine behavior that this harness cannot execute.
"""
from pathlib import Path
import sys,json,re,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from ts2_reader import Package,BCON,BHAV,constants,disassemble
from dbpf import read_index,read_resource
from build_localization_stbl_0300 import read_table
from localize_pet_shops_0320 import signature
O=Path('D:/TS3_Modding_Build/OFB/perks_0_33_0');T=O/'tests'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dump(p,v):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf8')
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def source_array(s,name):return [int(x)for x in re.search(r'\b'+name+r'\s*=\s*\{([^}]+)',s)[1].split(',')]
def original():
 model=(B/'src/BusinessModel.cs').read_text(encoding='utf8');influence=(B/'src/BusinessInfluence.cs').read_text(encoding='utf8');proof=[]
 for ep in ['EP3','EP9']:
  path=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')/ep/'TSData/Res/Objects/objects.package';p=Package(path);entries={e[:3]:e for e in p.entries}
  def tuning(group,i):
   e=entries[BCON,group,i];raw=p.read(e);r=constants(raw);proof.append(dict(ep=ep,tgi=[BCON,group,i],sha256=hashlib.sha256(raw).hexdigest(),decoded=r));return r['values']
  global_=tuning(0x7fd46cd0,0x156);discount=tuning(0x7fd46cd0,0x159);currency=tuning(0x7fd46cd0,0x143)
  assert source_array(model,'WholesaleDiscount')==discount
  assert source_array(model,'CashRewards')==[global_[n+1]+10000*global_[n]for n in [5,7,9,11,13]]
  assert source_array(model,'FriendThresholds')==currency[:5]
  native_costs=[currency[n]for n in [12,25,15,13,14,24,17,18,23,16,20,21,19,22]]
  assert source_array(influence,'Costs')==native_costs
  # These RHS literals are decoded as BCON0143 low-seven-bit indices.
  for i,index in [(0x2281,16),(0x2282,24),(0x2283,18),(0x2284,20),(0x2285,21),(0x2286,17),(0x2287,19),(0x2288,22),(0x2289,23)]:
   raw=p.read(entries[BHAV,0x7f01ec29,i]);tree=disassemble(raw);hits=[n for n in tree['nodes']if n['opcode']==2 and int.from_bytes(bytes.fromhex(n['operands'])[2:4],'little')==0xc180+index];assert hits,(ep,i,index)
   proof.append(dict(ep=ep,tgi=[BHAV,0x7f01ec29,i],sha256=hashlib.sha256(raw).hexdigest(),influence_cost_index=index))
  net=tuning(0x7f182a83,0x1003);assert net==[5,5,15,15]
  speech=tuning(0x7fcecbbd,0x1003);up=tuning(0x7f182a34,0x1003);manip=tuning(0x7f9d77cb,0x1003);rally=tuning(0x7f01ec29,0x2045)
  assert speech[1]==up[1]==180 and up[0]==50
  assert source_array(model,'SpeechCosts')==[speech[n]for n in [2,5,4,7,6,8]]
  assert source_array(model,'PerkUpCosts')==[up[n]for n in [2,5,4,7,6,8]]
  assert source_array(model,'ManipulationCosts')==[manip[n]for n in [2,5,4,7,6,8]]
  assert rally[:7]==[20]*7 and rally[7:14]==[-180]*7 and rally[14:16]==[-75,4]
  mood=tuning(0x7f01ec29,0x2044);assert mood==[-50,-15,15,50]
  assert tuning(0x7f01ec29,0x2046)==[1,1,1,0]
  raw=p.read(entries[0x53545223,0x7fd46cd0,0x130]);pos=68;english=[]
  import struct
  for n in range(struct.unpack_from("<H",raw,66)[0]):
   lang=raw[pos];pos+=1;end=raw.index(b"\0",pos);label=raw[pos:end].decode("utf8",errors="replace");pos=end+1;pos=raw.index(b"\0",pos)+1
   if lang==1:english.append(label)
  assert english[39]=="Business - Get In Temp 0 - Customer Loyalty"
  scope=disassemble(p.read(entries[BHAV,0x7f01ec29,0x23cb]));assert scope["nodes"][5]["operands"].startswith("30012800")
  assert "return -shopping+loyalty+mood;" in model
  del p
 dump(T/'original_rules.json',dict(status='PASS',resources=proof,comfort_omission='approved',original_game_executed=False))
def localization():
 m=load(O/'localization_manifest.json');assert len(m['resources'])==23
 catalogue=load(B/'resources/localization/catalog.json');locales={l['locale']:load(B/'resources/localization/locales'/(l['locale']+'.json'))for l in catalogue['locales']}
 bycode={loc['stbl']:loc for loc in catalogue['locales']};tables=[];checked=0
 for row in m['resources']:
  p=O/row['file'];assert sha(p)==row['sha256'];values=read_table(p.read_bytes());loc=bycode[row['instance']>>56]
  for message in m['messages']:
   text=message['values'][loc['locale']];assert text.strip()and values[int(message['key'],16)]==text
   assert '\ufffd'not in text and signature(text)==signature(message['source'])
   assert locales[loc['locale']]['translations'][message['id']]==text;checked+=1
  tables.append(loc['locale'])
 numeric=(B/'src/OFBLocalization.cs').read_text(encoding='utf8');assert 'StringTable' in numeric
 baseline=(O/'baseline/src/OFBLocalization.cs').read_text(encoding='utf8');assert numeric.split('  private static ulong Key(')[0]==baseline.split('  private static ulong Key(')[0]
 dump(T/'localization.json',dict(status='PASS',languages=tables,verified_cells=checked,original_TS2_except_Greek_and_four_blank_TW_descriptions=True,safe_numeric_runtime_preserved=True))
def contracts():
 s=(B/'src/BusinessPerkInteractions.cs').read_text(encoding='utf8');social=(B/'src/BusinessSocial.cs').read_text(encoding='utf8');runtime=(B/'src/BusinessPerkRuntime.cs').read_text(encoding='utf8')
 assert 'Target.CanCallSim(Actor.SimDescription,sim,false)'in s and 'Target.PushCallChat(Actor,selected)'in s
 assert 'sim.RoomId==Actor.RoomId'in s and 'critical>=4&&Actor.CanBeKilled()'in s
 assert social.index('if(!mBound){foreach(Mode mode')<social.index('BusinessData b=Registry.At(a.LotCurrent)')
 assert 'Perks[(int)PerkTrack.Connections]'not in (B/'src/BusinessSession.cs').read_text(encoding='utf8')
 assert 'kDreamConditionsSatisfied'not in runtime and 'kPromisedDreamCompleted' in runtime
 assert 'info.mAvailabilityFlags=Sims3.SimIFace.CAS.CASAGSAvailabilityFlags.HumanAgeMask' in runtime and 'info.mIncreasedEffectivenessList=new List<SocialManager.SocialEffectiveness>()' in runtime and 'info.mReducedEffectivenessList=new List<SocialManager.SocialEffectiveness>()' in runtime
 assert '(Actor.SimDescription.GetCASAGSAvailabilityFlags() & newBuff.mBuff.AvailabilityFlags) == 0' in (B/'build/BuffManager0330.cs').read_text(encoding='utf8')
 assert 'InfluenceOrders' in (B/'src/Registry.cs').read_text(encoding='utf8')
 baseline=load(O/'baseline/compile_manifest.json')['sources'];current=load(B/'build/compile_manifest.json')['sources'];changed=[p for p,h in current.items()if baseline.get(p)!=h]
 allowed={'BusinessModel','BusinessSession','BusinessSocial','BusinessUI','Registry','Bootstrap','ModRemoval','OFBLocalization','BusinessPerkRuntime','BusinessPerkInteractions','BusinessInfluence'}
 assert {Path(p).stem for p in changed}==allowed,changed
 dump(T/'integration.json',dict(status='PASS',sources=len(current),changed_sources=changed,unchanged_existing_sources=len(current)-len(changed),checks='static contracts; native compile is separate; no engine execution'))
def main():
 T.mkdir(parents=True,exist_ok=True);original();localization();contracts()
 r=subprocess.run([sys.executable,str(B/'tests/run_perks_runtime_0330.py')],capture_output=True,text=True,encoding='utf8',errors='replace');assert r.returncode==0,(r.stdout,r.stderr);print(r.stdout)
 paths=[T/'original_rules.json',T/'localization.json',T/'integration.json',T/'runtime/verification.json']
 dump(T/'focused_verification.json',dict(status='PASS',reports={str(p):sha(p)for p in paths},native_game_executed=False))
 print('PASS: original EP3/EP9 tuning,23 languages, production effects, influence orders and four negative controls.')
if __name__=='__main__':main()
