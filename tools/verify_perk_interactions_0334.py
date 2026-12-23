"""Read original resources and execute real production methods at controlled boundaries.

No mock result is labelled native gameplay, routing, rendering or binary-save proof.
"""
from pathlib import Path
import sys,json,hashlib,subprocess,struct,io,re,math
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'research/animations/vendor'),str(B/'build/gmdc_source'),str(B/'tools'),str(B)]
O=Path('D:/TS3_Modding_Build/OFB/perk_interactions_0_33_4');T=O/'tests';CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf8')
def run(args):
 r=subprocess.run(list(map(str,args)),cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace');assert r.returncode==0,r.stdout+r.stderr;return r.stdout
def method(s,name):
 a=s.index(name);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
def runtime():
 T.mkdir(parents=True,exist_ok=True);selfsource=(B/'src/BusinessPerkInteractions.cs').read_text(encoding='utf8');selfsource=selfsource[:selfsource.index(' // Use the game')]+ '\n}\nnamespace Sims3.Gameplay.Utilities{public static class RandomUtil{public static int GetInt(int a,int b){return a;}}}'
 selfpath=T/'PerkSelfProduction.cs';selfpath.write_text(selfsource,encoding='utf8');sources=[B/'tests/PerkInteractionsTests0334.cs',B/'src/BusinessModel.cs',B/'src/BusinessPerkLesson.cs',B/'src/BusinessPerkRallyScene.cs',selfpath]
 exe=T/'PerkInteractions.exe';run([CSC,'/nologo','/out:'+str(exe)]+sources);output=run([exe]);negative=[]
 for name,path,old,new in [('early_award','BusinessModel','ExchangesPerLevel=100','ExchangesPerLevel=1'),('stale_world','BusinessPerkLesson','generation!=Bootstrap.Generation','false'),('foreign_hand','BusinessPerkRallyScene','actor.GetObjectInRightHand()!=null||',''),('endless_rally','BusinessModel','RallyCycles=3','RallyCycles=4'),('unbounded_audience','BusinessModel','RallyRange=5','RallyRange=50')]:
  original=B/'src'/(path+'.cs');text=original.read_text(encoding='utf8');assert old in text;altered=T/(name+'.cs');altered.write_text(text.replace(old,new),encoding='utf8');binary=T/(name+'.exe');run([CSC,'/nologo','/out:'+str(binary)]+[altered if p==original else p for p in sources]);r=subprocess.run([str(binary)],capture_output=True,text=True);assert r.returncode!=0,name;negative.append(name)
 source=(B/'src/CustomerBehaviour.cs').read_text(encoding='utf8');host=T/'DesireProduction.cs';host.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Utilities;namespace Elanvr.OpenForBusiness{public static partial class CustomerBehaviour{'+method(source,'        public static ulong DesiredProduct(')+'}}',encoding='utf8');exe=T/'Desire.exe';run([CSC,'/nologo','/out:'+str(exe),host,B/'tests/PerkDesireTests0334.cs',B/'src/BusinessModel.cs']);desire=run([exe]);text=host.read_text(encoding='utf8');altered=T/'reroll_desire.cs';altered.write_text(text.replace('if(brain.DesiredProduct!=0)return brain.DesiredProduct;',''),encoding='utf8');run([CSC,'/nologo','/out:'+str(T/'reroll_desire.exe'),altered,B/'tests/PerkDesireTests0334.cs',B/'src/BusinessModel.cs']);assert subprocess.run([str(T/'reroll_desire.exe')],capture_output=True).returncode!=0;negative.append('reroll_desire')
 dump(T/'runtime.json',dict(status='PASS',output=output+desire,negative_controls=negative,native_game_executed=False,sources={str(p):sha(p)for p in sources+[host,B/'tests/PerkDesireTests0334.cs',B/'src/CustomerBehaviour.cs']}));print(output+desire)
def assets():
 import numpy as np
 from animation_retarget import Skeleton,source_skeleton,source_pose,unit,rotate,multiply,inverse
 from build_trade_objects import skeleton,D
 from verify_trade_port import verify_mesh
 from dbpf import read_index
 from clip_verify import read_clip
 from s3py.animation import ClipResource
 from s3py.animation.rig import SkeletonRig
 from s3py.helpers import FNV32
 from build_business_animations import rcol_chunks
 from ts2_anim import decode
 m=load(O/'scene/manifest.json');records=m['resources'];keys={(r['type'],r['group'],r['instance'])for r in records};assert len(keys)==len(records)==28;assert not keys&{e[:3]for e in read_index(O/'baseline/Elanvr_OpenForBusiness_TS3.package')}
 for r in records:assert sha(O/'scene'/r['file'])==r['sha256']
 originals=load(O/'research/scene/assets.json');assert all(sha(O/'research/scene'/r['file'])==r['sha256']for r in originals)
 clips={r['instance']:r for r in m['clips']};assert len(clips)==17
 for c in clips.values():
  raw=(O/'scene'/c['file']).read_bytes();p=read_clip(raw);assert p['name']==c['name']and p['frames']==c['frames']and math.isclose(p['dt'],1/30,abs_tol=1e-8)
  for (_,kind),frames in p['curves'].items():
   assert frames[0][0]==0 and frames[-1][0]==p['frames']-1
   if kind==2:assert all(abs(sum(q*q for q in values)-1)<.005 for _,values in frames)
  reader=ClipResource();reader.read(io.BytesIO(raw));expected=[(int(re.search(r'^event=(\d+)',e['text'],re.M)[1]),round(e['time_ms']/1000,3))for e in c['original_events']if e['type']==1005]
  assert [(e.id,round(e.time_code,3))for e in reader.event_table.events]==expected
  if c['source'].startswith('a'):
   original=decode((O/'research/scene'/(c['source']+'_anim.bin')).read_bytes());assert c['duration_ms']==original['duration_ms']
 graphs=[O/'scene'/r['file']for r in records if r['type']==0x02d5df13];assert len(graphs)==3;run([B/'build/object_tools/TradeJazzCheck.exe']+graphs)
 for f in graphs:
  raw=f.read_bytes();parts=rcol_chunks(raw);states={i:struct.unpack_from('<I',raw,p+8)[0]for i,(p,n)in enumerate(parts)if raw[p:p+4]==b'S_St'};start,length=parts[0];root=raw[start:start+length];mark=root.index(struct.pack('<I',0xdeadbeef))+4;assert struct.unpack_from('<I',root,mark)[0]==9
  for p,n in parts:
   if raw[p:p+4]==b'Play':
    flags=struct.unpack_from('<I',raw,p+92)[0];assert flags&0x87==5;assert struct.unpack_from('<Q',raw,p+8)[0]in clips;assert struct.unpack_from('<f',raw,p+108)[0]==0
   elif raw[p:p+4]==b'S_St':
    assert not struct.unpack_from('<I',raw,p+12)[0]&8;count=struct.unpack_from('<I',raw,p+20)[0];targets=[struct.unpack_from('<I',raw,p+24+4*i)[0]&0xfffffff for i in range(count)];assert all(t in states for t in targets)
    if states[next(i for i,(pp,_)in enumerate(parts)if pp==p)]==FNV32.hash('Exit'):assert not targets
  if f.stem=='ElanvrOFBRallyOriginal':
   for cycle in range(1,7):assert FNV32.hash('Loop'+str(cycle))in states.values()
   assert all(m['states']['Loop'+str(n)]==m['states']['Loop'+str(n+3)]for n in range(1,4))
 raw=(O/'scene/Megaphone.dds').read_bytes();h,w=struct.unpack_from('<II',raw,12);count=struct.unpack_from('<I',raw,28)[0];assert raw[84:88]==b'DXT5'and count==int(math.log2(max(w,h)))+1;assert len(raw)==128+sum(max(1,(max(1,w>>n)+3)//4)*max(1,(max(1,h>>n)+3)//4)*16 for n in range(count))
 rig=SkeletonRig();rig.read(io.BytesIO((O/'scene/Megaphone.rig').read_bytes()));assert [b.name for b in rig.bones]==m['object']['bones'];groups=load(O/'scene/Megaphone.json');meshes=[]
 target=Skeleton({b.name:dict(p=np.array(b.position),q=unit(np.array(b.orientation)),parent=b.parent.name if b.parent else None)for b in rig.bones});bind=target.world(target.bind());byhash={FNV32.hash(n):n for n in target.names};mesh_checks=[0]
 def check(ok,why):
  assert ok,why;mesh_checks[0]+=1
 for lod in ['modl','mlod']:
  geometry=json.loads(run([B/'build/object_tools/RestockMeshTool.exe','geometry',O/'scene'/('Megaphone.'+lod)]));assert len(geometry)==len(groups)
  for mesh,group in zip(geometry,groups):
   assert len(mesh['vertices'])==len(group['vertices'])and len(mesh['indices'])==len(group['faces'])*3;used=sorted({j for joints in group['joints']for j in joints});subset=dict(m['object'],palette=[m['object']['palette'][j]for j in used]);verify_mesh(mesh,group,'Megaphone',lod,subset,bind,byhash,check,meshes)
  inspected=json.loads(run([B/'build/object_tools/RestockMeshTool.exe','inspect',O/'scene'/('Megaphone.'+lod)]));assert all(draw['shader']!='DropShadow'or draw['vertices']==draw['faces']==0 for chunk in inspected['chunks']for draw in chunk['meshes'])
 original=load(Path('D:/TS3_Modding_Build/OFB/perk_audit_0_32_5/EP9.json'));rally=next(r for r in original['records']if r['name']=='Interaction - Rally Forth!');assert rally['nodes'][23]['operands'].startswith('01000300000b1907');tuning=next(r for r in original['records']if r['name']=='Rally Forth Tuning')['values'];assert tuning[:7]==[20]*7 and tuning[-1]==5
 from s3py.animation.rig import BoneDelta
 source,_=skeleton(O/'research/scene/accessoryMegaphone_cres.bin');human=source_skeleton('auSkel_controls.cres');grip=human.bones['r_hand_grip'];bond=BoneDelta();bond.read(io.BytesIO((B/'research/animations/afBottomPantsSkinnyLegLowRise_longnormal.bond').read_bytes()));delta=bond.deltas[FNV32.hash('b__R_Hand_slot')];dp=np.array(delta.position);dq=unit(np.array(delta.orientation));contacts=0;max_error=0
 for c in clips.values():
  if not c['source'].startswith('o2'):continue
  parsed=read_clip((O/'scene'/c['file']).read_bytes());anim=decode((O/'research/scene'/(c['source']+'_anim.bin')).read_bytes())
  for frame in range(parsed['frames']):
   pose=target.bind()
   for name,(position,rotation)in list(pose.items()):
    key=FNV32.hash(name)
    if (key,1)in parsed['curves']:position=np.array(parsed['curves'][key,1][frame][1])
    if (key,2)in parsed['curves']:rotation=unit(np.array(parsed['curves'][key,2][frame][1]))
    pose[name]=position,rotation
   actual=target.world(pose);sp,_=source_pose(source,anim,min(frame*1000/30,anim['duration_ms']),False)
   for name,(position,rotation)in source.world(sp).items():
    ap,aq=actual[name];expected=grip['p']+rotate(grip['q'],position);error=float(np.linalg.norm(dp+rotate(dq,ap)-expected));max_error=max(max_error,error);assert error<.002
    eq=unit(multiply(multiply(grip['q'],rotation),inverse(D)));assert abs(float(np.dot(unit(multiply(dq,aq)),eq)))>.99999;contacts+=1
 dump(T/'assets.json',dict(status='PASS',resources=28,clips=17,graphs=3,mesh_assertions=mesh_checks[0],mesh_lods=meshes,prop_bone_frame_contacts=contacts,max_prop_contact_error_m=max_error,original_rally_loop_node=rally['nodes'][23],original_rally_tuning=tuning,native_game_executed=False,limits=m['limitations']));print('PASS:28 private resources;17 packed clips, original events, finite graphs, native Jazz readback, both mesh LODs, native binds, every prop frame and DDS mip chain.')
def regressions():
 source=(B/'tools/verify_perks_bags_0332.py').read_text(encoding='utf8').replace('D:/TS3_Modding_Build/OFB/perks_bags_0_33_2',O.as_posix());scope={'__name__':'boundary','__file__':str(B/'tools/verify_perks_bags_0332.py')};exec(compile(source,scope['__file__'],'exec'),scope);print(scope['flow']());print(scope['cleanup']());scope['perks']()
 source=(B/'tools/verify_social_sync_0333.py').read_text(encoding='utf8');scope={'__name__':'boundary','__file__':str(B/'tools/verify_social_sync_0333.py')};exec(compile(source,scope['__file__'],'exec'),scope);outputs={}
 for name,p in [('production',B/'src/BusinessSocial.cs'),('rejected_0332',Path('D:/TS3_Modding_Build/OFB/social_sync_0_33_3/baseline/src/BusinessSocial.cs'))]:
  path=T/(name+'_sales.cs');path.write_text(scope['host'](p.read_text(encoding='utf8')),encoding='utf8');exe=path.with_suffix('.exe');run([CSC,'/nologo','/out:'+str(exe),B/'tests/SalesRetestTests0333.cs',path]);r=subprocess.run([str(exe)],capture_output=True,text=True);assert (r.returncode==0)==(name=='production');outputs[name]=dict(exit_code=r.returncode,output=r.stdout,stderr=r.stderr)
 dump(T/'sales.json',dict(status='PASS',runs=outputs,native_game_executed=False))
def localization():
 from build_localization_stbl_0300 import read_table
 from dbpf import read_index,read_resource
 m=load(O/'localization_manifest.json');assert len(m['resources'])==23 and len(m['messages'])==13;base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';old={e[:3]:e for e in read_index(base)};catalog=load(B/'resources/localization/catalog.json');bycode={l['stbl']:l for l in catalog['locales']}
 allowed={int(r['key'],16)for r in m['messages']}
 for r in m['resources']:
  path=O/r['file'];assert sha(path)==r['sha256'];rows=read_table(path.read_bytes());before=read_table(read_resource(base,old[r['type'],r['group'],r['instance']]));locale=bycode[r['instance']>>56]['locale'];assert all(rows[k]==v for k,v in before.items()if k not in allowed)
  for message in m['messages']:assert rows[int(message['key'],16)]==message['values'][locale]
 old=(O/'baseline/src/OFBLocalization.cs').read_text(encoding='utf8').split('  private static ulong Key(')[0];current=(B/'src/OFBLocalization.cs').read_text(encoding='utf8').split('  private static ulong Key(')[0];assert current==old
 dump(T/'localization.json',dict(status='PASS',locales=23,original_captions=13,greek='authored',safe_numeric_runtime_unchanged=True));print('PASS:23 locale tables; original captions and numeric localization runtime preserved.')
def main():
 T.mkdir(parents=True,exist_ok=True);runtime();assets();localization();regressions();reports=[T/(n+'.json')for n in ['runtime','assets','localization','flow','cleanup','sales']]+[T/'perks_runtime/verification.json'];dump(T/'focused_verification.json',dict(status='PASS',reports={str(p):sha(p)for p in reports},native_game_executed=False))
if __name__=='__main__':main()
