"""Archive the supplied native crash and establish only observable evidence."""
from pathlib import Path
import hashlib,json,struct,zipfile
import capstone,pefile
B=Path(__file__).resolve().parents[1]
G=Path('D:/Sims 3 Saves/Los Sims 3');O=Path('D:/TS3_Modding_Diagnostics/clothing_0_15_1');O.mkdir(parents=True,exist_ok=True)
TXT=G/'xcpt DESKTOP-IS2B3T7 26-10-14 00.44.44.txt';DUMP=TXT.with_suffix('.mdmp');EXE=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/Game/Bin/TS3W.exe')
pe=pefile.PE(str(EXE));decoder=capstone.Cs(capstone.CS_ARCH_X86,capstone.CS_MODE_32)
instructions=[dict(address=hex(i.address),mnemonic=i.mnemonic,operands=i.op_str)for i in decoder.disasm(pe.get_data(0xe54db4-pe.OPTIONAL_HEADER.ImageBase,80),0xe54db4)]
logs=sorted(G.glob('ScriptError*10-14-2026*xml'),key=lambda p:p.stat().st_mtime)
archive=O/'crash_20261014_004444.zip'
if not archive.exists():
 with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED)as z:
  for p in [TXT,DUMP,*logs]:z.write(p,p.name)
evidence=dict(version='0.15.1',date='2026-10-14 00:44:44',crash='ACCESS_VIOLATION reading 0x00000003',instruction='0x00e54dda: mov ecx, dword ptr [eax]',eax='0x00000003',native_stack_top=['0x00e54dda','0x00e5a77e','0x00d7f4fd','0x00d7ff09','0x00d821a2'],trace=['Both Sims reached start sync','Last scene stage first entry; no FirstIn phase-begin trace retained','Both actions returned false and reached finish/end traces before crash'],sha256={p.name:hashlib.sha256(p.read_bytes()).hexdigest()for p in [TXT,DUMP,EXE]},instructions=instructions,archive=str(archive),exact_managed_method_known=False,interpretation='Native execution dereferenced a small invalid pointer. Native frames alone do not identify the exact managed call or prove the constructor/cleanup hypothesis. No evidence of an out-of-memory exception.',runtime_tested_fix=False)
(B/'research/clothing/crash_20261014_004444.json').write_text(json.dumps(evidence,indent=2),encoding='utf8');print(json.dumps({k:v for k,v in evidence.items()if k not in('instructions','sha256')},indent=2))
