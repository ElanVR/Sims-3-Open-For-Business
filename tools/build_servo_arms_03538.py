"""Keep the original FK gesture above native hand IK, without touching feet."""
from pathlib import Path
import sys,json,struct,io,contextlib,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
from package_mod import fnv
from animation_retarget import target_skeleton
from build_business_animations import rcol_chunks
from clip_verify import read_clip
from s3py.animation import ClipResource
from s3py.helpers import FNV32

S=Path('D:/TS3_Modding_Build/OFB/servo_arms_0_35_38');A=S/'assets'
OLD=Path('D:/TS3_Modding_Build/OFB/servo_running_0_35_37')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.37/Elanvr_OpenForBusiness_TS3.package')
BASE_HASH='4d83853338c1cb80856035f1b2329f5fff0b0c521a7c40bb8bca627baa191bb2'
CONTROLS=[s+'_Info'+str(i)for s in 'LR'for i in range(1,11)]+['L_slotInfo','R_slotInfo']
def sha(b):return hashlib.sha256(b).hexdigest()

def fk_controls(raw,name):
 start=12+struct.unpack_from('<I',raw,12)[0];size=struct.unpack_from('<I',raw,8)[0];d=raw[start:start+size]
 count,floats,table=struct.unpack_from('<3I',d,24);assert floats==0 and table==48
 old=read_clip(raw);assert old['frames']==17 and not old['ik']
 rows=[]
 for i in range(count):
  h=d[table+20*i:table+20*(i+1)];offset,key,bias,scale,n,flags,kind=struct.unpack('<IIffHBB',h);assert flags&7==4 and kind==2
  rows.append((h,d[offset:offset+n*12]))
 for control in CONTROLS:
  # Position.z is the native target influence. Zero ALL ten targets on
  # both arm chains, including the slot-info control. No goals or feet.
  h=struct.pack('<IIffHBB',0,FNV32.hash(control),0.,1.,2,2,1)
  rows.append((h,struct.pack('<HHIHHI',0,0,0,16,0,0)))
 sp=struct.unpack_from('<I',d,44)[0];source=d[sp:d.index(b'\0',sp)+1]
 data=bytearray(d[:48])+bytearray(20*len(rows));np=len(data);data+=name.encode()+b'\0';sp=len(data);data+=source;fp=len(data)
 for i,(h,b)in enumerate(rows):
  h=bytearray(h);struct.pack_into('<I',h,0,len(data));data[48+20*i:48+20*(i+1)]=h;data+=b
 struct.pack_into('<6I',data,24,len(rows),0,48,fp,np,sp)
 oldend=(start+size+3)&~3;newend=(start+len(data)+3)&~3;delta=newend-oldend
 out=bytearray(raw[:start])+data+bytearray(b'~'*(newend-start-len(data)))+raw[oldend:];struct.pack_into('<I',out,8,len(data))
 for p in [16,20,24,36]:
  off=struct.unpack_from('<I',raw,p)[0]
  if off:assert p+off>=oldend;struct.pack_into('<I',out,p,off+delta)
 return bytes(out)

def main():
 A.mkdir(exist_ok=True,parents=True);prior=json.loads((OLD/'assets_manifest.json').read_text());rows=[];clips={}
 for kind in ['Flail','Both']:
  old=next(r for r in prior['resources']if r.get('kind')==kind);raw=(OLD/'assets'/old['file']).read_bytes();assert sha(raw)==old['sha256'];name=old['name'].replace('03537','03538');out=fk_controls(raw,name);key=ClipResource.create_key(name).i;file=name+'.clip';(A/file).write_bytes(out)
  c=read_clip(out);lib=ClipResource();buf=io.StringIO()
  with contextlib.redirect_stdout(buf):lib.read(io.BytesIO(out))
  assert not buf.getvalue() and len(lib.clip.tracks)==len(old['retained_bones'])+len(CONTROLS)
  row=dict(name=name,file=file,type=0x6b20c4f3,group=0,instance=key,sha256=sha(out),added=True,kind=kind,original_bones=old['retained_bones'],controllers=CONTROLS,previous_file=str(OLD/'assets'/old['file']));rows.append(row);clips[kind]=row
 oldmask=prior['reused_masks']['Flail'];raw=bytearray(Path('D:/TS3_Modding_Build/OFB/servo_running_0_35_36/assets',oldmask['file']).read_bytes());off,size=rcol_chunks(raw)[0];rig=target_skeleton();wanted=set(clips['Flail']['original_bones']+CONTROLS);name='Elanvr.OFB03538.ServoRun.FlailFK';key=fnv(name);struct.pack_into('<Q',raw,20,key)
 for i,n in enumerate(rig.names):struct.pack_into('<f',raw,off+60+4*i,float(n in wanted))
 file=name+'.tkmk';(A/file).write_bytes(raw);mask=dict(name=name,file=file,type=0x033260e3,group=0,instance=key,sha256=sha(raw),added=True,weighted_bones=sorted(wanted));rows.append(mask)
 oldgraph=next(r for r in prior['resources']if r['type']==0x02d5df13);raw=bytearray((OLD/'assets'/oldgraph['file']).read_bytes());name='ElanvrOFB03538ServoRun';key=fnv(name);struct.pack_into('<Q',raw,20,key);off,_=rcol_chunks(raw)[0];struct.pack_into('<I',raw,off+8,FNV32.hash(name))
 replacements={next(r['instance']for r in prior['resources']if r.get('kind')==k):v['instance']for k,v in clips.items()}
 for off,size in rcol_chunks(raw):
  if raw[off:off+4]!=b'Play':continue
  oldclip=struct.unpack_from('<Q',raw,off+8)[0]
  if oldclip in replacements:struct.pack_into('<Q',raw,off+8,replacements[oldclip]);struct.pack_into('<Q',raw,off+24,mask['instance'])
 file=name+'.jazz';(A/file).write_bytes(raw);rows.append(dict(name=name,file=file,type=0x02d5df13,group=0,instance=key,sha256=sha(raw),added=True))
 (S/'assets_manifest.json').write_text(json.dumps(dict(version='0.35.38',base=str(BASE),base_sha256=BASE_HASH,resources=rows,reused_spin=next(r for r in prior['resources']if r.get('kind')=='Spin'),reused_spin_mask=prior['reused_masks']['Spin']),indent=2)+'\n',encoding='utf8');print('4 private resources: FK clips preserve every old curve; both hand IK chains masked to zero')
if __name__=='__main__':main()
