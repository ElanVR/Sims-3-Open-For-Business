"""Compare wall sign catalogs/proxies and packed vertices with a native painting."""
from pathlib import Path
import subprocess,json,hashlib
from wall_profile import B,DONOR,profile
def main():
 checks=0;native=profile();models=[]
 def check(ok,label):
  nonlocal checks
  if not ok:raise ValueError(label)
  checks+=1
 tool=B/'build/object_tools/RestockMeshTool.exe';catalog=B/'build/object_tools/ObjectCatalogTool.exe'
 for directory,names in [('local_ts3_open_closed',['Open','Closed']),('local_ts3_restock_signs',['Wall'])]:
  root=B/directory;manifest=json.loads((root/'manifest.json').read_text())
  for name in names:
   proxy=json.loads(subprocess.check_output([str(tool),'inspect',str(root/(name+'.vpxy'))],text=True));chunk=next(c for c in proxy['chunks']if c['tag']=='VPXY');refs=chunk['refs']
   check(any(k['type']==0x03b4c61d and k['instance']==native['footprint']for k in refs),'painting footprint '+name)
   check(any(k['type']==0x8eaf13de and k['instance']==native['rig']for k in refs),'painting rig '+name)
   check(any(k['type']==0xd3044521 and k['instance']==native['rig']for k in refs),'painting slot resource '+name)
   check(not any(k['instance']in(0x18d0efee,0xe0f3c)and k['type']in(0x01661233,0x01d10f34)for k in refs),'private render references '+name)
   for ext in ('modl','mlod'):
    groups=json.loads(subprocess.check_output([str(tool),'geometry',str(root/(name+'.'+ext))],text=True));vertices=[v for g in groups for v in g['vertices']];rear=min(v['position'][2]for v in vertices);front=max(v['position'][2]for v in vertices)
    check(abs(rear-native['wall_plane_z'])<.00015,'packed wall plane agrees with painting '+name+'.'+ext)
    check(0<front-rear<.15,'original sign thickness '+name+'.'+ext)
    models.append(dict(file=directory+'/'+name+'.'+ext,rear_z=rear,front_z=front))
  inspected=[json.loads(line)['data']for line in subprocess.check_output([str(catalog),'inspect',str(root)],text=True).splitlines()]
  name='ElanvrOFBOpenClosedSign'if directory.endswith('open_closed')else 'ElanvrOFBRestockWall';obj=next(c for c in inspected if c['name']==name)
  check(obj['wall']==0xcc02 and obj['placement']==1 and obj['object_type']&0x40,'native painting placement '+name)
  check(not any(k['type']==0x319e4f1d and k['instance']==0x6e2 for k in obj['tgi']),'no floor sculpture fallback '+name)
 report=dict(assertions=checks,native_painting=native,models=models,in_game_tested=False,scope='Native painting catalog/proxy/rig/slots and decoded packed wall planes; wall cutaway and visual anchoring still require TS3.')
 (B/'build/wall_signs_report.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
if __name__=='__main__':main()
