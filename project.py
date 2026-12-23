"""Single project entry point; existing validated exporters remain compatible."""
from pathlib import Path
import argparse,json,os,struct,subprocess,sys
B=Path(__file__).resolve().parent;sys.path.insert(0,str(B/'tools'))
from organize_project import PLAN,META,STORE,INSTALLED,sha,verify
def current_sources():
 p=META/'current_sources.json'
 return json.loads(p.read_text())if p.exists()else json.loads(PLAN.read_text())['sources']
def discovered_sources():
 result=[]
 for folder in[B/'modules',B/'ui']:
  for root,dirs,files in os.walk(folder,followlinks=False):
   dirs[:]=[d for d in dirs if not(Path(root)/d).is_junction()and not(Path(root)/d).is_symlink()]
   result.extend(Path(root)/n for n in files if n.endswith('.cs'))
 return sorted(result)
def sync():
 rows=current_sources();known={r['new']for r in rows}
 for p in discovered_sources():
  relative=p.relative_to(B).as_posix()
  if relative in known:continue
  old=B/'src'/p.name
  if old.exists():raise RuntimeError('Nombre C# ya utilizado: '+p.name)
  os.link(p,old);rows.append(dict(old=old.relative_to(B).as_posix(),new=relative))
 (META/'current_sources.json').write_text(json.dumps(rows,indent=2),encoding='utf8');print('Fuentes registradas:',len(rows))
def check():
 rows=current_sources();known={r['new']for r in rows}
 for p in discovered_sources():
  if p.relative_to(B).as_posix()not in known:raise RuntimeError('Nueva fuente sin registrar: '+str(p)+'; ejecuta project.py sync')
 for r in rows:assert os.path.samefile(B/r['old'],B/r['new']),r
 views=json.loads((META/'asset_views.json').read_text())
 for r in views['junctions']:assert os.path.samefile(B/r['path'],r['target']),r
 for r in views['files']:assert os.path.samefile(r['path'],r['target']),r
 animation_plan=META/'object_animation_links.json'
 if animation_plan.exists():
  for r in json.loads(animation_plan.read_text())['junctions']:assert os.path.samefile(B/r['path'],r['target']),r
 print('Estructura correcta:',len(rows),'fuentes;',views['object_count'],'objetos/variantes;',len(views['files']),'enlaces de assets')
def reproduce(output):
 """Reproduce the frozen verified snapshot, not a new source-code release."""
 lock=json.loads((META/'resource_lock.json').read_text());output=Path(output).absolute()
 if output==INSTALLED or str(output).casefold().startswith(str(INSTALLED.parents[2]).casefold()):raise ValueError('No se escribe dentro de la carpeta de la partida')
 output.parent.mkdir(parents=True,exist_ok=True)
 if output.exists():
  assert sha(output)==lock['package_sha256'],'El destino contiene otro archivo'
  print('Paquete idéntico ya existente:',sha(output));return output
 pending=output.with_suffix(output.suffix+'.pending');assert not pending.exists(),'Existe una escritura anterior incompleta'
 import hashlib
 entries=[]
 with pending.open('wb')as f:
  f.write(bytes(96))
  for r in lock['resources']:
   f.write(bytes((-f.tell())%4));offset=f.tell();digest=hashlib.sha256();total=0
   with(B/r['path']).open('rb')as source:
    for block in iter(lambda:source.read(65536),b''):f.write(block);digest.update(block);total+=len(block)
   assert total==r['size']and digest.hexdigest()==r['sha256'],r['path']
   entries.append(struct.pack('<8I',r['type'],r['group'],r['instance']>>32,r['instance']&0xffffffff,offset,total|0x80000000,total,0x10000))
  f.write(bytes((-f.tell())%4));index=f.tell();data=struct.pack('<I',0)+b''.join(entries);f.write(data)
  header=bytearray(96);header[:4]=b'DBPF';struct.pack_into('<II',header,4,2,0);struct.pack_into('<I',header,36,len(entries));struct.pack_into('<I',header,44,len(data));struct.pack_into('<I',header,60,3);struct.pack_into('<I',header,64,index);f.seek(0);f.write(header)
 assert sha(pending)==lock['package_sha256'],'La reproducción no coincide con el paquete verificado'
 pending.rename(output);print('Paquete reproducido byte por byte:',sha(output));return output
def main():
 p=argparse.ArgumentParser(description='Herramientas del proyecto Open For Business');p.add_argument('command',choices=['status','check','sync','compile','test','audit','reproduce']);p.add_argument('--suite',choices=['collection','all'],default='collection');p.add_argument('--out',type=Path,default=STORE/'artifacts/reproduced_0.21.4.package');a=p.parse_args()
 if a.command=='status':
  m=json.loads(PLAN.read_text());print('Open For Business\nRaíz: '+str(B)+'\nScripts: '+str(len(current_sources()))+'\nAlmacén externo: '+str(STORE)+'\nD: disponible: '+str(STORE.exists()))
 elif a.command=='sync':sync()
 elif a.command=='check':check()
 elif a.command=='audit':verify(True);check()
 elif a.command=='reproduce':check();reproduce(a.out)
 elif a.command=='compile':check();raise SystemExit(subprocess.call([sys.executable,str(B/'compile.py')],cwd=B))
 else:
  check();file='verify_collection_current.py'if a.suite=='collection'else'run_localization_regressions_0300.py';raise SystemExit(subprocess.call([sys.executable,str(B/'tools'/file)],cwd=B))
if __name__=='__main__':main()
