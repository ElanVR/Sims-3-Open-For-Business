"""Execute actual native adapters; compare serialized tray vertices to GMDC."""
import subprocess,json,hashlib
import numpy as np
import build_workbench_objects_0350 as factory
from research_workbenches_0350 import O,B,dump
from animation_retarget import COORDINATES,rotate
from build_trade_objects import skeleton
from gmdc_tools import load_resource
from build_localization_stbl_0300 import read_table

def main():
 out=O/'tests/munchie_food';out.mkdir(exist_ok=True);sources=[B/'modules/services/crafting'/n for n in['WorkbenchMunchieRules.cs','WorkbenchMunchieDemand.cs','WorkbenchTakeoutTray.cs','WorkbenchFoodModels.cs','WorkbenchFoodText.cs']];tests=[B/'tests/WorkbenchMunchieFood0350Boundary.cs',B/'tests/WorkbenchMunchieFood0350Tests.cs']
 def run(paths,label):
  exe=out/(label+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),*map(str,paths+tests)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;return subprocess.run([str(exe)],capture_output=True,text=True,timeout=20)
 r=run(sources,'Food');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for which,label,old,new in[(1,'visitor_demand','sim.IsSelectable','true'),(1,'inventory_food','||meal.InInventory',''),(1,'pizza_undercount','meal.GetNumServingsLeft()','1'),(1,'burnt_count','OrdinaryFood(meal.CookingProcess.FoodPoints,meal.CookingProcess.FoodState==FoodCookState.Burnt','OrdinaryFood(meal.CookingProcess.FoodPoints,false'),(2,'lost_portion','Boxes--;','Boxes-=2;'),(2,'lost_one_shape','Boxes==1?WorkbenchFoodModels.WorkbenchChineseTrayOne:',''),(2,'lost_empty_shape','Boxes<=0?WorkbenchFoodModels.WorkbenchChineseTrayEmpty:',''),(2,'reload_refill','base.OnStartup();AppliedModel=0;','base.OnStartup();Boxes=8;AppliedModel=0;'),(2,'export_native_counter','writer.WriteInt32(BoxesKey,Boxes)','writer.WriteInt32(BoxesKey,base.NumServingsLeft)'),(2,'import_refill','Boxes=Math.Max(0,Math.Min(8,boxes))','Boxes=8'),(2,'missing_key_refill','out boxes,base.NumServingsLeft','out boxes,8'),(2,'overwritten_native_key','BoxesKey=0xD0351001u','BoxesKey=101590428u')]:
  text=sources[which].read_text(encoding='utf8');assert text.count(old)==1,(label,text.count(old));p=out/(label+'.cs');p.write_text(text.replace(old,new),encoding='utf8');paths=list(sources);paths[which]=p;r=run(paths,label);assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr,'Survived: '+label;negative.append(label)
 primary=json.loads((O/'research/food_assets/assets.json').read_text(encoding='utf8'));by={r['name'].lower():r for r in primary};raw=load_resource(by['foodtraytakeout_root_rot_gmdc']['file'],0).nodes[0].geometry;rig,_=skeleton(by['foodtraytakeout_cres']['file']);pos,q=rig.world(rig.bind())['root_rot'];mesh=raw.index_groups[0];data=raw.data_groups[mesh.data_group_index];maxerror=0.;points=checks=0;native_shapes={}
 for label,morph in [('WorkbenchChineseTray',None),('WorkbenchChineseTrayOne','foodboxesone'),('WorkbenchChineseTrayEmpty','foodboxesnone')]:
  expected=np.array(data.vertices);index=next(i for i,n in enumerate(raw.morph_names)if n[1]==morph)if morph else None
  if index is not None:
   for i,key in enumerate(data.keys):
    if index in key and data.dVerts[key.index(index)]:expected[i]+=np.array(data.dVerts[key.index(index)][i])
  expected=np.array([rotate(COORDINATES,pos+rotate(q,v))for v in expected]);faces=np.array(mesh.indices).flatten();expected=expected[faces]
  for ext in['modl','mlod']:
   r=subprocess.run([str(B/'build/object_tools/ClothingMeshTool.exe'),'geometry',str(O/'food_assets'/(label+'.'+ext))],capture_output=True,text=True,check=True);draw=json.loads(r.stdout);assert len(draw)==1;draw=draw[0];vertices=np.array([v['position']for v in draw['vertices']]);actual=vertices[draw['indices']];assert actual.shape==expected.shape;(out/(label+'.'+ext+'.geometry.json')).write_text(r.stdout,encoding='utf8');error=np.linalg.norm(actual-expected,axis=1);maxerror=max(maxerror,float(error.max()));assert error.max()<.00005,(label,ext,error.max());points+=len(error);checks+=len(error)
   native_shapes[label,ext]=actual
  assert np.array_equal(native_shapes[label,'modl'],native_shapes[label,'mlod']),'Both visible LODs retain the same shape'
 for a,b in[('WorkbenchChineseTray','WorkbenchChineseTrayOne'),('WorkbenchChineseTrayOne','WorkbenchChineseTrayEmpty')]:assert np.linalg.norm(native_shapes[a,'modl']-native_shapes[b,'modl'],axis=1).max()>.05,'Lost source morph must fail';negative.append('omitted_'+b+'_morph')
 text=json.loads((O/'food_localization/manifest.json').read_text(encoding='utf8'));tables=[read_table((O/'food_localization'/r['file']).read_bytes())for r in text['resources']];assert len(tables)==23 and all(set(t)==set(tables[0])and all(v.strip()and '\ufffd'not in v for v in t.values())for t in tables)
 dump(O/'tests/munchie_food_verification.json',dict(status='PASS',result=result,geometry_checks=checks,serialized_triangle_vertices=points,max_position_error_m=maxerror,languages=23,negative_controls=negative,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in sources+tests},native_game_executed=False,scope='Actual tray/demand controllers with native boundaries simulated; serialized MODL and MLOD full/one/empty vertices compared directly to original GMDC deltas. Eating/render/serialization/robot delivery remain pending.'))
 print('Original tray mesh PASS:',checks,'vertices;',len(negative),'negative controls; 23 languages')

if __name__=='__main__':main()
