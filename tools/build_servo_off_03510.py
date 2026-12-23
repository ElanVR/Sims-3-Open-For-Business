"""Convert only inactive Servo states from finite Play into interruptible loops."""
from pathlib import Path
import sys,json,struct,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
from dbpf import read_index,read_resource
from package_mod import fnv
from animation_retarget import FNV32
from build_business_animations import rcol_chunks
STAGE=Path('D:/TS3_Modding_Build/OFB/servo_off_0_35_10')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.9/Elanvr_OpenForBusiness_TS3.package')
HASH='af5d19bba5eb770a02708923c820a5244a18029b1fea1f9352bf19bb26800dc4'
KEY=(0x02d5df13,0,fnv('ElanvrOFB0350Servo'))
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def patch(original):
 raw=bytearray(original);chunks=rcol_chunks(raw);changed=[]
 for off,size in chunks:
  if raw[off:off+4]!=b'S_St':continue
  name=next((s for s in ['LoopOff','LoopBroken'] if FNV32.hash(s)==struct.unpack_from('<I',raw,off+8)[0]),None)
  if name is None:continue
  stateflags=struct.unpack_from('<I',raw,off+12)[0];assert not stateflags&8;struct.pack_into('<I',raw,off+12,stateflags|8)
  dg=struct.unpack_from('<I',raw,off+16)[0]&0xfffffff;dg_off,_=chunks[dg];assert raw[dg_off:dg_off+4]==b'S_DG';n=struct.unpack_from('<I',raw,dg_off+12)[0];assert n==1
  play=struct.unpack_from('<I',raw,dg_off+16)[0]&0xfffffff;play_off,_=chunks[play];assert raw[play_off:play_off+4]==b'Play'
  flags=struct.unpack_from('<I',raw,play_off+92)[0];assert flags&0x8000 and not flags&2;struct.pack_into('<I',raw,play_off+92,flags|0x82)
  changed.append(dict(state=name,state_offset=off+12,play_offset=play_off+92,clip=struct.unpack_from('<Q',raw,play_off+8)[0]))
 assert len(changed)==2;return bytes(raw),changed
def main():
 assert sha(BASE)==HASH;idx={e[:3]:e for e in read_index(BASE)};original=read_resource(BASE,idx[KEY]);raw,changes=patch(original);STAGE.mkdir(exist_ok=True)
 before=STAGE/'ElanvrOFB0350Servo.previous.jazz';before.write_bytes(original);out=STAGE/'ElanvrOFB0350Servo.jazz';out.write_bytes(raw)
 row=dict(type=KEY[0],group=KEY[1],instance=KEY[2],file=str(out),sha256=sha(out),previous_file=str(before),previous_sha256=sha(before))
 (STAGE/'assets_manifest.json').write_text(json.dumps(dict(version='0.35.10',base_sha256=HASH,resources=[row],changes=changes),indent=2)+'\n',encoding='utf8');print('Two inactive states converted; all other graph bytes and clips preserved')
if __name__=='__main__':main()
