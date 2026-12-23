"""Independent native preset references and every BC3 specular mip readback."""
from pathlib import Path
import io,json,struct,subprocess,hashlib,sys,xml.etree.ElementTree as ET
from PIL import Image
import numpy as np
B=Path(__file__).resolve().parents[1]
S=B/'local_ts3_surface_repairs_0_21_3';O=S/'specular'

def decoded_mips(raw):
 assert raw[:4]==b'DDS 'and raw[84:88]==b'DXT5'
 h,w=struct.unpack_from('<II',raw,12);count=struct.unpack_from('<I',raw,28)[0]
 assert count==max(w,h).bit_length()
 offset=128
 for level in range(count):
  width,height=max(1,w>>level),max(1,h>>level)
  length=max(1,(width+3)//4)*max(1,(height+3)//4)*16
  block=raw[offset:offset+length];assert len(block)==length;offset+=length
  header=bytearray(raw[:128]);struct.pack_into('<II',header,12,height,width)
  struct.pack_into('<I',header,20,length);struct.pack_into('<I',header,28,1)
  image=np.array(Image.open(io.BytesIO(bytes(header)+block)).convert('RGBA'))
  yield level,image
 assert offset==len(raw)

def main():
 manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'))
 alpha_report=json.loads((B/'research/surface_audit_0213/alpha_equality.json').read_text(encoding='utf8'))
 alpha_required={r['label']for r in alpha_report['failures']}
 resources={(r['type'],r['group'],r['instance']):r for r in manifest['resources']}
 checks=0;records=[]
 def check(ok,message):
  nonlocal checks
  if not ok:raise AssertionError(message)
  checks+=1
 for r in manifest['resources']:
  check(hashlib.sha256((S/r['file']).read_bytes()).hexdigest()==r['sha256'],'Resource checksum '+r['file'])
  if r['type']!=0x00b2d882:continue
  raw=(S/r['file']).read_bytes();means=[];variances=[]
  for n,im in decoded_mips(raw):
   check(np.all(im[:,:,3]==0),'Zero specular alpha at every mip')
   means.append(float(im[:,:,:3].mean()));variances.append(float(im[:,:,:3].std()))
  # All-zero coefficients are valid. Nonzero coefficients must survive down
  # the complete mip chain; alpha-zero premultiplication would turn these black.
  if means[0]>1:
   check(all(x>0 for x in means),'Specular RGB lost in a smaller mip')
   check(abs(means[-1]-means[0])<12,'Smallest mip lost original specular energy')
  if variances[0]<.0001:check(max(means)-min(means)<.0001,'Constant coefficient changed across mips')
  records.append(dict(texture=r['instance'],mips=len(means),mean_rgb=means))
 lines=subprocess.check_output([str(B/'build/object_tools/SpecularMapTool0213.exe'),'catalog-info',str(O)],text=True)
 catalogs={Path(row['file']).stem:row for row in map(json.loads,lines.splitlines())}
 for obj in manifest['objects']:
  label=obj['label'];actual=catalogs[label]
  expected=json.loads((O/(label+'.presets.json')).read_text(encoding='utf8'))
  check(len(actual['presets'])==len(expected),'Preset count '+label)
  root=ET.parse(S/resources[(0x0333406c,0,obj['private_complate'])]['file']).getroot()
  variables={v.attrib['name']for v in root.find('variables')}
  for ix,(preset,wanted)in enumerate(zip(actual['presets'],expected)):
   check(preset['id']==ix+1,'Unique native preset ID '+label)
   check(preset['xml']==obj['private_complate'],'Private native complate binding '+label)
   values={v['name']:v['key']for v in preset['textures']}
   for spec in wanted['specular']:
    check(values[spec['parameter']]==int(spec['texture'],16),'Exact specular texture binding '+label)
    check(spec['parameter']in variables,'Declared native specular variable '+label)
    check((0x00b2d882,0,int(spec['texture'],16))in resources,'Actual specular DDS exists '+label)
  parts=root.findall('texturePart')
  check(len(parts)==(3 if label.startswith(('ClubCounter','LoftCounter'))else 1),'Counter part count '+label)
  actual_alpha=sum(len([d for d in p.findall('destination')if d.attrib.get('textureName')=='AlphaMap'])for p in parts)
  check(actual_alpha==(1 if label in alpha_required else 0),'Dynamic AlphaMap only where original alternate cutouts differ '+label)
  for part in parts:
   check(len([d for d in part.findall('destination')if d.attrib['textureName']=='SpecMap'])==1,'Single native SpecMap destination '+label)
 result=dict(status='PASS',checks=checks,native_game_executed=False,specular_dds=records,
  catalogs=len(catalogs),uniform_shininess_exceptions=sum(len(o['uniform_shininess_differences'])for o in manifest['objects']),
  dynamic_alpha_labels=sorted(alpha_required),
  contract='Native Phong uses SpecularMap.rgb * MATD.Specular; MATD.Shininess remains uniform.')
 (O/'audit.json').write_text(json.dumps(result,indent=2),encoding='utf8')
 print('SPECULAR AUDIT PASS',checks,'checks',len(records),'DDS',len(catalogs),'catalogs')

if __name__=='__main__':main()
