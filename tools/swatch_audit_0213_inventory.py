"""Original TXMT/preset differences and alpha-only rebake without UV/layout edits.

Input image is the 0.21.2 DDS. Alpha is regenerated FROM TS2 TXTR + TXMT,
never multiplied onto an already repaired image. RGB texels are byte-preserved.
No files outside research/swatch_audit_0213 are written by this module.
"""
from pathlib import Path
import json,io,sys,math
import numpy as np
from PIL import Image
import build_commercial_objects as c
import build_shop_fixtures as f
from dbpf import read_index,read_resource

B=c.BASE;O=B/'research/swatch_audit_0213';S={**c.BY,**f.BY}
c.trade.original=lambda n:S[n.lower()]
M=json.loads((B/'local_ts3_catalog_repairs/manifest.json').read_text(encoding='utf8'))
OBJECTS={o['label']:o for o in M['objects']}
CACHE={}

def props(material):
 p=dict(f.load_resource(str(S[material.lower()+'_txmt']),0).nodes[0].Mat_properties)
 p.setdefault('stdMatSpecCoef','0,0,0');p.setdefault('stdMatSpecPower','20');p.setdefault('stdMatAlphaBlendMode','none')
 return p

def image(p):
 t=p.get('stdMatBaseTextureName')
 if t:
  t=t.split('!')[-1]+'_txtr'
  if t not in CACHE:CACHE[t]=Image.open(io.BytesIO(c.trade.texture(t))).convert('RGBA')
  return CACHE[t].copy()
 return Image.new('RGBA',(16,16),(255,255,255,round(float(p.get('stdMatUntexturedDiffAlpha','1'))*255)))

def category(p):
 return 'additive'if p.get('stdMatAlphaBlendMode')=='additive'else'blend'if p.get('stdMatAlphaBlendMode')=='blend'else'cutout'if p.get('stdMatAlphaTestEnabled')=='1'else'opaque'

def groups(label):
 obj=OBJECTS[label]
 return json.loads((B/obj['folder']/(label+'.json')).read_text(encoding='utf8'))

def effective(label,variant):
 gs=groups(label);mp=variant.get('mapping',{})
 return [(g,props(mp[str(ix)])if str(ix)in mp else g['properties'])for ix,g in enumerate(gs)]

def corrected_alpha_atlas(label,variant,packed_bytes):
 """Image RGBA, affected-material metadata. RGB from baseline stays exact."""
 result=Image.open(io.BytesIO(packed_bytes)).convert('RGBA');pixels=np.array(result);before=pixels[:,:,:3].copy();x=4;changed=[]
 for ix,(g,p)in enumerate(effective(label,variant)):
  base=image(g['properties']);im=image(p);alpha=float(p.get('stdMatAlphaMultiplier','1'))
  # Recolors use baseline geometry and atlas rectangle size, as original builder.
  im=im.resize(base.size,Image.Resampling.LANCZOS)
  uv=np.array(g.get('source_uv',g['uv']));lo=np.floor(uv.min(axis=0)+1e-5).astype(int);hi=np.maximum(np.ceil(uv.max(axis=0)-1e-5).astype(int),lo+1);span=hi-lo
  w,h=base.width*int(span[0]),base.height*int(span[1])
  if abs(alpha-1)>1e-9:
   a=np.array(im.getchannel('A'));a=np.clip(np.rint(a.astype(float)*alpha),0,255).astype('uint8');tile=np.tile(a,(int(span[1]),int(span[0])))
   # Match the source builder's four padding strips; corners are unused RGBA0.
   # Giving those black corners nonzero alpha would introduce dark mip fringes.
   pixels[4:h+4,x:x+w,3]=tile
   pixels[4:h+4,x-4:x,3]=tile[:,:1]
   pixels[4:h+4,x+w:x+w+4,3]=tile[:,-1:]
   pixels[:4,x:x+w,3]=tile[:1,:]
   pixels[h+4:h+8,x:x+w,3]=tile[-1:,:]
   changed.append(dict(subset=ix,name=g['name'],material=p.get('stdMatBaseTextureName'),multiplier=alpha,rectangle=[x-4,0,w+8,h+8]))
  x+=w+8
 assert np.array_equal(before,pixels[:,:,:3]),'RGB unexpectedly changed'
 return Image.fromarray(pixels),changed

def triangle_alpha_samples(label,variant,packed_bytes,max_triangles=20000):
 """Independent geometry samples: original UV->TXTR vs packed UV->DDS.

 Compare each triangle at 4 interior barycentric points with bilinear wrapping.
 This exercises exact source coordinates, independently of atlas placement.
 """
 atlas=np.array(Image.open(io.BytesIO(packed_bytes)).convert('RGBA'))[:,:,3]/255
 def sample(a,uv,wrap=True):
  h,w=a.shape;uv=np.array(uv);q=uv*[w,h]-.5;lo=np.floor(q).astype(int);frac=q-lo
  x0,y0=lo[:,0],lo[:,1];x1,y1=x0+1,y0+1
  if wrap:x0%=w;x1%=w;y0%=h;y1%=h
  else:x0=np.clip(x0,0,w-1);x1=np.clip(x1,0,w-1);y0=np.clip(y0,0,h-1);y1=np.clip(y1,0,h-1)
  fx,fy=frac[:,0],frac[:,1]
  return a[y0,x0]*(1-fx)*(1-fy)+a[y0,x1]*fx*(1-fy)+a[y1,x0]*(1-fx)*fy+a[y1,x1]*fx*fy
 rows=[]
 for ix,(g,p)in enumerate(effective(label,variant)):
  if category(p)not in ['blend','cutout','additive']:continue
  im=image(p);base=image(g['properties']);im=im.resize(base.size,Image.Resampling.LANCZOS);a=np.array(im)[:,:,3]/255;mul=float(p.get('stdMatAlphaMultiplier','1'));tri=np.array(g['faces'][:max_triangles]);bary=np.array([[1/3]*3,[.6,.2,.2],[.2,.6,.2],[.2,.2,.6]])
  packeduv=np.array(g['uv'])[tri];originaluv=np.array(g.get('source_uv',g['uv']))[tri]
  outuv=np.einsum('bj,tjc->tbc',bary,packeduv).reshape(-1,2);srcuv=np.einsum('bj,tjc->tbc',bary,originaluv).reshape(-1,2)
  expected=sample(a,srcuv)*mul;got=sample(atlas,outuv,False);error=np.abs(expected-got)
  rows.append(dict(subset=ix,name=g['name'],category=category(p),multiplier=mul,samples=len(error),mean_expected=float(expected.mean()),mean_actual=float(got.mean()),mae=float(error.mean()),max_error=float(error.max()),above_01=int((error>.1).sum())))
 return rows

def inventory():
 keys=['stdMatAlphaMultiplier','stdMatAlphaBlendMode','stdMatAlphaTestEnabled','stdMatAlphaRefValue','stdMatUntexturedDiffAlpha','reflectivity','stdMatEnvCubeCoef','stdMatEnvCubeMode','stdMatDiffCoef','stdMatSpecCoef','stdMatSpecPower','stdMatEmissiveCoef']
 variants=[];multiplied=[];category_changes=[]
 for label,obj in OBJECTS.items():
  gs=groups(label)
  for ix,g in enumerate(gs):
   if abs(float(g['properties'].get('stdMatAlphaMultiplier','1'))-1)>1e-9:multiplied.append(dict(label=label,subset=ix,name=g['name'],material=g['material'],category=category(g['properties']),multiplier=g['properties']['stdMatAlphaMultiplier']))
  for vi,v in enumerate(obj['variants']):
   for ix,name in v['mapping'].items():
    ix=int(ix);base=gs[ix]['properties'];alt=props(name);diff={k:[base.get(k),alt.get(k)]for k in keys if base.get(k)!=alt.get(k)};bs,vs=image(base).size,image(alt).size
    if bs!=vs:diff['texture_dimensions']=[bs,vs]
    if diff:variants.append(dict(label=label,variant=vi,subset=ix,name=gs[ix]['name'],base_material=gs[ix]['material'],variant_material=name,base_category=category(base),variant_category=category(alt),diff=diff))
    if category(base)!=category(alt):category_changes.append(variants[-1])
 report=dict(alpha_multiplied_defaults=multiplied,variant_differences=variants,shader_category_changes=category_changes)
 O.mkdir(exist_ok=True);(O/'inventory.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf8');print(json.dumps(dict(default_alpha=multiplied,variants=len(variants),category_changes=category_changes),indent=2))
 return report

if __name__=='__main__':inventory()
