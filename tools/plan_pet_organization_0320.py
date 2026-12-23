"""Prepare pet object/view descriptors in staging; never change release indices."""
from pathlib import Path
import hashlib,json
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0')
P=O/'organization'
OVERLAY='resources/generated/overlays/pet_shops_0_32_0'
FOLDERS={'PetShopCatDisplay':'modules/pets/objects/cat_display','PetShopDogDisplay':'modules/pets/objects/dog_display','PetSaleToken':'modules/pets/objects/pet_sale_token'}
SCRIPTS=['modules/pets/objects/PetShopDisplay.cs','modules/pets/logic/PetShop.cs','modules/pets/logic/PetShopModel.cs','modules/pets/logic/PetOwnership.cs','modules/pets/logic/PetShopInteraction.cs','modules/pets/logic/PetShopCheckout.cs']

def category(r):
 t=r['type']
 return {0x8eaf13de:'models/rig',0x01661233:'models/render',0x01d10f34:'models/render',0xd382bf57:'models/placement',0xd3044521:'models/placement',0x736884f1:'models/references',0x319e4f1d:'catalog/definitions',0x02dc343f:'catalog/bindings',0x0333406c:'materials/compositors',0x033a1435:'materials/compositors',0x0341acc9:'materials/compositors',0x00b2d882:'textures/diffuse'}.get(t,'resources')

def main():
 P.mkdir(parents=True,exist_ok=True);m=json.loads((O/'assets/manifest.json').read_text());objects=[];links=[];files=[]
 for obj in m['objects']:
  folder=FOLDERS[obj['label']];rows=[]
  for r in obj['resources']:
   source=O/'assets'/r['file'];assert hashlib.sha256(source.read_bytes()).hexdigest()==r['sha256'];cat=category(r)
   row=dict(tgi='%08X:%08X:%016X'%(r['type'],r['group'],r['instance']),category=cat,sha256=r['sha256'],package_source=OVERLAY+'/assets/'+r['file']);rows.append(row)
   links.append(dict(path=folder+'/'+cat+'/'+r['file'],target=str(source),sha256=r['sha256'],kind='hardlink',resource=row['tgi']))
  descriptor=dict(label=obj['label'],folder=folder,business='pets',script_class=obj['script_class'],scripts=SCRIPTS,resources=rows,visible_in_catalog=obj['visible_in_catalog'],source_manifest=OVERLAY+'/assets/manifest.json',version='0.32.0',requires_expansion='EP5',native_game_tested=False)
  for key in ['price','swatches','routes','keys','reuses_accepted_parcel_model']:
   if key in obj:descriptor[key]=obj[key]
  (P/(obj['label']+'.object.json')).write_text(json.dumps(descriptor,indent=2,ensure_ascii=False),encoding='utf8');objects.append(descriptor)
  readme='# '+obj['label']+'\n\n'
  readme+='Objeto de la tienda de mascotas, versión 0.32.0. Requiere Los Sims 3 ¡Vaya fauna! (EP5).\n\n'
  if obj['visible_in_catalog']:
   readme+='Vitrina de Los Sims 2 Mascotas, precio de catálogo §222, 16 presets nativos. Conserva COORDINATES en malla, rig, slots y sombras. Mascota técnica real en ContainmentSlot_0; compra y reposición no venden la vitrina.\n\n'
  else:readme+='Token interno, oculto en Comprar. Reutiliza la malla aceptada del paquete de ropa; no se añade al mundo. Conserva los datos de compra hasta el cobro y la confirmación del hogar.\n\n'
  readme+='Los scripts compartidos están en `modules/pets/logic/` y `../PetShopDisplay.cs`. Los recursos de esta vista enlazan al staging versionado; no son copias editables independientes. La auditoría de recursos y las pruebas con límites nativos simulados no demuestran render, rutas o guardado nativos.\n'
  (P/(obj['label']+'.README.md')).write_text(readme,encoding='utf8');files += [dict(staged=str(P/(obj['label']+'.object.json')),destination=folder+'/object.json'),dict(staged=str(P/(obj['label']+'.README.md')),destination=folder+'/README.md')]
 shared=[r for r in m['resources']if not any(r in o['resources']for o in m['objects'])]
 plan=dict(status='PREPARED_NOT_APPLIED',version='0.32.0',objects=objects,files=files,asset_links=links,junctions=[dict(path=OVERLAY,target=str(O))],shared_asset_resources=shared,shared_animations_manifest=OVERLAY+'/animations/manifest.json',ui_manifest=OVERLAY+'/ui/manifest.json',ui_controller='ui/pets/PetSelectionDialog.cs',index_changes=[dict(path='.project/objects.json',operation='append three descriptors after successful gate/install'),dict(path='.project/asset_views.json',operation='append overlay junction and exact asset links after successful gate/install'),dict(path='docs/OBJECT_INDEX.md',operation='append three pet rows, counts30/30/2'),dict(path='modules/README.md',operation='add pets module'),dict(path='ui/README.md',operation='add pet selection modal'),dict(path='.project/current_resource_lock.json',operation='derive complete installed package only after successful gate/install'),dict(path='.project/current_release.json',operation='derive installed0.32.0 release only after successful gate/install')],limits='This script writes only organization files in versioned staging. It does not update project/release indices, create links, package, install, run TS3, or modify saves.')
 (P/'plan.json').write_text(json.dumps(plan,indent=2,ensure_ascii=False),encoding='utf8')
 print('PREPARED:3 object descriptors,62 exact resource links,overlay junction and index actions; no project/release changes.')
if __name__=='__main__':main()
