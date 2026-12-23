"""0.36.26 on the EXACT 0.36.25 package: two text defects every player saw.

- The load notice ("Versión {0} cargada...") carried a corrupted literal
  ("diagnÃ³stico") that matched no catalog key, so every language showed the raw
  Spanish text with the typo; the literal is now the catalogued text.
- The booth socials "Acurrucarse", "Charla amorosa" and "Besuqueo ardiente" had no
  catalog entry; they now carry the TS2 Nightlife texts (EP2 TTAs
  0x7FECE1E3:0x80 [0..2]) in all 23 languages.
- tools/verify_text_catalog_03626.py checks that every localizable literal is in
  the catalog (and found exactly these two defects on 0.36.25).

Replaces the DLL and the 23 main STBL (3 added keys each). Every other resource
stays byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
from dbpf import read_resource
from build_localization_stbl_0300 import read_table
S=Path('D:/TS3_Modding_Build/OFB/text_fixes_0_36_26');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.26')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.25/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='4f49f721a93aa7521001c54756b7ae86f1d78ef85b3181317d0fcfd32954677c'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/shared/localization/OFBLocalization.cs'}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.26.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 import verify_text_catalog_03626 as catalog_check
 assert catalog_check.main()==0,'Localizable literal missing from the catalog'
 extra={};loc=read(S/'localization_manifest.json')
 for row in loc['resources']:
  key=row['type'],row['group'],row['instance'];p=S/row['file'];assert key in original and sha(p)==row['sha256'];extra[key]=p.read_bytes()
  old=read_table(read_resource(BASE,original[key]));new=read_table(extra[key]);assert len(new)==len(old)+row['added']and all(new[k]==v for k,v in old.items())
 assert len(extra)==23
 added=0
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base={k:e for k,e in original.items()if k not in extra}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.26',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.26.0',resources=count,replaced_resources=24,added_resources=added,
  unchanged_previous_resources=len(original)-24,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  targeted_tests=dict(text_catalog='tools/verify_text_catalog_03626.py: every localizable literal is a catalog message'),
  localized_messages=len(loc['messages']),locale_tables_changed=23,
  ts2_reference=['TS2 Nightlife booth pie menu EP2 TTAs 0x7FECE1E3:0x80 [0] Cuddle, [1] Love Talk, [2] Hot Smooch'],
  limits=['Texts verified by tool; the in-game load notice and booth social names need a glance in game.','Five other catalogued literals keep corrupted Spanish source text; players see the correct translation.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/TEXTOS_0_36_26.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL + 23 STBL replaced; previous resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
