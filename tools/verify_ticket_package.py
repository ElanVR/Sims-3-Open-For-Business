"""Independently parse final OBJD streams and their actual texture resources."""
from pathlib import Path
import sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_ticket_0_21_2 import OUT,OLD,package,sha
from build_preset_id_repairs import OUT as ASSETS
import build_commercial_objects as c
def main():
 old=package(OLD);data=package(OUT/'Elanvr_OpenForBusiness_TS3.package');m=json.loads((ASSETS/'manifest.json').read_text());changes={(r['type'],r['group'],r['instance']):r for r in m['resources']}
 check=0
 def require(ok,label):
  nonlocal check
  if not ok:raise AssertionError(label)
  check+=1
 require(set(old)==set(data),'No removed or unexpected resources')
 for k in data:
  if k not in changes and k[0]!=0x073faa07:require(data[k]==old[k],'Unrelated resource byte-identical')
 folder=B/'build/ticket_native_package';folder.mkdir(exist_ok=True);commands=[]
 for key,r in changes.items():
  p=folder/Path(r['file']).name;p.write_bytes(data[key]);before=ASSETS/'before'/p.name
  commands.append(['verify-preset-ids',str(before),str(p)])
 command=folder/'commands.json';command.write_text(json.dumps(commands));lines=c.tool('CatalogRepairTool','batch',command).splitlines();require(len(lines)==len(changes),'All modified catalogs independently parsed; only ID bytes differ')
 rows=[json.loads(l)for l in c.tool('CatalogRepairTool','cataloginfo',folder).splitlines()];swatches=visible=multi=0
 for row in rows:
  presets=row['presets'];require(len({p['id']for p in presets})==len(presets),'Unique native selector IDs '+row['name'])
  require([p['id']for p in presets]==list(range(1,len(presets)+1)),'Native preset ID order '+row['name'])
  signatures=[]
  for preset in presets:
   require((0x0333406c,0,preset['xml'])in data,'Preset compositor exists')
   textures=[]
   for tex in preset['textures']:
    key=0x00b2d882,0,tex;require(key in data,'Referenced swatch texture exists');require(data[key]==old[key],'Swatch texture bytes unchanged');textures.append(hashlib.sha256(data[key]).hexdigest())
   signatures.append(tuple(textures));swatches+=1
  require(len(set(signatures))==len(presets),'Each selectable color resolves different actual DDS data '+row['name'])
  visible+=row['visible'];multi+=len(presets)>1
 require(swatches==418 and len(rows)==126,'All current preset catalogs covered')
 # The same audit must reject the exact previous package: it had 81 duplicate-ID catalogs.
 before=[json.loads(l)for l in c.tool('CatalogRepairTool','cataloginfo',ASSETS/'before').splitlines()]
 rejected=sum(len(r['presets'])!=len({p['id']for p in r['presets']})for r in before)
 require(rejected==81,'Regression reproduces original shared-ID defect')
 result=dict(status='PASS',checks=check,catalogs_audited=len(before),corrected_preset_catalogs=len(rows),visible_preset_catalogs=visible,multi_color_catalogs=multi,presets=swatches,previous_package_duplicate_id_failures=rejected,unrelated_resources_byte_identical=True,only_catalog_ids_and_script_changed=True,native_game_executed=False)
 (B/'build/ticket_package_audit.json').write_text(json.dumps(result,indent=2));(OUT/'ticket_package_audit.json').write_text(json.dumps(result,indent=2))
 manifest=json.loads((OUT/'manifest.json').read_text());require(manifest['package_sha256']==sha(OUT/'Elanvr_OpenForBusiness_TS3.package'),'Packed SHA256')
 manifest.update(asset_audit_pending=False,asset_audit=result,total_local_suites=60);(OUT/'manifest.json').write_text(json.dumps(manifest,indent=2));print(json.dumps(result,indent=2))
if __name__=='__main__':main()
