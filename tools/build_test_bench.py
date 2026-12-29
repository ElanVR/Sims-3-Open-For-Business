"""Build the disposable OFB Test Bench package (lab only; never a release).

lab package = the EXACT installed release package with only its S3SA replaced by
a lab DLL: production sources (unchanged on disk) + automation/TestBench.cs, with
two in-memory hooks in Bootstrap (Bench.Boot() in the static constructor,
Bench.OnReady() after Ready=true). Fixture name, scenarios and run id are baked
into the DLL. Output goes to D:/TS3_Modding_Diagnostics/test_bench/<run>/.
"""
import argparse,hashlib,json,re,shutil,struct,subprocess,sys
from pathlib import Path
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import script_resource
from dbpf import read_index,read_resource
ROOT=Path('D:/TS3_Modding_Diagnostics/test_bench')
SCENARIOS={"storage_save","storage_load","register_choice","public_produce","changes0410","venues","gallery0410","food_basket","salon_pump","effects","effectscenes",'ui_native','cas_parity','cas_tiles','cas_mouse','pet_cas','awning_icons','signs','produce','produce_cold','produce_look','cook','cook1','cook2','cook3','simmer','prepare','pickup_carry','podium','seated','restaurant','shop','clothing','salon','owned','ticket','workbench','pets','pets_native','salon_native','clothing_buy_native','clothing_try_native','clothing_style_native','uniform_native','employees','hired_salon','hired_restaurant','massage','lemonade','catalog','schedule','manager','massage_business','ui_tour','booth_romance','business_travel','business_devices','post_swap','hire_native','town_bar','staff_cap','town_community','soak','soak_load','community_soak','estate','formal_job','ofb_gaps','servo_occult'}
STAND_INS=[('RestaurantServiceScenes.cs','private static bool Keeps(InteractionInstance action){return action is RestaurantBatchAction||action is RestaurantPeerAction;}',
 'private static bool Keeps(InteractionInstance action){return action is RestaurantBatchAction||action is RestaurantPeerAction||action is global::Elanvr.OFBTestBench.BenchAction;}'),
 # Lab-only trace: pelt layers of every generated pet in the purchase window.
 ('PetSelectionDialog.cs','Viewer.Show(D.Base.Pet,D.Outfit);','try{global::Elanvr.OFBTestBench.Bench.PetOutfit(D.Outfit,D.Layers().Count,0,true);}catch{}Viewer.Show(D.Base.Pet,D.Outfit);'),
 ('PetOwnership.cs','cached=new SimOutfit(key);','cached=new SimOutfit(key);try{global::Elanvr.OFBTestBench.Bench.PetCached(cached,settings.Layers,species,age,gender);}catch{}')]
def append_assembly(installed,package,payload,extra=None,added=None):
 """Lab package = byte copy of the installed release + new S3SA appended + new
 index. Every other resource keeps its exact bytes and offset (seconds, not minutes).
 extra: optional {(type,group,instance): bytes} replacements of existing resources
 (staged fixes from automation/lab_overrides.json), appended the same way."""
 # added: keys of extra that are new resources (staged rows with replaces_sha256 null).
 entries=read_index(installed);extra=dict(extra or{});added=set(added or())
 if sum(e[0]==0x073faa07 for e in entries)!=1:raise ValueError('expected exactly one assembly')
 present={e[:3]for e in entries};missing=[k for k in extra if k not in present and k not in added]
 if any(k in present for k in added):raise ValueError('lab addition already in the installed package')
 if missing:raise ValueError('lab override not in the installed package: %r'%missing)
 shutil.copyfile(installed,package)
 with open(package,'r+b')as f:
  header=bytearray(f.read(96));f.seek(0,2);end=f.tell();f.write(bytes((-end)%4));pos=f.tell();f.write(payload)
  placed={}
  for k,raw in extra.items():
   end=f.tell();f.write(bytes((-end)%4));placed[k]=(f.tell(),len(raw));f.write(raw)
  rows=[]
  for t,g,i,off,size,mem,flags in entries:
   if t==0x073faa07:off,size,mem,flags=pos,len(payload),len(payload),0x00010000
   elif (t,g,i) in placed:off,size=placed[(t,g,i)];mem,flags=size,0x00010000
   rows.append(struct.pack('<8I',t,g,i>>32,i&0xffffffff,off,size|0x80000000,mem,flags))
  for t,g,i in sorted(added):off,size=placed[(t,g,i)];rows.append(struct.pack('<8I',t,g,i>>32,i&0xffffffff,off,size|0x80000000,size,0x00010000))
  end=f.tell();f.write(bytes((-end)%4));index_pos=f.tell();index=struct.pack('<I',0)+b''.join(rows);f.write(index)
  struct.pack_into('<I',header,36,len(rows));struct.pack_into('<I',header,44,len(index));struct.pack_into('<I',header,64,index_pos);f.seek(0);f.write(header)
 back=read_index(package)
 assert len(back)==len(entries)+len(added) and all(a[:3]==b[:3] and (a[0]==0x073faa07 or a[:3] in extra or a[3:]==b[3:]) for a,b in zip(entries,back)),'lab index mismatch'
 for k,raw in extra.items():assert read_resource(package,next(e for e in back if e[:3]==k))==raw,'lab override readback mismatch'
 assert read_resource(package,next(e for e in back if e[0]==0x073faa07))==payload,'lab assembly readback mismatch'
 return len(entries)
def lab_overrides():
 """Staged, not yet released resource fixes tested over the installed release:
 automation/lab_overrides.json = list of staged manifest.json paths whose
 resources (type/group/instance/file/sha256) replace the installed ones."""
 spec=B/'automation/lab_overrides.json';out={}
 if not spec.exists():return out
 for m in json.loads(spec.read_text(encoding='utf8')):
  m=Path(m);rows=json.loads(m.read_text(encoding='utf8'))['resources']
  for r in rows:
   f=m.parent/r['file'];raw=f.read_bytes()
   if hashlib.sha256(raw).hexdigest()!=r['sha256']:raise ValueError('lab override hash mismatch: '+str(f))
   out[(r['type'],r['group'],r['instance'])]=(raw,str(f),r['sha256'],'replaces_sha256'in r and r['replaces_sha256']is None)
 return out
def sha(p):
 h=hashlib.sha256()
 with open(p,'rb')as f:
  for b in iter(lambda:f.read(1<<20),b''):h.update(b)
 return h.hexdigest()
def build(fixture,scenarios,run,installed,mode='test'):
 if not re.fullmatch(r'Elanvr_OFB_Auto_[A-Za-z0-9_]+\.sims3',fixture):raise ValueError('fixture must be Elanvr_OFB_Auto_*.sims3')
 bad=[s for s in scenarios if s not in SCENARIOS]
 if mode not in('test','prepare'):raise ValueError('mode must be test or prepare')
 if bad or (not scenarios and mode=='test'):raise ValueError('unknown scenarios: %s (known: %s)'%(bad,sorted(SCENARIOS)))
 out=ROOT/run;out.mkdir(parents=True,exist_ok=False)
 release=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'))
 if sha(installed)!=release['sha256']:raise ValueError('installed package is not the current release; refusing to build a lab from it')
 sources=sorted((B/'src').glob('*.cs'))
 boot=(B/'src/Bootstrap.cs').read_text(encoding='utf8')
 for anchor in ['World.OnWorldLoadFinishedEventHandler+=Loaded;','Ready=true;']:
  if boot.count(anchor)!=1:raise ValueError('Bootstrap hook anchor changed: '+anchor)
 boot=boot.replace('World.OnWorldLoadFinishedEventHandler+=Loaded;','World.OnWorldLoadFinishedEventHandler+=Loaded;try{Elanvr.OFBTestBench.Bench.Boot();}catch{}')
 boot=boot.replace('Ready=true;','Ready=true;try{Elanvr.OFBTestBench.Bench.OnReady();}catch(Exception ex){Error("TestBench",ex);}')
 boot=boot.replace('[assembly:System.Reflection.AssemblyVersion("','[assembly:System.Reflection.AssemblyVersion("',1)
 if 'community_soak' in scenarios:
  a='try { OFBDebug.Register();';b='OFBDebug.Checkpoint("MAINTENANCE_END",false);'
  i=boot.index(a);j=boot.index(b,i)
  seg=re.sub(r'(\b[A-Za-z_][A-Za-z_0-9.]*\(\);)',lambda m:m.group(1)+'Elanvr.OFBTestBench.Bench.Mem("'+m.group(1)[:-3]+'");',boot[i+len(a):j])
  boot=boot[:i]+'try { Elanvr.OFBTestBench.Bench.MemStart();OFBDebug.Register();'+seg+boot[j:]
 (out/'Bootstrap.lab.cs').write_text(boot,encoding='utf8')
 # The bench's BenchAction stands in for the production RestaurantBatchAction
 # (which needs a live party/assignment): the tray posture must treat it alike.
 doubles={}
 for name,anchor,repl in STAND_INS:
  text=doubles.get(name) or (B/'src'/name).read_text(encoding='utf8')
  if text.count(anchor)!=1:raise ValueError('stand-in anchor changed: '+anchor)
  doubles[name]=text.replace(anchor,repl)
 for name,text in doubles.items():(out/(name[:-3]+'.lab.cs')).write_text(text,encoding='utf8')
 bench=(B/'automation/TestBench.cs').read_text(encoding='utf8').replace('__FIXTURE__',fixture).replace('__SCENARIOS__',','.join(scenarios)).replace('__RUNID__',run).replace('__MODE__',mode)
 (out/'TestBench.lab.cs').write_text(bench,encoding='utf8')
 files=[out/(s.name[:-3]+'.lab.cs') if s.name=='Bootstrap.cs' or s.name in doubles else s for s in sources]+[out/'TestBench.lab.cs']
 dll=out/'Elanvr_OpenForBusiness.dll'
 refs=['mscorlib','System','System.Xml','Sims3GameplaySystems','Sims3GameplayObjects','Sims3StoreObjects','UI','SimIFace','ScriptCore','Sims3Metadata']
 cmd=[r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/noconfig','/nostdlib+','/target:library','/platform:anycpu','/define:GAME','/optimize+','/out:'+str(dll)]
 cmd+=['/reference:%s/local_refs/%s.dll'%(B,n)for n in refs]+[str(f)for f in files]
 rsp=out/'csc_sources.rsp';rsp.write_text('\n'.join('"'+a+'"' for a in cmd[1:] if a!='/noconfig')+'\n',encoding='utf8')  # Windows command-line limit
 r=subprocess.run([cmd[0],'/noconfig','@'+str(rsp)],capture_output=True,text=True)
 if r.returncode:print(r.stdout+r.stderr);raise SystemExit('lab compile failed')
 overrides=lab_overrides();package=out/'Elanvr_OpenForBusiness_TS3.LAB.package';count=append_assembly(installed,package,script_resource(dll.read_bytes()),{k:v[0]for k,v in overrides.items()},[k for k,v in overrides.items()if v[3]])
 original=[None]*count
 manifest=dict(run=run,mode=mode,fixture=fixture,scenarios=scenarios,lab_package=str(package),lab_package_sha256=sha(package),lab_dll_sha256=sha(dll),
  production_package=str(installed),production_package_sha256=release['sha256'],production_version=release['version'],unchanged_nonassembly_resources=len(original)-1-len(overrides),resource_overrides=[dict(type=k[0],group=k[1],instance=k[2],file=v[1],sha256=v[2])for k,v in overrides.items()],stand_ins=[n for n,a,r in STAND_INS],never_saves=True,release=False)
 (out/'lab_manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8');return manifest
if __name__=='__main__':
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--fixture',required=True);p.add_argument('--scenarios',required=True);p.add_argument('--run',required=True)
 p.add_argument('--installed',type=Path,default=Path('D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package'))
 a=p.parse_args();print(json.dumps(build(a.fixture,[s for s in a.scenarios.split(',')if s],a.run,a.installed),indent=2))
