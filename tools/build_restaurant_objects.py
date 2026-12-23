"""Private host podium and commercial stove using installed native TS3 assets.

Only OBJD/OBJK are cloned. Meshes, materials, rig, footprint, slots, native stove
animations and all approved retail resources remain untouched. TS2 catalog
prices are read directly from local EP3 master OBJDs.
"""
from pathlib import Path
import argparse,hashlib,json,struct,subprocess,sys
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B))
from package_mod import fnv
from dbpf import read_index,read_resource
from ts2_reader import Package,name

OBJD,OBJK=0x319e4f1d,0x02dc343f
def digest(raw):return hashlib.sha256(raw).hexdigest()
def main():
 parser=argparse.ArgumentParser();parser.add_argument('--game-root',type=Path,default=Path('D:/The Sims 3 Ultimate Collection'));args=parser.parse_args()
 out=B/'local_ts3_restaurant';out.mkdir(exist_ok=True)
 source=B/'research/restaurant_objects';native=source/'native';native.mkdir(exist_ok=True)
 deps=B/'build/object_tools';exe=deps/'RestaurantCatalogTool.exe'
 refs=['s3pi.CatalogResource','s3pi.ObjKeyResource','s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom']
 subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/target:exe','/reference:System.Web.Extensions.dll','/out:'+str(exe)]+['/reference:'+str(deps/(n+'.dll'))for n in refs]+[str(source/'RestaurantCatalogTool.cs')],check=True)
 ts2path=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP3/TSData/Res/Objects/objects.package');ts2=Package(ts2path)
 objects=[];resources=[];strings={}
 for label,pack,key,ts2group,display,desc in [
  ('HostStand','The Sims 3 University Life',0x98DB11,0x7F1F9E13,'Podio de recepción — Abren Negocios','Recibe a los comensales, organiza las mesas y administra el menú del restaurante. Asigna un anfitrión para dar la bienvenida y acompañar a cada grupo a su mesa. Equivalente nativo de Los Sims 3: requiere Movida en la facultad. Decoración > Varios.'),
  ('Stove','The Sims 3',0x6FE,0x7F2B8FB4,'Cocina de restaurante — Abren Negocios','Estación de cocina para el chef del restaurante. Prepara los pedidos de los comensales con las comidas, utensilios y animaciones nativas de Los Sims 3. Disponible para viviendas y locales comunitarios.')]:
  original=next(e for e in ts2.entries if e[:3]==(0x4f424a44,ts2group,0x41A7));ts2raw=ts2.read(original)
  # SimPE OBJD field numbering starts at the 64-byte filename; price is word0x12.
  price=struct.unpack_from('<H',ts2raw,64+2*0x12)[0]
  assert price==(200 if label=='HostStand' else 2500)
  package_dir=args.game_root/pack/'GameData/Shared/Packages';packages=sorted(package_dir.glob('*Build*.package'),key=lambda p:(not p.name.startswith('Delta'),p.name))
  payloads={};entries={}
  for typ in (OBJD,OBJK):
   for package in packages:
    found=[e for e in read_index(package)if e[0]==typ and e[2]==key]
    if found:entry=found[0];payloads[typ]=read_resource(package,entry);entries[typ]=dict(package=str(package),tgi=list(entry[:3]),sha256=digest(payloads[typ]));break
   else:raise FileNotFoundError(f'Missing installed native {label} {typ:08X}:{key:016X}')
   (native/(label+('.objd'if typ==OBJD else'.objk'))).write_bytes(payloads[typ])
  stem='Elanvr.OpenForBusiness.Restaurant.'+label;keys={k:fnv(stem+'.'+k)for k in('OBJD','OBJK','Name','Description')}
  raw=subprocess.check_output([str(exe),str(native/(label+'.objd')),str(native/(label+'.objk')),str(out/label),label,f"{keys['Name']:016X}",f"{keys['Description']:016X}",f"{keys['OBJK']:016X}",str(price)],text=True)
  catalog=json.loads(raw)
  for typ,ext in [(OBJD,'objd'),(OBJK,'objk')]:
   filename=label+'.'+ext;resources.append(dict(type=typ,group=0,instance=keys[ext.upper()],file=filename,sha256=digest((out/filename).read_bytes())))
  strings[stem+'.Name']=display;strings[stem+'.Description']=desc
  objects.append(dict(label=label,name=catalog['name'],keys=keys,catalog=catalog,sources=entries,script_class='Sims3.Gameplay.Objects.ElanvrBusiness.Restaurant'+label,ts2=dict(package=str(ts2path),tgi=list(original[:3]),name=name(ts2raw),price=price,sha256=digest(ts2raw)),route_slot='RoutingSlot_0',requires_expansion='EP9' if label=='HostStand' else None))
 productmap='RestaurantObjects.ngmp';mapkey=fnv('Elanvr.OpenForBusiness.Restaurant.Objects.ProductMap')
 (out/productmap).write_bytes(struct.pack('<II',1,len(objects))+b''.join(struct.pack('<QQ',fnv(o['name']),o['keys']['OBJD'])for o in objects))
 resources.append(dict(type=0xf3a38370,group=0,instance=mapkey,file=productmap,sha256=digest((out/productmap).read_bytes())))
 manifest=dict(objects=objects,resources=resources,strings=strings,provenance='Private native TS3 catalog/script clones with original TS2 catalog prices. No native or approved retail resources overridden. All visuals and physical native resources remain installed-game references.',donor_asset_policy='Do not copy or regenerate native meshes, textures, rigs, footprints, slots, JAZZ or CLIPs.',status='Build verified; runtime placement and restaurant flow require TS3 test.')
 (out/'manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf8')
 print(json.dumps(dict(resources=len(resources),objects=[dict(name=o['name'],price=o['catalog']['price'],requires=o['requires_expansion'])for o in objects])))
if __name__=='__main__':main()
