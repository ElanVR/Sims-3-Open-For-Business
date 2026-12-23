"""0.38.6 on the EXACT 0.38.5 package: faster and more faithful 3D preview (code only).

User request (8/12/2026): "investiga a fondo como poder optimizar y mejorar la vista previa 3D"
then "Sí, implementa" the first low-risk set (docs/VISTA_PREVIA_3D_INVESTIGACION_0_38_5.md):
- ClothingSimPreview.cs (all four 3D windows):
  V6 keep the model when the native rig, species and age match (a pet's sex no longer rebuilds it);
  F1 the person's occult look as the game's live portraits apply it (ghost, vampire/werewolf/genie, alien);
  F2 the human idle starts before the outfit swap, as CASLogic.CreateGeneticsPreviewSim does;
  M1 per-phase durations (catalog-compose ms, swapMs, totalMs, model new/reused/kept) in the trace.
- PetOwnership.cs: V2 an edit of an existing template recomposes from the dialog's held candidate
  instead of making a throwaway breed pet first (one GeneticsPet.MakePet fewer per change).
- PetSelectionDialog.cs: V1 personality and sign no longer rebuild the pet (applied to the accepted
  pet in Choose); V4 opacity and morph sliders rebuild once the value rests for 250 ms.
- Bootstrap.cs: version 0.38.6.

Resources: only the script DLL is replaced. Every other resource of 0.38.5 stays byte-identical.
One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/preview_speed_0_38_6');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.6')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.5/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='1b061fe168eb50088c54e7260039ad09aec2ed8d199cfde5cce4a937adbdfc86'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/pets/logic/PetOwnership.cs','ui/pets/PetSelectionDialog.cs','ui/shared/sim_preview/scripts/ClothingSimPreview.cs'}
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
 writer.BASE=BASE;writer.VERSION='0.38.6.0';dll,dllhash,stamp=writer.check_build()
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
 kept=dict(original);extra={}
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,extra,script,replacement,pending)
 count=writer.round_trip(pending,kept,extra,script,replacement);assert count==len(original),(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.6',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.6.0',resources=count,
  replaced_resources=1,replaced=dict(dll=1),added_resources=0,removed_resources=0,unchanged_previous_resources=len(original)-1,
  base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],changed_source_files=changed,added_source_files=added,production_source_hashes=sources,
  changes=['V1 pet personality/sign without rebuild','V2 pet edits recompose from the held candidate','V4 slider rebuild after 250 ms rest',
   'V6 3D model kept when rig/species/age match','F1 occult look on the person (ghost, vampire/werewolf/genie, alien)','F2 human idle before the outfit swap','M1 per-phase durations in the trace'],
  investigation='docs/VISTA_PREVIA_3D_INVESTIGACION_0_38_5.md',
  targeted_tests=dict(text_catalog='tools/verify_text_catalog_03626.py',massage_fixes='tools/verify_massage_fixes_0372.py',massage_lemonade='tools/verify_massage_lemonade_0370.py',workbench_scans='verify_workbench_cutouts_03632 / verify_workbench_uv_selectors_03631'),
  known_issues=['Dog "Face" body tab draws its frame without the icon (the tab works).','Breed tile and body picture repaint a few seconds after a change while TS3 renders the thumbnail.'],
  native_game_executed=False,user_validation='pending (no bench run by request)')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 for doc,name in[(B/'docs/VISTA_PREVIA_3D_0_38_6.md','LEEME.md'),(B/'docs/VISTA_PREVIA_3D_INVESTIGACION_0_38_5.md','VISTA_PREVIA_3D_INVESTIGACION.md'),(B/'docs/MASCOTAS_INTERFAZ_NATIVA_0_38_5.md','MASCOTAS_INTERFAZ_NATIVA.md'),(B/'docs/mascotas_interfaz_nativa_0_38_5.jpg','mascotas_interfaz_nativa.jpg'),(B/'docs/MASAJES_NEGOCIO_0_38_3.md','MASAJES_NEGOCIO.md'),(B/'docs/GERENTES_0_38_2.md','GERENTES.md'),(B/'docs/HORARIO_NEGOCIO_0_38_1.md','HORARIO_NEGOCIO.md')]:
  if doc.exists():shutil.copy2(doc,R/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; only the DLL replaced; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
