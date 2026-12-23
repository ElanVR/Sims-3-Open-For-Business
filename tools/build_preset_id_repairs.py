"""Fix native preset selection IDs against immutable 0.21.1 streams."""
from pathlib import Path
import sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_commercial_objects as c
from dbpf import read_index,read_resource
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.1/Elanvr_OpenForBusiness_TS3.package')
OUT=B/'local_ts3_ticket_0_21_2'
BASELINE='00853d0a05d5457d3c4898099b134155ff1325616dc75bab18b52743cc1d3dbb'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 assert sha(OLD)==BASELINE
 before=OUT/'before';after=OUT/'after';before.mkdir(exist_ok=True,parents=True);after.mkdir(exist_ok=True)
 c.clothing.compile_tool('CatalogRepairTool',['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.CatalogResource','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'])
 keys={}
 for e in read_index(OLD):
  if e[0]==0x319e4f1d:
   name=f'{e[2]:016X}.objd';(before/name).write_bytes(read_resource(OLD,e));keys[name]=e[:3]
 rows=[json.loads(r)for r in c.tool('CatalogRepairTool','cataloginfo',before).splitlines()]
 commands=[['preset-ids',str(before/r['file']),str(after/r['file'])]for r in rows if r['presets']]
 f=OUT/'commands.json';f.write_text(json.dumps(commands));c.tool('CatalogRepairTool','batch',f)
 verify=[['verify-preset-ids',str(before/r['file']),str(after/r['file'])]for r in rows if r['presets']]
 f.write_text(json.dumps(verify));lines=c.tool('CatalogRepairTool','batch',f).splitlines();assert len(lines)==len(verify)
 resources=[]
 for row in rows:
  if not row['presets']:continue
  p=after/row['file'];t,g,k=keys[row['file']];resources.append(dict(type=t,group=g,instance=k,file='after/'+p.name,sha256=sha(p),previous_sha256=sha(before/p.name)))
 report=dict(baseline_sha256=BASELINE,resources=resources,catalogs_examined=len(rows),preset_catalogs=len(resources),swatches=sum(len(r['presets'])for r in rows),duplicate_id_catalogs_in_old=sum(len({p['id']for p in r['presets']})<len(r['presets'])for r in rows),textures_models_rigs_animations_changed=False)
 (OUT/'manifest.json').write_text(json.dumps(report,indent=2));print({k:v for k,v in report.items()if k!='resources'})
if __name__=='__main__':main()
