+"""Freeze source ANIMs for original business scenes, with explicit role recipes."""
from pathlib import Path
import sys,json,hashlib,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from ts2_reader import Package
from social_motion_source_0338 import read_anim
O=Path('D:/TS3_Modding_Build/OFB/business_scenes_0_34_0');A=O/'research/animations'
def dump(p,x):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(x,indent=2),encoding='utf8')
def main():
 catalog=json.loads((B/'research/animations/ts2_catalog.json').read_text(encoding='utf8'));by={r['name'].lower().removesuffix('_anim'):r for r in catalog};recipes=[]
 def pair(label,left,right,child=True):
  for age in ['Adult','Child']if child else ['Adult']:
   names=[('a2a-'if age=='Adult'else'a2c-')+left,('a2a-'if age=='Adult'else'c2a-')+right]
   missing=[n for n in names if n.lower()not in by]
   # Original generic social clips sometimes share a non-paired age prefix.
   selected=[]
   for n,role in zip(names,'xy'):
    candidates=[n,n.replace('a2a-','a-').replace('a2c-','a-').replace('c2a-','c-')]
    found=next((s for s in candidates if s.lower()in by),None)
    if found is None:
     adult='a2a-'+(left if role=='x'else right)
     if adult.lower()not in by:raise ValueError((label,n,'no original adult source'))
     found=adult
    selected.append(dict(role=role,source=found,target_age='c'if age=='Child'and role=='y'else'a',source_age='c'if found.startswith(('c-','c2a-','c2c-'))else'a',scaled_original=age=='Child'and role=='y'and not found.startswith(('c-','c2a-','c2c-'))))
   recipes.append(dict(name=label+age,kind='pair',actors=selected))
 def solo(label,source):
  for age in 'ac':
   n=age+'-'+source
   if n.lower()not in by:n='a-'+source
   recipes.append(dict(name=label+('Child'if age=='c'else'Adult'),kind='solo',actors=[dict(role='x',source=n,target_age=age,source_age='c'if n.startswith('c-')else'a',scaled_original=age=='c'and n.startswith('a-'))]))
 for outcome in ['accept','reject']:
  pair('Order'+outcome.title(),'soc-admire-admirer-'+outcome,'soc-admire-admiree-'+outcome,False)
 pair('Appreciate','soc-changeWage-positive-employer-appreciative','soc-changeWage-positive-employee-appreciative',False)
 pair('Demote','soc-changeWage-negative-employer-disappointed','soc-changeWage-negative-employee-disappointed',False)
 for mood in ['angry','cry']:
  pair('Fire'+mood.title(),'soc-getFired-'+mood+'-employer','soc-getFired-'+mood+'-employee-fullbody',False)
 for mood in ['angry','disappointed']:
  pair('WageNegative'+mood.title(),'soc-changeWage-negative-employer-'+mood,'soc-changeWage-negative-employee-'+mood,False)
 for mood in ['appreciative','disappointed','elated']:
  pair('WagePositive'+mood.title(),'soc-changeWage-positive-employer-'+mood,'soc-changeWage-positive-employee-'+mood,False)
 pair('GoHome','soc-wave-waver','soc-wave-wavee',False)
 for mood in ['dismissive','plead']:
  pair('Quit'+mood.title(),'soc-quitJob-'+mood+'-quitter-fullbody','soc-quitJob-'+mood+'-quittee',False)
 for outcome in ['accept','reject']:
  pair('Resume'+outcome.title(),'soc-sell-getBackToWork-accept-employer','soc-sell-getBackToWork-'+outcome+'-employee',False)
  for family,label in [('basic','Basic'),('hardSell','Hard'),('discount','Discount'),('infatuate','Dazzle'),('mayIHelpYou','Help'),('AskShowObject','Show')]:
   pair('Sales'+label+outcome.title(),'soc-sell-'+family+'-'+outcome+'-seller','soc-sell-'+family+'-'+outcome+'-sellee')
  pair('Manipulate'+outcome.title(),'sales-manipulate-seller-'+outcome,'sales-manipulate-sellee-'+outcome)
  pair('Cheer'+outcome.title(),'soc-cheerUp-cheerer-'+outcome,'soc-cheerUp-cheeree-'+outcome)
  pair('Speech'+outcome.title(),'soc-motivateSpeech-motivater-'+outcome,'soc-motivateSpeech-motivatee-'+outcome)
  pair('Network'+outcome.title(),'soc-askSign-'+outcome+'-asker','soc-askSign-'+outcome+'-askee')
 pair('ShowPoint','soc-sell-showObject-shower','soc-sell-showObject-showee')
 pair('Handshake','soc-shakeHands-shaker','soc-shakeHands-shakee')
 for response in ['weHave','dontHave','dontKnow','imBusy']:
  pair('AskedHelp'+response,'soc-sell-askForHelp-'+response+'-askee','soc-sell-askForHelp-'+response+'-asker')
 # One completed source exchange is one persisted knowledge-learning step.
 # The original repertoire is conversational, not a new magic teaching pose.
 recipes.append(dict(name='KnowledgeAdult',kind='pair',actors=[dict(role='x',source='a-soc-talkTalk-loop1xTalkEveryone',source_age='a',target_age='a',scaled_original=False),dict(role='y',source='a-soc-talkListen-side-loop200-drift-med',source_age='a',target_age='a',scaled_original=False)]))
 for height in ['high','med','low']:
  solo('Buy'+height,'buyObject-'+height)
  for phase in ['start','breathe','loop1','loop2','loop3','loop4','loop5','stop']:
   solo('Browse'+height+phase,'browse-'+height+'-'+phase)
 for phase in ['lookAround1-start','indecision1','indecision2','lookAround1-loop1','lookAround1-loop2','lookAround1-loop3','lookAround1-loop4','lookAround1-loop5','lookAround1-stop']:
  solo('NeedHelp'+phase.replace('-',''),'needHelp-'+phase)
 selected={a['source'] for r in recipes for a in r['actors']};packages={};rows=[];A.mkdir(exist_ok=True)
 for n in sorted(selected):
  row=by.get(n.lower())
  if row is None:raise ValueError('Source missing:'+n)
  path=row['package'];p=packages.get(path)
  if p is None:p=Package(path);packages[path]=p
  tgi=tuple(int(s,16)if isinstance(s,str)else s for s in row['tgi']);e=next(e for e in p.entries if e[:3]==tgi);raw=p.read(e);f=A/(n+'_anim.bin');f.write_bytes(raw);anim=read_anim(f)
  rows.append(dict(name=n,file=f.name,package=path,tgi=tgi,sha256=hashlib.sha256(raw).hexdigest(),duration_ms=anim['duration_ms'],ik=[dict(begin=c['begin'],end=c['end'],strategy=c['strategy'],target_types=[g['type']for g in c['targets']])for c in anim['targets'][0]['ik']]))
 dump(O/'research/recipes.json',recipes);dump(O/'research/animations.json',rows)
 print('Original sources:',len(rows),'recipes:',len(recipes),'scaled child sources:',sum(a['scaled_original']for r in recipes for a in r['actors']))
 print('Strategies',sorted({hex(c['strategy'])for r in rows for c in r['ik']}))
if __name__=='__main__':main()
