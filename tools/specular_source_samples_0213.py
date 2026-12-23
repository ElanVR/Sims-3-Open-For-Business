"""Sample actual final-package SpecMap at every triangle/preset against TS2 TXMT.

Independent of atlas rectangle construction. Actual native short UVs, selectors,
OBJD preset bindings, compositor destinations and BC3 DDS bytes are read back.
Does not start TS3 or claim to reproduce its lighting/rendering.
"""
from pathlib import Path
import sys,json,subprocess,hashlib,io,xml.etree.ElementTree as ET
from concurrent.futures import ThreadPoolExecutor
from functools import lru_cache
import numpy as np
from PIL import Image
import swatch_audit_0213_inventory as original
from dbpf import read_index,read_resource
B=Path(__file__).resolve().parents[1];S=B/'local_ts3_surface_repairs_0_21_3';O=B/'research/material_audit_0213/specular_source_readback';O.mkdir(parents=True,exist_ok=True)
P=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.3/Elanvr_OpenForBusiness_TS3.package');T=B/'build/object_tools';EXPECTED='30f258667b0adc70a095d8398950fbc6d3f1c7eb2050535fed8d850740a56754'
def sha(raw):return hashlib.sha256(raw).hexdigest()
def call(name,*args):return subprocess.check_output([str(T/(name+'.exe'))]+list(map(str,args)),text=True)
def sample(rgb,uv):
 h,w=rgb.shape[:2];q=np.asarray(uv)*[w,h]-.5;lo=np.floor(q).astype(int);frac=q-lo;x0,y0=lo[:,0]%w,lo[:,1]%h;x1,y1=(lo[:,0]+1)%w,(lo[:,1]+1)%h;fx,fy=frac[:,0,None],frac[:,1,None]
 return rgb[y0,x0]*(1-fx)*(1-fy)+rgb[y0,x1]*fx*(1-fy)+rgb[y1,x0]*(1-fx)*fy+rgb[y1,x1]*fx*fy
@lru_cache(None)
def props(name):return original.props(name)
def main():
 actualsha=sha(P.read_bytes());assert actualsha==EXPECTED,(actualsha,EXPECTED);index={e[:3]:e for e in read_index(P)};manifest=json.loads((S/'specular/manifest.json').read_text());objects={o['label']:o for o in manifest['objects']};sourcegroups={label:original.groups(label)for label in objects};models=[];textures={};catalogfiles={};checks=0
 def check(ok,label):
  nonlocal checks
  if not ok:raise AssertionError(label)
  checks+=1
 for r in manifest['resources']:
  key=r['type'],r['group'],r['instance'];raw=read_resource(P,index[key]);check(sha(raw)==r['sha256'],'Real package resource equals audited overlay '+r['file'])
  if r['type']==0x00b2d882:
   im=np.asarray(Image.open(io.BytesIO(raw)).convert('RGBA'));check(np.all(im[:,:,3]==0),'Specular alpha remains independent from source RGB');textures[r['instance']]=im[:,:,:3].astype(float)/255
  elif r['type']in [0x01661233,0x01d10f34]:
   label=Path(r['file']).stem;ext=Path(r['file']).suffix;path=O/(label+ext);path.write_bytes(raw);models.append(dict(label=label,path=path,key=key))
  elif r['type']==0x319e4f1d:
   label=Path(r['file']).stem;path=O/(label+'.objd');path.write_bytes(raw);catalogfiles[label]=path
 print('Copied actual package:',len(models),'models',len(catalogfiles),'catalogs',len(textures),'DDS',flush=True)
 catalogs={Path(d['file']).stem:d for d in map(json.loads,call('SpecularMapTool0213','catalog-info',O).splitlines())};commands=[]
 for m in models:commands.append(['dump',str(m['path'])])
 cmd=O/'material_commands.json';cmd.write_text(json.dumps(commands));parsed=[json.loads(x)for x in call('material_audit_0213_repair','batch',cmd).splitlines()];check(len(parsed)==len(models),'Every actual model material parsed')
 def geometry(m):
  path=m['path'].with_suffix(m['path'].suffix+'.geometry.json');raw=call('CommercialMeshTool','geometry',m['path']);path.write_text(raw);return [x for x in json.loads(raw)if x['vertices']]
 with ThreadPoolExecutor(max_workers=4)as pool:geometries=list(pool.map(geometry,models))
 print('Decoded every actual native UV/index buffer',flush=True)
 bary=np.array([[1/3,1/3,1/3],[.6,.2,.2],[.2,.6,.2],[.2,.2,.6]]);failures=[];records=[];samplestotal=eligiblemodels=subsetpresets=0;maxerror=0.;worst=None;native_power_exceptions=[]
 for m,parsed,geometry in zip(models,parsed,geometries):
  label=m['label'];gs=sourcegroups[label];draws=parsed['materials'];check(len(geometry)==len(draws)==len(gs),'Original/native subset coverage '+str(m['path']));variants=original.OBJECTS[label]['variants'];obj=objects[label];catalog=catalogs[label];check(len(catalog['presets'])==len(variants)==obj['presets'],'Every native preset available '+label);active=False
  uv_samples={};defaults={}
  for ix,(g,geo,native)in enumerate(zip(gs,geometry,draws)):
   if native['body']['shader']not in ['Phong','PhongAlpha']:continue
   active=True;d={x['field']:x['value']for x in native['body']['fields']};check(d['Specular']==[1,1,1],'Neutral base coefficient makes atlas exact '+label+str(ix));check(d['SpecularMap']['key']['instance']==obj['specular_textures'][0],'Actual default MATD points to this object source atlas '+label+str(ix));check(d['SpecularUVSelector']==d['DiffuseUVSelector'],'Source color/specular use same UV channel '+label+str(ix));check(d['SpecularUVScale']==d['DiffuseUVScale'],'Source color/specular use same tiling '+label+str(ix))
   uv=np.array([v['uv'][0]for v in geo['vertices']]);tri=np.array(geo['indices']).reshape(-1,3);source=np.array(g['uv'])[np.array(g['faces'])];packed=uv[tri];check(packed.shape==source.shape and np.max(np.abs(packed-source))<.00005,'Actual packed UVs match original authored source '+label+str(ix));selector=np.array(d['SpecularUVSelector']);scales=np.array(d['UVScales']);check(selector[0]==scales[0]and selector[1]==selector[2]==0,'Exact GPU short-UV unpacking coefficient '+label+str(ix));tile=np.array(d['SpecularUVScale']);gpu_uv=packed*(selector[0]/scales[0])*tile;uv_samples[ix]=np.einsum('bj,tjc->tbc',bary,gpu_uv).reshape(-1,2);defaults[ix]=d
  eligiblemodels+=active
  for vi,(variant,preset)in enumerate(zip(variants,catalog['presets'])):
   check(preset['id']==vi+1,'Native preset identity remains unique '+label+str(vi));xmlraw=read_resource(P,index[(0x0333406c,0,preset['xml'])]);xml=ET.fromstring(xmlraw);values={x['name']:x['key']for x in preset['textures']};parts=xml.findall('texturePart');ownpart=next((p for p in parts if p.attrib['part']=='ofbAtlas.'+label),None)
   if ownpart is None:
    check(len(parts)==1 and parts[0].attrib['part']=='($partType)','Native compositor part identity '+label);ownpart=parts[0]
   dest=ownpart.find("destination[@textureName='SpecMap']");check(dest is not None,'Native compositor actually updates SpecMap '+label);steps=dest.findall('step');check(len(steps)==1 and steps[0].attrib.get('enableBlending')=='false'and steps[0].attrib.get('colorWrite')=='All','Native specular RGB copied without opacity blend '+label);variable=steps[0].attrib['texture'];check(variable.startswith('($')and variable.endswith(')'),'Native sampler comes from a preset variable '+label);texture=values[variable[2:-1]];check(texture==obj['specular_textures'][vi],'OBJD -> compositor -> selected actual DDS '+label+str(vi));rgb=textures[texture]
   for ix,uv in uv_samples.items():
    p=props(variant['mapping'][str(ix)])if str(ix)in variant['mapping']else gs[ix]['properties'];coef=np.array([float(x)for x in p.get('stdMatSpecCoef','0,0,0').split(',')]);actual=sample(rgb,uv);error=np.abs(actual-coef);maximum=float(error.max());mean=float(error.mean());samplestotal+=len(uv);subsetpresets+=1
    row=dict(label=label,lod=Path(m['path']).suffix,preset=vi+1,subset=ix,original_material=variant['mapping'].get(str(ix),gs[ix]['material']),texture=texture,expected_specular=coef.tolist(),samples=len(uv),mae=mean,max_error=maximum,above_004=int(np.any(error>.04,axis=1).sum()))
    if maximum>maxerror:maxerror=maximum;worst=row
    if maximum>.04:failures.append(row)
    records.append(row)
   native_power_exceptions.extend(dict(label=label,**x)for x in obj.get('uniform_shininess_differences',[]))if Path(m['path']).suffix=='.modl'else None
 native_power_exceptions=list({json.dumps(x,sort_keys=True):x for x in native_power_exceptions}.values())
 report=dict(status='FAIL'if failures else'PASS',package=str(P),package_sha256=actualsha,package_still_same_sha256=sha(P.read_bytes())==actualsha,checks=checks,model_resources=len(models),eligible_model_resources=eligiblemodels,preset_subset_lod_comparisons=subsetpresets,triangle_interior_samples=samplestotal,barycentric_points_per_triangle=bary.tolist(),max_error_budget=.04,measured_max_error=maxerror,worst=worst,failures=failures,source_uniform_shininess_exceptions=native_power_exceptions,original_source_contract='Each effective original TXMT stdMatSpecCoef versus actual selected DDS RGB at all packed triangle interior UVs; MATD.Specular is 1,1,1',game_executed=False,comparisons=records)
 target=B/'research/material_audit_0213/specular_source_samples.json';target.write_text(json.dumps(report,indent=2));print(json.dumps({k:v for k,v in report.items()if k not in ['comparisons','source_uniform_shininess_exceptions']},indent=2));assert not failures,'Actual source-specular sampling errors exceed0.04'
if __name__=='__main__':main()
