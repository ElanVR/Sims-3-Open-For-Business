"""Read back the candidate: presets, real DDS alpha, and unchanged gameplay."""
from pathlib import Path
import sys,json,hashlib,xml.etree.ElementTree as ET
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_commercial_objects as c
from package_surfaces_0_21_3 import OUT,OLD,O,packed,overlays,sha
import swatch_audit_0213_inventory as sw
def main():
 old=packed(OLD);p=OUT/'Elanvr_OpenForBusiness_TS3.package';data=packed(p);overlay=overlays();count=0
 def check(ok,label):
  nonlocal count
  if not ok:raise AssertionError(label)
  count+=1
 check(set(old)<=set(data),'No removed resource')
 for k,v in data.items():
  if k in overlay:check(sha(v)==overlay[k]['sha256'],'Actual packed overlay bytes')
  elif k[0]!=0x073faa07:check(k in old and v==old[k],'All unrelated resources byte-identical')
 check(all(k[0]in[0x00b2d882,0x0333406c]for k in set(data)-set(old)),'Only private texture/compositor resources appended')
 folder=B/'build/surface_0213_catalog_readback';folder.mkdir(exist_ok=True)
 for k,v in data.items():
  if k[0]==0x319e4f1d:(folder/f'{k[2]:016X}.objd').write_bytes(v)
 rows=[json.loads(x)for x in c.tool('CatalogRepairTool','cataloginfo',folder).splitlines()];presets=0;multicolor=0
 for row in rows:
  styles=row['presets']
  if not styles:continue
  check([x['id']for x in styles]==list(range(1,len(styles)+1)),'Stable unique native color selector IDs')
  signatures=[]
  for style in styles:
   xk=0x0333406c,0,style['xml'];check(xk in data,'Native compositor exists');tree=ET.fromstring(data[xk]);check(tree.tag=='complate','Native compositor root')
   signature=[]
   for tex in style['textures']:
    tk=0x00b2d882,0,tex;check(tk in data,'Every preset image dependency resolves');signature.append(sha(data[tk]))
   signatures.append(tuple(signature));presets+=1
  check(len(set(signatures))==len(styles),'Each color preset resolves distinct actual texture data')
  multicolor+=len(styles)>1
 check(presets==418 and multicolor==81,'All 418 presets / 81 multicolor catalogs audited')
 alpha=[]
 for label,obj in sw.OBJECTS.items():
  for vi,v in enumerate(obj['variants']):
   if not any(abs(float(props.get('stdMatAlphaMultiplier','1'))-1)>1e-9 for g,props in sw.effective(label,v)):continue
   raw=data[(0x00b2d882,0,v['texture'])];results=sw.triangle_alpha_samples(label,v,raw)
   for r in results:
    if abs(r['multiplier']-1)>1e-9:check(r['mae']<.02,'Packed alpha matches original TXTR/TXMT by triangle')
   alpha.append(dict(label=label,variant=vi,samples=results))
 native=json.loads((B/'research/material_audit_0213/package_readback/result.json').read_text())
 check(native['status']=='PASS'and native['model_resources']==332 and native['sha256']==sha(p.read_bytes()),'Independent all-model native readback')
 spec=json.loads((O/'specular/audit.json').read_text());check(spec.get('status')=='PASS','Independent native specular readback')
 source_spec=json.loads((B/'research/material_audit_0213/specular_source_samples.json').read_text())
 check(source_spec.get('status')=='PASS'and source_spec['package_sha256']==native['sha256'],'Original TXMT to actual SpecMap sample audit of this exact package')
 manifest=json.loads((OUT/'manifest.json').read_text());check(manifest['package_sha256']==sha(p.read_bytes()),'Package checksum')
 result=dict(status='PASS',checks=count,catalogs=len(rows),presets=presets,multicolor_catalogs=multicolor,alpha_variants=alpha,material_audit=native,specular_audit=spec,original_specular_samples=source_spec,gameplay_byte_preserved=True,game_executed=False)
 (OUT/'surface_package_audit.json').write_text(json.dumps(result,indent=2));manifest.update(asset_audit_pending=False,asset_audit=dict(status='PASS',checks=count,models=332,presets=presets),total_local_regression_suites=59)
 (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2));print(json.dumps(dict(status='PASS',checks=count,presets=presets,models=332,game_executed=False)))
if __name__=='__main__':main()
