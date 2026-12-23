"""Verified additive browse-with-bag release; no historical assets overwritten."""
from package_retail_motion_0341 import B,sha,load,dump,script_resource,read_index,read_resource,regression
from pathlib import Path
import sys,struct,shutil,hashlib,copy,subprocess
O=Path('D:/TS3_Modding_Build/OFB/bag_browse_0_34_2');VERSION='0.34.2';BASEHASH='bc1e6dbfd7fe9cf3054627ef0756cd72c10394a022c4405af4718c162a8fabbc'
def proofs():
 c=load(B/'build/compile_manifest.json');assert c['version']=='0.34.2.0'and len(c['sources'])==217 and sha(B/'build/Elanvr_OpenForBusiness.dll')==c['assembly_sha256'];assert all(sha(B/p)==h for p,h in c['sources'].items())
 old=load(O/'baseline/compile_manifest.json');assert set(old['sources'])==set(c['sources']);assert {Path(p).name for p,h in c['sources'].items()if old['sources'][p]!=h}=={'Bootstrap.cs','BusinessSoloScene.cs'}
 g=load(B/'build/ticket_0_21_2_stamp.json');r=load(B/'build/ticket_0_21_2_tests.json');assert g['status']=='PASS'and g['test_suites']==len(r)==59 and all(x['exit_code']==0 for x in r);assert g['assembly_sha256']==c['assembly_sha256']and g['inputs']==regression.inputs()and g['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 a=load(O/'assets_manifest.json');assert a['status']=='PASS'and len(a['resources'])==96 and a['max_hand_rotation_error_degrees']<.15;assert all(sha(O/r['file'])==r['sha256']for r in a['resources'])
 return c,a
def package():
 c,a=proofs();base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH;prior={e[:3]:e for e in read_index(base)};assert len(prior)==5479
 source=[B/'tests/BusinessBodyLayerTests0341.cs',B/'modules/shared/socials/BusinessSoloScene.cs',B/'modules/shared/socials/BusinessAnimationHandoff.cs',B/'modules/shared/objects/shopping_bag/scripts/ShoppingBagPosture.cs'];exe=O/'tests/body.exe'
 subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/define:GAME','/out:'+str(exe),*map(str,source)],check=True);result=subprocess.run([str(exe)],check=True,capture_output=True,text=True);assert '18 production' in result.stdout
 dump(O/'tests/focused.json',dict(status='PASS',sources=c['sources'],assembly_sha256=c['assembly_sha256'],body=result.stdout,assets_sha256=sha(O/'assets_manifest.json'),native_render_tested=False))
 key,=[k for k in prior if k[0]==0x073faa07];script=O/'Script_0.34.2.bin';script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches=a['resources']+[dict(type=key[0],group=key[1],instance=key[2],file=script.name,sha256=sha(script))];updates={tuple(r[n]for n in ('type','group','instance')):r for r in patches};assert len(updates)==97 and set(updates)&set(prior)=={key}
 out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.pending');assert not out.exists()and not pending.exists();rows=[]
 with pending.open('wb')as stream:
  stream.write(bytes(96))
  for k in list(prior)+[k for k in updates if k not in prior]:
   raw=(O/updates[k]['file']).read_bytes()if k in updates else read_resource(base,prior[k]);stream.write(bytes((-stream.tell())%4));off=stream.tell();stream.write(raw);rows.append((k,off,len(raw)))
  stream.write(bytes((-stream.tell())%4));off=stream.tell();index=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);stream.write(index);h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for p,n in [(36,len(rows)),(44,len(index)),(60,3),(64,off)]:struct.pack_into('<I',h,p,n)
  stream.seek(0);stream.write(h)
 entries=read_index(pending);assert len(entries)==5575;locales=0
 for e in entries:
  k=e[:3];assert read_resource(pending,e)==((O/updates[k]['file']).read_bytes()if k in updates else read_resource(base,prior[k]));locales+=k[0]==0x220557da
 assert locales==23;proofs();pending.rename(out)
 for n in ['compile_manifest.json','Elanvr_OpenForBusiness.dll']:shutil.copyfile(B/'build'/n,O/n)
 for n in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/n,O/'tests'/n)
 dump(O/'candidate/manifest.json',dict(status='PASS',version=VERSION,package_sha256=sha(out),installed_baseline_sha256=BASEHASH,sources=217,resources=5575,changed_existing_resources=1,added_resources=96,unchanged_resources=5478,locale_tables=23,regression_suites=59,focused_reports=2,verification_report=str(O/'tests/focused.json'),verification_sha256=sha(O/'tests/focused.json'),regression_report=str(O/'tests/ticket_0_21_2_tests.json'),regression_report_sha256=sha(O/'tests/ticket_0_21_2_tests.json'),patches=patches,native_game_tested=False));print('Packaged0.34.2;5478 unchanged;96 additive variants;23STBL unchanged')
def index():
 from index_pet_shops_0320 import junction
 m=load(O/'candidate/manifest.json');installed=load(O/'candidate/installation.json');assert sha(installed['installed_package'])==m['package_sha256']==installed['installed_sha256'];assert sha(installed['backup'])==BASEHASH;proofs()
 lock=load(B/'.project/current_resource_lock.json');current=load(B/'.project/current_release.json');assert lock['version']==current['version']=='0.34.1';old={tuple(r[n]for n in ('type','group','instance')):r for r in lock['resources']};assert len(old)==5479
 backup=O/'metadata_before';assert not backup.exists();backup.mkdir()
 for n in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/n,backup/n)
 views=load(B/'.project/asset_views.json');prefix='resources/generated/overlays/bag_browse_0_34_2/';junction(B/prefix,O,views);updates={tuple(r[n]for n in ('type','group','instance')):r for r in m['patches']};rows=[]
 for e in read_index(O/'candidate/Elanvr_OpenForBusiness_TS3.package'):
  k=e[:3];raw=read_resource(O/'candidate/Elanvr_OpenForBusiness_TS3.package',e);row=copy.deepcopy(old[k])if k in old else dict(type=k[0],group=k[1],instance=k[2],original_path=None)
  if k in updates:row.update(path=prefix+updates[k]['file'],sha256=updates[k]['sha256'],size=len(raw));assert sha(O/updates[k]['file'])==hashlib.sha256(raw).hexdigest()
  else:assert row['sha256']==sha(B/row['path'])==hashlib.sha256(raw).hexdigest()
  rows.append(row)
 lock.update(version=VERSION,package_sha256=m['package_sha256'],resources=rows);current.update(version=VERSION,assembly_version=VERSION+'.0',package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=5575,sources=217,in_game_tested=False,retail_motion_status='dedicated_carry_arm_browse_variants_pending_visual_test',retail_motion_evidence=prefix+'assets_manifest.json')
 for n,v in [('current_resource_lock.json',lock),('current_release.json',current),('asset_views.json',views)]:dump(B/'.project'/n,v)
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);p.write_text(s[:a]+'Entrega actual: **0.34.2 candidata instalada**, variantes de examinar con bolsa para adultos y menores, conservando cuerpo y brazo de transporte original. 59 suites y comprobacion de fotogramas local; prueba visual en TS3 pendiente.'+s[z:],encoding='utf8')
 dump(O/'indexed.json',dict(status='PASS',version=VERSION,package_sha256=m['package_sha256']));print('Indexed0.34.2')
if __name__=='__main__':{'package':package,'index':index}[sys.argv[1]]()
