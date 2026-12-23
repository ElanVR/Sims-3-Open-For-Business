from pathlib import Path
import hashlib,json,subprocess,struct,sys,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[2];sys.path.insert(0,str(B/'tools'));sys.path.insert(0,str(B))
from dbpf import read_index
from package_mod import fnv
root=B/'local_ts3_restaurant';manifest=json.loads((root/'manifest.json').read_text(encoding='utf8'));ui=json.loads((root/'ui/manifest.json').read_text());checks=0
def check(value,description):
 global checks
 if not value:raise AssertionError(description)
 checks+=1
allkeys=[]
for directory,m in[(root,manifest),(root/'ui',ui)]:
 for r in m['resources']:
  check(hashlib.sha256((directory/r['file']).read_bytes()).hexdigest()==r['sha256'],'Manifest checksum '+r['file']);allkeys.append((r['type'],r['group'],r['instance']))
check(len(set(allkeys))==len(allkeys),'Distinct private resource keys')
catalog=B/'build/object_tools/ObjectCatalogTool.exe'
clones={Path(i['file']).stem:i['data']for i in map(json.loads,subprocess.check_output([str(catalog),'inspect',str(root)],text=True).splitlines())}
donors={Path(i['file']).stem:i['data']for i in map(json.loads,subprocess.check_output([str(catalog),'inspect',str(B/'research/restaurant_objects/native')],text=True).splitlines())}
for o in manifest['objects']:
 c=clones[o['label']];d=donors[o['label']];check(c['price']==o['ts2']['price'],'Original TS2 master price');check(c['status']==0x61,'Native ShowInCatalog production flags')
 check(c['rooms']&0x600==0,'Both community and residential catalog');check(c['name_guid']==o['keys']['Name']and c['desc_guid']==o['keys']['Description'],'Private translated strings')
 check(c['tgi'][c['objk_index']]==dict(type=0x02dc343f,group=0,instance=o['keys']['OBJK']),'Private script reference')
 check([x for i,x in enumerate(c['tgi'])if i!=c['objk_index']]==[x for i,x in enumerate(d['tgi'])if i!=d['objk_index']],'Native non-model catalog dependencies retained')
 clonekey=json.loads(subprocess.check_output([str(catalog),'keyinfo',str(root/(o['label']+'.objk'))],text=True));donorkey=json.loads(subprocess.check_output([str(catalog),'keyinfo',str(B/'research/restaurant_objects/native'/(o['label']+'.objk'))],text=True))
 check(clonekey['script_class']==o['script_class'],'Correct factory class');check(o.get('original_model') and clonekey['tgi'][0]==dict(type=0x736884f1,group=0x18000001,instance=o['model']),'Private original model proxy');check(clonekey['components']==donorkey['components'],'Native model/animation/SACS capabilities preserved')
ngmp=(root/'RestaurantObjects.ngmp').read_bytes();version,count=struct.unpack_from('<II',ngmp);check(version==1 and count==2 and len(ngmp)==40,'Two private product entries')
for i,o in enumerate(manifest['objects']):check(struct.unpack_from('<QQ',ngmp,8+i*16)==(fnv(o['name']),o['keys']['OBJD']),'Factory map '+o['label'])
tree=E.parse(root/'ui/Elanvr.OpenForBusiness.RestaurantMenu.xml');ids=[int(p.get('value'),0)for p in tree.findall(".//prop[@name='ControlID']")];check(len(ids)==len(set(ids)),'Distinct UI controls');check(all(0xd0fb3000<=i<0xd0fb4000 for i in ids),'Isolated restaurant controls')
for parent in tree.findall(".//prop[@name='Children']"):check(int(parent.get('count'))==len(parent),'Native UI child count')
schema=ui['control_schema'];expected=[schema[k]for k in('accept','cancel','add','remove','title','left_scroll','right_scroll','thumbnail','selection_info','cooking_caption')]+schema['left_buttons']+schema['right_buttons']+schema['left_labels']+schema['right_labels']+schema['skill_pills'];check(all(schema['base']+i in ids for i in expected),'Complete interactive schema')
check(len(tree.findall(".//object[@cls='VerticalScrollbar']"))==2,'Two native scrollbars')
baseline=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.11.7/Elanvr_OpenForBusiness_TS3.package')
if baseline.exists():check(not set(allkeys)&{e[:3]for e in read_index(baseline)},'No approved 0.11.7 resource overridden')
report=dict(checks=checks,status='PASS',runtime_test=False,resources=len(allkeys),object_model_policy='Original TS2 meshes and atlases, hybrid private rigs, native route/food slots; two-tile stove body',layout_policy='Original selective TS2 artwork, exact source geometry; native TS3 controls',source_binding_note=ui['binding_evidence'])
(B/'research/restaurant_objects/asset_verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(report))
