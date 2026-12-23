from pathlib import Path
import json,hashlib,shutil,struct,re,sys
import pefile,capstone
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/ticket_price_0_30_14')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 for n in ('baseline','research','assets','candidate','tests'): (O/n).mkdir(parents=True,exist_ok=True)
 prior=Path('D:/TS3_Modding_Build/OFB/ticket_lifecycle_0_30_13')
 if not (O/'baseline/compile_manifest.json').exists():
  shutil.copytree(prior/'sources',O/'baseline/sources')
  for n in ('compile_manifest.json','lifecycle_verification.json'):shutil.copyfile(prior/n,O/'baseline'/n)
  shutil.copyfile(prior/'candidate/Elanvr_OpenForBusiness_TS3.package',O/'baseline/Elanvr_OpenForBusiness_TS3.package')
  assert sha(O/'baseline/Elanvr_OpenForBusiness_TS3.package')=='3ed1943ddd44b83306ef982c674c38d559ec9b693d3b27e02f9bb66dd3f0947d'
  for n in ('current_release.json','current_resource_lock.json'):shutil.copyfile(B/'.project'/n,O/'baseline'/n)
 p=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP9/TSBin/Sims2EP9.exe');raw=p.read_bytes();pe=pefile.PE(data=raw);base=pe.OPTIONAL_HEADER.ImageBase;dec=capstone.Cs(capstone.CS_ARCH_X86,capstone.CS_MODE_32)
 va=lambda off:base+pe.get_rva_from_offset(off)
 refs=lambda address:[m.start()for m in re.finditer(re.escape(struct.pack('<I',address)),raw)]
 name=raw.index(b'.?AVcTSWinProcSetPriceDialog@@');td=va(name-8);cols=[];tables=[]
 for ref in refs(td):
  at=ref-12
  if at<0 or struct.unpack_from('<I',raw,at)[0]!=0:continue
  cols.append(va(at))
  for vt in refs(va(at)):
   pointers=[]
   for n in range(65):
    ptr=struct.unpack_from('<I',raw,vt+4+n*4)[0]
    try:section=pe.get_section_by_rva(ptr-base)
    except:break
    if section is None or not section.Characteristics&0x20000000:break
    pointers.append(ptr)
   if len(pointers)<5:continue
   methods=[]
   for n,ptr in enumerate(pointers):
    code=[]
    for i in dec.disasm(pe.get_data(ptr-base,2400),ptr):
     code.append('%08X %-8s %s'%(i.address,i.mnemonic,i.op_str))
     if i.mnemonic.startswith('ret')or len(code)>=600:break
    methods.append(dict(slot=n,address=hex(ptr),code=code))
   tables.append(dict(address=hex(va(vt+4)),references=[hex(va(r))for r in refs(va(vt+4))],methods=methods))
 report=dict(executable=str(p),sha256=sha(p),type_descriptor=hex(td),complete_object_locators=[hex(n)for n in cols],vtables=tables,native_game_executed=False)
 (O/'research/native_price_dialog.json').write_text(json.dumps(report,indent=2),encoding='utf8')
 print('Original price dialog vtables:',[(v['address'],len(v['methods']),v['references'][:5])for v in tables])
 for v in tables:
  for m in v['methods']:
   hits=[line for line in m['code']if any(w in line for w in ('0xa100','0xaa00','0xa000','0xd062','0x28','fmul','fld','fild'))]
   if hits:print(m['slot'],m['address'],hits[:14])
if __name__=='__main__':main()
