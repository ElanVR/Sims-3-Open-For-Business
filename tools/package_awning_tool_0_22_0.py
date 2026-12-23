"""Preserve 0.21.7 byte payloads; add a scoped build tool and hide its modules."""
from pathlib import Path
import sys,json,struct,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from dbpf import read_index
from package_mod import script_resource
from build_orientation_0_21_5 import digest
O=Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0');OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.7/Elanvr_OpenForBusiness_TS3.package');OUT=OLD.parent.parent/'Abren_Negocios_TS3_0.22.0'
BASELINE='3cab544bf9520de3c5b5f9df8707d57da16597e9d2457a609ab9c251632bb5d7'
def resource_sha(path,e):
 h=hashlib.sha256()
 with path.open('rb')as f:
  f.seek(e[3]);left=e[5]
  while left:
   block=f.read(min(65536,left));assert block;h.update(block);left-=len(block)
 return h.hexdigest()
def main():
 assert digest(OLD)==BASELINE
 proof=json.loads((O/'verification_stamp.json').read_text());manifest=json.loads((O/'manifest.json').read_text())
 assert proof['status']=='PASS'and proof['version']=='0.22.0'and proof['asset_manifest_sha256']==digest(O/'manifest.json')and proof['asset_audit_sha256']==digest(O/'asset_audit.json')and proof['runtime_report_sha256']==digest(O/'runtime_tests.json')
 compiled=json.loads((B/'build/compile_manifest.json').read_text());current={p.relative_to(B).as_posix():digest(p)for p in(B/'src').glob('*.cs')};assert proof['sources']==current=={k.replace('\\','/'):v for k,v in compiled['sources'].items()};assert proof['assembly_sha256']==compiled['assembly_sha256']==digest(B/'build/Elanvr_OpenForBusiness.dll')
 previous={k.replace('\\','/'):v for k,v in json.loads((O/'runtime_before/compile_manifest.json').read_text())['sources'].items()}
 changed_sources=sorted(k for k in previous if previous[k]!=current[k]);added_sources=sorted(set(current)-set(previous));assert set(previous)<=set(current)
 assert set(changed_sources)=={'src/Bootstrap.cs','src/BusinessBuildTools.cs','src/BusinessCatalogCollection.cs','src/CommercialObjects.cs','src/FixtureCatalog.cs','src/Market.cs'},changed_sources
 assert set(added_sources)=={'src/AwningGrid.cs','src/AwningBuilder.cs','src/AwningCatalog.cs','src/AwningToolUI.cs'},added_sources
 patches={}
 for r in manifest['resources']:
  k=(r['type'],r['group'],r['instance']);p=O/r['file'];assert k not in patches and digest(p)==r['sha256'];patches[k]=p
 index=read_index(OLD);keys={e[:3]for e in index};assert {k[0]for k in patches if k in keys}=={0x319e4f1d};assert len(keys&set(patches))==91 and len(set(patches)-keys)==552
 script=next(k for k in keys if k[0]==0x073faa07);payload=O/'Script_0.22.0.bin';payload.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches[script]=payload
 OUT.mkdir(exist_ok=True);output=OUT/'Elanvr_OpenForBusiness_TS3.package';pending=output.with_suffix('.package.pending');assert not output.exists()and not pending.exists(),'Do not replace a frozen release'
 entries=[];ordered=[e[:3]for e in index]+sorted(set(patches)-keys);oldindex={e[:3]:e for e in index}
 with pending.open('wb')as f,OLD.open('rb')as old:
  f.write(bytes(96))
  for k in ordered:
   f.write(bytes((-f.tell())%4));offset=f.tell();p=patches.get(k)
   if p:
    size=p.stat().st_size
    with p.open('rb')as content:
     for block in iter(lambda:content.read(65536),b''):f.write(block)
   else:
    e=oldindex[k];assert e[4]==e[5]and e[6]==0x10000;size=e[5];old.seek(e[3]);left=size
    while left:
     block=old.read(min(65536,left));assert block;f.write(block);left-=len(block)
   entries.append(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,offset,size|0x80000000,size,0x10000))
  f.write(bytes((-f.tell())%4));pos=f.tell();raw=bytes(4)+b''.join(entries);f.write(raw);header=bytearray(96);header[:4]=b'DBPF';struct.pack_into('<II',header,4,2,0);struct.pack_into('<I',header,36,len(entries));struct.pack_into('<I',header,44,len(raw));struct.pack_into('<I',header,60,3);struct.pack_into('<I',header,64,pos);f.seek(0);f.write(header)
 after=read_index(pending);assert [e[:3]for e in after]==ordered;changes=[];unchanged=0
 for e in after:
  k=e[:3];sha=resource_sha(pending,e)
  if k in patches:
   assert sha==digest(patches[k]);changes.append(dict(type=k[0],group=k[1],instance=k[2],sha256=sha,new=k not in keys))
  else:assert sha==resource_sha(OLD,oldindex[k]);unchanged+=1
 assert len(after)==3682 and unchanged==3038 and len(changes)==644
 pending.rename(output)
 report=dict(version='0.22.0',candidate=True,package_sha256=digest(output),baseline_sha256=BASELINE,resources=len(after),changed_existing_resources=92,new_resources=552,unchanged_resources=unchanged,changes=changes,changed_sources=changed_sources,added_sources=added_sources,asset_audit_pending=False,asset_audit=json.loads((O/'asset_audit.json').read_text()),verification=proof,complete_one_to_one=False,in_game_tested=False,game_controlled=False,saves_changed=False,original_awnings_preserved=True,original_native_build_layout_overwritten=False,native_undo_integration=False,native_sledgehammer_for_new_surfaces=False,restaurant_clothing_checkout_assets_byte_preserved=True,limitations=['Visual tool placement, native picking and awning joints require user tests in TS3','Use the palette Undo/Redo buttons and Ctrl+drag erase; the native undo history is separate','Old manually placed modules remain independent; they are not automatically converted to drawn surfaces'])
 (OUT/'manifest.json').write_text(json.dumps(report,indent=2),encoding='utf8')
 for name,p in [('compile_manifest.json',B/'build/compile_manifest.json'),('asset_audit.json',O/'asset_audit.json'),('runtime_tests.json',O/'runtime_tests.json'),('verification_stamp.json',O/'verification_stamp.json'),('collection_tests.json',B/'build/fixture_runtime_tests.json'),('removal_tests.json',B/'build/mod_removal_tests.json'),('regression_tests.json',B/'build/ticket_0_21_2_tests.json'),('LEEME.md',B/'docs/TOLDOS_0_22_0.md')]:shutil.copyfile(p,OUT/name)
 for p in OLD.parent.iterdir():
  if p.suffix=='.md'and p.name!='LEEME.md'and not(OUT/p.name).exists():shutil.copyfile(p,OUT/p.name)
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  if(OLD.parent/name).exists():shutil.copyfile(OLD.parent/name,OUT/name)
 print(json.dumps({k:report[k]for k in ['version','package_sha256','resources','new_resources','changed_existing_resources','unchanged_resources','in_game_tested']},indent=2))
if __name__=='__main__':main()
