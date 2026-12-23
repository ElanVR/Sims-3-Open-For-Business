"""0.36.28: the persistent table wait yields to a queued paired restaurant scene.

Bench run 20261204_095553 (hired_restaurant, 0.36.27): DropTray dispatch released
the diner's RestaurantDiningWait (FinishWait), but while the waiter walked to the
stove MaintainWait queued a fresh wait. The receiver RestaurantPeerAction, added
later with AddNext, sat in queue[1] behind that wait for 75 sim minutes until
DropTray failed (SynchronizationFailed); two NPC parties paid without food.

Checks on the production source:
- PeerQueued scans the actor's queue for a RestaurantPeerAction of this party;
- SeatedCurrent (parity SmallLoop and simple loop) and WaitLoop (DoLoop path)
  stop when it is true;
- simulation of the logged sequence with the real predicate order:
  old rule (Released only) keeps the second wait running, new rule ends it.
"""
from pathlib import Path
import re,sys
B=Path(__file__).resolve().parents[1]
def main():
 s=(B/'src/RestaurantNative.cs').read_text(encoding='utf8');ok=True
 m=re.search(r'internal static bool PeerQueued\(Sim actor,RestaurantParty party\)\s*\{(.*?)\n',s)
 body=m.group(1)if m else''
 c1=bool(m)and'RestaurantPeerAction peer=item as RestaurantPeerAction'in body and'peer.Party==party'in body and'actor.InteractionQueue.InteractionList'in body
 c2='private bool SeatedCurrent(){return !Released&&!PeerQueued(Actor,Party)&&'in s
 c3='if(Released||PeerQueued(Actor,Party)||mGeneration'in s
 c4='FinishWait(p,d.Sim)'in(B/'src/RestaurantPeers.cs').read_text(encoding='utf8')
 for n,v in[('PeerQueued scans the queue for this party',c1),('SeatedCurrent yields',c2),('WaitLoop yields',c3),('dispatch still releases present waits',c4)]:print(('PASS 'if v else'FAIL ')+n);ok&=v
 # Logged sequence: W1 released at dispatch, W1 ends, MaintainWait queues W2,
 # then AddNext puts the peer behind W2 (queue[1]).
 queue=[dict(kind='wait',released=False),dict(kind='peer',party=1)]
 def old(w):return not w['released']
 def new(w):return not w['released']and not any(i['kind']=='peer'and i['party']==1 for i in queue)
 o=old(queue[0]);n=new(queue[0])
 print('control: old rule keeps second wait running:',o);print('new rule keeps second wait running:',n)
 ok&=o and not n
 print('PASS'if ok else'FAIL');return 0 if ok else 1
if __name__=='__main__':raise SystemExit(main())
