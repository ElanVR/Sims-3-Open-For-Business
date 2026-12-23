"""Native managed owner-request replay. Does not execute the C++ scheduler."""
from pathlib import Path
import hashlib,json,re,subprocess
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/salon_staff_0_28_10')
T=O/'dispatch_tests';T.mkdir(exist_ok=True)
CSC=Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def run(args):
 r=subprocess.run(list(map(str,args)),cwd=B,capture_output=True,text=True)
 assert r.returncode==0,r.stdout+r.stderr
 return r.stdout+r.stderr

def main():
 source=B/'modules/services/logic/SalonAnimation.cs';test=B/'tests/SalonGlobalRequestTests.cs'
 exe=T/'SalonOwnerRequests.exe';run([CSC,'/nologo','/out:'+str(exe),source,test]);output=run([exe]);assert '90 salon owner-request lifecycle checks PASS'in output
 previous=Path('D:/TS3_Modding_Build/OFB/salon_video_0_28_7/baseline/sources/src/SalonAnimation.cs')
 assert 'RequestState(true,null,state'in previous.read_text(encoding='utf8')
 negatives=[]
 for name,text,reason in [
  ('baseline0286',previous.read_text(encoding='utf8'),'Standing origins must be isolated before actor binding'),
  ('default_priority',source.read_text(encoding='utf8').replace(',AnimationPriority.kAPNormalPlus)',')'),'Salon scene must inherit NormalPlus driver priority'),
  ('global_dispatch',source.read_text(encoding='utf8').replace('RequestState(true,"x",','RequestState(true,null,'),'Salon request must use isolated owner x'),
  ('standing_bridge_enabled',source.read_text(encoding='utf8').replace('Driver.UseActorBridgeOrigins=false;','Driver.UseActorBridgeOrigins=true;'),'Standing origins must be isolated before actor binding')]:
  path=T/(name+'.cs');path.write_text(text,encoding='utf8');neg=T/(name+'.exe');run([CSC,'/nologo','/out:'+str(neg),path,test]);r=subprocess.run([str(neg)],capture_output=True,text=True)
  assert r.returncode!=0 and reason in r.stdout+r.stderr,r.stdout+r.stderr
  negatives.append(dict(name=name,rejected=True,output=r.stdout+r.stderr,source_sha256=sha(path)))
 # Extract the original waiter and queue methods without replacing their logic.
 native=B/'research/animations/StateMachineClient.cs';original=native.read_text(encoding='utf8')
 def method(declaration):
  start=original.index(declaration);body=original.index('{',start);end=body+1;depth=1
  while depth:depth+=(original[end]=='{')-(original[end]=='}');end+=1
  return original[start:end]
 declarations=['public void RequestState(bool yield, string actorName, string stateName, DriverRequestFlags flags, int timeoutInSimMinutes, StateMachineClient bridgeClient, string bridgeActorName, BridgeOrigin origin)','private void UpdateTimeoutTime()','public bool GetNextEvent(bool wait, out IEvent evt)','public bool PollNextEvent(out IEvent evt)','public bool WaitNextEvent(out IEvent evt)','public void FlushEventQueue()']
 text='\n'.join(method(d)for d in declarations).replace('bridgeClient?.mDriver.mHandle ?? 0','(bridgeClient == null ? 0u : bridgeClient.mDriver.mHandle)')
 text=re.sub(r'\b(?:yield|wait|callback|synchronous):\s*','',text)
 host=T/'OriginalRequestState.cs';host.write_text('using System;using System.Collections.Generic;public partial class StateMachineClient{'+text+'}',encoding='utf8')
 base=B/'tests/NativeSacsRequestContractTests.cs';fixture=base.read_text(encoding='utf8');fixture=fixture[fixture.index('public static class NativeScene'):]
 fixture='using System;using System.Collections.Generic;\n'+fixture
 fixture=fixture.replace('Pattern,RequestCount,BridgeReads;','Pattern,RequestCount,BridgeReads,BridgeClears,BridgeToCount;public static DriverRequestFlags LastFlags;')
 fixture=fixture.replace('Pattern=RequestCount=BridgeReads=0;','Pattern=RequestCount=BridgeReads=BridgeClears=BridgeToCount=0;LastFlags=DriverRequestFlags.kNone;')
 fixture=fixture.replace('NativeScene.BridgeReads++;return null;','NativeScene.BridgeReads++;return new BridgeOrigin{UseInterrupt=true};').replace('return new BridgeOrigin{UseInterrupt=true};}set{}','return new BridgeOrigin{UseInterrupt=true};}set{NativeScene.BridgeClears++;}')
 fixture=fixture.replace('return false;}public void MakeRequest(){}public void BridgeTo(StateMachineClient sm,string actor){}','return true;}public void MakeRequest(){}public void BridgeTo(StateMachineClient sm,string actor){NativeScene.BridgeToCount++;}')
 fixture=fixture.replace('NativeScene.RequestCount++;NativeScene.ActorHash=actor;','NativeScene.RequestCount++;NativeScene.ActorHash=actor;NativeScene.LastFlags=flags;')
 fixture+="""
class SalonNativeOwnerTests{
 static int count;static void Check(bool value,string message){if(!value)throw new Exception(message);count++;}
 static StateMachineClient Fresh(bool isolated){NativeScene.Reset();StateMachineClient sm=new StateMachineClient();sm.UseActorBridgeOrigins=!isolated;return sm;}
 static void Main(){
  StateMachineClient sm=Fresh(true);sm.RequestState(true,"x","Start1",DriverRequestFlags.kRequestEmulateEdith,10,null,null,null);
  Check(NativeScene.ActorHash==ResourceUtils.HashString32("x"),"Native proxy receives the named owner hash");
  Check(NativeScene.RequestCount==1,"Exactly one native proxy request");
  Check(NativeScene.BridgeReads==0&&NativeScene.BridgeClears==0&&NativeScene.BridgeToCount==0,"Isolated owner never consumes standing bridge");
  Check((NativeScene.LastFlags&(DriverRequestFlags.kRequestWaitOnBridge|DriverRequestFlags.kInterrupt))==0,"No standing wait or interrupt inherited");
  Check(NativeScene.Clock==6,"Original waiter waits for combined terminal completion");
  Check(sm.HandleEventsAsynchronously,"Native asynchronous callback mode restored");
  sm=Fresh(false);sm.RequestState(true,"x","Start1",DriverRequestFlags.kRequestEmulateEdith,10,null,null,null);
  Check(NativeScene.BridgeReads==1&&NativeScene.BridgeClears==1&&NativeScene.BridgeToCount==1,"Control reproduces named request bridge consumption");
  Check((NativeScene.LastFlags&(DriverRequestFlags.kRequestWaitOnBridge|DriverRequestFlags.kInterrupt))==(DriverRequestFlags.kRequestWaitOnBridge|DriverRequestFlags.kInterrupt),"Control inherits standing wait and interrupt");
  sm=Fresh(true);sm.RequestState(true,null,"Start1",DriverRequestFlags.kRequestEmulateEdith,10,null,null,null);
  Check(NativeScene.ActorHash==0&&NativeScene.RequestCount==1,"Global control dispatches actor zero once at managed boundary");
  sm=Fresh(true);NativeScene.Pattern=1;sm.RequestState(true,"x","Work1",DriverRequestFlags.kRequestEmulateEdith,10,null,null,null);
  Check(NativeScene.Clock==6,"Early completion cannot satisfy later destination");
  sm=Fresh(true);NativeScene.Pattern=2;bool timeout=false;try{sm.RequestState(true,"x","Work2",DriverRequestFlags.kRequestEmulateEdith,1,null,null,null);}catch(SacsTimeoutException){timeout=true;}
  Check(timeout&&NativeScene.Clock>=40,"Missing completion preserves native bounded timeout");
  sm=Fresh(true);NativeScene.Pattern=3;bool interrupted=false;try{sm.RequestState(true,"x","Work3",DriverRequestFlags.kRequestEmulateEdith,10,null,null,null);}catch(SacsErrorException){interrupted=true;}
  Check(interrupted,"Competing destination preserves native interruption");
  Console.WriteLine(count+" original managed salon-owner SACS checks PASS; C++ scheduler/render not executed");
 }
}
"""
 fixturepath=T/'NativeOwnerFixture.cs';fixturepath.write_text(fixture,encoding='utf8');nativeexe=T/'NativeOwnerFixture.exe';run([CSC,'/nologo','/out:'+str(nativeexe),host,fixturepath]);nativeoutput=run([nativeexe]);assert '12 original managed salon-owner SACS checks PASS'in nativeoutput
 tattoo=Path('D:/TS3_Modding_Build/OFB/salon_video_0_28_7/TattooChair.cs');interaction=B/'research/restaurant_native/InteractionInstance.cs'
 assert 'SetActorAndEnter(Target.ActorForTattooer, Actor, "Enter")'in tattoo.read_text(encoding='utf8')
 assert 'EnterState(Target.ActorForTattooed, "Enter")'in tattoo.read_text(encoding='utf8')
 assert 'AnimateSim("Tattoo")'in tattoo.read_text(encoding='utf8')and 'AnimateSim("Exit")'in tattoo.read_text(encoding='utf8')
 assert re.search(r'public void AnimateSim\(string state\)\s*\{\s*mCurrentStateMachine.RequestState\("x", state\)',interaction.read_text(encoding='utf8'))
 assert source.read_text().index('Driver.UseActorBridgeOrigins=false')<source.read_text().index('Driver.SetActor("x"')
 proof=dict(status='PASS',output=output,native_output=nativeoutput,negative_controls=negatives,native_primary_reference='TattooChair enters both Sims, then AnimateSim requests only x. RequestState uses named hash while UseActorBridgeOrigins=false skips standing origins.',inputs={str(p):sha(p)for p in [Path(__file__),source,test,previous,native,base,interaction,tattoo,host,fixturepath,B/'infrastructure/references/ts3/Sims3GameplayObjects.dll']},native_game_executed=False,scope='Actual native managed RequestState/queue methods; native proxy/event queue doubled. Proves dispatch and bridge isolation; repeated C++ playback/render must be checked in TS3.')
 (O/'dispatch_verification.json').write_text(json.dumps(proof,indent=2),encoding='utf8');print(output.strip());print(nativeoutput.strip());print('0.28.10 dispatch verification PASS; baseline, default priority, global dispatch and standing bridges rejected')
if __name__=='__main__':main()
