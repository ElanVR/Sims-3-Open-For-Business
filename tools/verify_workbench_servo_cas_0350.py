"""Independent serialized CAS skin/palette/texture checks and software preview.

The image is not the native TS3 renderer and cannot certify its shaders.
"""
import sys,json,subprocess,hashlib,struct,math
from pathlib import Path
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
from PIL import Image,ImageDraw
from animation_retarget import target_skeleton,rotate,inverse
from research_workbenches_0350 import O,dump
N=O/'research/servo_native';OUT=O/'servo_cas';COUNT=0
def check(test,label):
 global COUNT
 COUNT+=1
 if not test:raise AssertionError(label)
def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def skcon(raw):
 import io
 s=io.BytesIO(raw);version,count=struct.unpack('<II',s.read(8));check(version==1,'Native skcon version');names=[]
 for _ in range(count):
  length=shift=0
  while True:
   b=s.read(1)[0];length|=(b&127)<<shift;shift+=7
   if b<128:break
  names.append(s.read(length).decode('utf-16be'))
 check(struct.unpack('<I',s.read(4))[0]==count,'skcon matrix count');matrices=np.frombuffer(s.read(count*48),dtype='<f4').reshape(count,4,3);check(not s.read(),'No unread skeleton bytes');return dict(zip(names,matrices))
def draw(meshes,angle):
 width,height=400,560;cy,sy=math.cos(angle),math.sin(angle);pitch=-.08;cp,sp=math.cos(pitch),math.sin(pitch);view=np.array([[cy,0,-sy],[sp*sy,cp,sp*cy],[cp*sy,-sp,cp*cy]]);allpoints=np.array([v['position']for mesh,tex in meshes for v in mesh['vertices']]);center=(allpoints.min(0)+allpoints.max(0))/2;scale=485/np.ptp((allpoints-center)@view.T,axis=0)[1];pixels=np.full((height,width,3),230,np.uint8);depth=np.full((height,width),-np.inf)
 for mesh,texture in meshes:
  original=np.array([v['position']for v in mesh['vertices']]);points=(original-center)@view.T;points[:,0]=width/2+scale*points[:,0];points[:,1]=height/2-scale*points[:,1];uv=np.array([v['uv']for v in mesh['vertices']]);tex=np.array(Image.open(texture).convert('RGBA'))
  for face in mesh['faces']:
   tri=points[face];a,b,c=tri;x0=max(0,int(np.floor(tri[:,0].min())));x1=min(width,int(np.ceil(tri[:,0].max()))+1);y0=max(0,int(np.floor(tri[:,1].min())));y1=min(height,int(np.ceil(tri[:,1].max()))+1)
   if x0>=x1 or y0>=y1:continue
   den=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
   if abs(den)<1e-8:continue
   x,y=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5);wa=((b[1]-c[1])*(x-c[0])+(c[0]-b[0])*(y-c[1]))/den;wb=((c[1]-a[1])*(x-c[0])+(a[0]-c[0])*(y-c[1]))/den;wc=1-wa-wb;z=wa*a[2]+wb*b[2]+wc*c[2];region=depth[y0:y1,x0:x1];mask=(wa>=0)&(wb>=0)&(wc>=0)&(z>region+1e-6);u=uv[face];at=wa[...,None]*u[0]+wb[...,None]*u[1]+wc[...,None]*u[2];rgba=tex[np.floor(np.mod(at[...,1],1)*tex.shape[0]).astype(int),np.floor(np.mod(at[...,0],1)*tex.shape[1]).astype(int)];mask&=rgba[...,3]>0;pixels[y0:y1,x0:x1][mask]=rgba[...,:3][mask];region[mask]=z[mask]
 return Image.fromarray(pixels)
def main():
 stage=json.loads((OUT/'manifest.json').read_text(encoding='utf8'));plan=json.loads((OUT/'build_plan.json').read_text(encoding='utf8'));libs=B/'build/object_tools';vendor=N/'vendor';csc='C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe';deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks','System.Custom'];exe=libs/'WorkbenchCasMeshProbe0350.exe';r=subprocess.run([csc,'/nologo','/out:'+str(exe),'/reference:System.Web.Extensions.dll',*['/reference:'+str(libs/(n+'.dll'))for n in deps],str(B/'tools/WorkbenchCasMeshProbe0350.cs')],capture_output=True,text=True);check(r.returncode==0,r.stdout+r.stderr)
 files=[OUT/r['file']for r in stage['resources']if r['type']in[0x015a1849,0x736884f1]];r=subprocess.run([str(exe),'--geometry',*map(str,files)],capture_output=True,text=True);check(r.returncode==0,r.stdout+r.stderr);packed=json.loads(r.stdout);dump(OUT/'independent_geometry.json',packed);by={Path(r['file']).name:r['chunks'][0]for r in packed}
 bones=skcon((OUT/'Servo.skcon').read_bytes());target=target_skeleton();world=target.world(target.bind())
 for name,mat in bones.items():
  p,q=world[name];rotation=np.array([rotate(q,v)for v in np.eye(3)]);check(np.max(abs(rotation@mat[:3]-np.eye(3)))<1e-5,'Inverse bind rotation cancels actual auRig');check(np.linalg.norm(p@mat[:3]+mat[3])<1e-5,'Inverse bind translation cancels actual auRig')
 for recipe in plan['geometry']:
  g=by[Path(recipe['file']).name];check(g['shader']=='SimSkin','Native SimSkin shader retained');check(g['bones']==recipe['bone_hashes'],'Actual bone hashes');check(g['geometry']['faces']==recipe['faces'],'Actual source topology');check(g['keys'][g['skinIndex']]==recipe['references'][3],'Private native skeleton binding')
  for a,b in zip(g['geometry']['vertices'],recipe['vertices']):
   check(np.max(abs(np.array(a['position'])-b['position']))<2e-7,'Serialized native-rest vertex');check(abs(sum(a['weights'])-1)<1e-6,'Normalized four weights');check(all(((a['joints']>>(8*i))&255)<len(g['bones'])for i in range(4)),'All joints are palette indices');check(np.max(abs(np.array(a['normal'])-b['normal']))<1e-6,'Original retargeted normal');check(np.max(abs(np.array(a['uv'])-b['uv']))<1e-6,'Original UV preserved')
 for row in stage['resources']:check(sha(OUT/row['file'])==row['sha256'],'Actual resource hash')
 panels=[]
 for gender in['Male','Female']:
  meshes=[(by[gender+part+'.lod1.geom']['geometry'],OUT/(gender+part+'.dds'))for part in['Body','Head']]
  for angle in[0,.6]:panels.append(draw(meshes,angle))
 image=Image.new('RGB',(1600,600),'white');d=ImageDraw.Draw(image)
 for i,panel in enumerate(panels):image.paste(panel,(i*400,20))
 d.text((10,580),'Actual serialized Servo meshes and original textures. Software projection; native TS3 rendering remains untested.',fill='black');image.save(OUT/'Servo_software_preview.png')
 report=dict(status='PASS',checks=COUNT,resources=len(stage['resources']),meshes=len(plan['geometry']),actual_tool_sha256=sha(B/'tools/WorkbenchCasMeshProbe0350.cs'),native_game_executed=False,preview=str(OUT/'Servo_software_preview.png'));dump(O/'tests/servo_cas_verification.json',report);print('Servo CAS PASS:',COUNT,'checks;',len(plan['geometry']),'meshes;',len(bones),'native bones')
if __name__=='__main__':main()
