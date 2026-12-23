"""Independent complete installed-package MATD readback, without game execution."""
from pathlib import Path
import sys,json,subprocess,hashlib
from dbpf import read_index,read_resource
B=Path(__file__).resolve().parents[1];O=B/'research/material_audit_0213/package_readback';O.mkdir(parents=True,exist_ok=True);T=B/'build/object_tools/material_audit_0213_repair.exe'
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.2/Elanvr_OpenForBusiness_TS3.package')
def main():
 target=Path(sys.argv[1]);current=read_index(target);baseline={e[:3]:e for e in read_index(OLD)};keys={e[:3]for e in current};commands=[];models=[]
 for e in current:
  if e[0]not in [0x01661233,0x01d10f34]:continue
  key=e[:3];label=f'{e[0]:08X}_{e[1]:08X}_{e[2]:016X}';old=O/(label+'.old.rcol');new=O/(label+'.new.rcol');old.write_bytes(read_resource(OLD,baseline[key]));new.write_bytes(read_resource(target,e));models.append(dict(key=key,label=label));commands.append(['verify-append',str(old),str(new)]);commands.append(['dump',str(old)])
 path=O/'commands.json';path.write_text(json.dumps(commands));raw=subprocess.check_output([str(T),'batch',str(path)],text=True);(O/'native_readback.jsonl').write_text(raw,encoding='utf8');rows=[json.loads(x)for x in raw.splitlines()];assert len(rows)==2*len(models)
 checks=0;selectors=alpha=preserved=meshes=0
 def check(ok,label):
  nonlocal checks
  if not ok:raise AssertionError(label)
  checks+=1
 for n,model in enumerate(models):
  result=rows[2*n];original=rows[2*n+1];parsed=result['parsed']['materials'];preserved+=result['non_material_chunks_preserved'];check(len(parsed)==len(original['materials']),'Native subset count '+model['label'])
  for old,m in zip(original['materials'],parsed):
   meshes+=1;d={f['field']:f['value']for f in m['body']['fields']};before={f['field']:f['value']for f in old['body']['fields']};check(m['body']['name']==old['body']['name'],'Existing material binding preserved '+model['label']);scales=d.get('UVScales')
   for name,v in d.items():
    if name.endswith('UVSelector')and isinstance(v,list)and scales:
     check(all(x==0 or abs(x-scales[i])<1e-10 for i,x in enumerate(v)),'Actual renderer selector scale '+model['label']+name);selectors+=1
    if isinstance(v,dict)and v.get('key')is not None:
     k=v['key'];check((k['type'],k['group'],k['instance'])in keys,'Draw material dependency exists '+model['label']+name)
   if m['body']['shader']=='PhongAlpha':
    check('AlphaMap'in d and 'DiffuseMap'in d,'Both native alpha samplers supplied '+model['label']);check(d['AlphaMap']['key']==d['DiffuseMap']['key'],'Alpha/diffuse sampler image agrees '+model['label']);threshold=d.get('AlphaMaskThreshold',[0])[0];check(threshold==0 or threshold>=1,'Native threshold byte units '+model['label']);alpha+=1
   if m['body']['shader']in ['GlassForObjects','GlassForObjectsTranslucent']:check(d.get('Diffuse')==before.get('Diffuse')and d.get('Transparency')==before.get('Transparency'),'Native uniform glass opacity preserved '+model['label'])
 report=dict(status='PASS',checks=checks,model_resources=len(models),draw_materials=meshes,renderer_uv_selectors=selectors,alpha_materials=alpha,non_material_chunks_byte_identical=preserved,sha256=hashlib.sha256(target.read_bytes()).hexdigest(),package=str(target),game_executed=False);(O/'result.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
if __name__=='__main__':main()
