"""Index the exact verified package and expose per-object assets without copies."""
from pathlib import Path
import json,hashlib,struct,os,re,sys
from collections import defaultdict
from organize_project import B,META,PLAN,STORE,INSTALLED,sha,save
TYPES={0x01661233:('models/render','.modl'),0x01d10f34:('models/render','.mlod'),0x8eaf13de:('models/rig','.rig'),0x736884f1:('models/references','.vpxy'),0xd3044521:('models/placement','.rslt'),0xd382bf57:('models/placement','.ftpt'),0x319e4f1d:('catalog/definitions','.objd'),0x02dc343f:('catalog/bindings','.objk'),0x00b2d882:('textures/diffuse','.dds'),0x2f7d0004:('textures/icons','.png'),0x0333406c:('materials/compositors','.xml'),0x6b20c4f3:('animations/clips','.clip'),0x02d5df13:('animations/graphs','.jazz')}
def package_entries(p):
 with p.open('rb')as f:
  header=f.read(96);assert header[:4]==b'DBPF'and struct.unpack_from('<I',header,4)[0]==2
  count=struct.unpack_from('<I',header,36)[0];f.seek(struct.unpack_from('<I',header,64)[0]);assert f.read(4)==bytes(4)
  for n in range(count):
   t,g,hi,lo,offset,disk,size,flags=struct.unpack('<8I',f.read(32));assert disk&0x7fffffff==size and flags==0x10000
   yield dict(type=t,group=g,instance=(hi<<32)|lo,offset=offset,size=size)
def token(r):return f'{r["type"]:08X}:{r["group"]:08X}:{r["instance"]:016X}'
def slug(text):return re.sub(r'(?<!^)(?=[A-Z][a-z])','_',text).lower().replace(' ','_')
def object_home(label,family):
 if family=='local_ts3_shop_fixtures':
  for suffix in ['Inside','Outside','Top','Corner']:
   if label.endswith(suffix):return'modules/retail/objects/'+slug(label[:-len(suffix)])+'/variants/'+suffix.lower()
  return'modules/retail/objects/'+slug(label)
 if family=='local_ts3_commercial_objects':
  if label.startswith('Awning'):return'modules/shared/objects/awnings/variants/'+label.lower()
  if label in['TicketMachine','Ticket']or label.startswith('TicketScreen'):return'modules/ticket_venues/objects/electron_ticket'+(''if label=='TicketMachine'else'/variants/'+slug(label))
  if label=='CarDisplay':return'modules/retail/objects/car_display'
  if label.endswith('Off'):return'modules/shared/objects/'+slug(label[:-3])+'/variants/off'
  return'modules/shared/objects/'+slug(label)
 if family=='local_ts3_clothing_objects':
  names={'ClothingRack':'standard_rack','ClothingRackPremium':'premium_rack','ClothingDressRack':'dress_rack','ClothingDressRackPremium':'premium_dress_rack','FittingBooth':'fitting_booth','FittingBoothModern':'modern_fitting_booth','ClothingParcel':'clothing_parcel','ClothingStepStool':'step_stool'}
  if label.endswith('Empty'):return'modules/clothing/objects/'+names[label[:-5]]+'/variants/empty'
  return'modules/clothing/objects/'+names[label]
 if family=='local_ts3_trade_objects':return'modules/retail/'+('objects/cash_register'if label=='Register'else'props/'+slug(label))
 if family=='local_ts3_restaurant_models':return'modules/restaurant/objects/'+('host_stand'if label=='HostStand'else'stove')
 if family.startswith('local_ts3_restaurant'):return'modules/restaurant/'+('objects/menu'if label=='RestaurantMenu'else'props/'+slug(label.removeprefix('Restaurant')))
 if family=='local_ts3_customer_bags':return'modules/shared/objects/shopping_bag/variants/'+slug(label)
 if family=='local_ts3_open_closed':return'modules/shared/objects/open_closed_sign/variants/'+label.lower()
 if family=='local_ts3_restock_signs':return'modules/shared/objects/restock_sign/variants/'+label.lower()
 if family=='local_ts3_customer_award':return'modules/shared/objects/customer_award'
 if family=='local_ts3_customer_indicator':return'ui/purchase_interest/objects/simoleon'
 raise ValueError((family,label))
def main():
 plan=json.loads(PLAN.read_text());assert plan['installed']['sha256']==sha(INSTALLED)
 redirects={r['old']:r['new']for r in plan['directories']};redirects.update({r['old']:r['new']for r in plan['sources']+plan['ui_sources']})
 def canonical(path):
  for old,new in sorted(redirects.items(),key=lambda x:-len(x[0])):
   if path==old or path.startswith(old+'/'):return new+path[len(old):]
  return path
 byhash=defaultdict(list)
 for r in plan['protected']:
  if r['path'].startswith(('local_ts3_','local_ts2_ui/','assets/')):byhash[r['sha256']].append(r['path'])
 def score(p):return ('/specular/'in p,'/after/'in p,p.startswith('local_ts3_surface'),p.startswith('local_ts3_catalog'),p.startswith('local_ts3_'),not'/before/'in p,p)
 extracted=STORE/'packaged/0.21.4';extracted.mkdir(parents=True,exist_ok=True);resources=[];keys={}
 with INSTALLED.open('rb')as f:
  for r in package_entries(INSTALLED):
   f.seek(r['offset']);raw=f.read(r['size']);digest=hashlib.sha256(raw).hexdigest();candidates=byhash.get(digest,[])
   if candidates:
    original=max(candidates,key=score);path=canonical(original);actual=B/path
   else:
    ext=TYPES.get(r['type'],('','.bin'))[1];name=token(r).replace(':','_')+ext;actual=extracted/name
    if actual.exists():assert sha(actual)==digest
    else:actual.write_bytes(raw)
    path='resources/packaged/0.21.4/'+name;original=None
   row={k:r[k]for k in['type','group','instance','size']};row.update(path=path,sha256=digest,original_path=original);resources.append(row);keys[token(row)]=(row,actual)
 save(META/'resource_lock.json',dict(version='0.21.4',package_sha256=plan['installed']['sha256'],resources=resources))
 datasets={}
 for old,new in redirects.items():
  p=B/old/'manifest.json'
  if old.startswith('local_ts3_')and p.exists():datasets[old]=json.loads(p.read_text(encoding='utf-8-sig'))
 spec_path=B/'local_ts3_surface_repairs_0_21_3/specular/manifest.json';spec=json.loads(spec_path.read_text());spec_objects={o['label']:o for o in spec['objects']}
 styles={o['label']:o for o in datasets['local_ts3_catalog_repairs']['objects']};spec_ids={k for o in spec['objects']for k in o['specular_textures']}
 view_groups=defaultdict(dict);objects=[];all_links=[];folders=[]
 def expose(row,actual,folder,name):
  matched=next((n for n in view_groups[folder]if n.casefold()==name.casefold()),None)
  existing=view_groups[folder].get(matched)if matched else None
  if existing is not None:
   if existing['sha256']==row['sha256']:return
   name=f'{Path(name).stem}_{row["instance"]:016X}{Path(name).suffix}'
  view_groups[folder][name]=dict(source=str(actual.resolve()),sha256=row['sha256'],resource=token(row))
 families=['local_ts3_shop_fixtures','local_ts3_commercial_objects','local_ts3_clothing_objects','local_ts3_trade_objects','local_ts3_restaurant_models','local_ts3_restaurant_completion','local_ts3_restaurant_order','local_ts3_restaurant_reception','local_ts3_customer_bags','local_ts3_restock_signs','local_ts3_open_closed','local_ts3_customer_award','local_ts3_customer_indicator']
 source_paths={Path(r['new']).name:r['new']for r in plan['sources']}
 for family in families:
  m=datasets[family];entries=m.get('objects',[])
  if family=='local_ts3_open_closed':entries=[dict(label=l,model=i)for l,i in m['models'].items()]
  if family=='local_ts3_customer_award':entries=[dict(label='CustomerAward')]
  if family=='local_ts3_customer_indicator':entries=[dict(label='Glyph')]
  for obj in entries:
   label=obj.get('label',obj.get('variant','')+obj.get('grade',''))or obj.get('name');home=object_home(label,family);base=B/home;base.mkdir(parents=True,exist_ok=True)
   prefix=label;related=[]
   for r in m.get('resources',[]):
    stem=Path(r['file']).name
    ids=set(v for v in obj.get('keys',{}).values()if isinstance(v,int));ids.update(v for k,v in obj.items()if k in['model','texture']and isinstance(v,int))
    if stem.startswith(prefix+'.')or stem.startswith(prefix+'_')or r['instance']in ids or family in['local_ts3_customer_award','local_ts3_customer_indicator']:related.append(r)
   related.extend(obj.get('resources',[]))
   if label in styles:
    related.extend(dict(type=0x00b2d882,group=0,instance=v['texture'])for v in styles[label]['variants'])
   if label in spec_objects:
    s=spec_objects[label];related.extend(dict(type=0x00b2d882,group=0,instance=v)for v in s['specular_textures']);related.append(dict(type=0x0333406c,group=0,instance=s['private_complate']))
   selected={token(r):r for r in related};assets=[]
   for k in sorted(selected):
    if k not in keys:continue
    row,actual=keys[k];category,ext=TYPES.get(row['type'],('catalog/metadata',Path(row['path']).suffix or'.bin'))
    if row['type']==0x00b2d882 and row['instance']in spec_ids:category='textures/specular'
    name=Path(row['path']).name
    if Path(name).suffix!=ext:name=f'{label}_{row["instance"]:016X}{ext}'
    expose(row,actual,home+'/'+category,name);assets.append(dict(tgi=k,category=category,sha256=row['sha256'],package_source=row['path']))
   # Geometry recipes retain the original TS2 provenance, UVs and materials.
   geometry=B/family/(label+'.json')
   if geometry.exists():
    data=json.loads(geometry.read_text(encoding='utf-8-sig'))
    if isinstance(data,list):
     recipe=canonical(family+'/'+geometry.name);expose(dict(type=0,group=0,instance=0,sha256=sha(geometry)),B/recipe,home+'/source/geometry',geometry.name)
     props=[dict(name=g.get('name'),material=g.get('material'),properties=g.get('properties',{}))for g in data if isinstance(g,dict)]
     if any(p['properties']for p in props):save(base/'materials/source/materials.json',dict(role='documentation_index',geometry_recipe=recipe,subsets=props))
   if family.startswith('local_ts3_restaurant'):refs=['RestaurantFlow.cs','RestaurantAnimationBridge.cs','RestaurantService.cs']
   elif family=='local_ts3_clothing_objects':refs=['ClothingObjects.cs','ClothingInteractions.cs','ClothingRetail.cs']
   elif family=='local_ts3_shop_fixtures':refs=['ShopFixtures.cs','FixtureCatalog.cs','FixtureMotion.cs','DisplayFood.cs']
   elif family=='local_ts3_commercial_objects':refs=['CommercialObjects.cs','CommercialBusiness.cs']+(['TicketAdmission.cs']if label.startswith('Ticket')else[])
   elif family=='local_ts3_trade_objects':refs=['BusinessRegister.cs','Checkout.cs','TradeAnimationSession.cs']
   else:refs={'local_ts3_customer_bags':['CustomerBagModels.cs','CustomerBasket.cs','ShoppingBagPosture.cs'],'local_ts3_open_closed':['OpenClosedSign.cs','SignRules.cs'],'local_ts3_restock_signs':['RestockSign.cs'],'local_ts3_customer_award':['CustomerAward.cs'],'local_ts3_customer_indicator':['CustomerIndicators.cs','PurchaseInterestMeter.cs']}[family]
   refs=[source_paths[x]for x in refs];local_scripts=[r['new']for r in plan['sources']if r['new'].startswith(home+'/scripts/')]
   record=dict(label=label,folder=home,business=home.split('/')[1],script_class=obj.get('script_class',obj.get('script')),scripts=sorted(set(local_scripts+refs)),resources=assets,source_dataset=redirects[family])
   save(base/'object.json',record);objects.append(record)
   links='\n'.join('- ['+Path(p).name+']('+os.path.relpath(B/p,base).replace('\\','/')+')'for p in record['scripts'])
   (base/'scripts').mkdir(exist_ok=True)
   (base/'scripts/README.md').write_text('# Scripts\n\nLos scripts específicos están en esta carpeta cuando el código existente ya está separado. Los adaptadores y servicios compartidos se mantienen únicos:\n\n'+links+'\n',encoding='utf8')
   (base/'README.md').write_text('# '+label+'\n\nTipo de negocio: `'+record['business']+'`.\n\n- `scripts/`: código específico y referencias a servicios compartidos.\n- `models/`: mallas, rig y datos de colocación.\n- `textures/`: texturas difusas, variantes y mapas especulares disponibles.\n- `materials/`: recetas del compositor y propiedades originales.\n- `source/`: geometría exportada y su procedencia, cuando existe.\n- `object.json`: recursos exactos que corresponden al paquete verificado.\n\nLos archivos de assets son enlaces al mismo archivo de los snapshots de exportación, no copias independientes. Los snapshots generados son evidencia de versiones anteriores: no deben editarse como si fueran fuentes nuevas. Las dependencias compartidas están en los scripts enlazados y en el índice general de recursos.\n',encoding='utf8')
 # UI resources are grouped by their actual exported component.
 for family,component in [('local_ts3_badges','badges'),('local_ts3_clothing_ui_0_19_1','clothing'),('local_ts3_clothing_ui_0_19_5','clothing'),('local_ts3_clothing_collection','clothing')]:
  for original in datasets.get(family,{}).get('resources',[]):
   if token(original)not in keys:continue
   row,actual=keys[token(original)];suffix=Path(original['file']).suffix
   category='textures'if row['type']in[0x2f7d0004,0x00b2d882]else'generated_layouts'
   expose(row,actual,'ui/'+component+'/'+category,Path(original['file']).name)
 # One shared animation library per feature. No animation graph is split.
 libraries=[('retail','local_ts3_trade_animations'),('retail','local_ts3_commercial_animations'),('clothing','local_ts3_clothing_animations'),('clothing','local_ts3_clothing_extensions'),('restaurant','local_ts3_restaurant_completion'),('restaurant','local_ts3_restaurant_order'),('restaurant','local_ts3_restaurant_reception')]
 for domain,family in libraries:
  for original in datasets.get(family,{}).get('resources',[]):
   if original['type']not in[0x6b20c4f3,0x02d5df13]or token(original)not in keys:continue
   row,actual=keys[token(original)];category='clips'if row['type']==0x6b20c4f3 else'graphs';expose(row,actual,'modules/'+domain+'/animations/'+category,Path(original['file']).name)
 # Shared original UI artwork remains available without duplicating its files.
 folders.append(dict(path='resources/packaged/0.21.4',target=str(extracted)))
 folders.append(dict(path='ui/shared/original_assets',target=str((B/redirects['local_ts2_ui']).resolve())))
 for folder,items in view_groups.items():
  drives={Path(v['source']).drive.lower()for v in items.values()}
  if drives=={B.drive.lower()}:parent=B/folder
  elif len(drives)==1:
   parent=STORE/'asset_views'/folder;parent.mkdir(parents=True,exist_ok=True);folders.append(dict(path=folder,target=str(parent)))
  else:
   # Exact package fallbacks can live on D: alongside local source assets.
   # Keep local assets flat and expose the external subset as one linked child.
   parent=B/folder;external=STORE/'asset_views'/folder/'package_snapshot';external.mkdir(parents=True,exist_ok=True)
   folders.append(dict(path=folder+'/package_snapshot',target=str(external)))
   for name,v in items.items():
    target=parent if Path(v['source']).drive.lower()==B.drive.lower()else external
    all_links.append(dict(path=str(target/name),target=v['source'],sha256=v['sha256']))
   continue
  for name,v in items.items():all_links.append(dict(path=str(parent/name),target=v['source'],sha256=v['sha256']))
 full=dict(project=str(B),external_store=str(STORE),junctions=folders,files=all_links,object_count=len(objects));save(META/'asset_views.json',full)
 pending=dict(full);pending['junctions']=[];pending['files']=[]
 for entry in folders:
  dest=B/entry['path']
  if dest.exists():assert os.path.samefile(dest,entry['target']),entry
  else:pending['junctions'].append(entry)
 for entry in all_links:
  dest=Path(entry['path'])
  if dest.exists():assert os.path.samefile(dest,entry['target']),entry
  else:pending['files'].append(entry)
 save(META/'asset_views_pending.json',pending)
 save(META/'objects.json',objects)
 lines=['# Índice de objetos','','Cada carpeta contiene sus scripts o referencias compartidas, y los recursos que coinciden con el paquete verificado.','','| Negocio | Objeto/variante | Carpeta | Recursos |','|---|---|---|---:|']
 for obj in objects:lines.append('| '+obj['business']+' | '+obj['label']+' | ['+obj['folder']+'](../'+obj['folder']+'/README.md) | '+str(len(obj['resources']))+' |')
 (B/'docs/OBJECT_INDEX.md').write_text('\n'.join(lines)+'\n',encoding='utf8')
 print(json.dumps(dict(resources=len(resources),extracted=len(list(extracted.iterdir())),objects=len(objects),asset_links=len(all_links),folder_links=len(folders))))
if __name__=='__main__':main()
