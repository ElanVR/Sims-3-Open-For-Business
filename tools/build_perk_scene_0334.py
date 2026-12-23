"""Isolated original TS2 rally body/megaphone conversion; never run old exporter main()."""
from pathlib import Path
import sys,json,hashlib,struct,inspect,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'build/clothing_python'),str(B/'tools'),str(B)]
import build_trade_objects as objects
import build_trade_animations as motion
import build_restaurant_models as atlas
from compress_clothing_dds import encode
from animation_retarget import inverse,multiply,rotate,unit
from gmdc_tools import load_resource
from PIL import Image
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/perk_interactions_0_33_4');A=O/'research/scene';D=O/'scene'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 D.mkdir(exist_ok=True);rows=json.loads((A/'assets.json').read_text(encoding='utf8'));by={r['name'].lower():A/r['file']for r in rows}
 def original(name):return by[name.lower()]
 objects.original=original;objects.OUT=D;atlas.original=original;atlas.texture=objects.texture;atlas.O=D
 record=objects.build_one('Megaphone','accessoryMegaphone_cres','accessoryMegaphone_root_rot_gmdc',objects.texture('accessorymegaphone-surface_txtr'))
 gs=json.loads((D/'Megaphone.json').read_text());materials=[]
 for g in gs:
  material=g['name'].lower()+'_txmt';props=dict(load_resource(str(original(material)),0).nodes[0].Mat_properties)
  for k,v in [('stdMatSpecPower','20'),('stdMatSpecCoef','0,0,0'),('stdMatAlphaBlendMode','none')]:props.setdefault(k,v)
  g['material']=material;g['properties']=props;materials.append(dict(name=material,file=str(original(material)),sha256=sha(original(material)),properties=props))
 atlas.atlas(gs,'Megaphone');(D/'Megaphone.dds').write_bytes(encode(Image.open(D/'Megaphone.png').convert('RGBA')));(D/'Megaphone.json').write_text(json.dumps(gs))
 donor=B/'research/retail_0_6/native'
 for ext,source in [('modl','01661233_18000001_0000000018D0EFEE.bin'),('mlod','01D10F34_18000000_0000000018D0EFEE.bin')]:
  subprocess.run([str(B/'build/object_tools/ClothingMeshTool.exe'),'convert',str(donor/source),str(D/'Megaphone.json'),str(D/('Megaphone.'+ext)),f"{record['model']:016X}",f"{record['texture']:016X}",'0','animated',str(D/'Megaphone.skin.json')],check=True,capture_output=True)
 for r in record['resources']:r['sha256']=sha(D/r['file'])
 record['materials']=materials;resources=list(record['resources']);product=D/'Megaphone.ngmp';product.write_bytes(struct.pack('<IIQQ',1,1,fnv(record['name']),record['keys']['OBJD']));resources.append(dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OpenForBusiness.Perk.Megaphone.ProductMap'),file=product.name,sha256=sha(product)))
 motion.A=A;motion.OUT=D;motion.CACHE={};motion.RESOURCES=[];motion.CLIPS=[];motion.original=original
 # Reuse the proven grip calibration with this original object's CRES.
 code=inspect.getsource(motion.object_clip).replace("{'Register':'cashRegister_cres','Clipboard':'accessoryClipBoard_cres','Pen':'accessoryPen_cres','Cash':'cashRegisterBills_cres'}[label]","'accessoryMegaphone_cres'")
 exec(code,motion.__dict__)
 states={'Enter':{}}
 for phase,suffix in [('Start','start'),('Loop1','loop1'),('Loop2','loop2'),('Loop3','loop3'),('End','stop')]:
  source='a2o-megaphone-rally-'+suffix;duration=motion.source(source)['duration_ms']
  states[phase]={'x':motion.body_clip(source,'x',duration=duration),'megaphone':motion.object_clip('o2a-megaphone-rally-rHand-pose','Megaphone','megaphone','r_hand_grip',duration=duration,variant=phase)}
 for n in range(3):states['Loop'+str(n+4)]=states['Loop'+str(n+1)]
 states['Exit']={};name='ElanvrOFBRallyOriginal';raw=bytearray(motion.graph(name,['x','megaphone'],states));chunks=motion.rcol_chunks(raw)
 # Each spoken cycle is finite. Request the next cycle explicitly so motive
 # pulses and cancellation cannot be stuck inside an infinite Play node.
 for offset,length in chunks:
  tag=raw[offset:offset+4]
  if tag==b'Play':
   flags=struct.unpack_from('<I',raw,offset+92)[0];struct.pack_into('<I',raw,offset+92,(flags&0x2000)|5)
   obj=bool(flags&0x2000);old=struct.unpack_from('<f',raw,offset+104)[0];struct.pack_into('<ff',raw,offset+104,0 if obj else old,0)
  elif tag==b'S_St':
   flags=struct.unpack_from('<I',raw,offset+12)[0];struct.pack_into('<I',raw,offset+12,flags&~8)
 offset,length=chunks[0];delimiter=raw[offset:offset+length].index(struct.pack('<I',0xdeadbeef));struct.pack_into('<I',raw,offset+delimiter+4,9)
 graph=D/(name+'.jazz');graph.write_bytes(raw);motion.RESOURCES.append(dict(type=0x02d5df13,group=0,instance=fnv(name),file=graph.name,name=name,sha256=sha(graph)))
 for graphname,source in [('ElanvrOFBAssessOriginal','a-assess'),('ElanvrOFBScopeOriginal','a-attraction-scopeRoom')]:
  statesolo={'Enter':{},'Start':{'x':motion.body_clip(source,'x')},'Exit':{}};data=bytearray(motion.graph(graphname,['x'],statesolo));parts=motion.rcol_chunks(data);pos,length=parts[0];marker=data[pos:pos+length].index(struct.pack('<I',0xdeadbeef));struct.pack_into('<I',data,pos+marker+4,9)
  for pos,length in parts:
   if data[pos:pos+4]==b'Play':struct.pack_into('<f',data,pos+108,0)
  path=D/(graphname+'.jazz');path.write_bytes(data);motion.RESOURCES.append(dict(type=0x02d5df13,group=0,instance=fnv(graphname),file=path.name,name=graphname,sha256=sha(path)))
 resources+=motion.RESOURCES;assert len({(r['type'],r['group'],r['instance'])for r in resources})==len(resources)
 manifest=dict(resources=resources,object=record,clips=motion.CLIPS,graph=name,states={phase:{actor:r['name']for actor,r in clips.items()}for phase,clips in states.items()},native_game_executed=False,limitations=['Original TS2 voice and footsteps not converted; body/prop/event timing preserved.'])
 (D/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8');print('Built original rally:',len(resources),'resources;',len(motion.CLIPS),'clips.')
if __name__=='__main__':main()
