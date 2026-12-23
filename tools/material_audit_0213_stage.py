"""Independent readback of all staged 0.21.3 models before packaging."""
from pathlib import Path
import sys,json,subprocess,hashlib
from dbpf import read_index
B=Path(__file__).resolve().parents[1];D=B/'local_ts3_surface_repairs_0_21_3';O=B/'research/material_audit_0213/stage1';O.mkdir(parents=True,exist_ok=True);T=B/'build/object_tools/material_audit_0213_repair.exe'
def main():
 m=json.loads((D/'manifest.json').read_text());commands=[]
 for row in m['models']:commands.extend([['verify',str(D/row['before']),str(D/row['file'])],['dump',str(D/row['before'])]])
 cmd=O/'commands.json';cmd.write_text(json.dumps(commands));raw=subprocess.check_output([str(T),'batch',str(cmd)],text=True);(O/'native_readback.jsonl').write_text(raw);rows=[json.loads(x)for x in raw.splitlines()];assert len(rows)==2*len(m['models']);checks=selectors=alpha=cutout=preserved=meshcount=changed=0
 keys={e[:3]for e in read_index(Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.2/Elanvr_OpenForBusiness_TS3.package'))}|{(r['type'],r['group'],r['instance'])for r in m['resources']}
 def check(ok,label):
  nonlocal checks
  if not ok:raise AssertionError(label)
  checks+=1
 for n,model in enumerate(m['models']):
  result=rows[2*n];old=rows[2*n+1]['materials'];new=result['parsed']['materials'];preserved+=result['non_material_chunks_preserved'];check(len(old)==len(new),'Native subset count '+model['file']);source=json.loads((B/model['source']).read_text())if model['source']else None
  if source is not None:check(len(source)==len(new),'Source/native draw subset coverage '+model['file'])
  changed+=(D/model['file']).read_bytes()!=(D/model['before']).read_bytes()
  for ix,(a,b)in enumerate(zip(old,new)):
   meshcount+=1;d={x['field']:x['value']for x in b['body']['fields']};before={x['field']:x['value']for x in a['body']['fields']};check(a['body']['name']==b['body']['name'],'Stored design binding intact '+model['file']);check(d.get('DiffuseMap')==before.get('DiffuseMap'),'Original diffuse resource reference preserved '+model['file']);scales=d.get('UVScales')
   for name,v in d.items():
    if name.endswith('UVSelector')and isinstance(v,list)and scales:
     check(all(x==0 or abs(x-scales[i])<1e-10 for i,x in enumerate(v)),'Renderer selector coefficient '+model['file']+name);selectors+=1
    if isinstance(v,dict)and v.get('key')is not None:
     k=v['key'];check((k['type'],k['group'],k['instance'])in keys,'Material image dependency exists '+model['file']+name)
   if b['body']['shader']=='PhongAlpha':check('AlphaMap'in d and d['AlphaMap']['key']==d['DiffuseMap']['key'],'Native alpha uses exact diffuse image '+model['file']);check(d.get('AlphaMaskThreshold',[0])[0]==0 or d['AlphaMaskThreshold'][0]>=1,'Native alpha cutoff uses byte units '+model['file']);alpha+=1
   if b['body']['shader']in ['GlassForObjects','GlassForObjectsTranslucent']:check(d.get('Diffuse')==before.get('Diffuse')and d.get('Transparency')==before.get('Transparency'),'Uniform native glass opacity unchanged '+model['file'])
   if source is not None:
    p=source[ix]['properties'];is_cutout=p.get('stdMatAlphaTestEnabled')=='1';blend=p.get('stdMatAlphaBlendMode','none')
    if is_cutout:check(b['body']['shader']=='PhongAlpha'and d['AlphaMaskThreshold']==[float(p.get('stdMatAlphaRefValue','127'))],'Original binary source threshold applied '+model['file']);cutout+=1
    if blend=='none'and not is_cutout:check(b['body']['shader']not in ['PhongAlpha','GlassForObjects','GlassForObjectsTranslucent'],'Opaque source has opaque shader '+model['file'])
 report=dict(status='PASS',checks=checks,model_resources=len(m['models']),changed_models=changed,draw_subsets=meshcount,renderer_uv_selectors=selectors,alpha_subsets=alpha,original_binary_cutout_subsets=cutout,non_material_chunks_byte_identical=preserved,stage='Before neutral-specular-map append',game_executed=False);(O/'result.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
if __name__=='__main__':main()
