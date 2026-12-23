"""0.36.10 on the EXACT 0.36.9 package: seated scenes close with their own
put-away clip, standing pairs never bind a seated Sim, and four CLIPs lose a
long-way-around hand spin, and the five chef simmer CLIPs stand upright
(knees no longer forward into the TS3 stove).

Replaces the DLL (tools: compile.py + 59-suite gate), the four CLIPs from
build/motion_0370 (tools/fix_rotation_spins_0370.py) and the five simmer CLIPs
from build/simmer_0370/straight (0.34 re-conversion + legacy hands +
tools/straighten_simmer_legs_0370.py) with the same instances, events, actor
and frame counts. Every other resource stays byte-identical.
One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,io,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
from dbpf import read_resource
S=Path('D:/TS3_Modding_Build/OFB/restaurant_scenes_0_36_10');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.10')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.9/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='656ef37077e33baae1f5ecaba2f9318b852674aeb4052e2fc5dfeb71d17e3ca7'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/restaurant/logic/RestaurantServiceScenes.cs','modules/restaurant/logic/RestaurantPeers.cs','modules/shared/socials/OriginalBusinessSocial.cs'}
ASSETS=B/'local_ts3_restaurant_motion_0370';PREV=B/'local_ts3_restaurant_motion_0369';CLIP=0x6b20c4f3
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def assets():
 ASSETS.mkdir(exist_ok=True);prev={r['file']:r for r in read(PREV/'manifest.json')['resources']};ver={r['name']:r for r in read(B/'build/motion_0370/verify.json')};res=[]
 for r in read(B/'build/motion_0370/spins.json'):
  if not r['changed']:continue
  f=r['name']+'.clip';src=B/'build/motion_0370'/f;dst=ASSETS/f;shutil.copy2(src,dst);p=prev[f];v=ver[r['name']]
  res.append(dict(type=CLIP,group=0,instance=p['instance'],name=p['name'],file=f,sha256=sha(dst),replaces_sha256=p['sha256'],spins_removed=r['spins'],verify=v))
 assert len(res)==4
 m3=read(B/'local_ts3_restaurant_parity_0363/manifest.json');par={r['file']:r for r in m3['clips'] if r.get('file','').startswith('a_elanvrOFB_stove_simmer_')};st={r['name']:r for r in read(B/'build/simmer_0370/straight/straightened.json')}
 assert len(par)==5
 for f,p in sorted(par.items()):
  src=B/'build/simmer_0370/straight'/f;dst=ASSETS/f;shutil.copy2(src,dst)
  res.append(dict(type=CLIP,group=0,instance=p['instance'],name=p['name'],file=f,sha256=sha(dst),replaces_sha256=sha(B/'local_ts3_restaurant_parity_0363'/f),straighten=st[p['name']]))
 dump(ASSETS/'manifest.json',dict(version='0.36.10',purpose='Remove long-way-around hand/forearm spins (podium menu, upscale serve, cook v3); chef simmer standing upright with the same hands and feet.',resources=res,builder=['tools/fix_rotation_spins_0370.py','tools/reconvert_restaurant_scenes_0367.py','tools/restore_hand_orientation_0369.py','tools/straighten_simmer_legs_0370.py'],in_game_tested=False))
 return res
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.10.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 from s3py.animation import ClipResource
 def ev(b):
  c=ClipResource();c.read(io.BytesIO(b));return sorted((e.id,round(e.time_code,3))for e in c.event_table.events),c.actor_name,c.clip.max_frame_count
 res=assets();extra={}
 for r in res:
  key=next(k for k in original if k[0]==CLIP and k[2]==r['instance'])
  installed=read_resource(BASE,original[key]);assert hashlib.sha256(installed).hexdigest()==r['replaces_sha256'],r['name']
  raw=(ASSETS/r['file']).read_bytes();assert ev(raw)==ev(installed),('event/actor/frames contract',r['name']);extra[key]=raw
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base={k:e for k,e in original.items()if k not in extra}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.10',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.10.0',resources=count,replaced_resources=len(extra)+1,added_resources=0,
  unchanged_previous_resources=len(original)-len(extra)-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  replaced_clips=[dict(name=r['name'],instance=r['instance'],sha256=r['sha256'],replaces_sha256=r['replaces_sha256'],spins_removed=r.get('spins_removed'),straighten=r.get('straighten'))for r in res],
  limits=['The T-pose root cause is not confirmed by a log; the scene changes are defensive and traced (SEATED_GRACEFUL_END, SCENE_RESET_BEFORE_EXIT, *_SKIPPED_SEATED).','Clips verified on bones and TS3-mesh renders; in-game validation pending.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/RESTAURANTE_ANIMACIONES_0_36_10.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 pv=R/'previews';pv.mkdir(exist_ok=True)
 for f in [B/'previews/carta_podio_mano_0370.png',B/'previews/simmer_legs_fix_0370.png']:
  if f.exists():shutil.copy2(f,pv/f.name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL +',len(extra),'CLIP replaced; every other resource byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
