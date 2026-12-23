"""Exercise corrected object motion and footprint factories in isolated staging."""
import io,json,subprocess,sys,shutil
import numpy as np
from prepare_orientation_0267 import B,O,sha
sys.path[:0]=[str(B),str(B/'tools')]
from animation_retarget import rotate
from s3py.animation import ClipResource
from s3py.helpers import FNV32
import build_clothing_animations as c
import build_trade_animations as trade
def read(p):
 r=ClipResource();r.read(io.BytesIO(p.read_bytes()));return r
def frame(curve,n):return next((f.data for f in curve.frames if f.frame_index==n),curve.frames[0].data)
def main():
 folder=O/'factory_motion';folder.mkdir(exist_ok=True);c.OUT=folder;trade.OUT=folder;trade.A=c.SOURCE;trade.RESOURCES=[];trade.CLIPS=[]
 m=json.loads((O/'manifest.json').read_text());rows={(r['type'],r['group'],r['instance']):r for r in m['resources']};old=json.loads((B/'local_ts3_clothing_animations/manifest.json').read_text());checks=0
 for label in ['FittingBooth','FittingBoothModern','ClothingRack','ClothingRackPremium']:
  chosen=next(r for r in old['clips']if r.get('morph_bone_label')==label and r['name'].startswith('a2o_')and r['source'].endswith('getIn'if label.startswith('FittingBooth')else'compareSelf'))
  record=c.object_clip(chosen['source'],chosen['source_cres'],'booth'if label.startswith('FittingBooth')else'rack','FrameFactory'+label,'a',chosen['duration_ms'],aliases=False)
  generated=read(folder/record['file']);accepted=read(O/rows[chosen['type'],chosen['group'],chosen['instance']]['file']);reference={t.track_key:t for t in accepted.clip.tracks}
  for t in generated.clip.tracks:
   assert t.track_key in reference;u=reference[t.track_key]
   for a,z in [(t.positions,u.positions),(t.orientations,u.orientations)]:
    if not a:continue
    assert z
    for n in sorted({0,min(generated.clip.max_frame_count-1,accepted.clip.max_frame_count-1)//2,min(generated.clip.max_frame_count-1,accepted.clip.max_frame_count-1)}):
     x=np.array(frame(a,n));y=np.array(frame(z,n));error=np.linalg.norm(x-y)if a is t.positions else min(np.linalg.norm(x-y),np.linalg.norm(x+y));assert error<.005,(label,t.track_key,n,error);checks+=1
 # Compile the source footprint generator into its own directory, then compare
 # it against the frozen old physical shapes through an independent native reader.
 deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks']
 for dll in(B/'build/object_tools').glob('*.dll'):shutil.copyfile(dll,folder/dll.name)
 exe=folder/'ClothingPhysicsTool.exe';subprocess.run(['C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe','/nologo','/reference:System.Web.Extensions.dll','/reference:System.Core.dll','/out:'+str(exe)]+['/reference:'+str(B/'build/object_tools'/(d+'.dll'))for d in deps]+[str(B/'tools/ClothingPhysicsTool.cs')],check=True)
 pairs=[]
 for obj in m['objects']:
  path=folder/(obj['label']+'.ftpt');subprocess.run([str(exe),'footprint',str(B/'research/clothing/native/Dresser_2D1880D46FE4B5A5.ftpt'),str(path),f"{obj['keys']['Footprint']:016X}",obj['label']],check=True);pairs.append([str(B/'local_ts3_clothing_objects'/(obj['label']+'.ftpt')),str(path)])
 path=folder/'footprint_pairs.json';path.write_text(json.dumps(pairs));p=subprocess.run([str(O/'ClothingFrameProbe0267.exe'),str(path)],capture_output=True,text=True,check=True);physics=json.loads(p.stdout)
 # The other exporters use clothing.make_rig under their own scoped axis.
 runner=(B/'tools/verify_orientation_factories_0215.py').read_text().replace("B=Path(__file__).resolve().parents[1]","B=Path.cwd()").replace("OUT=O/'factory_check';OUT.mkdir(exist_ok=True)","OUT=Path("+repr(str(O/'commercial_factory'))+");OUT.mkdir(exist_ok=True)")
 path=folder/'commercial_factory_runner.py';path.write_text(runner,encoding='utf8');p=subprocess.run([sys.executable,str(path)],cwd=B,capture_output=True,text=True,check=True);(folder/'commercial_factory.log').write_text(p.stdout+p.stderr)
 report=dict(status='PASS',motion_factory_models=4,motion_checks=checks,footprint_models=10,native_physics=physics,commercial_factory=json.loads((O/'commercial_factory/result.json').read_text()),native_game_executed=False)
 (O/'factory_verification.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
if __name__=='__main__':main()
