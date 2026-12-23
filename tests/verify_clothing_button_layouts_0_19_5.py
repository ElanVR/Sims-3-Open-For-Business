"""Native button-state order and structural resource delta for all dialogs."""
from pathlib import Path
import json,sys,hashlib,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from build_clothing_ui_0_19_5 import OLD,SHA,O,STATES
checks=0
def check(value,why):
 global checks
 checks+=1
 if not value:raise AssertionError(why)
def main():
 check(hashlib.sha256(OLD.read_bytes()).hexdigest()==SHA,'immutable 0.19.4')
 native=(B/'research/clothing/native/Sims3.UI.DrawableBase.decompiled.cs').read_text(encoding='utf8');positions=[native.index(n)for n in ['kNormal','kDisabled','kHighlighted','kActive','kCheckedNormal','kCheckedDisabled','kCheckedHighlighted','kCheckedActive']];check(positions==sorted(positions),'primary native drawable state order')
 check(STATES==[1,0,3,2,2,0,2,2],'original TS2 crops map to native enum, checked hover/press stay selected')
 art=json.loads((B/'local_ts3_clothing_ui_0_19_1/manifest.json').read_text(encoding='utf8'));bykey={r['instance']:r for r in art['resources']};ix={e[:3]:e for e in read_index(OLD)};manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'));buttons=toggles=0;image_hashes={}
 for r in manifest['resources']:
  raw=(O/r['file']).read_bytes();check(hashlib.sha256(raw).hexdigest()==r['sha256'],'fresh corrected layout');check(raw==(B/'assets'/r['file']).read_bytes(),'runtime test uses exact packaged layout')
  old=E.fromstring(read_resource(OLD,ix[r['type'],r['group'],r['instance']]));new=E.fromstring(raw);before=list(old.find('object/prop[@name="Children"]'));after=list(new.find('object/prop[@name="Children"]'));check(len(before)==len(after),'same controls')
  for a,b in zip(before,after):
   off=int(b.find('prop[@name="ControlID"]').attrib['value'],16)-0xd0fb9000
   for name in ['Area','ControlID','Caption','TextFont']:
    x=a.find(f'prop[@name="{name}"]');y=b.find(f'prop[@name="{name}"]');check((None if x is None else x.attrib)==(None if y is None else y.attrib),'geometry, IDs, captions and fonts preserved')
   if b.attrib['cls']in ['Window','Text']:check(int(b.find('prop[@name="WindowFlags"]').attrib['value'],0)&0x10,'decorations pass pointer to actual control')
   if b.attrib['cls']!='Button':continue
   check(b.find('prop[@name="ButtonStateFlags"]').attrib['value']=='1','native button state initially enabled')
   selectable=off in [0x20,0x21,0x22,0x30,0x31]or 0x40<=off<=0x46 or 0x100<=off<=0x107 or 0x200<=off<=0x207
   check(int(b.find('prop[@name="ButtonType"]').attrib['value'])==(2 if selectable else 1),'persistent options toggle; commands remain momentary');toggles+=selectable
   images=b.find('prop[@name="ButtonDrawable"]/object/prop[@name="Image"]')
   if not images[0].attrib.get('key'):continue
   iid=None
   for n,image in enumerate(images):
    key=int(image.attrib['key'].split(':')[-1],16);meta=art['images'][bykey[key]['file']];iid=meta['iid']if iid is None else iid;check(meta['iid']==iid and meta['state']==STATES[n],'every button uses correct exact original state crop')
    resource=bykey[key]
    if key not in image_hashes:image_hashes[key]=hashlib.sha256(read_resource(OLD,ix[resource['type'],resource['group'],resource['instance']])).hexdigest()
    check(image_hashes[key]==resource['sha256'],'state image already exists unchanged in baseline')
   buttons+=1
 result=dict(status='PASS',checks=checks,dialogs=3,button_drawables=buttons,toggles=toggles,changed_images=0,native_game_executed=False);(B/'build/clothing_button_layouts_0_19_5_audit.json').write_text(json.dumps(result,indent=2),encoding='utf8');print(json.dumps(result))
if __name__=='__main__':main()
