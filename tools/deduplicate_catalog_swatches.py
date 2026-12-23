"""Share identical DDS resources across presets without changing any texel."""
from pathlib import Path
import json,sys,hashlib
import build_commercial_objects as c
from package_mod import fnv
from dbpf import read_index,read_resource
B=c.BASE;O=B/'local_ts3_catalog_repairs';OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.0/Elanvr_OpenForBusiness_TS3.package')
def main():
 m=json.loads((O/'manifest.json').read_text(encoding='utf8'));hashes={};aliases={};removed=0;removedbytes=0
 for e in read_index(OLD):
  if e[0]==0x00b2d882 and e[1]==0:hashes.setdefault(hashlib.sha256(read_resource(OLD,e)).hexdigest(),e[2])
 kept=[]
 for r in m['resources']:
  if r['type']!=0x00b2d882:kept.append(r);continue
  digest=r['sha256'];canonical=hashes.setdefault(digest,r['instance']);aliases[r['instance']]=canonical
  if canonical==r['instance']:kept.append(r)
  else:removed+=1;removedbytes+=(O/r['file']).stat().st_size
 for obj in m['objects']:
  for variant in obj['variants']:variant['texture']=aliases.get(variant['texture'],variant['texture'])
 commands=[];changed=[]
 for obj in m['objects']:
  if not obj['catalog']:continue
  label=obj['label'];spec=O/(label+'.presets.json');presets=json.loads(spec.read_text(encoding='utf8'))
  for row in presets:
   for value in [row]+row.get('additional',[]):
    key=int(value['texture'],16);value['texture']=f'{aliases.get(key,key):016X}'
  spec.write_text(json.dumps(presets),encoding='utf8');family='ClubCounter'if label.startswith('ClubCounter')else'LoftCounter'if label.startswith('LoftCounter')else None;xml=fnv('Elanvr.OpenForBusiness.OriginalAtlas.'+family+'.Complate')if family else m['complate'];path=O/(label+'.objd');commands.append(['catalog',str(B/obj['folder']/(label+'.objd')),str(path),str(spec),f'{xml:016X}','ofbAtlas.'+label]);changed.append(path.name)
 file=O/'deduplicate_commands.json';file.write_text(json.dumps(commands),encoding='utf8');c.tool('CatalogRepairTool','batch',file)
 for r in kept:
  if r['file']in changed:r['sha256']=c.sha(O/r['file'])
 m['resources']=kept;m['deduplication']=dict(removed_identical_dds=removed,uncompressed_resource_bytes_saved=removedbytes,all_pixel_data_unchanged=True);(O/'manifest.json').write_text(json.dumps(m,indent=2,ensure_ascii=False),encoding='utf8');print(json.dumps(m['deduplication']))
if __name__=='__main__':main()
