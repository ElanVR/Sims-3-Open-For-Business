"""0.38.28 release strings: the staff window texts and the post names (tools/localize_staff_window_03828.py put them in the catalog).

1. regenerates the OFBLocalization key tree from the catalog (the 0.30.3 generator's code, without its
   Bootstrap/version and experiment side effects) and checks the ONLY change is the new keys;
2. writes the 23 main STBL tables = the exact 0.38.27 tables + those new rows (every published row byte-for-byte
   the same value), into D:/TS3_Modding_Build/OFB/staff_picker_0_38_28/strings.
OFBLocalization.cs is rewritten in place (same inode: the src/ hardlink is kept).
"""
from pathlib import Path
import sys,json,hashlib,os,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from build_localization_stbl_0300 import read_table,write_table
from dbpf import read_index,read_resource
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/staff_picker_0_38_28')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.27/Elanvr_OpenForBusiness_TS3.package')
BASE_SHA='cafcff2317188fe985bf2002802947ffbb7cdf103ffa305ae6c547d729a8ed7a'
NEW={'En el solar','Fuera del solar','{0} · nivel {1}'}|{'Vendedor de limonada','Asignar vendedor de limonada','Fabricante de robots','Asignar fabricante de robótica','Fabricante de juguetes','Asignar fabricante de juguetes','Florista','Asignar florista'}
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
PAIR=re.compile(r'CompareOrdinal\(source,("(?:[^"\\]|\\.)*")\);\s*if\(c==0\)return 0x([0-9A-F]{16})UL;')
def pairs(text):return {json.loads(t):k for t,k in PAIR.findall(text)}
def main():
 if sha(BASE)!=BASE_SHA:raise SystemExit('Base 0.38.27 package hash mismatch')
 c=read(B/'resources/localization/catalog.json')
 runtime=B/'modules/shared/localization/OFBLocalization.cs';before=Path('D:/TS3_Modding_Build/OFB/staff_picker_0_38_27/checkpoint/sources/modules/shared/localization/OFBLocalization.cs').read_text(encoding='utf8');ino=os.stat(runtime).st_ino;links=os.stat(runtime).st_nlink
 assert links==2 and os.path.samefile(runtime,B/'src/OFBLocalization.cs')
 # The 0.30.3 generator, minus its Bootstrap rewrite, key manifest and experiment record.
 gen=(B/'tools/generate_localization_keys_0303.py').read_text(encoding='utf8').split('# Record actual successful native experiment')[0]
 a=gen.index("p=B/'src/Bootstrap.cs';");gen=gen[:a]
 gen=gen.replace("(O/'before/OFBLocalization.cs').write_bytes(p.read_bytes());p.write_text(s,encoding='utf8')","GENERATED.append(s)")
 assert 'GENERATED.append(s)' in gen
 gen=gen.replace("O=Path('D:/TS3_Modding_Build/OFB/localization_load_0_30_3');(O/'before').mkdir(parents=True,exist_ok=True)","")
 out=[];env={'__name__':'staff_picker_keys','GENERATED':out,'__file__':str(B/'tools/generate_localization_keys_0303.py')}
 cwd=os.getcwd();os.chdir(B)
 try:exec(compile(gen,'generate_localization_keys_0303.py','exec'),env)
 finally:os.chdir(cwd)
 s,=out
 old,new=pairs(before),pairs(s)
 assert before.split('  private static ulong Key(')[0]==s.split('  private static ulong Key(')[0],'runtime prefix changed'
 assert all(new.get(t)==k for t,k in old.items()),'a published key changed or vanished'
 added=set(new)-set(old);assert added==NEW,added
 # Write in place, keeping the file's CRLF and its inode (hardlink with src/).
 data=s.replace('\r\n','\n').replace('\n','\r\n').encode('utf8')
 with open(runtime,'r+b')as f:f.seek(0);f.write(data);f.truncate()
 assert os.stat(runtime).st_ino==ino and os.stat(runtime).st_nlink==2
 messages=[]
 locales={p.stem:read(p)['translations']for p in (B/'resources/localization/locales').glob('*.json')}
 for source in sorted(NEW):
  m=next(m for m in c['messages']if m['source']==source)
  messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values={loc['locale']:locales[loc['locale']][m['id']]for loc in c['locales']}))
 bycode={loc['stbl']:loc for loc in c['locales']};low=fnv('Elanvr.OpenForBusiness.Localization.Strings')&0x00FFFFFFFFFFFFFF;resources=[]
 for e in read_index(BASE):
  if e[0]!=0x220557da or e[2]&0x00FFFFFFFFFFFFFF!=low:continue
  before_rows=read_table(read_resource(BASE,e));rows=dict(before_rows);loc=bycode[e[2]>>56]
  for m in messages:
   k=int(m['key'],16);assert k not in before_rows,(loc['locale'],m['source']);rows[k]=m['values'][loc['locale']]
  assert all(rows[k]==v for k,v in before_rows.items())and len(rows)==len(before_rows)+len(messages)
  p=O/'strings'/('%02x.stbl'%(e[2]>>56));p.parent.mkdir(parents=True,exist_ok=True);raw=write_table(rows);p.write_bytes(raw);assert read_table(p.read_bytes())==rows
  resources.append(dict(type=e[0],group=e[1],instance=e[2],file=p.relative_to(O).as_posix(),sha256=sha(p),locale=loc['locale'],rows=len(rows),added=len(messages),replaces_sha256=hashlib.sha256(read_resource(BASE,e)).hexdigest()))
 assert len(resources)==23,len(resources)
 dump(O/'strings_manifest.json',dict(version='0.38.28',base=str(BASE),base_sha256=BASE_SHA,key_tree_entries=len(new),added_keys=sorted(added),runtime_sha256=sha(runtime),resources=resources,messages=messages))
 print('PASS: key tree',len(old),'->',len(new),'entries (+'+', '.join(sorted(added))+'); 23 STBL, +%d row each'%len(messages))
if __name__=='__main__':main()
