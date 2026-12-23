"""Production UI geometry, hidden menu results and exact third-party contracts."""
from pathlib import Path
import sys,json,hashlib,subprocess,re,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from prepare_compat_0324 import O,FONTS,sha,dump,BASEHASH
from dbpf import read_index,read_resource
C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe';T=O/'tests'
def run(args,ok=True):
 p=subprocess.run(list(map(str,args)),cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace')
 if ok:assert p.returncode==0,(args,p.stdout,p.stderr)
 return p
def method(text,name):
 a=text.index('  private static '+name);brace=text.index('{',a);depth=1;i=brace+1
 while depth:
  depth+=(text[i]=='{')-(text[i]=='}');i+=1
 return text[a:i]
def geometry():
 folder=T/'geometry';folder.mkdir(parents=True,exist_ok=True);source=(B/'ui/business_hud/scripts/BusinessHud.cs').read_text(encoding='utf8')
 bodies='\n'.join(method(source,x)for x in ['void Position(','float HudTop(','bool TrackerHit('])
 probe=folder/'Tracker.cs';probe.write_text('using System;using Sims3.UI;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public static partial class TrackerProbe{'+bodies+'}}',encoding='utf8')
 files=[B/'ui/shared/scripts/UiFontGuard.cs',B/'tests/UICompatibilityTests0324.cs',probe];exe=folder/'Tests.exe';run([C,'/nologo','/out:'+str(exe)]+files);result=run([exe]);negative=[]
 for label,old,new in [('double_scale_projection','bottom.y+8*scale','(bottom.y+8)*scale'),('unscaled_hit_test','x/=scale;y/=scale;',''),('unscaled_root_size','width=512*scale,height=177*scale','width=512,height=177')]:
  assert old in bodies;mutant=folder/(label+'.cs');mutant.write_text(probe.read_text().replace(old,new),encoding='utf8');bin=folder/(label+'.exe');run([C,'/nologo','/out:'+str(bin)]+files[:-1]+[mutant]);p=run([bin],False);assert p.returncode!=0,label;negative.append(label)
 modal_files=['BusinessDialog','PetSelectionDialog','PetPriceDialog','ClothingCollectionDialog','BusinessPerksDialog','SalonAppearanceDialog','RestaurantMenuDialog','BusinessUniformDialog','TicketPriceDialog']
 for name in modal_files:
  p=next((B/'ui').rglob(name+'.cs'));s=p.read_text(encoding='utf8');assert 'OFBUIScale.Center('in s and 'screen.Width-'not in s,name
 dump(folder/'verification.json',dict(status='PASS',output=result.stdout,negative_controls=negative,modal_controllers=len(modal_files),native_game_tested=False));return result.stdout
def guards():
 folder=T/'guards';folder.mkdir(parents=True,exist_ok=True)
 # Extend the existing runner's native boundary at the same versioned location.
 code=(B/'tools/verify_business_use_0310.py').read_text(encoding='utf8').replace('D:/TS3_Modding_Build/OFB/service_staff_0_31_0/tests',folder.as_posix())
 code=code.replace("native=O/'BusinessUseNativeBoundary.cs'",'''code=code.replace('public class PersistableAttribute:Attribute{}','public class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool v){}}public class ResetException:Exception{}')
 code=code.replace('public class Computer:Sims3.Gameplay.Abstracts.GameObject{}','public class Computer:Sims3.Gameplay.Abstracts.GameObject{}public class ComputerLaptop:Computer{}')
 native=O/'BusinessUseNativeBoundary.cs' ''')
 ns={'__name__':'compat_boundary','__file__':str(B/'tools/verify_business_use_0310.py')};exec(compile(code,'compat_0324','exec'),ns);ns['main']()
 # Sale tests use a distinct assembly, as production exempts its own assembly.
 native=folder/'SaleBoundary.dll';run([C,'/nologo','/target:library','/out:'+str(native),B/'tests/SaleUseNativeBoundary.cs'])
 localization=folder/'Localization.cs';localization.write_text('namespace Elanvr.OpenForBusiness{public static class OFBLocalization{public static string Text(string s){return s;}}}',encoding='utf8')
 exe=folder/'SaleTests.exe';files=[B/'src/SaleUse.cs',B/'src/DisplayRouting.cs',B/'tests/SaleUseTests.cs',localization];run([C,'/nologo','/r:'+str(native),'/out:'+str(exe)]+files);result=run([exe])
 # The accepted previous production guard must fail the newly added hidden case.
 old=O/'baseline/src/SaleUse.cs';bin=folder/'Before.exe';run([C,'/nologo','/r:'+str(native),'/out:'+str(bin),old]+files[1:]);negative=run([bin],False);assert negative.returncode!=0 and 'native hidden failure'in negative.stderr
 dump(folder/'verification.json',dict(status='PASS',output=result.stdout,previous_release_rejected=True,native_game_tested=False));return result.stdout
def resources():
 base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH;entries={e[:3]:e for e in read_index(base)};m=json.loads((O/'ui/manifest.json').read_text())
 assert len(m['removed'])==8 and m['global_stylesheets_replaced']==0
 patches={tuple(r[k]for k in ['type','group','instance']):r for r in m['resources']};changed=0
 for key,r in patches.items():
  before=E.fromstring(read_resource(base,entries[key]));after=E.parse(O/r['file']).getroot();a=list(before.iter());z=list(after.iter());assert len(a)==len(z)
  for x,y in zip(a,z):
   attrs=dict(x.attrib)
   if x.tag=='prop'and x.get('name')=='TextFont'and 0xd0fc0100<=int(x.get('value'),0)<=0xd0fc0108:
    attrs['value']='0x%08x'%FONTS[int(x.get('value'),0)-0xd0fc0100];changed+=1
   assert x.tag==y.tag and attrs==y.attrib and x.text==y.text
 assert changed==m['private_font_references_replaced']==90
 # Exact friend's package and native CustomContentIcon both retain all mandatory
 # groups. Missing optional EP/store icons are explicitly null-checked by TS3.
 package=O/'third_party/S3DBG_CatalogueLagMemoryLeakFix_min.package';foreign=read_index(package);assert len(foreign)==1;key=foreign[0][:3];assert key not in entries,'No OFB resource conflict is expected'
 tree=E.fromstring(read_resource(package,foreign[0]));groups={int(p.get('value'),0):o for o in tree.iter('object')for p in o.findall("prop[@name='ControlID']")}
 for k in range(0x06749600,0x06749604):assert k in groups
 for k in range(0x06749601,0x06749604):assert groups[k].find("prop[@name='Children']/object/prop[@name='ControlID']").get('value')=='0x06749504'
 native=(B/'build/CustomContentIcon_compat.cs').read_text(encoding='utf8');assert 'if (childByID != null)'in native and 'if (childByID2 != null)'in native
 # Collection write/query implementation unchanged; no speculative repair of
 # another mod or user collections without reproducing the reported session.
 for name in ['BusinessCatalogIdentity.cs','BusinessCatalogCollection.cs','CatalogToolProxy.cs']:
  assert sha(B/'src'/name)==sha(O/'baseline/src'/name)
 dump(T/'resources.json',dict(status='PASS',private_layouts=len(patches),font_bindings=changed,removed_global_font_resources=8,third_party_sha256=sha(package),third_party_resource_collision=False,mandatory_control_contract=True,collection_failure_reproduced=False,native_game_tested=False))
def main():
 T.mkdir(exist_ok=True);g=geometry();u=guards();resources();dump(T/'compat_verification.json',dict(status='PASS',geometry=g,guards=u,native_game_tested=False,collection_conflict_status='not_reproduced_exact_package_has_no_TGI_collision'))
 print('PASS: optional scaling, native font isolation, preserved hidden results, exact catalogue-fix contract. Native visual test pending.')
if __name__=='__main__':main()
