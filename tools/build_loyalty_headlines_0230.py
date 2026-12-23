"""Read owned EP3 loyalty headline art; preserve original RGBA and evidence."""
from pathlib import Path
import hashlib,io,json,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from ts2_reader import Package,BHAV,BCON,constants,disassemble
from package_mod import fnv
from PIL import Image
import build_trade_objects as trade
O=Path('D:/TS3_Modding_Build/OFB/loyalty_headlines_0_23_0')
NAMES=['customerloyaltysingleplus','customerloyaltydoubleplus','customerloyaltysingleminus','customerloyaltydoubleminus']
def sha(raw):return hashlib.sha256(raw).hexdigest()
def main():
 O.mkdir(parents=True,exist_ok=True);(O/'original').mkdir(exist_ok=True);(O/'ui').mkdir(exist_ok=True)
 rows=json.loads((B/'research/commercial_objects/scene_names.json').read_text());hits=[r for r in rows if any(r['name']==f'uieffects-headlines-billboardtextures-{n}{suffix}'for n in NAMES for suffix in ['_txtr','0_lifo','1_lifo'])]
 assert len(hits)==12,len(hits)
 for source in sorted(set(r['package']for r in hits)):
  p=Package(source)
  for row in [r for r in hits if r['package']==source]:
   e=next(e for e in p.entries if e[:3]==tuple(row['tgi']));raw=p.read(e);file=O/'original'/(row['name']+'.bin');file.write_bytes(raw);row.update(file=str(file),sha256=sha(raw))
 trade.original=lambda n:Path(next(r['file']for r in hits if r['name']==n.lower()))
 resources=[]
 for n in NAMES:
  dds=trade.texture('uieffects-headlines-billboardtextures-'+n+'_txtr');im=Image.open(io.BytesIO(dds)).convert('RGBA');file=O/'ui'/(n+'.png');im.save(file)
  assert Image.open(file).convert('RGBA').tobytes()==im.tobytes()
  resources.append(dict(type=0x2f7d0004,group=0,instance=fnv('Elanvr.OpenForBusiness.Loyalty.Head.'+n),file='ui/'+file.name,sha256=sha(file.read_bytes()),size=list(im.size),rgba_sha256=sha(im.tobytes()),label=n))
 p=Package('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP3/TSData/Res/Objects/objects.package')
 con=constants(p.read(next(e for e in p.entries if e[:3]==(BCON,0x7fd46cd0,0x157))))
 bhav=disassemble(p.read(next(e for e in p.entries if e[:3]==(BHAV,0x7fd46cd0,0x4cf))))
 assert con['values'][61:63]==[10,50],con['values']
 proof=dict(bhav=bhav,tuning=con,source=str(p.path),single_threshold=10,double_threshold=50,notes='Global 04CF nodes 35/34 compare absolute delta with 0157:3E=50 / 0157:3D=10; nodes 36/39/41/42 use headline strings 013D/013F/013C/013E. Actual point changes, not a permanently visible meter.')
 (O/'original_rules.json').write_text(json.dumps(proof,indent=2),encoding='utf8')
 (O/'manifest.json').write_text(json.dumps(dict(version='0.23.0',resources=resources,original_sources=hits,original_rules=proof,native_game_executed=False),indent=2),encoding='utf8')
 canvas=Image.new('RGBA',(256,64),(45,45,60,255))
 for i,n in enumerate(NAMES):canvas.alpha_composite(Image.open(O/'ui'/(n+'.png')).convert('RGBA').resize((64,64)),(i*64,0))
 canvas.save(O/'preview.png');print('Four original loyalty headline PNGs; original thresholds 10 / 50; RGBA verified')
if __name__=='__main__':main()
