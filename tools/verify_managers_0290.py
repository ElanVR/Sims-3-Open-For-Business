"""Exercise production manager model/helper and exact Market.Tick with explicit native boundaries."""
from pathlib import Path
import argparse,hashlib,json,re,subprocess
B=Path(__file__).resolve().parents[1]
CSC=Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def method(source,signature):
 start=source.index(signature);brace=source.index('{',start);depth=0
 for i in range(brace,len(source)):
  if source[i]=='{':depth+=1
  elif source[i]=='}':
   depth-=1
   if depth==0:return source[start:i+1]
 raise AssertionError('unbalanced method '+signature)
def main():
 p=argparse.ArgumentParser();p.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/manager_0_29_0'));a=p.parse_args();out=a.stage/'manager_tests';out.mkdir(parents=True,exist_ok=True)
 model=B/'modules/core/business/BusinessModel.cs';helper=B/'modules/shared/employees/BusinessManagers.cs';market=B/'modules/core/business/Market.cs';pure=B/'tests/ManagerRulesTests.cs';boundary=B/'tests/ManagerRuntimeBoundary.cs';tests=B/'tests/ManagerRuntimeTests.cs';boot=B/'modules/core/lifecycle/Bootstrap.cs';session=B/'modules/core/business/BusinessSession.cs'
 originals={q:q.read_text(encoding='utf-8-sig') for q in (model,helper,market)}
 def run(name,kind,modified=None):
  modified=modified or {};name_dir=out/name;name_dir.mkdir(exist_ok=True);sources=[]
  for path in (model,helper) if kind=='runtime' else (model,):
   text=modified.get(path,originals[path]);dest=name_dir/path.name;dest.write_text(text,encoding='utf8');sources.append(dest)
  if kind=='runtime':
   raw=modified.get(market,originals[market]);tick=method(raw,'public static void Tick()')+method(raw,'public static int FairWage(');dest=name_dir/'MarketTick.cs';dest.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.Utilities;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.Gameplay.Skills;namespace Elanvr.OpenForBusiness{public static partial class Market{'+tick+'}}',encoding='utf8');sources +=[dest,boundary,tests]
  else:sources +=[pure]
  exe=name_dir/(name+'.exe');compile=subprocess.run([str(CSC),'/nologo','/out:'+str(exe)]+[str(q) for q in sources],capture_output=True,text=True)
  if compile.returncode:raise AssertionError('Compilation failed '+name+'\n'+compile.stdout+compile.stderr)
  return subprocess.run([str(exe)],capture_output=True,text=True)
 reports={}
 for kind in ('rules','runtime'):
  r=run(kind,kind);assert r.returncode==0,r.stdout+r.stderr;reports[kind]={'output':r.stdout+r.stderr,'status':'PASS'};print(r.stdout.strip())
 mutations=[
  ('retail_has_waiters','runtime',helper,'if(RestaurantFlow.Podium(b)==null)return 0;',''),
  ('home_promotion_enabled','runtime',helper,'&&Registry.Lot(b).IsCommunityLot',''),
  ('badge_requirement_loosened','rules',model,'return total>=5;','return total>=4;'),
  ('legacy_duty_not_migrated','rules',model,'ManagerMindStore=true;Job=StaffJob.Sales;','ManagerMindStore=true;'),
  ('original_cashier_priority_lost','rules',model,'new int[]{1,465,500}','new int[]{1,465,1}'),
  ('promotion_erases_duty','runtime',helper,'e.Manager=true;b.RemoteManagement=true;','e.Manager=true;e.Job=StaffJob.Cashier;b.RemoteManagement=true;'),
  ('break_blocks_assigned_rank','runtime',helper,'if(IsManager(e)&&Employed(e))return true;','if(IsManager(e)&&!e.OnBreak&&Employed(e))return true;'),
  ('reservation_guard_lost','runtime',helper,'Reserved(session,e.SimId))continue;','false)continue;'),
  ('scan_throttle_lost','runtime',helper,'now-b.LastManagerScan<ManagerRules.ScanMinutes','false'),
  ('native_cleanable_ignored','runtime',helper,'if(abandoned||cleanable)dirty++;','if(abandoned)dirty++;'),
  ('manager_attendance_bypass_lost','runtime',market,'if(!present&&!manager) {','if(!present) {'),
 ]
 negatives=[]
 for name,kind,path,before,after in mutations:
  assert before in originals[path],name+' anchor missing';text=originals[path].replace(before,after);r=run(name,kind,{path:text});assert r.returncode!=0,'negative control unexpectedly passed: '+name;negatives.append({'name':name,'rejected':True,'output':r.stdout+r.stderr});print('rejected',name)
 # Source integration checks are kept distinct from executed behavior.
 text=originals[market];recover=method(text,'public static void Recover()');assert 'BusinessManagers.Migrate(b);b.LastManagerScan=-1;' in recover
 assert '[assembly:PersistableStatic]' in boot.read_text(encoding='utf8')
 assert 'BusinessManagers.Tick(this,now)' in session.read_text(encoding='utf8'), 'session must invoke scheduler before task dispatch'
 report={'status':'PASS','version':'0.29.0','pure_rules':reports['rules'],'runtime':reports['runtime'],'negative_controls':negatives,'source_checks':{'Recover_invokes_migration_and_invalidates_scan':True,'assembly_static_persistence_marker_retained':True,'session_invokes_manager_scheduler':True},'inputs':{str(q):sha(q) for q in (model,helper,market,pure,boundary,tests,boot,session,Path(__file__))},'native_game_executed':False,'scope':'BusinessModel.cs compiled unchanged without GAME; BusinessManagers.cs compiled unchanged; exact Market.Tick body extracted by balanced braces. Queueing, sessions, world identity, property ownership, SimDescriptions, motives, cleanable states and native objects use explicit doubles. Market closure/dismissal/session endpoints are counters; complete real EmployeeDuty, task execution, routing, animations and native save serializer do not execute. XML roundtrip verifies public field survival only. Recover and session scheduler links are source checks, not load execution.'}
 original_audit=a.stage/'research/original_manager_audit.json'
 if original_audit.exists():report['original_evidence']={'path':str(original_audit),'sha256':sha(original_audit)}
 (a.stage/'managers_verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8');print('manager production rules/helper/Market.Tick PASS; '+str(len(negatives))+' behavior-negative controls rejected')
if __name__=='__main__':main()
