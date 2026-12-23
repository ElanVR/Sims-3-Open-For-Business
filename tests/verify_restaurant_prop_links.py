"""Resolve the active serialized VPXY slot link all the way to its RSLT/rig."""
from pathlib import Path
import hashlib,json,re,subprocess,sys,io
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from animation_retarget import SkeletonRig,FNV32
from native_animation_slots import read_slots
from dbpf import read_index,read_resource
O=B/'local_ts3_restaurant_completion';m=json.loads((O/'manifest.json').read_text());checks=0
def check(ok,why):
 global checks
 if not ok:raise AssertionError(why)
 checks+=1
def refs(path):
 info=json.loads(subprocess.check_output([str(B/'build/object_tools/RestockMeshTool.exe'),'inspect',str(path)],text=True))
 table=next(c['refs']for c in info['chunks']if c['tag']=='VPXY')
 dump=subprocess.check_output([str(B/'build/object_tools/RestockMeshTool.exe'),'dump',str(path)],text=True).split('--- TGIBlockList:')[0]
 active={tuple(int(v,16)for v in hit)for hit in re.findall(r'\(0x([0-9A-F]{8})-0x([0-9A-F]{8})-0x([0-9A-F]{16})\)',dump)}
 return table,active
baseline=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.0/Elanvr_OpenForBusiness_TS3.package');old={e[:3]:e for e in read_index(baseline)};details=[]
for obj in m['objects']:
 label=obj['label'];proxy=next(r for r in m['resources']if r['file']==label+'.vpxy');slot=next(r for r in m['resources']if r['file']==label+'.rslt');key=(slot['type'],slot['group'],slot['instance'])
 table,active=refs(O/proxy['file']);links=[(r['type'],r['group'],r['instance'])for r in table if r['type']==0xd3044521]
 check(links==[key],label+' must resolve exactly its own RSLT, with no donor or malformed TGI');check(key in active,label+' RSLT is reachable by an active VPXY entry')
 check(all(r['type']in[0x03b4c61d,0x01661233,0x01d10f34,0x8eaf13de,0xd3044521,0xd382bf57]for r in table),label+' no shuffled ITG block masquerades as an unknown resource type')
 for typ in [0x01661233,0x01d10f34,0x8eaf13de]:
  target=next(r for r in m['resources']if r['type']==typ and r['file'].startswith(label+'.'));targetkey=target['type'],target['group'],target['instance'];check(targetkey in active,label+' active model/rig resolves into package');check(hashlib.sha256((O/target['file']).read_bytes()).hexdigest()==target['sha256'],label+' linked resource checksum')
 rig=SkeletonRig();rig.read(io.BytesIO((O/(label+'.rig')).read_bytes()));bones={FNV32.hash(b.name)for b in rig.bones};slots=read_slots((O/slot['file']).read_bytes())
 check(all(s['bone']in bones for s in slots),label+' RSLT names real bones in its referenced rig')
 if label=='RestaurantTray':check(len(slots)==1 and slots[0]['kind']=='container'and slots[0]['name']==FNV32.hash('ElanvrOFBRestaurantDome'),'Tray contains actual dome containment slot')
 else:check(not slots,label+' has no lingering donor surface/route slots')
 temp=B/'build'/('pre_fix_'+label+'.vpxy');temp.write_bytes(read_resource(baseline,old[proxy['type'],proxy['group'],proxy['instance']]))
 broken,brokenactive=refs(temp);check(key not in brokenactive,label+' reproduces 0.17.0 failure: requested RSLT unreachable');check(any(r['instance']==0xd3044521 and r['type']!=0xd3044521 for r in broken),label+' reproduces swapped ITG/TGI resource fields')
 details.append(dict(label=label,active_rslt=f'{key[0]:08X}:{key[1]:08X}:{key[2]:016X}',baseline_broken_reproduced=True))
report=dict(status='PASS',checks=checks,objects=details,asset_manifest_sha256=hashlib.sha256((O/'manifest.json').read_bytes()).hexdigest(),native_game_executed=False)
(B/'build/restaurant_prop_link_audit.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
