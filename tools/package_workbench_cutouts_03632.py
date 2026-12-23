"""0.36.32 on the EXACT 0.36.31 package: cutouts of recolorable objects come back.

User report (screenshot after 0.36.31): the flower workbench looks better, but
its cutouts are not applied (TS2 shows them cut). The parts of a recolorable
object share one composited DiffuseMap; TS3 caches it as DXT5 only when every
material bound to it uses alpha. With one opaque Phong in the set the composite
is DXT1 (compositorCache: FlowerWorkbench DXT1, all-cutout CraftJackBox DXT5)
and every cutout of the set is lost. tools/verify_workbench_cutouts_03632.py
checks it.

Replaces the DLL (version text) and the 12 MODL/MLOD resources of the 6 models
with a mixed composite set (flower workbench, evil kite, roses, tulips,
wildflowers, catalog freezer PoleAir): their opaque Phong materials get
AlphaMaskThreshold 1 (texkill of alpha 0 only; their atlas regions have none).
Only those thresholds change (checked by tools/CompositeAlphaRepair03632.cs).
Every other resource stays byte-identical. One complete .package; no DLL in
Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/workbench_cutouts_0_36_32');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.32')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.31/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='4a6092f3efd433058b6ac74292c9bffb2f44c2a804c74440334ad210b40fde6f'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs'}
TOOL=B/'build/object_tools/CompositeAlphaRepair03632.exe'
MODELS=(0x01661233,0x01D10F34)
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.32.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 import verify_text_catalog_03626 as catalog_check
 assert catalog_check.main()==0,'Localizable literal missing from the catalog'
 import verify_salon_timeout_03627 as timeout_check
 assert timeout_check.main()==0,'Salon phase limit shorter than its clips'
 import verify_restaurant_peer_yield_03628 as peer_check
 assert peer_check.main()==0,'Table wait does not yield to the queued peer scene'
 import verify_restaurant_umbrella_03629 as umbrella_check
 assert umbrella_check.main()==0,'Restaurant work does not fold the umbrella'
 import verify_robot_pickup_03630 as robot_check
 assert robot_check.main()==0,'Switched-off robot still refuses Buy mode pickup'
 import verify_workbench_uv_selectors_03631 as uv_check
 assert uv_check.main()==0,'Workbench UV selector repair contract failed'
 import verify_workbench_cutouts_03632 as cut_check
 assert cut_check.main([])==0,'Composite cutout repair contract failed'
 import dbpf,subprocess,tempfile
 extra={};repairs=[]
 with tempfile.TemporaryDirectory()as d:
  d=Path(d)
  for key,entry in original.items():
   if key[0]not in MODELS:continue
   raw=dbpf.read_resource(BASE,entry);src=d/('%08X_%08X_%016X.bin'%key);src.write_bytes(raw)
  rows=json.loads(subprocess.run([str(TOOL),'scan',str(d)],capture_output=True,text=True,check=True).stdout)
  for row in rows:
   src=d/row['file'];dst=d/(row['file']+'.fixed')
   out=json.loads(subprocess.run([str(TOOL),'repair',str(src),str(dst)],capture_output=True,text=True,check=True).stdout)
   t,g,i=row['file'][:-4].split('_');key=(int(t,16),int(g,16),int(i,16));assert key in original
   extra[key]=dst.read_bytes();repairs.append(dict(out,type=f'{key[0]:08X}',group=f'{key[1]:08X}',instance=f'{key[2]:016X}'))
 EXPECT={'%016X'%k for k in cut_check.MIXED}
 assert len(extra)==12 and {r['instance']for r in repairs}==EXPECT,(len(extra),repairs)
 added=0
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base={k:e for k,e in original.items()if k not in extra}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 n,left=cut_check.scan(pending);assert n==sum(1 for k in original if k[0]in MODELS)and not left,(n,left)
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.36.32',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.32.0',resources=count,replaced_resources=1+len(extra),added_resources=added,
  unchanged_previous_resources=len(original)-1-len(extra),composite_alpha_repairs=dict(models=len(EXPECT),resources=len(extra),materials=sum(r['opaque_materials_set_to_1']for r in repairs),objects=sorted(set(cut_check.MIXED.values())),rows=repairs),base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  targeted_tests=dict(text_catalog='tools/verify_text_catalog_03626.py',salon_timeout='tools/verify_salon_timeout_03627.py',peer_yield='tools/verify_restaurant_peer_yield_03628.py',umbrella='tools/verify_restaurant_umbrella_03629.py',robot_pickup='tools/verify_robot_pickup_03630.py',uv_selectors='tools/verify_workbench_uv_selectors_03631.py',cutouts='tools/verify_workbench_cutouts_03632.py: opaque parts have no alpha-0 texel in any swatch; cutout parts do; package scan has no mixed composite set'),
  locale_tables_changed=0,
  evidence=['User screenshot after 0.36.31: flower workbench cutouts not applied','compositorCache.package 0x03D843C2: CraftJackBox (4 cutout parts) composite DXT5; FlowerWorkbench (opaque,cut,opaque,opaque) DXT1 with alpha 255; 14 opaque port objects DXT1','All source atlases are DXT5, so the source format does not decide the composite format','Object Phong passes texkill on DiffuseMap alpha; AlphaMap (0xC3FAAC4F) is read by no Phong/PhongAlpha pass'],
  limits=['Composite format rule inferred from compositorCache; confirm in game that the flower workbench, kite, roses, tulips, wildflowers and the freezer show their cutouts (old DXT1 composites were moved aside with compositorCache.package).'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/RECORTES_RECOLOREABLES_0_36_32.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL +',len(extra),'model resources replaced; others byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
