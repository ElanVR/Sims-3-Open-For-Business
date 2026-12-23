"""0.36.11 on the EXACT 0.36.10 package: the restaurant tray can play its CLIPs.

Root cause of the chef's dome "shield" (video 2026-12-02 00-16-29, 220-223 s):
the RestaurantTray OBJK was cloned from NativeSign and lacks the Animation and
Sacs components, so SACS never applies the tray's CLIPs. In the chef's hand the
tray keeps the bare hand-slot orientation (on edge) and the dome on its slot
turns sideways in front of the body. The same missing animation tilts the tray
during carry, serve, pick-up and the drop scene.

Only the tray OBJK changes (two component hashes added in the RestaurantDome
order; data and TGI list kept). DLL and every other resource stay byte-identical.
One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import package_workbenches_0350 as writer
from dbpf import read_resource
from objk_components import components,ensure_components,ANIMATION,SACS
R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.11');S=Path('D:/TS3_Modding_Build/OFB/restaurant_tray_0_36_11')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.10/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='a880d5946200a22e1abdfb2795ad848ee0210366235a988578b0f095231b1976'
SOURCE=B/'modules/restaurant/props/tray/catalog/bindings/RestaurantTray.objk'
ASSETS=B/'local_ts3_restaurant_tray_0371'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE);writer.BASE=BASE
 old=SOURCE.read_bytes();new=ensure_components(old);assert new!=old and ANIMATION in components(new) and SACS in components(new)
 keys=[k for k in original if k[0]==writer.OBJK and read_resource(BASE,original[k])==old];assert len(keys)==1,keys;key=keys[0]
 ASSETS.mkdir(exist_ok=True);(ASSETS/'RestaurantTray.objk').write_bytes(new)
 dump(ASSETS/'manifest.json',dict(version='0.36.11',purpose='RestaurantTray OBJK gains Animation and Sacs so SACS plays its CLIPs (chef dome, carry, serve, pick-up, drop).',
  resources=[dict(type=writer.OBJK,group=key[1],instance=key[2],file='RestaurantTray.objk',sha256=sha(ASSETS/'RestaurantTray.objk'),replaces_sha256=hashlib.sha256(old).hexdigest(),
  components_before=['%08X'%h for h in components(old)],components_after=['%08X'%h for h in components(new)])],builder=['tools/objk_components.py','tools/package_restaurant_tray_03611.py'],in_game_tested=False))
 script,=[k for k in original if k[0]==writer.SCRIPT];dll=read_resource(BASE,original[script])
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 extra={key:new};base={k:e for k,e in original.items()if k not in extra}
 writer.pack(base,extra,script,dll,pending);count=writer.round_trip(pending,base,extra,script,dll);assert count==len(original)
 assert read_resource(pending,writer.table(pending)[script])==dll
 prior=json.loads(BASE.with_suffix('.manifest.json').read_text(encoding='utf8'))
 report=dict(status='PASS',version='0.36.11',package_sha256=sha(pending),assembly_sha256=prior['assembly_sha256'],assembly_version=prior['assembly_version'],resources=count,replaced_resources=1,added_resources=0,
  unchanged_previous_resources=count-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=prior['regression_suites'],native_game_executed=False,changed_source_files=[],added_source_files=[],
  production_source_hashes=prior['production_source_hashes'],replaced=[dict(type='OBJK',instance='%016X'%key[2],sha256=sha(ASSETS/'RestaurantTray.objk'),replaces_sha256=hashlib.sha256(old).hexdigest(),added_components=['Animation','Sacs'])],
  limits=['DLL unchanged (byte-identical script resource); the 59-suite gate result is the 0.36.10 one.','Verified with TS3-mesh renders and package readback; in-game validation pending.','The stove OBJK also lacks Animation/Sacs; its CLIPs (bottles, effects) stay unplayed as before, by choice.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report);S.mkdir(parents=True,exist_ok=True);dump(S/'delivery.json',report)
 doc=B/'docs/RESTAURANTE_BANDEJA_0_36_11.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 pv=R/'previews';pv.mkdir(exist_ok=True)
 for f in [B/'previews/campana_bandeja_0371.png']:
  if f.exists():shutil.copy2(f,pv/f.name)
 print('PASS:',count,'resources; tray OBJK replaced; DLL and every other resource byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
