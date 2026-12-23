"""0.36.25 targeted check: the production wage-level code against the original TS2 tuning.

Compiles the real src/BusinessModel.cs, src/BusinessPresentation.cs and
src/OFBLocalization.cs (StringTable stubbed) into a small probe and compares:
- WagePercents with BCON 7FD46CD0:015F "Business - Wage Level Percents" (EP3);
- WageFor(fair,level) with "Change Wage" 7FC66A2C:1004: fair*pct/100, integer;
- WageLevel(wage,fair) with "Update Wage Levels" 7FC67B8C:1008: highest level
  whose percent wage*100/fair reaches pct[level], otherwise 0;
- the seven wage names with TS2 STR# 0xDC[8..14] (Spanish source text);
- the layout, 7 TS2 faces and localization manifest built for 0.36.25.
Writes D:/TS3_Modding_Build/OFB/wage_panel_0_36_25/wage_panel_results.json.
"""
from pathlib import Path
import sys,json,subprocess,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from ts2_reader import Package,constants
S=Path('D:/TS3_Modding_Build/OFB/wage_panel_0_36_25');CSC=r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe'
EP3='D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP3/TSData/Res/Objects/objects.package'
PROBE=r'''
using System;using Elanvr.OpenForBusiness;
namespace Sims3.SimIFace{public static class StringTable{public static string GetLocalizedString(ulong key){return null;}}}
public static class Probe{public static void Main(){
 Console.WriteLine(string.Join(",",Array.ConvertAll(BusinessPresentation.WagePercents,delegate(int x){return x.ToString();})));
 Console.WriteLine(string.Join("|",BusinessPresentation.WageNames));
 for(int fair=0;fair<=300;fair++){System.Text.StringBuilder s=new System.Text.StringBuilder();s.Append(fair);
  for(int level=0;level<7;level++)s.Append(' ').Append(BusinessPresentation.WageFor(fair,level));
  for(int wage=0;wage<=600;wage++)s.Append(' ').Append(BusinessPresentation.WageLevel(wage,fair));Console.WriteLine(s.ToString());}
}}
'''
def main():
 checks=[];ok=lambda name,cond:checks.append(dict(check=name,passed=bool(cond)))
 p=Package(EP3);e=next(e for e in p.entries if e[0]==0x42434F4E and e[1]==0x7fd46cd0 and e[2]==0x015F);bcon=constants(p.read(e));pct=bcon['values'][:7]
 ok('BCON 015F is Wage Level Percents [25..175]','Wage Level Percents'in bcon['name']and pct==[25,50,75,100,125,150,175])
 out=B/'build/WagePanelProbe03625';out.mkdir(parents=True,exist_ok=True);probe=out/'Probe.cs';probe.write_text(PROBE,encoding='utf8');exe=out/'WagePanelProbe.exe'
 r=subprocess.run([CSC,'/nologo','/target:exe','/out:'+str(exe),str(probe)]+[str(B/'src'/n)for n in['BusinessModel.cs','BusinessPresentation.cs','OFBLocalization.cs']],capture_output=True,text=True)
 if r.returncode:raise SystemExit(r.stdout+r.stderr)
 lines=subprocess.run([str(exe)],capture_output=True,text=True,check=True).stdout.splitlines()
 ok('WagePercents equal TS2 BCON',[int(x)for x in lines[0].split(',')]==pct)
 ok('wage names are TS2 STR# 0xDC[8..14] (es)',lines[1].split('|')==['Absurdamente mal pagado','Muy mal pagado','Mal pagado','Salario justo','Salario excesivo','Salario muy excesivo','Salario absurdamente excesivo'])
 bad_for=bad_level=0
 for row in lines[2:]:
  v=[int(x)for x in row.split()];fair=v[0];fors=v[1:8];levels=v[8:]
  for level in range(7):
   want=max(1,min(1000,fair*pct[level]//100))
   if fors[level]!=want:bad_for+=1
  for wage,got in enumerate(levels):
   if fair<=0:want=3
   else:
    percent=wage*100//fair;want=next((n for n in range(6,0,-1)if percent>=pct[n]),0)
   if got!=want:bad_level+=1
 ok('WageFor = fair*pct/100 (Change Wage) for fair 0..300',bad_for==0)
 ok('WageLevel = Update Wage Levels for fair 0..300, wage 0..600',bad_level==0)
 ok('fair wage keeps the fair level (100% -> level 3) for TS2 fair wages 15..300',all(int(r.split()[8+int(r.split()[4])])==3 for r in lines[2+15:]))
 ui=json.loads((S/'ui_manifest.json').read_text(encoding='utf8'));faces=[r for r in ui['resources']if r.get('source_image')in(0xabba2595,0xabba2591,0xabba2588,0xabba2585,0xabba2582,0xabba2578,0xabba2575)]
 ok('seven TS2 wage faces from the TS2 Wage Panel',len(faces)==7 and ui['faces']==['abba2595','abba2591','abba2588','abba2585','abba2582','abba2578','abba2575'])
 ok('WagePanel layout present',any(r.get('name')=='Elanvr.OpenForBusiness.WagePanel'for r in ui['resources']))
 loc=json.loads((S/'localization_manifest.json').read_text(encoding='utf8'))
 ok('14 localized messages in 23 tables',len(loc['messages'])==14 and len(loc['resources'])==23 and all(len(m['values'])==23 for m in loc['messages']))
 code=(B/'src/EmployeeOrder.cs').read_text(encoding='utf8')
 ok('Change Wage uses the TS2 panel, not a numeric text box','WageDialog.Show(Actor,Target,b,e)'in code and 'StringInputDialog'not in code)
 result=dict(version='0.36.25',passed=all(c['passed']for c in checks),checks=checks,probe_sha256=hashlib.sha256(exe.read_bytes()).hexdigest(),native_game_executed=False)
 (S/'wage_panel_results.json').write_text(json.dumps(result,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
 for c in checks:print('PASS'if c['passed']else'FAIL',c['check'])
 print('RESULT',result['passed'])
 return 0 if result['passed']else 1
if __name__=='__main__':raise SystemExit(main())
