"""Human-facing project guides; does not modify runtime sources or assets."""
from pathlib import Path
import json,os
from organize_project import B,META,PLAN,STORE,save
def write(path,text):path.parent.mkdir(parents=True,exist_ok=True);path.write_text(text,encoding='utf8')
def main():
 plan=json.loads(PLAN.read_text());objects=json.loads((META/'objects.json').read_text());source={Path(r['new']).name:r['new']for r in plan['sources']};extra_links=[]
 styles=json.loads((B/'local_ts3_catalog_repairs/manifest.json').read_text());styles={o['label']:o for o in styles['objects']};spec=json.loads((B/'local_ts3_surface_repairs_0_21_3/specular/manifest.json').read_text());spec={o['label']:o for o in spec['objects']}
 for obj in objects:
  base=B/obj['folder'];p=base/'object.json';record=json.loads(p.read_text());label=obj['label'];family=obj['source_dataset'];refs=set(record['scripts'])
  if obj['business']=='clothing':
   names=['ClothingRackUse.cs']if'Rack'in label else['ClothingTryOn.cs','ClothingBoothRouting.cs','ClothingBoothSocials.cs']if'Booth'in label else[];refs.update(source[n]for n in names)
  record['scripts']=sorted(refs)
  if label in styles:
   record['swatches']=[dict(preset_id=i+1,original_material_mapping=v['mapping'],diffuse_texture=f'{v["texture"]:016X}',specular_texture=f'{spec[label]["specular_textures"][i]:016X}'if label in spec else None)for i,v in enumerate(styles[label]['variants'])]
  save(p,record);obj.update(record)
  links='\n'.join('- ['+Path(p).name+']('+os.path.relpath(B/p,base/'scripts').replace('\\','/')+')'for p in record['scripts'])
  write(base/'scripts/README.md','# Scripts\n\nLos archivos específicos se conservan aquí cuando ya estaban separados en el código. Los servicios y adaptadores compartidos mantienen una única fuente:\n\n'+links+'\n')
  library=None
  if obj['business']in['clothing','restaurant']:library='modules/'+obj['business']+'/animations'
  elif obj['folder'].startswith(('modules/retail/objects/cash_register','modules/retail/props/','modules/ticket_venues/')):library='modules/retail/animations'
  (base/'animations').mkdir(exist_ok=True)
  if library:
   extra_links.append(dict(path=obj['folder']+'/animations/shared_library',target=str(B/library)))
   text='# Animaciones\n\n`shared_library/` enlaza la biblioteca compartida del flujo. Los grafos sincronizan varios Sims y props; se mantienen juntos. Las dependencias específicas se consultan en los scripts de este objeto y en los manifiestos de exportación.\n'
  else:text='# Animación y estados\n\nEste índice no inventa clips propios para objetos estáticos. Los cambios de modelo, material o posición se consultan en los scripts y variantes del objeto; las animaciones nativas heredadas pertenecen al juego.\n'
  write(base/'animations/README.md',text)
  current=(base/'README.md').read_text(encoding='utf8');note='Los bloques de material MATD permanecen dentro de los archivos MODL/MLOD. `materials/source` documenta sus propiedades y `materials/compositors` contiene las recetas disponibles, sin cambiar su formato nativo.'
  if note not in current:current+='\n'+note+'\n'
  write(base/'README.md',current)
 save(META/'objects.json',objects);save(META/'object_animation_links.json',dict(project=str(B),external_store=str(STORE),junctions=extra_links,files=[]))
 labels={'core':('Lógica general','Registro, persistencia, ciclo de vida, contextos de negocio y herramientas de Comprar/Construir.'),'retail':('Tiendas y ventas','Caja, pago, reposición, expositores y sus servicios compartidos.'),'clothing':('Tiendas de ropa','Percheros, probadores, selección de ropa y guardarropa adquirido.'),'restaurant':('Restaurantes','Podio, cocina, camareros, mesas, servicio y facturación.'),'ticket_venues':('Negocios por entrada','Electrón-Ticket, admisión y tarifas.'),'services':('Servicios y fabricación','Lógica de servicios y creación de productos.'),'shared':('Sistemas compartidos','Clientes, empleados, insignias, bolsas, letreros y adaptadores de objetos compartidos.')}
 for key,(title,description)in labels.items():
  folder=B/'modules'/key;folder.mkdir(exist_ok=True);rows=[r for r in plan['sources']if r['new'].startswith('modules/'+key+'/')]
  links='\n'.join('- ['+r['new'].removeprefix('modules/'+key+'/')+']('+r['new'].removeprefix('modules/'+key+'/')+')'for r in rows)
  write(folder/'README.md','# '+title+'\n\n'+description+'\n\n## Código\n\n'+links+'\n\n## Objetos y recursos\n\nConsulta [el índice de objetos](../../docs/OBJECT_INDEX.md). Las variantes se agrupan bajo el objeto padre y los servicios compartidos no se duplican.\n')
 for folder in sorted(p for p in(B/'ui').iterdir()if p.is_dir()):
  rows=[r for r in plan['sources']+plan['ui_sources']if r['new'].startswith('ui/'+folder.name+'/')]
  links='\n'.join('- ['+r['new'].removeprefix('ui/'+folder.name+'/')+']('+r['new'].removeprefix('ui/'+folder.name+'/')+')'for r in rows)
  write(folder/'README.md','# UI: '+folder.name+'\n\n- `scripts/`: controladores y construcción dinámica de ventanas.\n- `layouts/`: XML de autoría cuando existe.\n- `generated_layouts/`: layouts compilados presentes en el paquete, cuando corresponde.\n- `textures/`: imágenes exportadas de este componente.\n\nLas ventanas que se construyen desde C# mantienen su layout en el controlador; no se crea un XML ficticio. El arte original compartido está en `../shared/original_assets/`.\n\n## Fuentes\n\n'+links+'\n')
 write(B/'ui/README.md','# Interfaces\n\nCada componente agrupa scripts, layouts y texturas. El código de ventanas conserva sus espacios de nombres y se compila en la misma DLL del mod.\n\n'+ '\n'.join('- ['+p.name+']('+p.name+'/README.md)'for p in sorted((B/'ui').iterdir())if p.is_dir())+'\n')
 write(B/'modules/README.md','# Módulos por negocio\n\n'+ '\n'.join('- ['+v[0]+']('+k+'/README.md)'for k,v in labels.items())+'\n')
 write(B/'resources/README.md','# Recursos\n\n- `original/`: recursos originales exportados de TS2.\n- `generated/`: snapshots versionados de los exportadores; incluyen mallas, rig, texturas, materiales y clips.\n- `generated/overlays/`: correcciones que sustituyen recursos de etapas anteriores al empaquetar.\n- `packaged/0.21.4/`: 24 recursos del paquete verificado sin archivo independiente previo, incluidos datos generados durante el empaquetado.\n- `archive/`: resultados históricos conservados.\n\nLas carpetas de cada objeto enlazan los recursos que coinciden con el paquete actual, no una versión antigua seleccionada solo por su nombre. El inventario completo, con TGI y SHA-256, está en `.project/resource_lock.json`. Los snapshots no son fuentes nuevas de autoría; conserva su evidencia y genera una etapa nueva cuando exportes cambios.\n')
 write(B/'infrastructure/README.md','# Infraestructura\n\n- `references/ts3/`: bibliotecas originales contra las que compila el código.\n- El directorio `build/` de la raíz conserva su enlace existente a D:.\n- La verificación y las vistas externas de assets están en `D:/TS3_Modding_Build/OFB/project_organization_0_21_4`.\n- Los exportadores permanecen físicamente en `tools/`: calculan la raíz a partir de su propia ubicación.\n\nLos enlaces de compatibilidad se registran en `.project/structure.json`; no son copias independientes de los scripts.\n')
 write(B/'tools/README.md','# Herramientas y exportadores\n\nEsta carpeta conserva la ubicación física de los exportadores y verificadores históricos. Algunos calculan la raíz mediante `__file__`, por lo que moverlos habría alterado sus rutas y huellas de procedencia.\n\nUsa `python project.py status`, `check`, `compile`, `test` o `reproduce` desde la raíz. Las herramientas de releases siguen siendo versionadas: `package_collection_0_21_4.py` corresponde a la última entrega. `package_mod.py` es histórico y no es el empaquetador de la versión actual.\n')
 write(B/'tests/README.md','# Pruebas\n\n`python project.py test --suite collection` ejecuta las comprobaciones de colecciones y retirada. `python project.py test --suite all` ejecuta las 59 suites de regresión de la cadena actual. Los límites nativos se simulan donde requieren TS3; no equivalen a ejecutar el juego.\n\nLos nombres y rutas históricos se conservan para no invalidar las referencias de los verificadores.\n')
 save(META/'current_sources.json',plan['sources'])
 workspace=dict(folders=[dict(path='.',name='Open For Business')],settings={'files.exclude':{'src':True,'assets':True,'local_refs':True,'local_ts2_ui':True,'local_ts3_*':True,'build_restos_verificados_0_10_3':True,'__pycache__':True},'search.exclude':{'src/**':True,'assets/**':True,'local_ts*/**':True,'build/**':True,'.project/**':True},'explorer.compactFolders':False})
 save(B/'OpenForBusiness.code-workspace',workspace)
 print('Project guides and per-object animation references ready:',len(extra_links))
if __name__=='__main__':main()
