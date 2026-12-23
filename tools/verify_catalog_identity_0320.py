from pathlib import Path
import sys,re,json,subprocess,hashlib,xml.etree.ElementTree as E
from PIL import Image
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/catalog_identity_0_32_0');T=O/'tests';C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def run(args,required=True):
 p=subprocess.run([str(a)for a in args],capture_output=True,text=True);print(p.stdout,p.stderr)
 if required:assert p.returncode==0,(args,p.stdout,p.stderr)
 return p
def main():
 T.mkdir(exist_ok=True);interface=(O/'research/IUserToolUtils.cs').read_text(encoding='utf8');interface=interface.replace('namespace Sims3.SimIFace;','namespace Sims3.SimIFace{')+'\n}';(T/'Interface.cs').write_text(interface,encoding='utf8');methods=[]
 productqueries={'GetObjectProductListFiltered','GetProductList','GetTerrainProductListByCategory','GetWallPatternProductListByType','GetFloorPatternProductListByType','GetDeckProductListByType','GetRoofProductList'}
 for typ,name,args in re.findall(r'^\s*(\w+(?:\[\])?) (\w+)\(([^)]*)\);',interface,re.M):
  body='Calls++;Last="'+name+'";'
  for arg in args.split(',')if args else[]:
   words=arg.strip().split()
   if words[0]=='ref':
    variable=words[-1];body+=variable+('+=3;'if words[1]in('uint','ulong','float')else'=new ResourceKey(17,18,19);')
  if name=='ProductGeneric':body+='if(funcID==0&&productHandle==FailLookup){if(ResetLookup)throw new ResetException();throw new InvalidOperationException("lookup injected");}if(funcID==0&&Keys.ContainsKey(productHandle))retResKey=Keys[productHandle];if(funcID==4){ReleaseAttempts.Add(productHandle);if(productHandle!=FailRelease||FailAfterRelease)Releases.Add(productHandle);if(productHandle==FailRelease)throw new InvalidOperationException("release injected");}'
  if typ!='void':
   value='ProductList'if name in productqueries else'PresetList'if name in{'GetCollectionPresetList','GetWallPatternPresetListByType','GetFloorPatternPresetListByType'}else'new '+typ[:-2]+'[0]'if typ.endswith('[]')else'"native"'if typ=='string'else'false'if typ=='bool'else'0'
   body+='return '+value+';'
  methods.append('public '+typ+' '+name+'('+args+'){'+body+'}')
 (T/'RecordingNative.cs').write_text('using System;using System.Collections.Generic;using Sims3.SimIFace;public class RecordingNative:IUserToolUtils{public int Calls;public string Last;public Dictionary<uint,ResourceKey> Keys=new Dictionary<uint,ResourceKey>();public List<uint> Releases=new List<uint>(),ReleaseAttempts=new List<uint>();public uint FailLookup,FailRelease;public bool FailAfterRelease,ResetLookup;public uint[] ProductList=new uint[0],PresetList=new uint[0];'+'\n'.join(methods)+'}',encoding='utf8')
 identity=B/'src/BusinessCatalogIdentity.cs';proxy=B/'src/CatalogToolProxy.cs';products=B/'src/BusinessCatalogProducts.cs';fixture=B/'tests/CatalogIdentityTests0320.cs';sources=[T/'Interface.cs',T/'RecordingNative.cs',fixture,identity,proxy,products]
 exe=T/'CatalogIdentity.exe';run([C,'/nologo','/optimize+','/out:'+str(exe)]+sources);result=run([exe]);negatives=[]
 for name,old,new in [('membership_removed','if(BusinessCatalogProducts.Contains(key))return true;','return true;'),('native_union_removed','if((bool)match.Invoke(cell,new object[]{product,true}))return true;','if(false)return true;'),('query_boundary_removed','if(caller!=typeof(BuyController)&&caller!=typeof(BuildController))return null;','caller=typeof(BuyController);'),('handle_release_removed','inner.ProductGeneric(handle,4,ref number,ref key,ref scalar);',''),('lookup_fallback_removed','filter.Faulted=true;Bootstrap.Error("Catalog filter lookup; original handles retained",ex);return original;','throw;'),('partial_release_returns_consumed_handles','return keep.ToArray();','return filter.Faulted?original:keep.ToArray();')]:
  text=identity.read_text(encoding='utf8');assert text.count(old)==1;mutant=T/(name+'.cs');mutant.write_text(text.replace(old,new),encoding='utf8');binary=T/(name+'.exe');run([C,'/nologo','/out:'+str(binary)]+[p if p!=identity else mutant for p in sources]);p=run([binary],False);assert p.returncode!=0,name;negatives.append(dict(name=name,rejected=True))
 assets=json.loads((O/'assets_manifest.json').read_text(encoding='utf8'));assert len(assets['resources'])==10
 for r in assets['resources']:
  p=O/r['file'];assert sha(p)==r['sha256']
  if p.suffix=='.png':
   im=Image.open(p);assert im.mode=='RGBA'and im.getextrema()[3][0]==0 and im.getextrema()[3][1]==255
   assert all(im.getpixel(x)[3]<4 for x in[(0,0),(im.width-1,0),(0,im.height-1),(im.width-1,im.height-1)])
  else:
   tree=E.parse(p);root=tree.find('object');assert root.get('id')=='0x00000001';assert int(root.find("prop[@name='WindowFlags']").get('value'),0)&0x10,'Mouse transparent badge'
   native=E.parse(O/'research/CustomContentIcon.xml');size=r['name'].split('Badge')[-1];parentid={'Large':0x06749601,'Small':0x06749602,'Tiny':0x06749603}[size]
   parent=next(o for o in native.findall('.//object')if o.find("prop[@name='ControlID']")is not None and int(o.find("prop[@name='ControlID']").get('value'),0)==parentid)
   template=next(o for o in parent.find("prop[@name='Children']")if o.find("prop[@name='ControlID']")is not None and int(o.find("prop[@name='ControlID']").get('value'),0)==0x06749510)
   assert root.find("prop[@name='Area']").get('value')==template.find("prop[@name='Area']").get('value')
   image=root.find(".//object[@cls='ImageDrawable']/prop[@name='Image']");key=int(image.get('key').split(':')[-1],16);texture=next(x for x in assets['resources']if x['type']==0x2f7d0004 and x['instance']==key);im=Image.open(O/texture['file']);bounds=[float(v)for v in root.find("prop[@name='Area']").get('value').split(',')];assert im.size==(int(bounds[2]-bounds[0]),int(bounds[3]-bounds[1]))
 localization=json.loads((O/'localization_manifest.json').read_text(encoding='utf8'));sys.path[:0]=[str(B),str(B/'tools')];from build_localization_stbl_0300 import read_table
 assert len(localization['resources'])==23
 for r in localization['resources']:
  p=O/r['file'];assert sha(p)==r['sha256'];rows=read_table(p.read_bytes());assert rows[int(localization['private_stbl_key'],16)]==localization['values'][next(l['locale']for l in json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'))['locales']if l['stbl']==r['instance']>>56)]
 report=dict(status='PASS',output=result.stdout,negative_controls=negatives,proxy_methods=len(methods),assets=10,localized_languages=23,native_game_tested=False,scope='Production controller, TGI membership and 65-method proxy against explicit UI/native lifetime doubles; original native field/method contracts and original icon layout geometry checked separately. Native rendering, game stack frames and input require in-game validation.',sources={str(p.relative_to(B)):sha(p)for p in [identity,proxy,products,fixture]})
 (T/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('Catalog identity gate PASS.')
if __name__=='__main__':main()
