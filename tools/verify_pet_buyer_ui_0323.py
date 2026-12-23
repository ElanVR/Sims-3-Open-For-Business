"""Run the actual four-page pet UI against real packaged control contracts."""
from pathlib import Path
import json,hashlib,subprocess,xml.etree.ElementTree as E,re
from PIL import Image
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3');T=O/'tests/buyer_ui';CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def main():
 T.mkdir(parents=True,exist_ok=True);manifest=load(O/'ui/manifest.json');contract=load(O/'ui/contract.json');layout=O/'ui/Elanvr.OpenForBusiness.PetShop.Select.xml';tree=E.parse(layout)
 for r in manifest['resources']:assert sha(O/'ui'/r['file'])==r['sha256']
 assert contract['dimensions']==manifest['dimensions']==[774,548]
 root=int(tree.find("./object/prop[@name='ControlID']").get('value'),0);assert root==0xd0fcb000
 assert tree.find("./object/prop[@name='Area']").get('value')=='0,0,774,548'
 children=tree.find("./object/prop[@name='Children']");actual=[];rows=[]
 for child in children:
  cid=int(child.find("prop[@name='ControlID']").get('value'),0);a=[float(x)for x in child.find("prop[@name='Area']").get('value').split(',')];assert 0<=a[0]<a[2]<=774 and 0<=a[1]<a[3]<=548
  actual.append(dict(id=cid,relative_id=cid-root,cls=child.get('cls'),area=a));rows.append('\t'.join([contract['layout'],str(cid),child.get('cls'),*map(str,a)]))
 assert len({x['id']for x in actual})==len(actual)==len(contract['controls'])
 assert {x['id']:x for x in actual}=={x['id']:x for x in contract['controls']}
 assert [x['relative_id']for x in actual]==list(reversed(contract['drawing_order']))
 byid={x['relative_id']:x for x in actual};assert len(contract['breed'])==4 and all(byid[x['button']]['cls']=='Button'and byid[x['picture']]['cls']=='Window'for x in contract['breed'])
 original={x['instance']:x for x in manifest['source_art']};main_art=next(r for r in manifest['resources']if r.get('original_image')==0xfeee9101)
 source=O/'research/art'/original[0xfeee9101]['file'];assert sha(source)==original[0xfeee9101]['sha256']
 assert Image.open(source).convert('RGBA').tobytes()==Image.open(O/'ui'/main_art['file']).convert('RGBA').tobytes(),'Original outerbitmap pixels changed'
 # The shopkeeper picker remains the accepted standalone 0.32.1 layout.
 breed=B/'resources/generated/overlays/pet_fixes_0_32_1/ui/Elanvr.OpenForBusiness.PetShop.Breed.xml';old=E.parse(breed)
 for child in old.find("./object/prop[@name='Children']"):
  cid=int(child.find("prop[@name='ControlID']").get('value'),0);area=child.find("prop[@name='Area']").get('value');rows.append('\t'.join(['Elanvr.OpenForBusiness.PetShop.Breed',str(cid),child.get('cls'),*area.split(',')]))
 path=T/'native_layout_controls.tsv';path.write_text('\n'.join(rows),encoding='utf8')
 fixture=B/'tests/PetBuyerUITests0323.cs';controller=B/'ui/pets/PetSelectionDialog.cs';exe=T/'PetBuyerUITests.exe'
 code=controller.read_text(encoding='utf8');assert 'Responder.'not in code and 'CASLogic.'not in code
 def run(name,text):
  generated=T/(name+'.cs');generated.write_text(text,encoding='utf8');binary=T/(name+'.exe');r=subprocess.run([CSC,'/nologo','/out:'+str(binary),str(fixture),str(generated)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(binary),str(path)],capture_output=True,text=True)
 result=run('production',code);assert result.returncode==0,result.stdout+result.stderr;print(result.stdout.strip());controls=[]
 for name,old,new in [('builder_owner_disposed_early','if(!Closed||!PreviewClosed||BuildRunning!=0)return;','if(!Closed||!PreviewClosed)return;'),('preview_owner_disposed_early','if(!Closed||!PreviewClosed||BuildRunning!=0)return;','if(!Closed||BuildRunning!=0)return;'),('deferred_generation_not_coalesced','serial!=Serial','false'),('native_images_not_released','previous.Dispose();',''),('foreign_page_visible','entry.Value.Visible=(id>>8)==(uint)(Step+1);','entry.Value.Visible=true;'),('stale_accept_retained','if(!dialog.Accepted||!Bootstrap.Ready||generation!=Bootstrap.Generation)','if(!dialog.Accepted)'),('initial_zodiac_not_imported','if(Style.Zodiac<0){int sign=(int)created.Pet.Zodiac;Style.Zodiac=sign>=0&&sign<12?sign:0;}',''),('repeated_initial_zoom','if(!InitialFraming){Viewer.AdjustPetView(0,-.4f);InitialFraming=true;}','{Viewer.AdjustPetView(0,-.4f);InitialFraming=true;}')]:
  assert old in code,(name,old);bad=run(name,code.replace(old,new));assert bad.returncode!=0,name;controls.append(dict(name=name,rejected=True,exit_code=bad.returncode))
 counts=re.search(r'Pet buyer UI: (\d+) checks; failures=0',result.stdout);assert counts
 report=dict(status='PASS',output=result.stdout,checks=int(counts.group(1)),controls=len(actual),resources=len(manifest['resources']),negative_controls=controls,native_game_tested=False,limits='Actual production UI controller and packaged layout/art/ordering contracts with explicit native controls, builder and preview doubles. No native renderer, keyboard/focus, routing or game-load executed.',inputs={str(p):sha(p)for p in [controller,fixture,layout,O/'ui/manifest.json',O/'ui/contract.json',Path(__file__)]})
 (T/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8')
if __name__=='__main__':main()
