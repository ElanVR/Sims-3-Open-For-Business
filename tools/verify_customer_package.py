"""Read back the final DBPF, verify private factories, strings and tested assembly."""
from pathlib import Path
import argparse,hashlib,json,struct,sys,zipfile,subprocess
from dbpf import read_index,read_namemap
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B));from package_mod import fnv
def main():
 p=argparse.ArgumentParser();p.add_argument('directory',type=Path);p.add_argument('--baseline',type=Path,default=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.11.1/Elanvr_OpenForBusiness_TS3.package'));args=p.parse_args();out=args.directory;manifest=json.loads((out/'manifest.json').read_text(encoding='utf8'));package=out/manifest['package'];blob=package.read_bytes();entries=read_index(package);checks=0
 def check(value,label):
  nonlocal checks
  if not value:raise ValueError(label)
  checks+=1
 check(hashlib.sha256(blob).hexdigest()==manifest['sha256'],'final package SHA256');keys=[r[:3]for r in entries];check(len(keys)==len(set(keys)),'unique TGI');check([f'{t:08X}:{g:08X}:{i:016X}'for t,g,i in keys]==manifest['resources'],'manifest inventory')
 data={r[:3]:blob[r[3]:r[3]+r[4]]for r in entries}
 # Only the assembly and four exact checkout Jazz keys may change.
 # CLIPs, meshes, textures, placement, carry, restock, factories and UI must match.
 baseline_blob=args.baseline.read_bytes();baseline_entries=read_index(args.baseline)
 baseline_hash=hashlib.sha256(baseline_blob).hexdigest()
 known_baselines={'5093d3c4124da189bc49dfc74dddaec43a10fb533be6a1652bcdedba50f9756a':0,'b2c80ac721056f77ef77ab4a5a20b925f8616dc7de876ea96ab8d5e276240d62':4,'24a4f8c21a8fda8877c8631bfa9ad42b8723b717a2eb9e3c131afcc1d8dd5d4d':0}
 check(baseline_hash in known_baselines,'verified preceding baseline')
 baseline={r[:3]:baseline_blob[r[3]:r[3]+r[4]]for r in baseline_entries}
 check(set(data)==set(baseline),'no resources added or removed')
 allowed_graphs={(0x02d5df13,0,fnv('ElanvrOFBCheckout'+tier+age))for tier in ('Low','High')for age in ('','Child')} if known_baselines[baseline_hash] else set()
 preserved=0;changed_graphs=[]
 for key,payload in data.items():
  if key[0]==0x073faa07:continue
  if key in allowed_graphs:
   check(payload!=baseline[key],'checkout finite-state graph changed '+str(key));changed_graphs.append(':'.join(f'{k:X}'for k in key));continue
  check(payload==baseline[key],'approved resource unchanged '+':'.join(f'{k:x}'for k in key));preserved+=1
 check(preserved==len(data)-1-len(allowed_graphs) and len(changed_graphs)==len(allowed_graphs),'only explicitly allowed resources may change')
 for directory in ('local_ts3_restock_signs','local_ts3_open_closed'):
  asset=json.loads((B/directory/'manifest.json').read_text())
  for resource in asset['resources']:check(hashlib.sha256(data[(resource['type'],resource['group'],resource['instance'])]).hexdigest()==resource['sha256'],'converted sign payload '+resource['file'])
 s=data[(0x073faa07,0,fnv('Elanvr.OpenForBusiness.Assembly'))];blocks=struct.unpack_from('<H',s,69)[0];dll=s[71+blocks*8:];original=(B/'build/Elanvr_OpenForBusiness.dll').read_bytes();check(dll==original.ljust(blocks*512,b'\0'),'packaged DLL equals verified DLL');check(hashlib.sha256(original).hexdigest()==manifest['assembly_sha256'],'assembly hash');check(manifest['version']=='0.11.2','release version')
 for entry in manifest['animations']['resources']:
  check(hashlib.sha256(data[(entry['type'],entry['group'],entry['instance'])]).hexdigest()==entry['sha256'],'final animation payload '+entry['file'])
 names=read_namemap(package,entries);clips=[r for r in manifest['animations']['resources']if r['type']==0x6B20C4F3]
 for label in ('trade_objects','trade_animations'):
  for r in manifest[label]['resources']:
   check(hashlib.sha256(data[(r['type'],r['group'],r['instance'])]).hexdigest()==r['sha256'],'trade packaged payload '+r['file'])
   if r['type']==0x6B20C4F3:check(names[r['instance']]==r['name'],'trade CLIP namespace resolves')
 check(len(clips)==4,'adult and child body and object carry all packaged')
 for entry in clips:check(names[entry['instance']]==entry['name'],'NMAP resolves correct age clip name')
 check(clips[0]['instance']^clips[1]['instance']==0x8300000000000000,'native child age key mask')
 check(clips[2]['instance']^clips[3]['instance']==0x8300000000000000,'native child object age key mask')
 factories={};objkeys=[]
 for key,payload in data.items():
  if key[0]!=0xf3a38370:continue
  version,count=struct.unpack_from('<II',payload);check(version==1 and len(payload)==8+16*count,'product map length')
  for n in range(count):
   name,obj=struct.unpack_from('<QQ',payload,8+16*n);check(name not in factories,'unique factory name');check((0x319e4f1d,0,obj)in data,'factory OBJD exists');factories[name]=obj
 for label,asset in manifest['customer_assets'].items():
  objects=asset.get('objects',[asset])
  for obj in objects:
   check(factories[fnv(obj['name'])]==obj['keys']['OBJD'],'customer factory mapping '+obj['name']);check((0x02dc343f,0,obj['keys']['OBJK'])in data,'customer OBJK exists')
   kind='CustomerBag'if label=='CustomerBag'else 'BusinessAward';klass='Sims3.Gameplay.Objects.ElanvrBusiness.'+kind;payload=data[(0x02dc343f,0,obj['keys']['OBJK'])];check(klass.encode('utf8')in payload or klass.encode('utf-16-le')in payload,'customer object script class')
  for r in asset['resources']:check(hashlib.sha256(data[(r['type'],r['group'],r['instance'])]).hexdigest()==r['sha256'],'asset payload '+r['file'])
 for obj in manifest['trade_objects']['objects']:
  if 'keys'not in obj:continue
  check(factories[fnv(obj['name'])]==obj['keys']['OBJD'],'temporary prop factory '+obj['name']);payload=data[(0x02dc343f,0,obj['keys']['OBJK'])];klass='Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp';check(klass.encode('utf8')in payload or klass.encode('utf-16-le')in payload,'temporary prop script class')
 check(len(factories)==17,'seventeen private factories')
 model=manifest['trade_objects']['objects'][0]['model'];check(manifest['exclusive_register']['source_model']==[0x736884f1,0x18000001,model],'exclusive register references original converted render proxy')
 # Both catalog clones must stay private; the reward keeps its native wall anchoring.
 for directory,label in [('local_ts3_customer_bags','CustomerBag'),('local_ts3_customer_award','BusinessAward')]:
  expected_files={r['file']for r in manifest['customer_assets'][label]['resources']if r['type']==0x319e4f1d}
  inspected=[r['data']for r in (json.loads(line)for line in subprocess.check_output([str(B/'build/object_tools/ObjectCatalogTool.exe'),'inspect',str(B/directory)],text=True).splitlines())if Path(r['file']).name in expected_files]
  check(len(inspected)==len(expected_files),'inspect every packaged customer catalog object')
  for obj in inspected:check(obj['price']==0 and not obj['status']&1,'hidden free runtime object');check(obj['common_name']=='Elanvr.OpenForBusiness.'+label+'.Name','object string key');check(label!='BusinessAward'or obj['wall']==0xcc02,'native wall certificate placement')
 string_count=0
 for key,payload in data.items():
  if key[0]!=0x220557da:continue
  check(payload[:4]==b'STBL','string table magic');count=struct.unpack_from('<I',payload,7)[0];pos=17;strings={}
  for _ in range(count):
   instance,length=struct.unpack_from('<QI',payload,pos);pos+=12;strings[instance]=payload[pos:pos+2*length].decode('utf-16-le');pos+=2*length
  check(pos==len(payload),'string table fully consumed');check(strings.get(fnv('Elanvr.OpenForBusiness.CustomerBag.Name'))=='Bolsa de compras','localized bag name');check(strings.get(fnv('Elanvr.OpenForBusiness.BusinessAward.Name'))=='Premio Â«Lo mejor de lo mejorÂ»','localized reward name');string_count+=1
 check(string_count==3,'fallback and both Spanish string tables')
 with zipfile.ZipFile(out/'Codigo_fuente_y_herramientas.zip')as z:
  check(not any(Path(n).suffix.lower()in('.dll','.exe','.dds','.ttf','.otf')for n in z.namelist()),'source archive excludes dependency and extracted art binaries');check('src/CustomerBehaviour.cs'in z.namelist()and 'tests/customer_windows.tsv'in z.namelist(),'rebuild and differential fixtures included');check(z.testzip()is None,'source archive CRC')
 from verify_trade_object_capabilities import verify as verify_capabilities
 capabilities=verify_capabilities(package=package);checks+=capabilities['assertions']
 report=dict(assertions=checks,resources=len(entries),factories=len(factories),package_sha256=manifest['sha256'],assembly_sha256=manifest['assembly_sha256'],object_animation_capabilities=capabilities,baseline_sha256=baseline_hash,approved_resources_unchanged=preserved,changed_checkout_graphs=changed_graphs,in_game_tested=False)
 (out/'verificacion_paquete.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(report,indent=2))
if __name__=='__main__':main()
