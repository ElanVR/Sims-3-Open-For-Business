"""New, versioned awning tool assets; never change historical exporters' output."""
from pathlib import Path
import sys,json,copy,io,struct,hashlib,subprocess,os,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
O=Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0')
from package_mod import fnv
from build_orientation_0_21_5 import digest
from dbpf import read_index,read_resource
import build_commercial_objects as C
from PIL import Image
from ts2_reader import Package
VERSION='0.22.0'
def setup():
    O.mkdir(parents=True,exist_ok=True)
    link=B/'resources/generated/overlays/awning_tool_0_22_0'
    if not link.exists():subprocess.run(['cmd','/c','mklink','/J',str(link),str(O)],capture_output=True,check=True)
    before=O/'runtime_before';before.mkdir(exist_ok=True)
    for p in [*sorted((B/'src').glob('*.cs')),B/'build/compile_manifest.json',B/'.project/current_resource_lock.json']:
        target=before/p.name
        if not target.exists():target.write_bytes(p.read_bytes())
    C.O=O/'objects';C.O.mkdir(exist_ok=True);C.clothing.O=C.O;C.materials.O=C.O
    C.materials.original=C.original;C.trade.original=C.original;C.materials.texture=lambda n:C.trade.texture(n)
def main():
    setup();old=json.loads((B/'local_ts3_commercial_objects/manifest.json').read_text(encoding='utf8'))
    existing=[o for o in old['objects']if o['script']=='CommercialAwning'];styles=old['awning_styles'];resources=[];objects=[];models={}
    # The prior compiled converter predates some fixes: rebuild the current source.
    C.clothing.compile_tool('CommercialMeshTool',['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'])
    for s,style in enumerate(styles):
        for part in ['QCross','QT','HCross','HT','HCapPole','Isolated']:
            label='AwningTool'+str(s).zfill(2)+part;cache=C.O/(label+'.object.json')
            if cache.exists():obj=json.loads(cache.read_text(encoding='utf8'))
            else:
                sourcepart='HCap'if part=='Isolated'else part
                original_subsets=C.subsets
                if part=='Isolated':
                    def isolated(*args,**kwargs):
                        groups=original_subsets(*args,**kwargs);end=max(v[1]for g in groups for v in g['vertices']);start=min(v[1]for g in groups for v in g['vertices']);scale=.5/(end-start)
                        for g in groups:
                            v=[[v[0],(v[1]-start)*scale,v[2]]for v in g['vertices']];n=[]
                            for normal in g['normals']:
                                normal=C.np.array([normal[0],normal[1]/scale,normal[2]]);n.append((normal/C.np.linalg.norm(normal)).tolist())
                            count=len(v);g['vertices']=v+[[x,-y,z]for x,y,z in v];g['normals']=n+[[x,-y,z]for x,y,z in n];g['uv']=g['uv']+copy.deepcopy(g['uv']);g['faces']=g['faces']+[[f[2]+count,f[1]+count,f[0]+count]for f in g['faces']]
                        return groups
                    C.subsets=isolated
                try:obj=C.build(label,style+sourcepart+'_cres',[(style+sourcepart+'_tslocator_gmdc','root_rot',{},None)],'CommercialAwning',style+' '+part,'Pieza interna de la herramienta de toldos',0,unskinned=True,catalog=False)
                finally:C.subsets=original_subsets
                # Bring raw animated-front meshes into the accepted 0.21.5 frame.
                for ext in ['modl','mlod']:
                    source=C.O/(label+'.'+ext);target=C.O/(label+'.oriented.'+ext)
                    subprocess.run([str(B/'build/object_tools/OrientationResourceTool0215.exe'),'rotate',str(source),str(target)],stdout=subprocess.DEVNULL,check=True)
                    source.write_bytes(target.read_bytes())
                for r in obj['resources']:r['sha256']=digest(C.O/r['file'])
                cache.write_text(json.dumps(obj,indent=2),encoding='utf8')
            objects.append(obj);models[(s,part)]=obj['keys']['Model']
            for r in obj['resources']:
                if r['type']in[0x01661233,0x01d10f34,0x00b2d882]:resources.append(dict(r,file='objects/'+r['file'],label=label))
            print(label,flush=True)
        for obj in existing:
            if obj['style']==style:models[(s,obj['piece'])]=obj['keys']['Model']
    # Hidden catalog entries keep their IDs, presets and saved objects intact.
    lock=json.loads((O/'runtime_before/current_resource_lock.json').read_text());ix={(r['type'],r['group'],r['instance']):r for r in lock['resources']}
    hide=[]
    for obj in existing:
        r=ix[(0x319e4f1d,0,obj['keys']['OBJD'])];target=O/'catalog'/(obj['label']+'.objd');target.parent.mkdir(exist_ok=True)
        hide.append([str(B/r['path']),str(target)]);resources.append(dict(type=r['type'],group=0,instance=r['instance'],file=target.relative_to(O).as_posix(),label=obj['label']))
    common=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.CatalogResource']
    C.clothing.compile_tool('AwningCatalogTool0220',common)
    command=O/'hide_commands.json';command.write_text(json.dumps(hide),encoding='utf8')
    subprocess.run([str(B/'build/object_tools/AwningCatalogTool0220.exe'),str(command)],check=True)
    # Original TS2 button strip, identified by the original Build UI's image ref.
    pkg=Package('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP3/TSData/Res/UI/ui.package')
    entry=next(e for e in pkg.entries if e[:3]==(0x856ddbac,0x499db772,0x500c5103));raw=pkg.read(entry);atlas=Image.open(io.BytesIO(raw)).convert('RGBA')
    atlas.putdata([(r,g,b,0 if(r,g,b)==(255,0,255)else a)for r,g,b,a in atlas.getdata()]);assert atlas.width%4==0
    art=O/'ui';art.mkdir(exist_ok=True);icons=[]
    for n in range(4):
        name='Elanvr.OpenForBusiness.Awning.Icon.'+str(n);key=fnv(name);path=art/(name+'.png');w=atlas.width//4;atlas.crop((n*w,0,(n+1)*w,atlas.height)).save(path);icons.append(key)
        resources.append(dict(type=0x2f7d0004,group=0,instance=key,file=path.relative_to(O).as_posix(),label='AwningToolIcon',source_tgi=list(entry[:3]),source_sha256=hashlib.sha256(raw).hexdigest()))
    # The official price strings, not the obsolete fixed 50 per module.
    textpkg=Package('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP3/TSData/Res/Text/Build.package');text=textpkg.read(next(e for e in textpkg.entries if e[2]==300));count=struct.unpack_from('<H',text,66)[0];pos=68;languages={}
    for _ in range(count):
        lang=text[pos];pos+=1;end=text.index(b'\0',pos);value=text[pos:end].decode('utf8',errors='replace');pos=end+1;end=text.index(b'\0',pos);pos=end+1;languages.setdefault(lang,[]).append(value)
    import re
    script=(O/'TS2_awnings.txt').read_text(encoding='cp1252')
    indexes={}
    for chunk in re.split(r'\nawning \d+\s*\n',script)[1:]:
        model=re.search(r'TileModel "(.*?)Tile"',chunk);index=re.search(r'\ncatalogTextIndex (\d+)',chunk)
        if model and index:indexes[model[1].lower()]=int(index[1])
    prices=[int(languages[1][indexes[s.lower()]*3])for s in styles];names=[languages.get(6,languages[1])[indexes[s.lower()]*3+1]for s in styles]
    from build_business_layouts import layout,node,picture,prop,ROOT
    import build_business_layouts as UI
    UI.ROOT=0xd0fb9000
    def save(name,g,c):
        c.set('count',str(len(c)));E.indent(g);path=art/(name+'.xml');E.ElementTree(g).write(path,encoding='utf-8',xml_declaration=True)
        resources.append(dict(type=0x025c95b6,group=0,instance=fnv(name),file=path.relative_to(O).as_posix(),label=name))
        dest=B/'ui/awning_tool/layouts'/path.name;dest.parent.mkdir(parents=True,exist_ok=True);dest.write_bytes(path.read_bytes())
    g,c=layout('AwningButton',0,26,24);root=g.find('object');root.remove(root.find("prop[@name='FillDrawable']"));b=node(c,'Button',1,(0,0,26,24))
    images=b.find("prop[@name='ButtonDrawable']/object/prop[@name='Image']")
    for n,v in enumerate(images):v.set('key',f'2f7d0004:00000000:{icons[[0,1,2,3,2,2,2,3][n]]:016x}')
    prop(b,'ButtonType','0xeec1d003','uint32',1);drawable=b.find("prop[@name='ButtonDrawable']/object");drawable.find("prop[@name='ScaleType']").set('value','1');area=drawable.find("prop[@name='ScaleArea']");drawable.remove(area)if area is not None else None;save('Elanvr.OpenForBusiness.Awning.Button',g,c)
    g,c=layout('AwningPalette',0x10,568,220)
    node(c,'Text',0x11,(12,8,550,31),'Toldos · Abren Negocios')
    # Native previews render the original current Tile model for each TS2 style.
    for n,style in enumerate(styles):
        x=12+(n%7)*78;y=37+(n//7)*66
        node(c,'Button',0x100+n,(x,y,x+72,y+60));picture(c,0x200+n,(x+3,y+2,x+69,y+46));node(c,'Text',0x300+n,(x+5,y+44,x+69,y+59),'§'+str(prices[n]))
    node(c,'Text',0x12,(12,173,556,193),'Arrastra: construir · Ctrl + arrastrar: borrar · Esc: cancelar')
    for id,area,label in [(0x20,(12,194,100,216),'Deshacer'),(0x21,(104,194,192,216),'Rehacer'),(0x22,(420,194,556,216),'Cerrar toldos')]:node(c,'Button',id,area,label)
    save('Elanvr.OpenForBusiness.Awning.Palette',g,c)
    for r in resources:r['sha256']=digest(O/r['file'])
    tiles=[next(o for o in existing if o['style']==style and o['piece']=='Tile')for style in styles]
    lines=['// Generated from TS2 EP3 Catalog/Scripts/awnings.txt and source CRES/GMDC.','using System;using Sims3.SimIFace;','namespace Elanvr.OpenForBusiness { public static class AwningCatalog {',
      'public static readonly string[] Styles=new string[]{'+','.join(json.dumps(s,ensure_ascii=True)for s in names)+'};',
      'public static readonly int[] Prices=new int[]{'+','.join(str(v)for v in prices)+'};',
      'public static readonly string[] TileNames=new string[]{'+','.join('"'+o['name']+'"'for o in tiles)+'};',
      'public static readonly ulong[] TileProducts=new ulong[]{'+','.join(f'0x{o["keys"]["OBJD"]:016X}UL'for o in tiles)+'};',
      'public static ulong Model(int style,string piece){switch(style){']
    for s in range(len(styles)):
        lines.append('case '+str(s)+':switch(piece){'+''.join('case "'+p+'":return 0x'+f'{k:016X}'+'UL;'for(st,p),k in models.items()if st==s)+'}break;')
    lines+=['}throw new ArgumentException("Missing awning model: "+style+" "+piece);}','}}']
    p=B/'modules/shared/objects/awnings/scripts/AwningCatalog.cs';p.parent.mkdir(exist_ok=True);p.write_text('\n'.join(lines),encoding='utf8')
    result=dict(version=VERSION,resources=resources,additional_parts=objects,styles=styles,names=names,prices=prices,source_catalog_sha256=hashlib.sha256(text).hexdigest(),hidden_products=[o['keys']['OBJD']for o in existing],native_build_layout_overwritten=False,original_button=dict(tgi=list(entry[:3]),sha256=hashlib.sha256(raw).hexdigest(),size=atlas.size),in_game_tested=False)
    (O/'manifest.json').write_text(json.dumps(result,indent=2),encoding='utf8');print('Assets',len(resources),'parts',len(objects),'hidden',len(existing))
if __name__=='__main__':main()
