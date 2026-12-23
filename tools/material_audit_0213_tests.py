"""Independent native MATD assertions, old regression reproduction and channels.

This exercises real s3pi resources. It does not claim game-rendering validation.
"""
from pathlib import Path
import subprocess,json
B=Path(__file__).resolve().parents[1];O=B/'research/material_audit_0213/tests';O.mkdir(parents=True,exist_ok=True);T=B/'build/object_tools';R=T/'material_audit_0213_repair_selftest.exe';F=T/'material_audit_0213_fixture_selftest.exe';checks=0
def check(v,label):
 global checks
 if not v:raise AssertionError(label)
 checks+=1
def compile(name,extra=()):
 deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks']+list(extra);out=T/(name+'_selftest.exe')
 subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/reference:System.Web.Extensions.dll','/reference:System.Core.dll','/out:'+str(out)]+['/reference:'+str(T/(x+'.dll'))for x in deps]+[str(B/'tools'/(name+'.cs'))],check=True)
 return out
def run(*args):return json.loads(subprocess.check_output([str(R)]+list(map(str,args)),text=True))
def material(m):return{k['field']:k['value']for k in m['body']['fields']}
def main():
 compile('material_audit_0213_repair');compile('material_audit_0213_fixture')
 for label in ['DecraChill','FoodShrine','JustShelves','StockStackCube']:
  old=B/'local_ts3_catalog_repairs'/(label+'.modl');out=O/(label+'.modl');source=json.loads((B/'local_ts3_catalog_repairs'/(label+'.materials.json')).read_text())
  run('repair',old,out,B/'local_ts3_catalog_repairs'/(label+'.materials.json'),label);oldm=run('dump',old)['materials'];newm=run('dump',out)['materials'];verify=run('verify',old,out)
  check(verify['non_material_chunks_preserved']>0,'Native geometry,bounds,rig chunks preserved '+label);check(len(newm)==len(source),'Actual subset coverage '+label)
  check(len({m['body']['name']for m in newm})==len(newm),'Each subset has unique native identity '+label)
  for n,(before,after,g)in enumerate(zip(oldm,newm,source)):
   b=material(before);d=material(after);p=g['properties'];check(d.get('DiffuseMap')==b.get('DiffuseMap'),'Exact original diffuse DDS ref '+label+str(n));scales=d['UVScales']
   for k,v in d.items():
    if k.endswith('UVSelector')and isinstance(v,list):check(all(x==0 or abs(x-scales[i])<1e-10 for i,x in enumerate(v)),'Renderer chooses same scaled UV channel '+label+str(n)+k)
   if p.get('stdMatAlphaTestEnabled')=='1':
    check(b['AlphaMaskThreshold'][0]<1,'Old normalized cutoff regression reproduced');check(d['AlphaMaskThreshold']==[float(p['stdMatAlphaRefValue'])],'Native byte alpha cutoff '+label+str(n));check(d['AlphaMap']['key']==d['DiffuseMap']['key'],'Native alpha sampler uses same exact DDS '+label+str(n))
   if after['body']['shader']=='GlassForObjects':check(d['Diffuse']==b['Diffuse']and d['Transparency']==b['Transparency'],'Uniform glass opacity not multiplied twice')
 # Exercise both permanent asset-conversion entry points, in addition to the
 # installed-asset repair. Write solely into this diagnostic directory.
 mesh_tool=compile('CommercialMeshTool');catalog_tool=compile('CatalogRepairTool',['s3pi.CatalogResource'])
 factory=O/'DecraChill.future_factory.modl';subprocess.run([str(mesh_tool),'convert',str(B/'research/retail_0_6/native/01661233_18000001_0000000018D0EFEE.bin'),str(B/'local_ts3_shop_fixtures/DecraChill.json'),str(factory),'0123456789ABCDEF','FEDCBA9876543210','0','animated',str(B/'local_ts3_shop_fixtures/DecraChill.skin.json')],stdout=subprocess.PIPE,check=True)
 fixed=O/'DecraChill.future_catalog.modl';subprocess.run([str(catalog_tool),'model',str(factory),str(fixed),str(B/'local_ts3_shop_fixtures/DecraChill.json'),'presets',str(B/'research/catalog_repairs/EndTable.modl'),'ofbAtlas.DecraChill'],stdout=subprocess.PIPE,check=True)
 for file in [factory,fixed]:
  mats=run('dump',file)['materials'];check(len(mats)==4,'Permanent converters preserve every subset')
  for m in mats:
   d=material(m);scales=d['UVScales']
   for k,v in d.items():
    if k.endswith('UVSelector')and isinstance(v,list):check(all(x==0 or abs(x-scales[n])<1e-10 for n,x in enumerate(v)),'Permanent converter writes actual selected UV scale')
   if m['body']['shader']=='PhongAlpha':check(d['AlphaMap']['key']==d['DiffuseMap']['key'],'Permanent converter binds native alpha sampler')
  check([material(m)['AlphaMaskThreshold'][0]for m in mats[:2]]==[127,127],'Permanent converters use original byte cutoff')
 fixture=O/'three_channels.modl';fixed=O/'three_channels_fixed.modl';subprocess.run([str(F),str(B/'local_ts3_catalog_repairs/JustShelves.modl'),str(fixture)],check=True);before=run('dump',fixture)['materials'];run('repair',fixture,fixed,'-');after=run('dump',fixed)['materials'];run('verify',fixture,fixed)
 for a,b in zip(before,after):
  d=material(b);check(d['DiffuseUVSelector']==[0,.25,0],'UV1 selection retained');check(d['SpecularUVSelector']==[0,0,.5],'UV2 selection retained');check(d['NormalMapUVSelector']==[.125,0,0],'UV0 selection retained');check(a['body']['name']==b['body']['name']and a['body']['shader']==b['body']['shader'],'Generic mode leaves identity/shader unchanged');check({k:v for k,v in material(a).items()if not k.endswith('UVSelector')}=={k:v for k,v in d.items()if not k.endswith('UVSelector')},'Generic mode changes only present selectors')
 invalid=O/'invalid_channels.modl';subprocess.run([str(F),str(fixture),str(invalid),'invalid'],check=True);r=subprocess.run([str(R),'repair',str(invalid),str(O/'must_not_exist.modl'),'-'],stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True);check(r.returncode!=0 and 'Selected UV channel'in r.stderr,'Invalid UV channel rejected before writing')
 native=[json.loads(x)for x in (B/'research/material_audit_0213/materials.jsonl').read_text().splitlines()][:60];contracts=[]
 for row in native:
  for m in row['materials']:
   d={x['field']:x['value']for x in m['fields']}
   if m['shader']=='PhongAlpha'and d.get('AlphaMaskThreshold',[0])[0]>1:contracts.append((row['file'],d['AlphaMaskThreshold'][0]))
 check(len(contracts)>=3,'Multiple independent shipped byte-valued alpha-test references')
 result=dict(status='PASS',checks=checks,native_cutout_examples=contracts,game_executed=False);(O/'result.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
if __name__=='__main__':main()
