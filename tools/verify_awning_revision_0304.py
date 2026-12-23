"""Build-mode ownership, native sizing replay and transactional wall reflow.

Executes production C# with explicit boundaries, never the native game/render.
The catalog size methods in the boundary are copied from the installed UI DLL.
"""
from pathlib import Path
import os,sys,json,hashlib,importlib.util,subprocess,shutil,re
import numpy as np
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/awning_revision_0_30_4');T=O/'tests';T.mkdir(exist_ok=True)
sys.path[:0]=[str(B/'tools'),str(B)]
from localization_test_support_0300 import compiler_args
from dbpf import read_index,read_resource
from package_mod import fnv
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
spec=importlib.util.spec_from_file_location('awning0270',B/'tests/run_awning_tool_0270.py');m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
boundary=T/'Boundary.cs';boundary.write_text(m.boundary_source(),encoding='utf8')
def run(name,sources,native=False):
 exe=T/(name+'.exe');compiler='C:/Windows/Microsoft.NET/Framework/'+('v4.0.30319'if native else'v3.5')+'/csc.exe'
 args=[compiler,'/nologo','/r:System.Xml.dll','/out:'+str(exe)]
 if native:
  iface=B/'local_refs/SimIFace.dll';args+=['/r:'+str(iface)];shutil.copyfile(iface,T/'SimIFace.dll')
 args=compiler_args(args+list(map(str,sources)));r=subprocess.run(args,capture_output=True,text=True);compiled=r.returncode==0
 if compiled:r=subprocess.run([str(exe)],capture_output=True,text=True,env={**os.environ,'OFB_AWNING_LAYOUT_ROOT':str(B/'ui/awning_tool/layouts')})
 result=dict(compiled=compiled,exit_code=r.returncode,stdout=r.stdout,stderr=r.stderr,sources={str(p):sha(p)for p in sources});(T/(name+'.json')).write_text(json.dumps(result,indent=2));return result
def require(r,success=True):
 assert r['compiled']and (r['exit_code']==0 if success else r['exit_code']!=0),r
def main():
 native_controller=(B/'research/business_buildbuy/BuildController.cs').read_text()
 replay=(B/'tests/AwningInputBoundary.cs').read_text().replace('\n ResizeCalls++;','')
 for name in ['ResizeCatalogGrid','GetNumColumnsToDisplay','GetCatalogWidthToDisplayAllItems']:
  match=re.search(r'\t(?:public|private) static [^\n]+\b'+name+r'\([^\n]+\)\s*\{',native_controller);start=match.start();end=match.end();depth=1
  while depth:depth+=(native_controller[end]=='{')-(native_controller[end]=='}');end+=1
  assert native_controller[start:end]in replay,name
 sources=[B/('src/'+n+'.cs')for n in ['AwningDrag','AwningGrid','AwningBuilder','AwningCatalog','AwningToolUI','AwningSceneInput','AwningMarker']]+[boundary,B/'tests/AwningInputBoundary.cs',B/'tests/AwningInputTests.cs']
 current=run('integration',sources);require(current)
 baseline=list(sources);baseline[4]=O/'baseline/ui/awning_tool/scripts/AwningToolUI.cs';old=run('baseline_context',baseline);require(old,False);assert 'BuildController owns the awning catalog'in old['stderr']
 runtime=[B/('src/'+n+'.cs')for n in ['AwningGrid','AwningBuilder','AwningCatalog']]+[B/'tests/AwningRuntimeBoundary.cs',B/'tests/AwningRuntimeTests.cs'];world=run('world',runtime);require(world)
 # Negative control: retain the old occupancy-only affected-set body. Both
 # versions compile with the same public API; only wall detection is removed.
 source=(B/'src/AwningBuilder.cs').read_text();start=source.index('   // Occupancy alone cannot detect walls');end=source.index('return keys;',start)
 negative=T/'AwningBuilderOccupancyOnly.cs';negative.write_text(source[:start]+'   }'+source[end:])
 # The loop just before the comment is already closed; remove that extra brace.
 negative.write_text(negative.read_text().replace('   }\n   }return keys;','   }\n   return keys;',1))
 oldworld=list(runtime);oldworld[1]=negative;control=run('baseline_wall_reflow',oldworld);require(control,False);assert 'adding wall replaces isolated mesh'in control['stderr']
 topology=[B/'tests/AwningOrientationTests0271.cs',B/'src/AwningGrid.cs',B/'src/AwningCatalog.cs'];orientation=run('orientation',topology,True);require(orientation)
 oldgrid=O/'baseline/modules/core/build_buy/AwningGrid.cs';badtop=list(topology);badtop[1]=oldgrid;bad=run('baseline_junctions',badtop,True);require(bad,False);assert 'four-way broad/narrow junction'in bad['stderr']
 # Read installed native grid XML and check the dimensions used in replay.
 game=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/Game/Bin/UI/UI.package');row=next(e for e in read_index(game)if e[0]==0x025c95b6 and e[2]==fnv('BuildExpandableCatalogGrid'));raw=read_resource(game,row)
 (O/'BuildExpandableCatalogGrid.xml').write_bytes(raw)
 import xml.etree.ElementTree as E
 grid=next(o for o in E.fromstring(raw).iter('object')if o.get('cls')=='ItemGrid')
 for prop,value in [('CellArea','54,54'),('CellPadding','0,0,-2,0'),('GridPadding','6,10,13,4')]:assert grid.find("prop[@name='"+prop+"']").get('value')==value
 # Independent geometric evidence: the broad quarters of the original QT
 # and QCross are asymmetric. Do not infer them from names or old constants.
 import build_commercial_objects as C
 from build_trade_objects import skeleton
 from animation_retarget import rotate
 geometry=[]
 for piece,wanted in [('QT',6),('QCross',14)]:
  stem='awningSlantBlue'+piece;cres=C.original(stem+'_cres');mesh=C.original(stem+'_tslocator_gmdc');rig,_=skeleton(cres);rig_world=rig.world(rig.bind());pos,q=rig_world.get('root_rot',rig_world[rig.names[0]])
  vertices=np.array([rotate(q,np.array(v))+pos for g in C.subsets(stem+'_tslocator_gmdc','root_rot')for v in g['vertices']]);native=np.column_stack((-vertices[:,0],vertices[:,2],vertices[:,1]));high=native[native[:,1]>2.77];mask=0
  for i,(x,z)in enumerate([(1,1),(1,-1),(-1,-1),(-1,1)]):
   if len(high[(high[:,0]*x>.35)&(high[:,2]*z>.35)]):mask|=1<<i
  assert mask==wanted,(piece,mask)
  geometry.append(dict(piece=piece,broad_diagonal_mask=mask,mesh=str(mesh),mesh_sha256=sha(mesh),cres=str(cres),cres_sha256=sha(cres)))
 # Production localization must remain the proven crash-safe implementation.
 assert (B/'modules/shared/localization/OFBLocalization.cs').read_bytes()==(O/'baseline/modules/shared/localization/OFBLocalization.cs').read_bytes()
 report=dict(status='PASS',version='0.30.4',integration=current,world=world,orientation=orientation,negative_controls=[old,control,bad],original_geometry=geometry,native_grid_sha256=hashlib.sha256(raw).hexdigest(),native_game_executed=False)
 (O/'verification.json').write_text(json.dumps(report,indent=2));print(current['stdout'],world['stdout'],orientation['stdout'],'PASS: 3 negative controls; original geometry and native sizing contract')
if __name__=='__main__':main()
