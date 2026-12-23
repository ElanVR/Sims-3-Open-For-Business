"""Compare the shipped 0.26.6 grip assets and carry call ordering, read only."""
import io,json,hashlib,struct,subprocess
from pathlib import Path
from prepare_clothing_grip_02612 import B,O,sha
from animation_retarget import FNV32
from dbpf import read_index,read_resource
from s3py.animation import ClipResource

def channels(raw):
 c=ClipResource();c.read(io.BytesIO(raw));result={}
 for t in c.clip.tracks:
  for field in ['positions','orientations','scales']:
   channel=getattr(t,field,None)
   if channel is not None:result[str(t.track_key)+':'+field]=[(f.frame_index,list(f.data))for f in channel.frames]
 return result,[(e.id,e.time_code,e.name)for e in c.event_table.events]

def main():
 r=O/'reference_0_26_6';r.mkdir(exist_ok=True)
 old=Path('D:/TS3_Modding_Build/OFB/wardrobe_0_26_6/candidate/Elanvr_OpenForBusiness_TS3.package')
 current=O/'baseline/Elanvr_OpenForBusiness_TS3.package'
 a={e[:3]:e for e in read_index(old)};b={e[:3]:e for e in read_index(current)}
 compiled=json.loads((old.parent/'compile_manifest.json').read_text());assert compiled['version']=='0.26.6.0'
 raw=read_resource(old,next(e for e in a.values()if e[0]==0x073faa07));blocks=struct.unpack_from('<H',raw,69)[0]
 dll=r/'Elanvr_OpenForBusiness.dll';dll.write_bytes(raw[71+blocks*8:]);assert sha(dll)==compiled['assembly_sha256']
 for cls in ['ClothingFittingJourney','ClothingAnimationHandoff']:
  p=subprocess.run([str(B/'tools/ilspy/ilspycmd.exe'),'--disable-updatecheck','-lv','CSharp3','-r',str(B/'local_refs'),'-t','Elanvr.OpenForBusiness.'+cls,str(dll)],capture_output=True,text=True,check=True)
  (r/(cls+'.cs')).write_text(p.stdout)
 original=Path('D:/TS3_Modding_Build/OFB/clothing_choreography_0_26_8/baseline/sources/modules/clothing/logic/ClothingFittingJourney.cs')
 assert sha(original)==compiled['sources']['src\\ClothingFittingJourney.cs']
 text=original.read_text();assert 'ReleaseRack();Stage("carry garments");StartCarry();'in text
 assert 'Stage("carry clothes back to rack");mParcel=ClothingActions.Parcel();'in text
 manifest=json.loads((B/'local_ts3_clothing_animations/manifest.json').read_text());rows=[]
 for resource in manifest['resources']:
  if not any(s in resource['name']for s in ['ElanvrOFBClothingParcelCarry','clothingParcel_carry_x','clothing_trashbag_Carry','ClothingParcel.RightArmMask']):continue
  k=resource['type'],resource['group'],resource['instance'];x=read_resource(old,a[k]);y=read_resource(current,b[k])
  row=dict(name=resource['name'],type=k[0],group=k[1],instance=k[2],unchanged=x==y,old_sha256=hashlib.sha256(x).hexdigest(),current_sha256=hashlib.sha256(y).hexdigest())
  if 'clothing_trashbag_Carry'in resource['name']:
   xc,xe=channels(x);yc,ye=channels(y);assert xc.keys()==yc.keys()
   error=0.0
   for name,frames in xc.items():
    assert len(frames)==len(yc[name])
    for oldframe,newframe in zip(frames,yc[name]):
     assert oldframe[0]==newframe[0] and len(oldframe[1])==len(newframe[1])
     error=max(error,max(abs(i-j)for i,j in zip(oldframe[1],newframe[1])))
   assert error<1e-6,resource['name'];assert [e for e in ye if e[0]!=49002]==xe
   assert len([e for e in ye if e[0]==49002])==1;row.update(curves_equivalent_within=1e-6,maximum_curve_delta=error,only_new_event=49002)
  else:assert x==y,resource['name']
  rows.append(row)
 assert len(rows)==6 and sum(row['unchanged']for row in rows)==4
 proof=dict(status='PASS',reference_version='0.26.6',reference_assembly_sha256=sha(dll),original_journey_sha256=sha(original),resources=rows,scope='Packed arm clips, mask and graph unchanged; garment object curves unchanged; original source hash matches shipped assembly manifest; native render not executed')
 (r/'comparison.json').write_text(json.dumps(proof,indent=2));print('0.26.6 comparison PASS: arm clips, carry graph and mask byte-identical; prop curves preserved; native carry followed finite-scene disposal')

if __name__=='__main__':main()
