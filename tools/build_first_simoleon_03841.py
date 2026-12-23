"""0.38.41 original TS2 «First Simoleon Award» (framed first simoleon) as a private TS3 wall object.

Source: tools/research_first_simoleon_03841.py (EP3 'signFirstSimolean' wall model, its SHPE materials and textures).
Reuses the proven commercial wall-sign pipeline (tools/build_commercial_objects.build, as the 0.21 shop signs):
rig, GMDC geometry (pre-turned 180 degrees: the award faces +Y, the shop signs -Y) registered to the native painting wall plane, atlas, MODL/MLOD, walkable footprint, RSLT, VPXY,
OBJD/OBJK (hidden from Buy mode: TS2 only grants it, it is never sold). Script class
Sims3.Gameplay.Objects.ElanvrBusiness.FirstSimoleonAward; instance name ElanvrOFBFirstSimoleonAward (NGMP alias).
Output: D:/TS3_Modding_Build/OFB/first_simoleon_0_38_41/assets (manifest.json). Never touches the commercial stage.
"""
from pathlib import Path
import sys,json,struct,subprocess,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_commercial_objects as cm
from package_mod import fnv
S=Path('D:/TS3_Modding_Build/OFB/first_simoleon_0_38_41');A=S/'research/assets';O=S/'assets'
LABEL='FirstSimoleonAward'
COMPRESS=r'''
import sys,io,json,hashlib,struct
from pathlib import Path
sys.path.insert(0,sys.argv[1]);sys.path.insert(0,sys.argv[1]+'/tools')
import compress_commercial_dds as c
from PIL import Image
import numpy as np
assert c.PIL.__version__.startswith('12.')
png=Path(sys.argv[2]);src=Image.open(png).convert('RGBA');raw=c.encode(src);dec=np.array(Image.open(io.BytesIO(raw)).convert('RGBA'));o=np.array(src)
vis=o[:,:,3]>0;err=float(np.abs(o[:,:,:3].astype(float)-dec[:,:,:3].astype(float))[vis].mean())
assert err<=8,err
png.with_suffix('.dds').write_bytes(raw);print(json.dumps(dict(file=png.with_suffix('.dds').name,dimensions=list(src.size),bytes=len(raw),mips=struct.unpack_from('<I',raw,28)[0],mean_rgb_error=err)))
'''
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 rows=json.loads((A/'assets.json').read_text(encoding='utf8'));O.mkdir(parents=True,exist_ok=True)
 cm.ROWS=rows;cm.BY={r['name'].lower():Path(r['file'])for r in rows};cm.A=A;cm.O=O
 cm.clothing.O=O;cm.materials.O=O;cm.materials.original=cm.original;cm.trade.original=cm.original;cm.materials.texture=lambda n:cm.trade.texture(n)
 # The shared wall step turns a sign 180 degrees ([-x,-y]): the TS2 shop signs face -Y, this award faces +Y, so the
 # bench (0.38.41 run 20261214_025953) showed its dark frame back. Pre-turning it 180 degrees about the vertical cancels
 # that turn: the wall step then only registers its back to the painting wall plane (run 20261214_030858: front out).
 shared=cm.subsets
 def turned(*args,**kwargs):
  groups=shared(*args,**kwargs)
  for g in groups:g['vertices']=[[-v[0],-v[1],v[2]]for v in g['vertices']];g['normals']=[[-v[0],-v[1],v[2]]for v in g['normals']]
  return groups
 cm.subsets=turned
 r=cm.build(LABEL,'signFirstSimolean_cres',[('signFirstSimolean_root_rot_gmdc','root_rot',{},None)],LABEL,'First Simoleon Award',
  'Original TS2 award granted at the first sale of a business.',0,wall=True,radius=0,catalog=False)
 out=subprocess.run([sys.executable,'-c',COMPRESS,str(B),str(O/(LABEL+'.png'))],capture_output=True,text=True)
 if out.returncode:raise SystemExit(out.stdout+out.stderr)
 dds=json.loads(out.stdout.strip().splitlines()[-1])
 for res in r['resources']:res['sha256']=sha(O/res['file'])
 aliases=[('ElanvrOFB'+LABEL,r['keys']['OBJD'])];p=O/'FirstSimoleonAward.ngmp'
 p.write_bytes(struct.pack('<II',1,len(aliases))+b''.join(struct.pack('<QQ',fnv(n),k)for n,k in aliases))
 resources=r['resources']+[dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OpenForBusiness.FirstSimoleon.Products'),file=p.name,sha256=sha(p))]
 manifest=dict(version='0.38.41',object=r,resources=resources,texture=dds,ts2_source=dict(objd_group='7F1CB141',guid='908F7829',model='signFirstSimolean',award_bhav='7FD46CD0:04FE'),
  provenance='Original TS2 EP3 mesh/textures converted into private TS3 resources; native TS3 donor containers (Dresser footprint/slots/vpxy, retail MODL/MLOD).',
  in_game_tested=False)
 (O/'manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf8')
 print('FIRST SIMOLEON',r['triangles'],'triangles',len(resources),'resources',dds)
if __name__=='__main__':main()
