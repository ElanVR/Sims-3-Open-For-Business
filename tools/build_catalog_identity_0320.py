"""Catalog-only assets; original object keys, pack requirements and artwork stay intact."""
from pathlib import Path
import sys,json,re,hashlib,shutil,copy,xml.etree.ElementTree as E
from PIL import Image
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import fnv
import build_business_layouts as ui
O=Path('D:/TS3_Modding_Build/OFB/catalog_identity_0_32_0')
SOURCE=B/'ui/catalog_collection/textures/source/OFB_Icon_Transparent.png'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 out=O/'assets';out.mkdir(parents=True,exist_ok=True);author=B/'ui/catalog_collection/textures/source';author.mkdir(parents=True,exist_ok=True)
 if not SOURCE.exists():shutil.copyfile('C:/Users/adaf2/.elanvr/generated_images/01a1a1a0-fe4b-71b3-b139-fb72ca5383c1/exec-586038d0-ea57-41ff-8148-1235c36ad022.png',SOURCE)
 if not(author/'OFB_Icon_User_Original.png').exists():shutil.copyfile('C:/Users/adaf2/Downloads/icono_open_for_business_simoleon_corregido.png',author/'OFB_Icon_User_Original.png')
 im=Image.open(SOURCE).convert('RGBA');assert im.getextrema()[3][0]==0
 resources=[]
 def add(t,n,p):resources.append(dict(type=t,group=0,instance=fnv(n),file=p.relative_to(O).as_posix(),sha256=sha(p),size=p.stat().st_size,name=n))
 for n in [9,18,24,32,64,128,256]:
  name='Elanvr.OpenForBusiness.Catalog.Icon'+str(n);p=out/(name+'.png');im.resize((n,n),Image.Resampling.LANCZOS).save(p);add(0x2f7d0004,name,p)
 native=E.parse(O/'research/CustomContentIcon.xml')
 for size,parentid,n in [('Large',0x06749601,24),('Small',0x06749602,18),('Tiny',0x06749603,9)]:
  parent=next(o for o in native.findall('.//object')if o.find("prop[@name='ControlID']")is not None and int(o.find("prop[@name='ControlID']").get('value'),0)==parentid)
  template=next(o for o in parent.find("prop[@name='Children']")if o.find("prop[@name='ControlID']")is not None and int(o.find("prop[@name='ControlID']").get('value'),0)==0x06749510)
  node=copy.deepcopy(template);node.set('id','0x00000001');ui.prop(node,'ControlID','0xeec1b001','uint32','0xd0fcd001')
  # Native position/anchor and mouse transparency are retained at each size.
  drawable=node.find("prop[@name='FillDrawable']")
  node.remove(drawable);d=E.SubElement(node,'prop',name='FillDrawable',propid='0xeec1b007',type='object');obj=E.SubElement(d,'object',cls='ImageDrawable',clsid='0xcf3c4eae')
  p=ui.prop(obj,'Image','0x4f3c4a26','image','');p.set('key','2f7d0004:00000000:%016x'%fnv('Elanvr.OpenForBusiness.Catalog.Icon'+str(n)))
  ui.prop(obj,'AlignmentHorizontal','0x4f3c4a29','uint32',3);ui.prop(obj,'AlignmentVertical','0x4f3c4a28','uint32',3);ui.prop(obj,'ImageDrawableFlags','0x4f3c4a27','uint32',0)
  graph=E.Element('graph',{'class':'Layout','type':'Layout'});graph.append(node);E.indent(graph);name='Elanvr.OpenForBusiness.Catalog.Badge'+size;p=out/(name+'.xml');E.ElementTree(graph).write(p,encoding='utf-8',xml_declaration=True);add(0x025c95b6,name,p)
 # Membership is exact TGI, not a shared CC flag or a localized title.
 base=Path('D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package')
 keys={e[:3]for e in read_index(base)if e[0]==0x319e4f1d}
 pet=json.loads((O.parent/'pet_shops_0_32_0/assets/manifest.json').read_text(encoding='utf8'))
 keys.update((r['type'],r['group'],r['instance'])for r in pet['resources']if r['type']==0x319e4f1d)
 source='using Sims3.SimIFace;\nnamespace Elanvr.OpenForBusiness{public static class BusinessCatalogProducts{\n public static bool Contains(ResourceKey key){if(key.TypeId!=0x319e4f1d)return false;switch(key.GroupId){\n'
 for group in sorted({k[1]for k in keys}):
  source+='case 0x%08Xu:switch(key.InstanceId){\n'%group
  source+=''.join('case 0x%016XUL:\n'%k[2]for k in sorted(keys)if k[1]==group)+'return true;default:return false;}\n'
 source+='default:return false;}}}}\n';target=B/'ui/catalog_collection/scripts/BusinessCatalogProducts.cs';target.write_text(source,encoding='utf8')
 interface=(O/'research/IUserToolUtils.cs').read_text(encoding='utf8');lines=[];wrapped=0
 productqueries={'GetObjectProductListFiltered','GetProductList','GetTerrainProductListByCategory','GetWallPatternProductListByType','GetFloorPatternProductListByType','GetDeckProductListByType','GetRoofProductList'}
 presetqueries={'GetCollectionPresetList','GetWallPatternPresetListByType','GetFloorPatternPresetListByType'}
 for returntype,name,args in re.findall(r'^\s*(\w+(?:\[\])?) (\w+)\(([^)]*)\);',interface,re.M):
  parameters=[]
  for arg in args.split(',')if args else[]:
   words=arg.strip().split();parameters.append(('ref 'if words[0]=='ref'else'')+words[-1])
  call='Inner.'+name+'('+','.join(parameters)+')'
  if name in productqueries|presetqueries:call='BusinessCatalogIdentity.FilterHandles(Inner,'+call+','+('true'if name in presetqueries else'false')+')';wrapped+=1
  lines.append(' public '+returntype+' '+name+'('+args+'){'+('return 'if returntype!='void'else'')+call+';}')
 assert len(lines)==65 and wrapped==10,(len(lines),wrapped)
 target=B/'ui/catalog_collection/scripts/CatalogToolProxy.cs';target.write_text('using Sims3.SimIFace;\nnamespace Elanvr.OpenForBusiness{\n // Generated typed forwarding boundary. Only catalog list queries have a predicate.\n public sealed class CatalogToolProxy:IUserToolUtils{\n public readonly IUserToolUtils Inner;public CatalogToolProxy(IUserToolUtils inner){Inner=inner;}\n'+'\n'.join(lines)+'\n}}\n',encoding='utf8')
 m=dict(version='0.32.0',resources=resources,original_image='ui/catalog_collection/textures/source/OFB_Icon_User_Original.png',original_image_sha256=sha(author/'OFB_Icon_User_Original.png'),transparent_image='ui/catalog_collection/textures/source/OFB_Icon_Transparent.png',transparent_image_sha256=sha(SOURCE),native_icon_layout_sha256=sha(O/'research/CustomContentIcon.xml'),image_edit_tool='built-in image_gen',image_prompt='Remove only the solid black exterior background; preserve the original emblem; transparent PNG.',membership=[list(k)for k in sorted(keys)],proxy_methods=len(lines),wrapped_queries=wrapped,native_game_tested=False)
 (O/'assets_manifest.json').write_text(json.dumps(m,ensure_ascii=False,indent=2),encoding='utf8');print('Catalog assets:',len(resources),'resources;',len(keys),'object identities;',len(lines),'forwarded native methods.')
if __name__=='__main__':main()
