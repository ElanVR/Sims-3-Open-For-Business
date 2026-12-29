"""0.40.11: the original food basket (accessoryMarketBasket) in the hand of who takes food from the freezers and the
produce stands, as in TS2 7FE10572:2043.

The body clips and their events are the shipped ones (event 101: the basket appears). The basket turns in the hand as
in the original object clips; the four display graphs gain a 'basket' actor and nothing else."""
from pathlib import Path
import sys,io,json,math,hashlib
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_workbench_animations_0350 as motion,build_workbench_accessories_0350 as acc,build_clothing_animations as clothing,build_trade_animations as trade
from ts2_reader import Package
from animation_catalog import sg_name
from animation_retarget import source_pose,source_skeleton,rotate,multiply,inverse,unit,COORDINATES
OUT=Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_11/basket');A=OUT/'source';ASSETS=OUT/'assets';FIX=B/'resources/generated/retail/fixture_motion'
LABEL='FoodBasket';STEM='accessoryMarketBasket'
SIMS=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/Base/TSData/Res/Sims3D')
PARTS=dict(Objects02=[0xD91842D4FF088C15,0x4170ED08FF51E08D,0x9ECF2B74FF999D68],Objects03=[0x679F5BE7FFF6A7A8],Objects04=[0x5362D6BFFF9C2599],Objects05=[0xBE8AADA1FF922577],Objects06=[0xA537D3D2FF33F0EB,0xCD2750C3FFD92FC9],Objects07=[0xAD58BA52FF1CC93D,0xB670B72AFF2A2200])
# graph: body clip, age, object clip, does the object clip start with the basket (True) or with the body (False)
SCENES={'Case':('a_elanvrOFB_foodDisplayCase_get_x','a','o2a-foodDisplayCase-get',True),'Low':('a_elanvrOFB_foodDisplayLow_get_x','a','o2a-foodDisplayLow-get',False),
 'CaseChild':('c_elanvrOFB_foodDisplayCase_get_x','c','o2c-foodDisplayCase-get',False),'LowChild':('c_elanvrOFB_foodDisplayLow_get_x','c','o2c-foodDisplayLow-get',False)}
BOND=dict(a=B/'research/animations/afBottomPantsSkinnyLegLowRise_longnormal.bond',c=Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/research/child_remote/cuBottomShortsPEnormal.bond'))
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def extract():
 by={r['name'].lower().removesuffix('_anim'):r for r in json.loads((B/'research/animations/ts2_catalog.json').read_text(encoding='utf8'))};packs={}
 for name in sorted({s[2]for s in SCENES.values()}|{age+'2o-foodDisplay'+k+'-get'for age in'ac'for k in('Case','Low')}):
  row=by[name.lower()];p=packs.setdefault(row['package'],None)or Package(row['package']);packs[row['package']]=p;tgi=tuple(int(s,16)for s in row['tgi'])
  raw=p.read(next(e for e in p.entries if e[:3]==tgi));assert hashlib.sha256(raw).hexdigest()==row['sha256'];(A/(name+'_anim.bin')).write_bytes(raw)
 rows=[]
 for package,keys in PARTS.items():
  p=Package(str(SIMS/(package+'.package')))
  for k in keys:
   e=next(e for e in p.entries if e[2]==k);raw=p.read(e);f=ASSETS/('%08X_%016X.bin'%(e[0],k));f.write_bytes(raw);rows.append(dict(name=sg_name(raw),file=str(f),package=package,tgi=list(e[:3]),sha256=sha(f)))
 (ASSETS/'assets.json').write_text(json.dumps(rows,indent=1));return rows
def prop(rows):
 acc.factory.ROWS.extend(rows);acc.factory.BY.update({r['name'].lower():Path(r['file'])for r in rows})
 acc.OUT=OUT/'prop';acc.OUT.mkdir(exist_ok=True);acc.SPECS[:]=[(LABEL,STEM,'BusinessAnimationProp')];acc.main()
 made=json.loads((acc.OUT/'manifest.json').read_text(encoding='utf8'));names=[r for r in made['resources']if r['type']==0xf3a38370];assert len(names)==1
 names[0]['instance']=acc.fnv('Elanvr.OFB0411.FoodBasket.Names');return[dict(r,file='prop/'+r['file'],name=LABEL)for r in made['resources']]
def body(name):
 from s3py.animation import ClipResource
 c=ClipResource();c.read(io.BytesIO((FIX/(name+'.clip')).read_bytes()));shown=[e.time_code for e in c.event_table.events if e.id==101];assert len(shown)==1,name
 return c.clip.max_frame_count,c.clip.frame_duration,shown[0]
def hand(age):
 """The original grip seen from the native hand slot."""
 from s3py.animation.rig import BoneDelta
 from s3py.helpers import FNV32
 bond=BoneDelta();bond.read(io.BytesIO(BOND[age].read_bytes()));d=bond.deltas[FNV32.hash('b__R_Hand_slot')];q=inverse(np.array(d.orientation));g=source_skeleton('cuSkel_controls.cres'if age=='c'else'auSkel_controls.cres').bones['r_hand_grip']
 return rotate(q,g['p']-np.array(d.position)),unit(multiply(multiply(q,g['q']),inverse(COORDINATES)))
def turn(kind,spec):
 name,age,source,late=spec;frames,step,shown=body(name);rig,_=motion.skeleton(motion.BY[STEM.lower()+'_cres']);anim=motion.read_anim(A/(source+'_anim.bin'));grip=hand(age);poses=[]
 for frame in range(frames):
  t=max(0.,frame*step-(shown if late else 0.))*1000;sp,_=source_pose(rig,anim,min(anim['duration_ms'],t),False)
  pose={n:(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))))for n,(p,q)in sp.items()};pose['OFB_attachment']=grip;poses.append(pose)
 alias='o_elanvrOFB_food_basket_'+kind;key,raw=motion.make_clip(alias,None,poses,positions=True,actor='basket')
 return motion.save(alias,raw,dict(source=source,source_sha256=sha(A/(source+'_anim.bin')),frames=frames,age=age,shown=shown,body=name))
def main():
 for d in(A,ASSETS):d.mkdir(parents=True,exist_ok=True)
 rows=extract();resources=prop(rows);motion.A=A;motion.OUT=OUT;motion.BY.update({r['name'].lower():Path(r['file'])for r in rows});clothing.OUT=OUT;trade.OUT=OUT;trade.RESOURCES=[]
 shipped={r['name']:r for r in json.loads((FIX/'manifest.json').read_text(encoding='utf8'))['resources']if'name'in r};recipes=[]
 for kind,spec in SCENES.items():
  clip=turn(kind,spec);resources.append(clip);start=dict(x=shipped[spec[0]]);actors=['x']
  if kind.startswith('Case'):start['display']=shipped['o_elanvrOFB_food_freezer_'+spec[1]];actors.append('display')
  if kind=='LowChild':start['stool']=shipped['o_elanvrOFB_food_child_stool'];actors.append('stool')
  # Without the basket the same call rebuilds the shipped graph byte for byte: only the actor is new.
  name='ElanvrOFBFoodDisplay'+kind;states=lambda s:({'Enter':{},'Start':s,'Exit':{}},{'Enter':['Start'],'Start':['Exit'],'Exit':[]})
  clothing.state_graph(name,actors,*states(dict(start)));same=(OUT/(name+'.jazz')).read_bytes()==(FIX/(name+'.jazz')).read_bytes()
  trade.RESOURCES.clear();clothing.state_graph(name,actors+['basket'],*states(dict(start,basket=clip)));row=dict(trade.RESOURCES.pop());row['replaces']=sha(FIX/(name+'.jazz'));resources.append(row)
  recipes.append(dict(name='FoodDisplay'+kind,basket=clip['name'],shown=clip['shown'],late=spec[3],actors=[dict(role='x',source=spec[1]+'2o-foodDisplay'+kind.removesuffix('Child')+'-get',clip=spec[0],source_age=spec[1],target_age=spec[1])]))
  print(kind,'frames',clip['frames'],'shown',round(clip['shown'],3),'graph rebuild identical',same)
 assert len({(r['type'],r['group'],r['instance'])for r in resources})==len(resources)
 # The renders read the shipped body clips.
 (OUT/'manifest.json').write_text(json.dumps(dict(version='0.40.11',resources=resources,converted=[dict(shipped[s[0]],file=str(FIX/shipped[s[0]]['file']))for s in SCENES.values()],recipes=recipes,native_game_executed=False),indent=2),encoding='utf8');print('DONE',len(resources))
if __name__=='__main__':main()
