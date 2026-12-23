"""0.37.2 contract: massage/lemonade fixes found with the in-game test bench.

Source contracts (production files) plus the staged resource fixes:
- give massage: masseuse freed before the follower is queued; RouteAway never cut;
- only a selectable massagee drops an autonomous action; leaving NPCs not picked;
  an NPC customer that left the lot does not come back;
- props released at the end of the scene; NPC attends from off the lot;
- lemonade customer routes ignore only the stand (buy, clean, smash);
- fresh lemonade: two TS3 limes (no lemon ingredient in TS3; approved adaptation);
- staged table: rig + skin + stone geometry bound to the hidden pose (stones inside
  the board at rest), shadows rebuilt;
- staged lemonade clips: rotated seat anchor, hands reach the props (shared IK
  controls), 'Seated' waiting state, cup grip in the sale and the drink.
"""
from pathlib import Path
import sys,json,hashlib,re
B=Path(__file__).resolve().parents[1]
M=B/'modules/services/massage_lemonade';S=Path('D:/TS3_Modding_Build/OFB/massage_fixes_0_37_2')
def text(n):return(M/n).read_text(encoding='utf8')
def main(argv=None):
 fails=[];checks=0
 def check(ok,what):
  nonlocal checks;checks+=1
  if not ok:fails.append(what)
 svc=text('MassageService.cs');work=text('MassageInteractions.cs');scene=text('MassageLemonadeScene.cs');lsvc=text('LemonadeService.cs');lint=text('LemonadeInteractions.cs')
 check('busy is Terrain.RouteAway' in svc,'Interrupt never cancels Terrain.RouteAway')
 check('if(s.Massagee.IsSelectable)Interrupt(s.Massagee,lead);' in svc,'only a selectable massagee drops its autonomous action')
 check('!(sim.CurrentInteraction is GoToLot)&&sim.InteractionQueue.Count<=1' in svc,'leaving / busy NPCs are not picked as customers')
 lead=work[work.index('if(IsLead){',work.index('private bool RunPair')):]
 check(lead.index('MassageService.Interrupt(s.Masseuse,null)')<lead.index('MassageWork follower='),'masseuse freed before the follower is created')
 check('MassageService.Interrupt(s.Masseuse,follower)' not in work,'follower no longer queued behind the action it cancels')
 check('PairFail("left_lot")' in work and '!Actor.IsSelectable&&Actor.LotCurrent!=Target.LotCurrent' in work,'NPC customer off the lot does not return')
 check('scene.ReleaseProps()' in work and 'internal void ReleaseProps()' in scene,'props released when the massage ends')
 check('MassageService.IsNpc(t,a)&&MassageService.Community(t)' in work,'NPC masseuse attends from off the lot')
 check(lint.count('LemonadeService.RouteToCustomer(Actor,Target)')==3,'buy, clean and smash use the customer route')
 check(not re.search(r'RouteToSlot\(Target,LemonadeService\.Customer\)',lint),'no direct route into the stand footprint left')
 check('route.AddObjectToIgnoreForRoute(stand.ObjectId);route.PlanToSlot(stand,Customer)' in lsvc,'customer route ignores only the stand')
 check(re.search(r'Current="Seated";bool seated=scene\.Phase\("Seated",false,(valid|waiting)\)',lint) is not None,'operator waits seated (Seated phase; 0.38.31: ends on reassignment)')
 check('scene.BindObject("cup",buyer.Cup)' in lint and 'objects["cup"]=HandCup;drink.Start(objects)' in lint and 'internal void BindObject(' in scene,'cup bound to the sale and drink scenes')
 check('Citrus={"Lemon","Lime"}' in lsvc and 'Array.Exists(Citrus,' in lsvc,'fresh lemonade takes TS3 limes (or a Lemon ingredient)')
 for sub,count in(('assets',5),('animations',None)):
  man=json.loads((S/sub/'manifest.json').read_text(encoding='utf8'));rows=man['resources']
  if count is not None:check(len(rows)==count,sub+' staged count')
  for r in rows:check(hashlib.sha256((S/sub/r['file']).read_bytes()).hexdigest()==r['sha256']and r['sha256']!=r.get('replaces_sha256'),sub+' staged hash '+r['file'])
  if sub=='assets':
   check(all(0.649<e['z'][0]and e['z'][1]<0.763 for e in man['stone_extent_z'])and len(man['stone_extent_z'])==4,'stones inside the board at rest')
   check(sorted(r['file']for r in rows)==sorted(['MassageTable.rig','MassageTable.modl','MassageTable.mlod','MassageTable.sun402718720.mlod','MassageTable.sun402718721.mlod']),'table rig, models and shadows replaced together')
   check(all(v['tags']==['SKIN']*4+['VBUF']*4 for v in man['transplanted'].values())and sorted(man['transplanted'])==['mlod','modl'],'only the stone vertex buffers and skins transplanted')
  else:
   check(man['anchor_after']==['bone_rz','slot_crate_std_0',90]and man['contract']['gap_m']<0.03,'seated clips continue getIN')
   check(len(man['contacts'])==4 and all(c['distance_m']<0.12 for c in man['contacts']),'hands reach lemon, sugar and pitcher')
   added=[r['name']for r in rows if not r['replaces_sha256']];check(len(added)==10 and sum('_Seated_x'in n for n in added)==2 and sum(n.endswith('_cup')for n in added)==8,'Seated clips and cup grips added')
   graphs={r['name']:r for r in rows if r['type']==0x02d5df13}
   check(all('Seated'in graphs['ElanvrOFBLemonadeStand'+t]['states']and all(graphs['ElanvrOFBLemonadeStand'+t]['states'][p].get('cup')for p in('SellAdult','SellChild'))for t in('Adult','Child')),'stand graphs: Seated state and sellee cup')
   check(all(all(v.get('cup')for v in graphs['ElanvrOFBLemonadeDrink'+t]['states'].values())for t in('Adult','Child')),'drink graphs hold the cup')
 print('0.37.2 massage/lemonade fixes:','PASS'if not fails else'FAIL','checks=%d'%checks)
 for f in fails:print('  FAIL',f)
 return 0 if not fails else 1
if __name__=='__main__':sys.exit(main(sys.argv[1:]))
