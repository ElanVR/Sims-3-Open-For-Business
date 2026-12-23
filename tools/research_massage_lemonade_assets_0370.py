"""Extract the original TS2 scenegraph assets and animations of the massage
table and the lemonade stand (read-only; never modifies TS2 packages).

Models come from the STR# 0x85 names of each object group (EP9 logic), plus the
textures they reference (TXMT -> TXTR -> LIFO closure). Animations are every
name listed in STR# 0x81/0x82/0x86/0x192 of those groups. Massage assets live in
EP6 (Bon Voyage); the lemonade stand in EP3; shared bases in Base.
Output: D:/TS3_Modding_Build/OFB/massage_lemonade_0_37_0/research/{assets,animations}.
"""
from pathlib import Path
import sys,json,hashlib,struct
sys.path.insert(0,str(Path(__file__).resolve().parent))
from ts2_reader import Package
from animation_catalog import sg_name
O=Path('D:/TS3_Modding_Build/OFB/massage_lemonade_0_37_0')
GAME=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
SCENE=[0xAC4F8687,0xE519C933,0xFC6EB1F7,0x7BA3838C,0x49596978,0x1C4A276C,0xED534136,0xC9C81B9B,0xC9C81BA3,0xC9C81BA9,0xC9C81BAD,0x253D2018]
ANIM=0xFB00791E
PACKS=['EP6','EP3','EP9','Base']
def lifos(raw):
 marker=b'\x0bcSGResource\0\0\0\0\x02\0\0\0';p=raw.index(marker)+len(marker);p+=1+raw[p];p+=20;p+=8;p+=1+raw[p];n=struct.unpack_from('<I',raw,p)[0];p+=4;out=[]
 for _ in range(n):
  ext=raw[p];p+=1
  if ext:size=raw[p];p+=1;out.append(raw[p:p+size].decode('ascii').lower());p+=size
  else:size=struct.unpack_from('<I',raw,p)[0];p+=4+size
 return out
def packages():
 for pack in PACKS:
  for sub in ['3D','Sims3D']:
   d=GAME/pack/'TSData/Res'/sub
   if d.exists():yield from sorted(d.glob('*.package'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,ensure_ascii=False,indent=1),encoding='utf8')
def main():
 logic=json.loads((O/'research/original/EP9_logic.json').read_text(encoding='utf8'))
 objects={'7F21F23E','7F9C13A1','7F05CDE9','7F3BAFBA','7F6800F3','7F949598','7FEEB375'}
 table=lambda inst:[s for r in logic['other'] if r['group'] in objects and r['tgi'].startswith('53545223') and r['instance']==inst for s in r['strings']]
 stems={s.strip().lower() for s in table('0085') if s.strip()}
 anims=set()
 for s in table('0081')+table('0082')+table('0086')+table('0192'):
  for part in s.split(','):
   n=part.split('(')[0].strip().lower()
   if n and n!='0':anims.add(n+'_anim')
 print('model stems',sorted(stems));print('animations wanted',len(anims))
 a=O/'research/assets';v=O/'research/animations';a.mkdir(parents=True,exist_ok=True);v.mkdir(parents=True,exist_ok=True)
 records={};clips={};pending_textures=set();texture_rows={}
 for path in packages():
  p=Package(path);hit=0
  for e in p.entries:
   if e[0]!=ANIM and e[0] not in SCENE:continue
   raw=p.read(e);n=sg_name(raw)
   if not n:continue
   low=n.lower()
   row=dict(name=n,package=str(path),tgi=['%08X'%e[0],'%08X'%e[1],'%016X'%e[2]],size=len(raw),sha256=hashlib.sha256(raw).hexdigest())
   if e[0]==ANIM:
    if low in anims and low not in clips:(v/(n+'.bin')).write_bytes(raw);clips[low]=row;hit+=1
    continue
   if e[0] in (0x1C4A276C,0xED534136):texture_rows.setdefault(low,(row,raw))
   if any(low.startswith(s) for s in stems) and low not in records:
    f=a/('%08X_%08X_%016X.bin'%e[:3]);f.write_bytes(raw);row['file']=str(f);records[low]=row;hit+=1
  if hit:print(path.parent.parent.parent.parent.name,path.name,hit,flush=True)
 # texture closure: TXMT base texture -> TXTR -> LIFO
 needed=set()
 for r in list(records.values()):
  raw=Path(r['file']).read_bytes()
  if r['name'].lower().endswith('_txmt'):
   for key in (b'stdMatBaseTextureName',b'stdMatNormalMapTextureName',b'stdMatEnvCubeTextureName'):
    pos=raw.find(key)
    if pos>=0:
     pos+=len(key);n=raw[pos];val=raw[pos+1:pos+1+n].decode('ascii').split('!')[-1].lower();needed.add(val if val.endswith('_txtr') else val+'_txtr')
 for _ in range(3):
  for n in sorted(needed-set(records)):
   if n in texture_rows:
    row,raw=texture_rows[n];f=a/('%s_%s_%s.bin'%tuple(row['tgi']));f.write_bytes(raw);row=dict(row,file=str(f));records[n]=row
  for r in list(records.values()):
   if r['name'].lower().endswith('_txtr'):needed.update(lifos(Path(r['file']).read_bytes()))
 missing_tex=sorted(needed-set(records));missing_anims=sorted(anims-set(clips))
 dump(a/'assets.json',list(records.values()));dump(v/'animation_sources.json',list(clips.values()))
 dump(O/'research/asset_contract.json',dict(stems=sorted(stems),resources=len(records),animations=len(clips),missing_textures=missing_tex,missing_animations=missing_anims))
 print('assets',len(records),'animations',len(clips),'missing textures',missing_tex,'missing animations',len(missing_anims),missing_anims[:40])
if __name__=='__main__':main()
