"""0.38.5 on the EXACT 0.38.3 package: the pet purchase window rebuilt with native TS3 art
replaces the converted TS2 one (0.38.4 was never released; its marking filter is included).

User requests (7/12 and 8/12/2026): an alternate purchase window that looks native, then
"implementa esa interfaz y quita la anterior".
- PetSelectionDialog.cs: the purchase window always opens PetShop.NativeSelect (native=false and
  the PetShop.Select path removed); selection, camera, layer table, body tabs, labels.
- PetShopInteraction.cs: "Comprar" opens it (the temporary "Comprar (interfaz TS3)" entry is gone;
  the file is back to its 0.38.3 bytes).
- ClothingSimPreview.cs: pets may zoom in further (minimum 0.2).
- PetOwnership.cs: only markings that survive GeneticsPet.MakePet are offered (0.38.4 fix).
- OFBLocalization.cs: key tree + the new string "Capa {0}" (23 STBL, one row each).
- Bootstrap.cs: version 0.38.5.

Resources: replaces the DLL and the 23 main STBL; ADDS the native layout and its 7 pictures
(tools/build_pet_native_ui_0385.py); REMOVES the old PetShop.Select layout and the 236 pictures
only it referenced. Every other resource of 0.38.3 stays byte-identical.
One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource,fnv
S=Path('D:/TS3_Modding_Build/OFB/pet_native_ui_0_38_5');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.5')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.3/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='1168691d61b7cd2b6fe88d877680661386d84044d6f22f5394f43b1287540795'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/pets/logic/PetOwnership.cs','modules/shared/localization/OFBLocalization.cs','ui/pets/PetSelectionDialog.cs','ui/shared/sim_preview/scripts/ClothingSimPreview.cs'}
EXPECTED_ADDED=set()
OLD_LAYOUT=(0x025c95b6,0,fnv('Elanvr.OpenForBusiness.PetShop.Select'))
LAYOUT=0x025c95b6;PNG=0x2f7d0004;STBL=0x220557da
KEY=re.compile(r'key="([0-9a-fA-F]{8}):([0-9a-fA-F]{8}):([0-9a-fA-F]{16})"')
EVIDENCE=('OFB Test Bench pets_native scenario (lab DLL + native layout over 0.38.3), real OS mouse clicks (tools/bench_mouse.py) '
 'on every control: runs 22 and 23 all buttons PASS (breed tiles, pages, species/sex/age, camera rotate/zoom, colours, palette, fur, '
 'marking browser, layer rows/opacity/up/down/scroll/delete, body tabs and pager, morph -/+, traits, zodiac, name, accept; purchase '
 'charged and pet added); run 23 RESULT PASS; frames reviewed. Known: the dog Face body tab shows no icon (pending).')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def hraw(b):return hashlib.sha256(b).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def refs(xml):return {(int(t,16),int(g,16),int(i,16))for t,g,i in KEY.findall(xml)}
def main():
 basehash=sha(BASE);assert basehash==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if n in prior and prior[n]!=h);added=sorted(set(sources)-set(prior))
 assert set(changed)==EXPECTED_CHANGED and set(added)==EXPECTED_ADDED and set(prior)<=set(sources),(changed,added)
 writer.BASE=BASE;writer.VERSION='0.38.5.0';dll,dllhash,stamp=writer.check_build()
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
 base=open(BASE,'rb')
 def raw_of(key):e=original[key];base.seek(e[3]);return base.read(e[4])
 kept=dict(original);extra={}
 # 1. Native layout + its pictures (new keys).
 ui=read(S/'manifest.json');assert ui['version']=='0.38.5'and ui['layout']=='Elanvr.OpenForBusiness.PetShop.NativeSelect'
 for r in ui['resources']:
  key=(r['type'],r['group'],r['instance']);raw=(S/r['file']).read_bytes();assert hraw(raw)==r['sha256'],r['file']
  assert r['replaces_sha256']is None and key not in original,('native resource collides',key);extra[key]=raw
 kinds={};[kinds.__setitem__(k[0],kinds.get(k[0],0)+1)for k in extra];assert kinds=={LAYOUT:1,PNG:7},kinds
 # 2. The 23 main STBL with "Capa {0}" (replace exactly the 0.38.3 tables).
 st=read(S/'strings_manifest.json');assert st['base_sha256']==BASEHASH and st['added_keys']==['Capa {0}']and len(st['resources'])==23
 for r in st['resources']:
  key=(r['type'],r['group'],r['instance']);raw=(S/r['file']).read_bytes();assert hraw(raw)==r['sha256'],r['file']
  assert r['type']==STBL and key in original and hraw(raw_of(key))==r['replaces_sha256'],('STBL differs from 0.38.3',key)
  del kept[key];extra[key]=raw
 assert st['runtime_sha256']==sha(B/'modules/shared/localization/OFBLocalization.cs'),'key tree changed after the strings step'
 # 3. Retire the old window: its layout and the pictures only it referenced.
 layouts={k:raw_of(k).decode('utf8','replace')for k in original if k[0]==LAYOUT}
 assert OLD_LAYOUT in layouts;own=set(original)
 old_refs=refs(layouts[OLD_LAYOUT])&own;other=set().union(*[refs(x)&own for k,x in layouts.items()if k!=OLD_LAYOUT])
 retired=sorted(old_refs-other);assert len(retired)==236 and all(k[0]==PNG for k in retired),len(retired)
 retired_rows=[dict(type=k[0],group=k[1],instance=k[2],sha256=hraw(raw_of(k)))for k in [OLD_LAYOUT]+retired]
 for k in [OLD_LAYOUT]+retired:del kept[k]
 # No production code names a retired picture (key literal or hashed name).
 code=''.join(p.read_text(encoding='utf8',errors='replace')for p in (B/'src').glob('*.cs'))
 literals={int(h,16)for h in re.findall(r'0x([0-9a-fA-F]{16})',code)};names={fnv(s)for s in re.findall(r'"([^"\r\n]{1,200})"',code)}
 assert not({k[2]for k in retired}&(literals|names)),'code still references a retired picture'
 assert 'Elanvr.OpenForBusiness.PetShop.Select"'not in code,'code still opens the retired layout'
 # The new layout points at no retired picture; every picture of ours it uses ships.
 new_xml=extra[(LAYOUT,0,fnv('Elanvr.OpenForBusiness.PetShop.NativeSelect'))].decode('utf8')
 used=refs(new_xml);after=set(kept)|set(extra)
 assert not(used&set(retired)),'native layout references a retired picture'
 ours={k for k in used if k[0]==PNG and k in own|set(extra)};assert ours<=after
 base.close()
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,extra,script,replacement,pending)
 count=writer.round_trip(pending,kept,extra,script,replacement);assert count==len(original)-237+8,(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.5',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.5.0',resources=count,
  replaced_resources=24,replaced=dict(dll=1,stbl=23),added_resources=8,added=dict(layout=1,png=7),removed_resources=237,removed=dict(layout=1,png=236),
  unchanged_previous_resources=len(original)-1-23-237,base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,
  native_layout=dict(name=ui['layout'],sha256=ui['resources'][0]['sha256'],size=ui['size'],builder='tools/build_pet_native_ui_0385.py'),
  retired_window=dict(layout='Elanvr.OpenForBusiness.PetShop.Select',resources=retired_rows),
  strings=dict(added=['Capa {0}'],tables=23,tool='tools/localize_pet_native_release_0385.py'),
  targeted_tests=dict(bench='OFB Test Bench pets_native (real mouse, tools/bench_mouse.py)',text_catalog='tools/verify_text_catalog_03626.py',massage_fixes='tools/verify_massage_fixes_0372.py',massage_lemonade='tools/verify_massage_lemonade_0370.py',workbench_scans='verify_workbench_cutouts_03632 / verify_workbench_uv_selectors_03631'),
  known_issues=['Dog "Face" body tab draws its frame without the icon (the tab works).','Breed tile and body picture repaint a few seconds after a change while TS3 renders the thumbnail.'],
  native_game_executed='test bench (lab DLL); user validation pending')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 for doc,name in[(B/'docs/MASCOTAS_INTERFAZ_NATIVA_0_38_5.md','LEEME.md'),(B/'docs/mascotas_interfaz_nativa_0_38_5.jpg','mascotas_interfaz_nativa.jpg'),(B/'docs/MASAJES_NEGOCIO_0_38_3.md','MASAJES_NEGOCIO.md'),(B/'docs/GERENTES_0_38_2.md','GERENTES.md'),(B/'docs/HORARIO_NEGOCIO_0_38_1.md','HORARIO_NEGOCIO.md')]:
  if doc.exists():shutil.copy2(doc,R/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL + 23 STBL replaced, native window added (8), old window removed (237); all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
