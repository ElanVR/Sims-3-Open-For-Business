from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from build_localization_stbl_0300 import read_table
from localize_pet_shops_0320 import signature
O=Path('D:/TS3_Modding_Build/OFB/debug_mailbox_0_33_1');T=O/'tests';CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf8')
def run(args):
 r=subprocess.run(list(map(str,args)),cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace');assert r.returncode==0,(r.stdout,r.stderr);return r.stdout
def runtime():
 s=(B/'src/Registry.cs').read_text(encoding='utf8');a=s.index('        public static BusinessData At(Lot lot)');z=s.index('        public static BusinessData ForStock',a)
 registry=T/'RegistryAt.cs';registry.write_text('using Sims3.Gameplay.Core;namespace Elanvr.OpenForBusiness{public static partial class Registry{'+s[a:z]+'}}',encoding='utf8')
 files=[B/'modules/shared/diagnostics/DebugMailboxInteractions.cs',B/'modules/core/business/BusinessModel.cs',B/'tests/DebugMailboxTests0331.cs',registry];exe=T/'Tests.exe';run([CSC,'/nologo','/out:'+str(exe)]+files);result=run([exe]);negative=[]
 # Mutate production behavior; the same tests must reject every altered build.
 for name,old,new in [('debug_gate','!OFBDebug.Enabled||',''),('wrong_lot','Registry.At(mailbox.LotCurrent)','Registry.At(new Lot{LotId=1})'),('replace_points','(long)talents.PerkPoints+amount','(long)amount'),('stale_world','generation!=Bootstrap.Generation||','')]:
  source=files[0].read_text(encoding='utf8');assert old in source;mutant=T/(name+'.cs');mutant.write_text(source.replace(old,new),encoding='utf8');binary=T/(name+'.exe');run([CSC,'/nologo','/out:'+str(binary),mutant]+files[1:]);r=subprocess.run([str(binary)],capture_output=True,text=True);assert r.returncode!=0,name;negative.append(name)
 dump(T/'runtime.json',dict(status='PASS',output=result,negative_controls=negative,native_game_executed=False));return result
def localization():
 m=load(O/'localization_manifest.json');assert len(m['resources'])==23 and len(m['messages'])==4
 c=load(B/'resources/localization/catalog.json');codes={l['stbl']:l['locale']for l in c['locales']};base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';entries={e[:3]:e for e in read_index(base)};checked=0
 for r in m['resources']:
  key=tuple(r[k]for k in ['type','group','instance']);before=read_table(read_resource(base,entries[key]));after=read_table((O/r['file']).read_bytes());assert sha(O/r['file'])==r['sha256']and len(after)==len(before)+4 and all(after[k]==v for k,v in before.items())
  for message in m['messages']:
   text=after[int(message['key'],16)];assert text==message['values'][codes[r['instance']>>56]]and text.strip()and '\ufffd'not in text and signature(text)==signature(message['source']);checked+=1
 assert m['messages'][0]['values']['en-US']=='Add Business Perk Points'
 for loc in c['locales']:
  before=load(O/'baseline/resources/localization/locales'/(loc['locale']+'.json'))['translations'];after=load(B/'resources/localization/locales'/(loc['locale']+'.json'))['translations'];assert all(after[k]==v for k,v in before.items())
 old=(O/'baseline/src/OFBLocalization.cs').read_text(encoding='utf8');new=(B/'src/OFBLocalization.cs').read_text(encoding='utf8');assert old.split('  private static ulong Key(')[0]==new.split('  private static ulong Key(')[0]
 dump(T/'localization.json',dict(status='PASS',languages=23,new_cells=checked,old_strings_unchanged=True,safe_numeric_lookup_preserved=True))
def integration():
 old=load(O/'baseline/compile_manifest.json')['sources'];new=load(B/'build/compile_manifest.json')['sources'];changed={Path(p).stem for p,h in new.items()if old.get(p)!=h};assert len(new)==206 and len(old)==205 and changed=={'Bootstrap','OFBLocalization','DebugMailboxInteractions'},changed
 source=(B/'src/Bootstrap.cs').read_text(encoding='utf8');assert 'foreach(Mailbox mailbox in Sims3.Gameplay.Queries.GetObjects<Mailbox>()) BindSafely(mailbox);'in source and 'if(obj is Mailbox)DebugMailboxInteractions.Bind((Mailbox)obj);'in source
 assert 'Ours(pair.InteractionDefinition)'in (B/'src/ModRemoval.cs').read_text(encoding='utf8')or 'Ours(p.InteractionDefinition)'in (B/'src/ModRemoval.cs').read_text(encoding='utf8')
 dump(T/'integration.json',dict(status='PASS',sources=206,unchanged_existing_sources=203,changed_sources=sorted(changed),startup_and_new_object_binding=True,native_game_executed=False))
def main():
 T.mkdir(parents=True,exist_ok=True);result=runtime();localization();integration();reports=[T/(n+'.json')for n in ['runtime','localization','integration']];dump(T/'focused_verification.json',dict(status='PASS',reports={str(p):sha(p)for p in reports},native_game_executed=False));print(result);print('PASS: mailbox scope/revalidation, four negative controls,23languages,203 existing source files unchanged.')
if __name__=='__main__':main()
