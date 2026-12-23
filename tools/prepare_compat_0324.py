"""Prepare private UI resource repairs without changing historical snapshots."""
from pathlib import Path
import sys,json,hashlib,os,shutil,re
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B))
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/compat_0_32_4')
PREV=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3')
BASEHASH='703e4cf7ee6d0a9ea478ca0757b4d2f770afeab9407a3db1e4662b3092602e78'
FONTS=[0x062eae05,0x062eae02,0x062eae06,0x062eae06,0x062eae06,0x062eae06,0x062eae00,0x062eae00,0x062eae07]
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dump(p,x):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(x,indent=2,ensure_ascii=False),encoding='utf8')
def main():
 base=PREV/'candidate/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH
 dest=O/'baseline/Elanvr_OpenForBusiness_TS3.package';dest.parent.mkdir(parents=True,exist_ok=True)
 if not dest.exists():os.link(base,dest)
 assert sha(dest)==BASEHASH
 c=json.loads((PREV/'compile_manifest.json').read_text(encoding='utf-8-sig'))
 if not (O/'baseline/compile_manifest.json').exists():shutil.copyfile(PREV/'compile_manifest.json',O/'baseline/compile_manifest.json')
 for rel,h in c['sources'].items():
  p=PREV/'sources'/rel;assert sha(p)==h
  out=O/'baseline'/rel;out.parent.mkdir(parents=True,exist_ok=True)
  if not out.exists():shutil.copyfile(p,out)
  assert sha(out)==h
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf-8-sig'));assert lock['version']=='0.32.3'
 rows={tuple(r[k] for k in ['type','group','instance']):r for r in lock['resources']}
 patches=[];removed=[];count=0
 fm=json.loads((B/'resources/original/ts2_ui/font/resources.json').read_text(encoding='utf8'))
 remove={(r['type'],r['group'],r['instance'])for r in fm['css']}
 remove.add((0x062e9ee0,0,fm['font']['instance']))
 for e in read_index(base):
  key=e[:3]
  if key in remove:
   removed.append(dict(zip(['type','group','instance'],key)));continue
  if key[0]!=0x025c95b6:continue
  raw=read_resource(base,e);txt=raw.decode('utf-8-sig')
  def sub(m):
   nonlocal count
   style=int(m[2],0)
   if not 0xd0fc0100<=style<=0xd0fc0108:return m[0]
   count+=1;return m[1]+'0x%08x'%FONTS[style-0xd0fc0100]+m[3]
  new=re.sub(r'(<prop\s+name="TextFont"[^>]*?value=")([^" ]+)(")',sub,txt)
  if new==txt:continue
  # Only layouts containing OFB's private style IDs can be rewritten.
  assert 'Elanvr' in txt or 'd0fb' in txt.lower() or '350611' in txt,rows[key]['path']
  p=O/'ui'/('%08x_%08x_%016x.xml'%key);p.parent.mkdir(exist_ok=True);p.write_bytes(new.encode('utf8'))
  patches.append(dict(type=key[0],group=key[1],instance=key[2],file=p.relative_to(O).as_posix(),sha256=sha(p),size=p.stat().st_size))
 assert len(removed)==8 and count>0,(len(removed),count)
 dump(O/'ui/manifest.json',dict(version='0.32.4',resources=patches,removed=removed,private_font_references_replaced=count,native_font_styles=FONTS,global_stylesheets_replaced=0))
 print('Prepared baseline and',len(patches),'private layouts;',count,'native font bindings; removed',len(removed),'global font resources.')
if __name__=='__main__':main()
