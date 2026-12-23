"""0.36.3: production RestaurantRules (206C/2037/2057/BCON1000) with negative controls.
Compiles the CANONICAL src/RestaurantRules.cs; mutants are written only to the stage."""
from pathlib import Path
import subprocess,json,sys
B=Path(__file__).resolve().parents[1];S=Path('D:/TS3_Modding_Build/OFB/restaurant_parity_0_36_3/tests_wait');S.mkdir(parents=True,exist_ok=True)
CSC=r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe'
TEST=r'''using System;using Elanvr.OpenForBusiness;
public static class T{static int n;static void Ok(bool c,string m){if(!c)throw new Exception(m);n++;}
public static int Main(){
 int[] lv={10,10,10,10,7,7,7,3,3,3,1};for(int i=0;i<=10;i++)Ok(RestaurantRules.ChefLoopCount(i)==lv[i],"chef loops level "+i);
 Ok(RestaurantRules.ChefLoopCount(-3)==10&&RestaurantRules.ChefLoopCount(25)==1,"chef clamp");
 Ok(RestaurantRules.MenuReadLoops(0)==1&&RestaurantRules.MenuReadLoops(1)==1&&RestaurantRules.MenuReadLoops(2)==2&&RestaurantRules.MenuReadLoops(3)==3&&RestaurantRules.MenuReadLoops(7)==3&&RestaurantRules.MenuReadLoops(8)==1,"menu loops 1,1,2,3");
 Ok(RestaurantRules.GlassVariant(true,false)==1&&RestaurantRules.GlassVariant(true,true)==1&&RestaurantRules.GlassVariant(false,true)==2&&RestaurantRules.GlassVariant(false,false)==3,"glass variants");
 int reads=0;Ok(RestaurantRules.SmallLoop(ref reads,0)==RestaurantRules.SmallLoopAction.Menu&&reads==1,"forced first read even on talk roll");
 Ok(RestaurantRules.SmallLoop(ref reads,45)==RestaurantRules.SmallLoopAction.Conversation&&reads==1,"45 talks");
 Ok(RestaurantRules.SmallLoop(ref reads,46)==RestaurantRules.SmallLoopAction.Water&&RestaurantRules.SmallLoop(ref reads,90)==RestaurantRules.SmallLoopAction.Water&&reads==1,"46..90 water");
 Ok(RestaurantRules.SmallLoop(ref reads,91)==RestaurantRules.SmallLoopAction.Menu&&reads==2,"second read");
 Ok(RestaurantRules.SmallLoop(ref reads,99)==RestaurantRules.SmallLoopAction.Menu&&reads==3,"third read");
 Ok(RestaurantRules.SmallLoop(ref reads,95)==RestaurantRules.SmallLoopAction.Water&&RestaurantRules.SmallLoop(ref reads,91)==RestaurantRules.SmallLoopAction.Water,"max three reads then water");
 int menus=0,talk=0,water=0;for(int r=0;r<100;r++){int k=1;var a=RestaurantRules.SmallLoop(ref k,r);if(a==RestaurantRules.SmallLoopAction.Menu)menus++;else if(a==RestaurantRules.SmallLoopAction.Conversation)talk++;else water++;}
 Ok(talk==46&&water==45&&menus==9,"distribution 46/45/9 got "+talk+"/"+water+"/"+menus);
 bool threw=false;try{int k=1;RestaurantRules.SmallLoop(ref k,100);}catch(ArgumentOutOfRangeException){threw=true;}Ok(threw,"roll range");
 Console.WriteLine("WaitCook0363 "+n+" production rule assertions passed");return 0;}}
'''
def build(name,rules):
 t=S/(name+'_T.cs');t.write_text(TEST,encoding='utf8');exe=S/(name+'.exe')
 p=subprocess.run([CSC,'/nologo','/out:'+str(exe),str(rules),str(t)],capture_output=True)
 if p.returncode:return dict(name=name,compiled=False,log=p.stdout.decode('cp850','replace')[-800:])
 q=subprocess.run([str(exe)],capture_output=True);return dict(name=name,compiled=True,exit=q.returncode,out=(q.stdout+q.stderr).decode('cp850','replace').strip()[-400:])
src=B/'src/RestaurantRules.cs';text=src.read_text(encoding='utf8');res=[build('production',src)]
mut={'chef_skill_div3':('points/333','Math.Max(0,Math.Min(10,cookingLevel))/3'),
 'menu_zero_loops':('return Math.Max(1,value);','return value;'),
 'four_reads':('menuReads<=MaximumMenuReads','menuReads<=MaximumMenuReads+1'),
 'water_first':('if(menuReads<1){menuReads=1;return SmallLoopAction.Menu;}','if(menuReads<1){menuReads=1;return SmallLoopAction.Water;}'),
 'glass_even':('return firstCoin?1:secondCoin?2:3;','return firstCoin?(secondCoin?1:2):3;')}
for k,(a,b) in mut.items():
 if text.count(a)!=1:raise SystemExit('mutant anchor missing '+k)
 m=S/('mutant_'+k+'.cs');m.write_text(text.replace(a,b),encoding='utf8');res.append(build('mutant_'+k,m))
ok=res[0].get('exit')==0 and all(r.get('compiled') and r.get('exit')!=0 for r in res[1:])
(S/'wait_cook_results.json').write_text(json.dumps(dict(passed=ok,results=res),indent=2),encoding='utf8')
for r in res:print(r['name'],'PASS' if r is res[0] and r.get('exit')==0 else ('REJECTED' if r.get('exit') else 'NOT REJECTED'),r.get('out','')[:160])
sys.exit(0 if ok else 1)
