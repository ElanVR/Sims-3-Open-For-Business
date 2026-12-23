"""Replay the crashing machine-code function with a bounded x86 emulator.

TS3 itself is not started. CRT strncmp is supplied at the imported boundary;
the recursive branch and return execute the installed executable's bytes.
"""
from pathlib import Path
import sys,hashlib,json,struct
O=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_2');sys.path.insert(0,str(O/'vendor'))
import pefile,unicorn,capstone
from unicorn.x86_const import UC_X86_REG_EAX,UC_X86_REG_ESP
P=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/Game/Bin/TS3W.exe')
pe=pefile.PE(str(P));image=pe.get_memory_mapped_image();base=pe.OPTIONAL_HEADER.ImageBase
ENTRY=0xd70970;RET=0x3000010;CRT=0x3000000;ARG=0x2001000;STACK=0x4000000
def run(name):
 u=unicorn.Uc(unicorn.UC_ARCH_X86,unicorn.UC_MODE_32)
 u.mem_map(base,0x1000000);u.mem_write(base,image)
 for p,n in [(0x2000000,0x2000),(0x3000000,0x1000),(STACK,0x10000)]:u.mem_map(p,n)
 # The crash's recursive branch proves a live non-null native context existed.
 u.mem_write(0x11ea4f8,struct.pack('<I',0x2000030));u.mem_write(0x200002c,struct.pack('<I',1))
 u.mem_write(0xf966d8,struct.pack('<I',CRT));u.mem_write(CRT,b'\xc3');u.mem_write(RET,b'\x90')
 u.mem_write(ARG,name.encode()+b'\0');sp=STACK+0xf000;u.mem_write(sp,struct.pack('<II',RET,ARG));u.reg_write(UC_X86_REG_ESP,sp)
 calls=0;returned=False
 def hook(cpu,address,size,data):
  nonlocal calls,returned
  if address==ENTRY:
   calls+=1
   if calls==32:cpu.emu_stop()
  elif address==CRT:
   at=cpu.reg_read(UC_X86_REG_ESP);a,b,n=struct.unpack('<III',cpu.mem_read(at+4,12));aa=bytes(cpu.mem_read(a,n));bb=bytes(cpu.mem_read(b,n))
   cpu.reg_write(UC_X86_REG_EAX,0 if aa==bb else 1)
  elif address==RET:returned=True;cpu.emu_stop()
 u.hook_add(unicorn.UC_HOOK_CODE,hook);u.emu_start(ENTRY,0,count=10000)
 return dict(script_class=name,entered=calls,returned=returned,result=u.reg_read(UC_X86_REG_EAX)if returned else None)
def main():
 pointer=pe.get_dword_at_rva(0x1150aa0-base);literal=pe.get_string_at_rva(pointer-base).decode()
 old=run('Elanvr.OpenForBusiness.ClothingPreviewModel');new=run('Sims3.Gameplay.Objects.ElanvrBusiness.ClothingPreviewModel');native=run('Sims3.Gameplay.CAS.CASGeneticsPreviewSim')
 assert old['entered']==32 and not old['returned']
 assert new['entered']==native['entered']==1 and new['returned']and native['returned']and new['result']==native['result']==1
 instructions=[dict(address=hex(i.address),mnemonic=i.mnemonic,operands=i.op_str)for i in capstone.Cs(capstone.CS_ARCH_X86,capstone.CS_MODE_32).disasm(pe.get_data(ENTRY-base,0x39),ENTRY)]
 report=dict(status='PASS',executable=str(P),executable_sha256=hashlib.sha256(P.read_bytes()).hexdigest(),entry=hex(ENTRY),recursive_return='0xd7099a',native_prefix_literal=literal,comparison_bytes=4,old=old,corrected=new,native=native,instructions=instructions,render_tested=False,limitations='Bounded instruction replay, not execution of the graphical renderer; live context and imported strncmp are supplied boundaries.')
 (O/'namespace_probe.json').write_text(json.dumps(report,indent=2));print(json.dumps({k:v for k,v in report.items()if k not in('instructions','limitations')},indent=2))
if __name__=='__main__':main()
