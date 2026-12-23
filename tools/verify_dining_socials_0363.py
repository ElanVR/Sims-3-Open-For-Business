"""0.36.3 D1: production RestaurantDiningSocialRules (7F1FCAC0:1023/1031/1048,
approved effects) with negative controls, plus graph inventory against the
D1 additive manifest. Mutants are written only to the stage folder."""
from pathlib import Path
import subprocess,json,sys
B=Path(__file__).resolve().parents[1];S=Path('D:/TS3_Modding_Build/OFB/restaurant_parity_0_36_3/tests_d1');S.mkdir(parents=True,exist_ok=True)
CSC=r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe'
TEST=r'''using System;using Elanvr.OpenForBusiness;
public static class T{static int n;static void Ok(bool c,string m){if(!c)throw new Exception(m);n++;}
static string P(float fx,float fz,float dx,float dz){string p;bool m;return RestaurantDiningSocialRules.Classify(fx,fz,dx,dz,out p,out m)?p+(m?"M":""):"none";}
public static int Main(){
 // Facing +Z: TS3 right is -X (rig b__R_Hand__ at -X).
 Ok(P(0,1,0,1.5f)=="Across","across ahead");Ok(P(0,1,0,3.4f)=="none","across too far");
 Ok(P(0,1,-1,0)=="Side","right side");Ok(P(0,1,1,0)=="SideM","left side mirrored");
 Ok(P(0,1,-.8f,.8f)=="Diag","front-right diagonal");Ok(P(0,1,.8f,.8f)=="DiagM","front-left mirrored");
 Ok(P(0,1,0,-1)=="none","behind");Ok(P(0,1,-2.2f,0)=="none","side too far");
 Ok(P(1,0,0,1)=="Side"&&P(1,0,0,-1)=="SideM","rotated actor facing +X: right is +Z (Cross(forward,Up))");
 Ok(RestaurantDiningSocialRules.NeatValue(true,false)==1000&&RestaurantDiningSocialRules.NeatValue(false,true)==0&&RestaurantDiningSocialRules.NeatValue(false,false)==500,"neat map");
 Ok(RestaurantDiningSocialRules.StealAccepted(56,0,500)&&!RestaurantDiningSocialRules.StealAccepted(56,-10,1000),"steal mood gate");
 Ok(RestaurantDiningSocialRules.StealAccepted(36,0,1000)&&!RestaurantDiningSocialRules.StealAccepted(36,0,500)&&RestaurantDiningSocialRules.StealAccepted(1,0,500)&&!RestaurantDiningSocialRules.StealAccepted(1,0,0)&&!RestaurantDiningSocialRules.StealAccepted(0,50,1000),"steal tree");
 Ok(RestaurantDiningSocialRules.ThrowFoodAccepted(36,0,0)&&!RestaurantDiningSocialRules.ThrowFoodAccepted(36,0,1000)&&RestaurantDiningSocialRules.ThrowFoodAccepted(1,0,0)&&!RestaurantDiningSocialRules.ThrowFoodAccepted(1,0,500)&&RestaurantDiningSocialRules.ThrowFoodAccepted(56,0,1000),"throw food tree");
 Ok(RestaurantDiningSocialRules.SharedRelationship(RestaurantDiningSocialRules.FeedAccept)==8.5f&&RestaurantDiningSocialRules.SharedRelationship(RestaurantDiningSocialRules.FeedReject)==-8f,"feed relationship once");
 Ok(RestaurantDiningSocialRules.SharedRelationship(RestaurantDiningSocialRules.ThrowDrinkEffect)==-13.5f&&RestaurantDiningSocialRules.SharedRelationship(RestaurantDiningSocialRules.StealReject)==-3.5f&&RestaurantDiningSocialRules.SharedRelationship(RestaurantDiningSocialRules.ThrowFoodAccept)==7f,"relationship averages");
 Ok(RestaurantDiningSocialRules.FeedAccept[0]==10&&RestaurantDiningSocialRules.FeedAccept[2]==8&&RestaurantDiningSocialRules.ThrowDrinkEffect[2]==-10,"individual social kept");
 Ok(RestaurantDiningSocialRules.Graph("FeedBite","Diag",true,true,"Reject","")=="ElanvrOFBDineFeedBiteDiagMirrorBarReject","graph name");
 Ok(RestaurantDiningSocialRules.Graph("ThrowFood","Side",false,false,"Accept","CA")=="ElanvrOFBDineThrowFoodSideAcceptCA","graph name ages");
 Ok(RestaurantDiningSocialRules.NiceValue(true,false,false,false)==1000&&RestaurantDiningSocialRules.NiceValue(false,true,false,false)==1000&&RestaurantDiningSocialRules.NiceValue(false,false,true,false)==0&&RestaurantDiningSocialRules.NiceValue(false,false,false,true)==0&&RestaurantDiningSocialRules.NiceValue(false,false,false,false)==500,"nice map");
 // 1028 node tree with one shared liking.
 Ok(!RestaurantDiningSocialRules.ToastAccepted(-10,-10,100,1000),"toast liking gate");
 Ok(RestaurantDiningSocialRules.ToastAccepted(21,21,1,0)&&RestaurantDiningSocialRules.ToastAccepted(21,21,-50,501)&&!RestaurantDiningSocialRules.ToastAccepted(21,21,0,500),"toast liking>20 branch");
 Ok(RestaurantDiningSocialRules.ToastAccepted(0,0,81,801)&&!RestaurantDiningSocialRules.ToastAccepted(0,0,81,800)&&!RestaurantDiningSocialRules.ToastAccepted(20,20,80,1000),"toast low-liking branch");
 Ok(RestaurantDiningSocialRules.ToastAccepted(-20,31,81,801)&&!RestaurantDiningSocialRules.ToastAccepted(-20,31,81,800)&&!RestaurantDiningSocialRules.ToastAccepted(-20,31,80,1000)&&!RestaurantDiningSocialRules.ToastAccepted(-20,30,100,1000)&&RestaurantDiningSocialRules.ToastAccepted(41,15,61,0),"toast original nodes 012/017/024/025");
 Ok(RestaurantDiningSocialRules.SharedRelationship(RestaurantDiningSocialRules.ToastAccept)==6.5f&&RestaurantDiningSocialRules.ObserverRelationship(RestaurantDiningSocialRules.ToastObserverAccept)==3f&&RestaurantDiningSocialRules.ObserverRelationship(RestaurantDiningSocialRules.ToastObserverReject)==-1.5f,"toast effects");
 Ok(RestaurantDiningSocialRules.HoldHandsCandidate(0)==1&&RestaurantDiningSocialRules.HoldHandsCandidate(1)==2&&RestaurantDiningSocialRules.HoldHandsCandidate(2)==3&&RestaurantDiningSocialRules.HoldHandsRepeat(2,2)&&!RestaurantDiningSocialRules.HoldHandsRepeat(1,2)&&RestaurantDiningSocialRules.HoldHandsLoops==4,"hold hands loops");
 Console.WriteLine("DiningSocials0363 "+n+" production rule assertions passed");return 0;}}
'''
def build(name,rules):
 t=S/(name+'_T.cs');t.write_text(TEST,encoding='utf8');exe=S/(name+'.exe')
 p=subprocess.run([CSC,'/nologo','/out:'+str(exe),str(rules),str(t)],capture_output=True)
 if p.returncode:return dict(name=name,compiled=False,log=p.stdout.decode('cp850','replace')[-800:])
 q=subprocess.run([str(exe)],capture_output=True);return dict(name=name,compiled=True,exit=q.returncode,out=(q.stdout+q.stderr).decode('cp850','replace').strip()[-300:])
src=B/'src/RestaurantDiningSocialRules.cs';text=src.read_text(encoding='utf8');res=[build('production',src)]
mut={'no_mirror':('mirror=angle<0;','mirror=false;'),
 'left_is_right':('right=-fz*vx+fx*vz','right=fz*vx-fx*vz'),
 'steal_neat_inverted':('(liking>35?neat>600:liking>0&&neat>400)','(liking>35?neat<600:liking>0&&neat<400)'),
 'steal_falls_through':('(liking>35?neat>600:liking>0&&neat>400)','liking>35&&neat>600||liking>0&&neat>400'),
 'relationship_twice':('return ((e[1]+e[4])+(e[3]+e[5]))/2f;','return ((e[1]+e[4])+(e[3]+e[5]));'),
 'no_mood_gate':('{return mood>-10&&(liking>55||(liking>35?neat>600','{return (liking>55||(liking>35?neat>600'),
 'toast_and_instead_of_or':('if(l1>20)return mood>0||nice>500;','if(l1>20)return mood>0&&nice>500;'),
 'nice_friendly_ignored':('return good||friendly?1000','return good?1000'),
 'hold_hands_repeat_allowed':('return candidate==previous;','return false;')}
for k,(a,b) in mut.items():
 if text.count(a)!=1:raise SystemExit('mutant anchor missing '+k)
 m=S/('mutant_'+k+'.cs');m.write_text(text.replace(a,b),encoding='utf8');res.append(build('mutant_'+k,m))
ok=res[0].get('exit')==0 and all(r.get('compiled') and r.get('exit')!=0 for r in res[1:])
# Every graph the runtime can request for the five food socials must exist.
man=B/'local_ts3_dining_socials_0363/manifest.json';inventory={}
if man.exists():
 names={r.get('name')for r in json.loads(man.read_text())['resources']if r['type']==0x02d5df13}
 want=[]
 for pos,mirs,bars in [('Across',[False],[False]),('Diag',[False,True],[False,True]),('Side',[False,True],[False,True])]:
  for mir in mirs:
   for bar in bars:
    tag=pos+('Mirror'if mir else'')+('Bar'if bar else'')
    for s in ['BlowKiss','FeedBite','StealBite']:
     for r in ['Accept','Reject']:want.append('ElanvrOFBDine'+s+tag+r)
    want.append('ElanvrOFBDineThrowDrink'+tag)
    for ages in ['','AC','CA','CC']:
     for r in ['Accept','Reject']:want.append('ElanvrOFBDineThrowFood'+tag+r+ages)
    if not bar:
     for r in ['Accept','Reject']:
      want.append('ElanvrOFBDineHoldHands'+tag+r);want.append('ElanvrOFBDinePropose'+tag+r)
      for l in (1,2,3):want.append('ElanvrOFBDineToast'+tag+r+'L%d'%l)
 for mir in ['','Mirror']:
  for s_ in ['Cuddle','LoveTalk','HotSmooch']:
   for r in ['Accept','Reject']:want.append('ElanvrOFBDine'+s_+'Side'+mir+r)
 missing=[w for w in want if w not in names];inventory=dict(expected=len(want),present=len(want)-len(missing),missing=missing)
 ok=ok and not missing
else:ok=False;inventory=dict(error='manifest missing')
(S/'d1_results.json').write_text(json.dumps(dict(passed=ok,results=res,graph_inventory=inventory),indent=2),encoding='utf8')
for r in res:print(r['name'],'PASS' if r is res[0] and r.get('exit')==0 else ('REJECTED' if r.get('exit') else 'NOT REJECTED'),r.get('out','')[:140].replace('\n',' '))
print('graph inventory',{k:(v if k!='missing' else v[:8]) for k,v in inventory.items()})
sys.exit(0 if ok else 1)
