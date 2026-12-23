"""Check complete LOD chains and native selection sentinels; inspect production IL."""
from pathlib import Path
import sys,json,struct,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from prepare_shadow_lods_0310 import O,lods,sha
from verify_shadows_0309 import read,u32,meshes,block
from dbpf import read_index,read_resource
MAX=struct.unpack('<f',bytes.fromhex('ffff7f7f'))[0]
def chain(raw,keys):
 r=read(raw);ls=lods(raw);assert [l['id']for l in ls]==[0,1,0x10000,0x10001]
 for j,l in enumerate(ls[2:]):
  assert l['minimum']==l['maximum']==MAX,'Non-native shadow LOD selection range'
  assert l['reference']>>28==3
  instance,type,group=r['refs'][(l['reference']&0xfffffff)-1];assert type==0x01d10f34 and group==0x18010000+j
  assert (type,group,instance)in keys
 high=ls[0];instance,type,group=r['refs'][(high['reference']&0xfffffff)-1];assert type==0x01d10f34 and group==0x18000000 and(type,group,instance)in keys
 return ls
def main():
 native=json.loads((O/'research/native_lod_contract.json').read_text(encoding='utf8'));assert native['native_models']==56 and native['native_shadow_entries']==80
 for row in native['sources']:
  assert sha(row['file'])==row['sha256'];assert all(l['minimum']==l['maximum']==MAX for l in lods(Path(row['file']).read_bytes())if l['id']>=0x10000)
 m=json.loads((O/'assets_manifest.json').read_text(encoding='utf8'));lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));keys={(r['type'],r['group'],r['instance'])for r in lock['resources']};assert len(m['resources'])==245
 tests=[];negative=0
 for row in m['resources']:
  before=B/row['previous_path'];after=O/row['file'];assert sha(before)==row['previous_sha256']and sha(after)==row['sha256'];old=before.read_bytes();new=after.read_bytes();expected=bytearray(old)
  for c in row['changes']:
   at=c['offset'];assert struct.unpack_from('<ff',old,at)==tuple(c['old_range']);struct.pack_into('<ff',expected,at,MAX,MAX)
  assert new==expected and len(new)==len(old)
  ls=chain(new,keys)
  # Nothing except the native LOD range floats may change inside MODL or its RCOL.
  x=read(old);y=read(new);assert x['keys']==y['keys']and x['refs']==y['refs']
  for a,b in zip(x['chunks'],y['chunks']):
   if a[:4]!=b'MODL':assert a==b
  if not negative:
   try:chain(old,keys)
   except AssertionError:negative+=1
   bad=bytearray(new);rr=read(new);table=20+16*(len(rr['keys'])+len(rr['refs']));ci=next(i for i,c in enumerate(rr['chunks'])if c[:4]==b'MODL');start=u32(new,table+ci*8);c=rr['chunks'][ci];at=start+len(c)-40;low_ref=u32(c,len(c)-20);struct.pack_into('<I',bad,at,low_ref)
   try:chain(bytes(bad),keys)
   except AssertionError:negative+=1
  # Check the high visible mesh resource too, rather than only embedded medium detail.
  modelid=row['instance'];high=next(r for r in lock['resources']if(r['type'],r['group'],r['instance'])==(0x01d10f34,0x18000000,modelid));p=B/high['path'];assert sha(p)==high['sha256'];rc=read(p.read_bytes());casters=0
  for c in rc['chunks']:
   if c[:4]!=b'MLOD':continue
   for _,mesh in meshes(c):
    if u32(mesh,44)==0:continue
    flags=u32(mesh,24)>>8
    if flags&0x10:casters+=1
  assert casters>0
  tests.append(dict(instance=modelid,lods=[l['id']for l in ls],high_visible_caster_groups=casters))
 assert negative==2
 exe=O/'research/ShadowRuntimeAudit0310.exe';subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/reference:System.Web.Extensions.dll','/out:'+str(exe),str(B/'tools/ShadowRuntimeAudit0310.cs')],check=True)
 refs=B/'infrastructure/references/ts3';reports={}
 for name,dll in [('current',B/'build/Elanvr_OpenForBusiness.dll'),('baseline',Path('D:/TS3_Modding_Build/OFB/shadows_0_30_9/Elanvr_OpenForBusiness.dll'))]:
  r=subprocess.run([str(exe),str(dll),str(refs)],capture_output=True,text=True);assert r.returncode==(0 if name=='current'else 1),(r.stdout,r.stderr);data=json.loads(r.stdout);reports[name]=data;(O/'research'/('runtime_'+name+'.json')).write_text(json.dumps(data,indent=2),encoding='utf8')
 assert reports['current']['world_enabled']==25 and reports['current']['world_disabled']==0 and reports['current']['ui_disabled']==2
 assert reports['baseline']['world_disabled']==22 and reports['baseline']['world_enabled']==0
 # Unchanged LOD0 visible data, shadow meshes and presentation resources are hashed here and read back again after packaging.
 changed={(r['type'],r['group'],r['instance'])for r in m['resources']};unchanged=[r for r in lock['resources']if r['type']in[0x01661233,0x01d10f34]and(r['type'],r['group'],r['instance'])not in changed]
 for r in unchanged:assert sha(B/r['path'])==r['sha256']
 report=dict(status='PASS',models=245,shadow_lod_entries=490,native_models=56,native_shadow_entries=80,high_visible_meshes_checked=245,preserved_model_resources=len(unchanged),negative_controls=3,cases=tests,runtime=reports,inputs={str(p):sha(p)for p in [B/'tools/prepare_shadow_lods_0310.py',B/'tools/build_shadow_lods_0310.py',B/'tools/verify_shadow_lods_0310.py',B/'tools/ShadowRuntimeAudit0310.cs',O/'assets_manifest.json',O/'research/native_lod_contract.json']},native_game_tested=False)
 (O/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps({k:v for k,v in report.items()if k not in ['cases','runtime','inputs']}))
if __name__=='__main__':main()
