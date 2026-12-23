"""Original TS2 contact poses vs independently decoded TS3 CLIP skeletons.

This is a diagnostic projection of real rig data, not a TS3 screenshot.
"""
import json,math
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from animation_retarget import BASE,source_skeleton,target_skeleton,source_pose,rotate,COORDINATES,mapping,unit
from ts2_anim import decode
from clip_verify import read_clip
from s3py.helpers import FNV32

def main():
    folder=BASE/'local_ts3_trade_animations';m=json.loads((folder/'manifest.json').read_text())
    selected=[('a2a-cashRegister-ringUp-ringerLow-loopEnterItems1','Cajero: procesar artículo'),('a2a-cashRegister-ringUp-ringeeLow-transToGiveMoney','Cliente: pagar'),('a2o-clipboard-setPrice-loop1','Reposición: anotar')]
    target=target_skeleton();reverse={v:k for k,v in mapping().items()}
    chains=[['b__Pelvis__','b__Spine0__','b__Spine1__','b__Spine2__','b__Neck__','b__Head__']]
    for side in 'LR':
        chains+=[['b__Spine2__',f'b__{side}_Clavicle__',f'b__{side}_UpperArm__',f'b__{side}_Forearm__',f'b__{side}_Hand__'],['b__Pelvis__',f'b__{side}_Thigh__',f'b__{side}_Calf__',f'b__{side}_Foot__',f'b__{side}_Toe__']]
    font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',16);small=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',12)
    out=Image.new('RGB',(1320,960),'white');d=ImageDraw.Draw(out)
    for row,(name,title)in enumerate(selected):
        anim=decode((BASE/'research/register_port'/(name+'_anim.bin')).read_bytes());src=source_skeleton()
        record=next(c for c in m['clips']if c['source']==name and c.get('hand_goals_retargeted')and c['name'].startswith('a_'))
        packed=read_clip((folder/record['file']).read_bytes())
        for column,fraction in enumerate((.15,.5,.85)):
            time=anim['duration_ms']*fraction;sp,_=source_pose(src,anim,time);sw=src.world(sp)
            tp=target.bind();frame=min(packed['frames']-1,round(time*.03))
            for bone in target.names:
                p,q=tp[bone]
                for kind in (1,2):
                    keys=packed['curves'].get((FNV32.hash(bone),kind))
                    if keys:
                        value=min(keys,key=lambda k:abs(k[0]-frame))[1]
                        if kind==1:p=np.array(value)
                        else:q=unit(np.array(value))
                tp[bone]=(p,q)
            tw=target.world(tp);origin=(column*440+220,row*300+270)
            d.text((column*440+12,row*300+7),f'{title} · {time/1000:.2f}s',font=font,fill='#263d50')
            d.text((column*440+12,row*300+29),'Azul: TS2 · Verde: TS3 CLIP · Vista de perfil',font=small,fill='#263d50')
            d.line([(column*440+35,origin[1]),(column*440+405,origin[1])],fill='#dddddd')
            def project(p):return origin[0]+p[2]*115,origin[1]-p[1]*115
            for source,color in ((True,'#3379ac'),(False,'#00825b')):
                for chain in chains:
                    points=[rotate(COORDINATES,sw[reverse[n]][0])if source else tw[n][0]for n in chain if not source or n in reverse]
                    d.line([project(p)for p in points],fill=color,width=3)
                    for p in points:
                        x,y=project(p);d.ellipse((x-2,y-2,x+2,y+2),fill=color)
    d.text((12,925),'Proyección de poses originales y pistas TS3 empaquetadas. No verifica la mezcla ni la sincronización en el motor del juego.',font=font,fill='#263d50')
    path=BASE/'build/trade_motion_preview.png';out.save(path);print(path)

if __name__=='__main__':main()
