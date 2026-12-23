"""0.38.10 on the EXACT 0.38.9 package: the salon and employee-uniform windows ask garment thumbnails with
the preset ID instead of the preset index (same fix 0.38.9 made in the three clothing windows).

User request (8/12/2026): "Si, corrigelas" (the salon and uniform windows had the same thumbnail bug).
- SalonAppearanceDialog.cs / BusinessUniformDialog.cs: catalog rows keep the preset index; ThumbPreset turns
  it into CASUtils.PartDataGetPresetId for the CAS ThumbnailKey (-1 when the part has no preset).
- Bootstrap.cs: version 0.38.10.

Resources: replaces the DLL only. Every other resource of 0.38.9 stays byte-identical. One complete .package;
no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/garment_thumbnails_0_38_10');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.10')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.9/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='7d7072917d28186aeb3ac6e42784de8830137cb2215c8dcfbe5332181fe2a89f'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','ui/salon/scripts/SalonAppearanceDialog.cs','ui/employees/uniforms/scripts/BusinessUniformDialog.cs'}
EVIDENCE=('OFB Test Bench salon_native run 20261208_144403 (lab DLL over 0.38.9, real mouse): 19 control checks ok, hair/hat thumbnails '
 'now consistent variants (0.38.8 run 20261208_110814 showed random variants: pink, blond); one zone_next2 click had no effect '
 '(the same button worked one click earlier and in the 0.38.8 run, code untouched). The hat is tinted with the customer hair colour '
 '(OutfitUtils.AdjustPresetForHairColor), as TS3. The uniform window has no bench scenario: not seen in game.')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 basehash=sha(BASE);assert basehash==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if n in prior and prior[n]!=h);added=sorted(set(sources)-set(prior))
 assert set(changed)==EXPECTED_CHANGED and not added and set(prior)<=set(sources),(changed,added)
 writer.BASE=BASE;writer.VERSION='0.38.10.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 import verify_text_catalog_03626 as catalog_check
 assert catalog_check.main()==0,'Localizable literal missing from the catalog'
 import verify_workbench_uv_selectors_03631 as uv_check
 import verify_workbench_cutouts_03632 as cut_check
 import verify_massage_lemonade_0370 as ml_check
 assert ml_check.main([])==0,'Massage/lemonade contract failed'
 import verify_massage_fixes_0372 as fix_check
 assert fix_check.main([])==0,'0.37.2 massage/lemonade fix contract failed'
 kept=dict(original);script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,{},script,replacement,pending)
 count=writer.round_trip(pending,kept,{},script,replacement);assert count==len(original),(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.10',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.10.0',resources=count,
  replaced_resources=1,replaced=dict(dll=1),added_resources=0,removed_resources=0,unchanged_previous_resources=len(original)-1,base=str(BASE),base_sha256=basehash,
  regression_suites=stamp['test_suites'],native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,
  thumbnails=dict(rule='CAS ThumbnailKey uses CASUtils.PartDataGetPresetId(part, index), as CASClothingRow',windows=['SalonAppearanceDialog','BusinessUniformDialog']),
  strings=dict(added=[],tables_changed=0),
  known_issues=['Legacy salon/employee unit suites (not in the gate) no longer compile for older reasons (OFBUIScale, Bootstrap.Trace); not touched.',
   'The employee uniform window thumbnails have not been seen in game (no bench scenario).',
   'The temporary design preset for CAS-recoloured garments (0.38.9) has not been exercised in game yet.'],
  native_game_executed='test bench (lab DLL); user validation pending')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 prev=BASE.parent
 for f in prev.iterdir():
  if f.suffix in('.md','.jpg')and f.name!='LEEME.md':shutil.copy2(f,R/f.name)
 shutil.copy2(prev/'LEEME.md',R/'ROPA_PROBAR_ESTILO_NATIVA.md')
 for doc,name in[(B/'docs/MINIATURAS_PELUQUERIA_UNIFORMES_0_38_10.md','LEEME.md'),(B/'docs/miniaturas_peluqueria_0_38_10.jpg','miniaturas_peluqueria_0_38_10.jpg')]:
  if doc.exists():shutil.copy2(doc,R/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
