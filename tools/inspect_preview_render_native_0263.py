from pathlib import Path
import sys,struct,json
sys.path.insert(0,'D:/TS3_Modding_Build/OFB/sim_preview_0_26_2/vendor')
import pefile,capstone
P=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/Game/Bin/TS3W.exe');raw=P.read_bytes();pe=pefile.PE(data=raw);base=pe.OPTIONAL_HEADER.ImageBase
O=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_3');decoder=capstone.Cs(capstone.CS_ARCH_X86,capstone.CS_MODE_32)
rows=[]
for name in ['CASUtils_InitSceneImpl','CASUtils_SetupSimHeadSceneImpl','CASUtils_AddObjectToBabyMakerSceneWindowImpl','World_ObjectSetCustomLightRig']:
 s=raw.index(('ScriptCore.'+('World::'if name.startswith('World')else'CASUtils::')+name).encode());va=base+pe.get_rva_from_offset(s);needle=struct.pack('<I',va);refs=[];p=0
 while True:
  p=raw.find(needle,p)
  if p<0:break
  refs.append(dict(offset=hex(p),va=hex(base+pe.get_rva_from_offset(p)),nearby=raw[max(0,p-20):p+24].hex()));p+=4
 rows.append(dict(name=name,string_va=hex(va),references=refs))
(O/'native_icalls.json').write_text(json.dumps(rows,indent=2));print(json.dumps(rows,indent=2))
