"""0.36.29: restaurant staff and diners fold the TS3 umbrella before working.

Bench run 20261204_103128 (hired_restaurant, 0.36.28) rained: staff and diners
walked in HoldingUmbrella posture. Sim.IsHoldingAnything() counts the umbrella
(GetObjectInLeftHand/RightHand), so every TakeOrder returned false at once,
no party ordered and all left (AUTO_WAIT_EXHAUSTED).

Native references (Sims3GameplaySystems IL):
- Umbrella.ShouldStartUsingUmbrella returns false when sim.CurrentInteraction is
  IInteractionPreventsRoutingWithUmbrellaSometimes and CanStartUsingUmbrella() is false;
- Umbrella.PopUmbrellaPostureIfNecessary(sim,false) -> HoldingUmbrella.StopHoldingUmbrella
  (RequestState "Exit", then previous posture: synchronous);
- SocialInteractionA.PutAwayUmbrellaIfNecessary folds actor and target.
Sim.IsHoldingAnythingBesidesUmbrella is private, so HandsBusy reimplements it.
"""
from pathlib import Path
import re,sys
B=Path(__file__).resolve().parents[1]
IFACE='IInteractionPreventsRoutingWithUmbrellaSometimes'
def src(n):return(B/'src'/n).read_text(encoding='utf8')
def klass(text,decl):
 i=text.index(decl);j=text.find('\n public sealed class',i+1);return text[i:j if j>0 else len(text)]
def main():
 ok=True;checks=[]
 n=src('RestaurantNative.cs');p=src('RestaurantPeers.cs');s=src('RestaurantService.cs');c=src('RestaurantChefDuty.cs');h=src('RestaurantHostDuty.cs')
 checks.append(('FoldUmbrella uses the native put-away','Umbrella.PopUmbrellaPostureIfNecessary(sim,false)'in n and'SearchForHoldingUmbrellaPosture(sim)==null)return'in n))
 checks.append(('HandsBusy ignores only the umbrella','!(l is Sims3.Gameplay.Objects.Umbrella)'in n and'!(r is Sims3.Gameplay.Objects.Umbrella)'in n))
 for name,text,decl,fold in[
  ('RestaurantNativeAction',n,' public sealed class RestaurantNativeAction','    if(!Current)return false;\n    RestaurantNative.FoldUmbrella(Actor);\n    switch(Data.Task){'),
  ('RestaurantDiningWait',n,' public sealed class RestaurantDiningWait','   RestaurantNative.FoldUmbrella(Actor);\n   BeginCommodityUpdates();'),
  ('RestaurantGreeting',p,' public sealed class RestaurantGreeting','RestaurantNative.FoldUmbrella(Actor);RestaurantNative.FoldUmbrella(Target);\n    if(Actor.IsHoldingAnything()||Target.IsHoldingAnything())return false;'),
  ('RestaurantPeerAction',p,' public sealed class RestaurantPeerAction','{RestaurantNative.FoldUmbrella(Actor);done=RunPair();}'),
  ('RestaurantBatchAction',s,' public sealed class RestaurantBatchAction','if(!Current)return false;RestaurantNative.FoldUmbrella(Actor);StandardEntry(false);'),
  ('RestaurantChefDuty',c,' public sealed class RestaurantChefDuty','if(!Active)return false;RestaurantNative.FoldUmbrella(Actor);'),
  ('RestaurantHostDuty',h,' public sealed class RestaurantHostDuty','if(!Active)return false;RestaurantNative.FoldUmbrella(Actor);')]:
  k=klass(text,decl);head=k.split('\n',1)[0]
  checks.append((name+' keeps the umbrella closed on routes',IFACE in head and'public bool CanStartUsingUmbrella(){return false;}'in k))
  checks.append((name+' folds an open umbrella at entry',fold in k))
 checks.append(('dispatch ignores the umbrella',n.count('HandsBusy(chef)')==1 and'RestaurantNative.HandsBusy(chef)||!RestaurantBatchRules'in s and'RestaurantNative.HandsBusy(waiter)'in s and'RestaurantNative.HandsBusy(chef))return;'in c))
 for t,v in checks:print(('PASS 'if v else'FAIL ')+t);ok&=v
 # Logged case: waiter holds only the umbrella; old gate refuses, new path folds then proceeds.
 def is_holding(hands):return any(x is not None for x in hands)
 def hands_busy(hands):return any(x is not None and x!='umbrella' for x in hands)
 def fold(hands):return [None if x=='umbrella' else x for x in hands]
 waiter=['umbrella',None]
 old=is_holding(waiter);new=is_holding(fold(waiter))
 print('control: old TakeOrder refused with umbrella:',old);print('new TakeOrder refused after fold:',new)
 ok&=old and not new and not hands_busy(waiter) and hands_busy(['plate',None]) and hands_busy(['umbrella','tray'])
 print('PASS'if ok else'FAIL');return 0 if ok else 1
if __name__=='__main__':raise SystemExit(main())
