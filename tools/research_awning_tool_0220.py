"""Read the installed TS2 tool definitions and inspect original modular geometry."""
from pathlib import Path
import sys,json,hashlib,shutil,re,copy
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
O=Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0');O.mkdir(exist_ok=True)
from build_commercial_objects import subsets,original,clothing,rotate,np
PIECES=['QCross','QExt','QT','QCap','HCross','HExt','HT','HCap','HCorner','Tile','Pole','HCapPole']
def geometry(style,piece):
    stem=style+piece;source=clothing.SourceRig(original(stem+'_cres')) if hasattr(clothing,'SourceRig') else None
    # make_rig supplies the same source rig used by the shipped exporter.
    source,*_=clothing.make_rig('AwningResearch',original(stem+'_cres'))
    world=source.world(source.bind());p,q=world.get('root_rot',world[source.names[0]])
    groups=subsets(stem+'_tslocator_gmdc','root_rot')
    for g in groups:g['vertices']=[list(rotate(q,np.array(v))+p)for v in g['vertices']]
    return groups
def main():
    from PIL import Image,ImageDraw
    src=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP3/TSData/Res/Catalog/Scripts/awnings.txt')
    shutil.copyfile(src,O/'TS2_awnings.txt')
    image=Image.new('RGB',(1280,960),'white');draw=ImageDraw.Draw(image);report=[]
    for n,part in enumerate(PIECES):
        ox=(n%4)*320+160;oy=(n//4)*320+170
        groups=geometry('awningSlantBlue',part)
        faces=[];colors=[];allv=[]
        for g in groups:
            v=np.array(g['vertices']);allv.extend(v)
            for f in g['faces']:faces.append([(v[i,0],-v[i,1])for i in f]);colors.append(float(np.mean([v[i,2]for i in f])))
        for f,c in sorted(zip(faces,colors),key=lambda x:x[1]):
            h=max(0,min(1,(c-1.6)/.95));draw.polygon([(ox+x*245,oy-y*245)for x,y in f],fill=(int(240*h),int(210*h),int(180*(1-h))),outline='#444444')
        draw.text((ox-120,oy-155),part,fill='black');draw.line((ox-125,oy,ox+125,oy),fill='red');draw.line((ox,oy-125,ox,oy+125),fill='red');v=np.array(allv)
        report.append(dict(piece=part,min=v.min(axis=0).tolist(),max=v.max(axis=0).tolist()))
    image.save(O/'TS2_topology.png')
    (O/'original_geometry.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print(json.dumps(report,indent=2))
if __name__=='__main__':main()
