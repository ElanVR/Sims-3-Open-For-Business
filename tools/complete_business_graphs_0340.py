"""Connect composite phases without releasing a Sim between their clips."""
from build_business_scenes_0340 import *
from ts2_reader import Package
def main():
 m=json.loads((OUT/'manifest.json').read_text());by={r['name']:r for r in m['resources']};recipes={r['name']:r for r in m['recipes']}
 for age in ['Adult','Child']:
  for first,second in [('SalesShowAccept','ShowPoint'),('NetworkAccept','Handshake')]:
   name='ElanvrOFB0340'+first+'And'+second+age
   def clips(label):
    r=recipes[label+age];result={}
    for a in r['actors']:
     other=next(b for b in r['actors']if b!=a);suffix=hashlib.sha256(other['source'].encode()).hexdigest()[:8]
     key=('c'if a['target_age']=='c'else'a')+'_elanvrOFB0340_'+a['source'].replace('-','_')+'_'+a['role']+'_'+suffix
     result[a['role']]=by[key]
    return result
   raw=bytearray(graph(name,['x','y'],{'Enter':{},'Start':clips(first),'LoopFollow':clips(second),'Exit':{}}))
   for off,size in rcol_chunks(raw):
    if raw[off:off+4]==b'Play':struct.pack_into('<I',raw,off+92,5);struct.pack_into('<ff',raw,off+104,.15,0.)
    if raw[off:off+4]==b'S_St'and struct.unpack_from('<I',raw,off+8)[0]==__import__('s3py.helpers',fromlist=['FNV32']).FNV32.hash('LoopFollow'):struct.pack_into('<I',raw,off+12,0x101)
    if raw[off:off+4]==b'S_SM':marker=raw.index(b'\xef\xbe\xad\xde',off,off+size);struct.pack_into('<I',raw,marker+4,9)
   f=OUT/(name+'.jazz');f.write_bytes(raw);m['resources'].append(dict(type=0x02d5df13,group=0,instance=fnv(name),name=name,file=f.name,sha256=sha(f)))
 catalog=json.loads((B/'research/animations/ts2_catalog.json').read_text());sources=json.loads((O/'research/animations.json').read_text())
 for age in'ac':
  source=age+'-attraction-scopeRoom';row=next((r for r in catalog if r['name']==source+'_anim'),None)
  if row is None:source='a-attraction-scopeRoom';row=next(r for r in catalog if r['name']==source+'_anim')
  p=Package(row['package']);key=tuple(int(v,16)if isinstance(v,str)else v for v in row['tgi']);raw=p.read(next(e for e in p.entries if e[:3]==key));f=A/(source+'_anim.bin');f.write_bytes(raw)
  a=dict(role='x',source=source,target_age=age,source_age='c'if source.startswith('c-')else'a',scaled_original=age=='c'and source.startswith('a-'))
  clip=convert((a,None));m['resources'].append(clip);name='ElanvrOFB0340Scope'+('Child'if age=='c'else'Adult');f=OUT/(name+'.jazz');f.write_bytes(finite(name,['x'],{'x':clip}));m['resources'].append(dict(type=0x02d5df13,group=0,instance=fnv(name),name=name,file=f.name,sha256=sha(f)))
  if not any(r['name']==source for r in sources):sources.append(dict(name=source,file=source+'_anim.bin',package=row['package'],tgi=key,sha256=sha(A/(source+'_anim.bin'))))
 dump(O/'research/animations.json',sources);dump(OUT/'manifest.json',m);print('Completed',len(m['resources']),'resources')
if __name__=='__main__':main()
