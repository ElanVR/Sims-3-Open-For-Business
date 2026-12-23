"""Static mesh preview from the serialized TS3 resource, not a game screenshot."""
from pathlib import Path
import json,subprocess
import numpy as np
from PIL import Image,ImageDraw,ImageFont
B=Path(__file__).resolve().parents[1]
meshes=json.loads(subprocess.check_output([str(B/'build/object_tools/RestockMeshTool.exe'),'geometry',str(B/'local_ts3_customer_indicator/Glyph.modl')],text=True))
tri=np.concatenate([np.array([v['position']for v in m['vertices']])[np.array(m['indices']).reshape(-1,3)]for m in meshes]);tri[:,:,1]-=.46
font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',22)
result=Image.new('RGB',(1000,350),(237,242,247));draw=ImageDraw.Draw(result);draw.text((24,12),'Mesh original de TS2 en el recurso de TS3 · vista estática',font=font,fill=(30,40,50))
light=np.array([-.4,.7,1.]);light/=np.linalg.norm(light)
for k,degrees in enumerate((0,45,90,135)):
 image=Image.new('RGB',(880,1000),(237,242,247));d=ImageDraw.Draw(image);a=np.deg2rad(degrees)
 R=np.array([[np.cos(a),0,np.sin(a)],[0,1,0],[-np.sin(a),0,np.cos(a)]]);points=tri@R.T
 for f in sorted(points,key=lambda p:p[:,2].mean()):
  n=np.cross(f[1]-f[0],f[2]-f[0]);n/=max(1e-12,np.linalg.norm(n));brightness=.43+.57*max(0,float(n@light))
  colour=tuple(int(255*c*brightness)for c in(.25,.8,.38));polygon=[(440+v[0]*6000,500-v[1]*6000)for v in f];d.polygon(polygon,fill=colour)
 result.paste(image.resize((220,250),Image.Resampling.LANCZOS),(15+k*250,60));draw.text((100+k*250,310),str(degrees)+'°',font=font,fill=(30,40,50))
out=B/'build/purchase_glyph_preview.png';result.save(out);print(out)
