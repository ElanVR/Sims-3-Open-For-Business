"""Derive recipe values from original BHAV/BCON; no guessed global recipes."""
from pathlib import Path
import json,re
from research_workbenches_0350 import B,O,dump
SPECS=[('Brick','brick','Toys',0),('JackBox','jackbox','Toys',1),('FireTruck','firetruck','Toys',1),('Twirl','twirl','Toys',2),('Kite','kite','Toys',2),('Sprinkler','sprinkler','Toys',3),('Daisies','daisies','Flowers',0),('Wildflowers','wildflowers','Flowers',1),('Tulips','tulips','Flowers',1),('Mixed','mixed','Flowers',2),('Roses','roses','Flowers',2),('Snapdragon','snapdragon','Flowers',3),('ToyRobot','toyrobot','Robotics',0),('HydroBot','hydrobot','Robotics',1),('CleanBot','cleanbot','Robotics',1),('SentryBot','sentrybot','Robotics',2),('MunchieBot','munchiebot','Robotics',2),('Servo','servo','Robotics',3)]
def main():
 data=json.loads((O/'research/original/EP3_logic.json').read_text(encoding='utf8'));latest=json.loads((O/'research/original/EP9_logic.json').read_text(encoding='utf8'));groups={v:k for k,v in data['groups'].items()};rows=[]
 for label,source,badge,required in SPECS:
  inherited={'jackbox':'jackbox_globals','kite':'kite_globals','sprinkler':'sprinkler_globals'}.get(source);rs=[r for r in data['resources']if r['group']==groups[source]];tables=rs+[r for r in data['resources']if inherited and r['group']==groups[inherited]];proof={}
  def table(fragment):
   r=next((r for r in tables if 'values'in r and fragment in r['name']),None)
   if r:proof[fragment]=dict(tgi=r['tgi'],sha256=r['sha256']);return r['values']
  rate=table('Badge Accumulation Rates');failure=table('Crafting Failure %');delays=table('Crafting Delays');bonus=table('Crafting Success Bonus %')
  price=next(r for r in rs if r['name']=='CT - Get in Temp 0 - Crafting Price');value=int(re.search(r'=(-?\d+)\)',price['nodes'][0]['expression'])[1]);proof['cost']=dict(tgi=price['tgi'],sha256=price['sha256'])
  if rate is None:
   # Three toys inherit their crafting callbacks through ToyGlobals, so keep
   # this unresolved until that semiglobal has been extracted, never infer
   # delay/failure from the use/play tuning table.
   status='requires_toy_globals'
  else:status='extracted';assert next(i for i,v in enumerate(rate)if v>0)==required
  old={r['tgi']:r for r in latest['resources']};changed=[r['name']for r in rs if r['tgi']in old and old[r['tgi']]['sha256']!=r['sha256']]
  rows.append(dict(id=len(rows)+1,label=label,source=source,group=groups[source],badge=badge,required_badge=required,cost=value,badge_rates=rate,failure_percent=failure,delay_ticks=delays,aspiration_bonus=bonus,status=status,evidence=proof,ep9_changed_resources=changed))
 adaptations=[
  dict(subject='aspiration_failure_bonus',decision='TS3 current mood substitutes original aspiration level; badge probabilities preserved',approved_by_user=True),
  dict(subject='comfort',decision='Omit only Comfort; retain original Fun, Energy and Hygiene effects',approved_by_user=True),
  dict(subject='servo_inheritance',decision='Copy creator native TS3 skills, traits and lifetime wish; retain original Servo appearance and needs',approved_by_user=True),
  dict(subject='employee_output_inventory',decision='Use owner personal inventory; family inventory only if that personal inventory is unavailable, not on insertion failure',approved_by_user=True),
  dict(subject='hydrobot_watering',decision='Water TS3 gardening crops that need water; retain fire extinguishing',approved_by_user=True),
  dict(subject='servo_environment',decision='Calculate and display Servo Environment need from native TS3 room/environment valuation; retain Power, Fun and Social',approved_by_user=True)]
 dump(O/'research/recipes.json',dict(version='0.35.0',recipes=rows,progress_increment_percent=2,ticks_per_sim_minute=30,clock_evidence='7F48FD30:1002,1005,1006; each station CT % Complete Inc = 2',approved_adaptations=adaptations,native_game_tested=False));print(len(rows),'recipes;',sum(r['status']=='extracted'for r in rows),'complete primary tables')
if __name__=='__main__':main()
