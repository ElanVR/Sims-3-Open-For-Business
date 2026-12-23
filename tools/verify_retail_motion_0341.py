"""Actual production source at simulated native boundaries; no render claim."""
from pathlib import Path
import sys,json,hashlib,subprocess,re
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/retail_motion_recovery_0_34_1');T=O/'tests';CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dump(p,v):p.write_text(json.dumps(v,indent=2),encoding='utf8')
def run(args,expected=True):
 r=subprocess.run(list(map(str,args)),capture_output=True,text=True,encoding='utf8',errors='replace');result=dict(exit_code=r.returncode,stdout=r.stdout,stderr=r.stderr)
 if expected:assert r.returncode==0,result
 return result
def exe(label,paths,game=False):
 p=T/(label+'.exe');run([CSC,'/nologo',*(['/define:GAME']if game else []),'/out:'+str(p),*paths]);return p
def main():
 social=B/'modules/shared/socials/OriginalBusinessSocial.cs';protocol=B/'tests/BusinessSceneProtocol0340.cs'
 result=run([exe('social_protocol',[social,protocol])]);mutants=[]
 for name,old,new in [('old_cancel_guard','if(!OriginalCanBegin(generation))','if(!OriginalLive(generation))'),('double_finish','FinishLinkedInteraction();WaitForSyncComplete();','FinishLinkedInteraction();FinishLinkedInteraction();WaitForSyncComplete();')]:
  s=social.read_text(encoding='utf8');assert old in s;p=T/(name+'.cs');p.write_text(s.replace(old,new),encoding='utf8');bad=run([exe(name,[p,protocol])],False);assert bad['exit_code']!=0;mutants.append(dict(name=name,rejected=True,result=bad))
 dump(T/'social_protocol.json',dict(status='PASS',result=result,negative_controls=mutants,native_game_executed=False))
 paths=[B/'tests/BusinessBodyLayerTests0341.cs',B/'modules/shared/socials/BusinessSoloScene.cs',B/'modules/shared/socials/BusinessAnimationHandoff.cs',B/'modules/shared/objects/shopping_bag/scripts/ShoppingBagPosture.cs'];result=run([exe('body_layers',paths,True)]);mutants=[]
 for name,index,old,new in [('unsafe_body_bridge',1,'driver.UseActorBridgeOrigins=false;','driver.UseActorBridgeOrigins=true;'),('wrong_height_axis',1,'obj.Position.y-actor.Position.y','obj.Position.z-actor.Position.z'),('skip_bag_idle',2,'if(!(actor.Posture is ShoppingBagPosture))return true;','return true;')]:
  source=paths[index].read_text(encoding='utf8');assert old in source;p=T/(name+'.cs');p.write_text(source.replace(old,new),encoding='utf8');changed=list(paths);changed[index]=p;bad=run([exe(name,changed,True)],False);assert bad['exit_code']!=0,name;mutants.append(dict(name=name,rejected=True,result=bad))
 dump(T/'body_layers.json',dict(status='PASS',result=result,negative_controls=mutants,native_game_executed=False))
 baseline=json.loads((O/'baseline/compile_manifest.json').read_text());current=json.loads((B/'build/compile_manifest.json').read_text());assert current['version']=='0.34.1.0'and len(current['sources'])==217
 assert all(sha(B/p)==h for p,h in current['sources'].items())
 for n in ['EmployeeHire.cs','BusinessPerkRallyScene.cs','OFBLocalization.cs']:
  key='src\\'+n;assert current['sources'][key]==baseline['sources'][key]
 # All repaired UI tokens are restored from the last working UTF8 source; no
 # new text or STBL keys. The localizer itself remains untouched.
 repairs=json.loads((O/'research/encoding_repairs.json').read_text(encoding='utf8'));assert repairs
 known={s for p in Path('D:/TS3_Modding_Build/OFB/business_scenes_0_34_0/baseline/src').glob('*.cs')for s in re.findall(r'"(?:\\.|[^"\\])*"',p.read_text(encoding='utf8'))}
 for row in repairs:
  source=(B/row['file']).read_text(encoding='utf8')
  for item in row['literals']:assert item['after']in known and item['after']in source and item['before']not in source
 dump(T/'localization_preservation.json',dict(status='PASS',restored_tokens=sum(len(r['literals'])for r in repairs),unchanged_numeric_localizer=True,native_game_executed=False))
 reports={str(T/n):sha(T/n)for n in ['social_protocol.json','body_layers.json','localization_preservation.json']};dump(T/'focused_verification.json',dict(status='PASS',version='0.34.1',assembly_sha256=current['assembly_sha256'],sources=current['sources'],reports=reports,native_game_executed=False));print('PASS: cancellation handoff, isolated body/base idle/carry, vertical height, UTF8 keys; 5 negative controls rejected')
if __name__=='__main__':main()
