"""Diagnostic skeleton/accessory renders; these are not game screenshots."""
import json,sys
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from animation_retarget import *
from build_business_animations import make_clip,slot_deltas

CHAINS=[['b__ROOT_bind__','b__Pelvis__','b__Spine0__','b__Spine1__','b__Spine2__','b__Neck__','b__Head__']]
for side in 'LR':
    CHAINS += [[f'b__Spine2__',f'b__{side}_Clavicle__',f'b__{side}_UpperArm__',f'b__{side}_Forearm__',f'b__{side}_Hand__'],
               ['b__Pelvis__',f'b__{side}_Thigh__',f'b__{side}_Calf__',f'b__{side}_Foot__',f'b__{side}_Toe__']]

def font(size):return ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',size)
def render(draw,points,chains,origin,side=False,mesh=None,label='',color='#406c9b'):
    def screen(v):return (origin[0]+v[2 if side else 0]*240,origin[1]-v[1]*240)
    for y in range(5):
        h=y*.5;draw.line([(origin[0]-145,origin[1]-h*240),(origin[0]+145,origin[1]-h*240)],fill='#e4e8ef')
    if mesh:
        faces=[]
        for vertices,indices in mesh:
            for f in indices:
                verts=[vertices[i] for i in f];depth=np.mean([v[0 if side else 2] for v in verts]);faces.append((depth,verts))
        for _,verts in sorted(faces,key=lambda a:a[0]):
            draw.polygon([screen(v) for v in verts],fill='#c3a577',outline='#836f52')
    for chain in chains:
        valid=[n for n in chain if n in points]
        for a,b in zip(valid,valid[1:]):draw.line([screen(points[a]),screen(points[b])],fill=color,width=4)
        for n in valid:
            x,y=screen(points[n]);draw.ellipse((x-3,y-3,x+3,y+3),fill=color)
    draw.text((origin[0]-125,55),label,font=font(18),fill='#283e54')

def main():
    out=BASE/'build/animation_previews';out.mkdir(exist_ok=True)
    source,target=source_skeleton(),target_skeleton();anim=decode((RESEARCH/'a2o-shppingBag-carry_anim.bin').read_bytes())
    sp,_=source_pose(source,anim,0,False);tp,_=retarget(source,target,sp,True,False)
    sw,tw=source.world(sp),target.world(tp)
    reverse={v:k for k,v in mapping().items()};source_chains=[[reverse[n]for n in chain if n in reverse]for chain in CHAINS]
    sourcepoints={n:rotate(COORDINATES,p)for n,(p,q)in sw.items()};targetpoints={n:p for n,(p,q)in tw.items()}
    groups=json.loads((BASE/'local_ts3_customer_bags/Carry.json').read_text());transform=json.loads((BASE/'local_ts3_animations/bag_hand_transform.json').read_text())
    d=np.array(transform['mesh_axes_rotation']);q=np.array(transform['rotation']);p=np.array(transform['position']);smesh=[];tmesh=[]
    for group in groups:
        local=[rotate(d,v)for v in group['vertices']]
        delta=slot_deltas('a')['b__R_Hand_slot']
        tmesh.append(([tw['b__R_Hand__'][0]+rotate(tw['b__R_Hand__'][1],delta[0]+rotate(delta[1],v))for v in local],group['faces']))
        original=[rotate(inverse(d),rotate(inverse(q),v-p))for v in local]
        smesh.append(([rotate(COORDINATES,sw['r_hand_grip'][0]+rotate(sw['r_hand_grip'][1],np.array([0,.01953125,0])+rotate(euler([90,-90,0]),v)))for v in original],group['faces']))
    image=Image.new('RGB',(1280,630),'#fafbfd');draw=ImageDraw.Draw(image)
    draw.text((25,15),'Bolsa original: comparación geométrica TS2 → TS3',font=font(23),fill='#182f46')
    for side,origin in [(False,180),(True,500)]:render(draw,sourcepoints,source_chains,(origin,550),side,smesh,'TS2 · '+('perfil'if side else'frente'))
    for side,origin in [(False,820),(True,1140)]:render(draw,targetpoints,CHAINS,(origin,550),side,tmesh,'TS3 · '+('perfil'if side else'frente'),color='#00735c')
    draw.text((25,590),'Esqueletos y malla reales. Prueba fuera del juego; la figura TS3 mantiene el brazo libre en su pose de referencia.',font=font(16),fill='#3b5063')
    image.save(out/'Bolsa_TS2_TS3.png')
    if '--carry-only'in sys.argv:
        print('Updated carry render with actual normal CAS hand-slot offset');return
    report=[]
    for filename in ['a2a-soc-sell-basic-accept-seller_anim','a-buyObject-low_anim','a2a-cashRegister-ringUp-ringeeHigh-start_anim']:
        anim=decode((RESEARCH/(filename+'.bin')).read_bytes());count=round(anim['duration_ms']*.03)+1;poses=[];deferred=set();gif=[]
        for frame in range(count):
            time=min(anim['duration_ms'],frame*1000/30);sp,ik=source_pose(source,anim,time);tp,feet=retarget(source,target,sp)
            for i in ik:
                if 'deferred'in i:deferred.add(i['deferred'])
            # Only mapped bones and TS3 extra distal fingers, not all 257 helpers.
            names=set(mapping().values())
            for side in 'LR':
                names.update(f'b__{side}_{finger}{i}__'for finger in ['Ring','Mid','Pinky','Index']for i in range(3))
            poses.append({n:tp[n]for n in target.names if n in names})
            if frame%3==0:
                im=Image.new('RGB',(680,600),'#fafbfd');draw=ImageDraw.Draw(im)
                draw.text((15,15),'PROTOTIPO · interpolación pendiente de validar',font=font(18),fill='#9d4b16')
                sw,tw=source.world(sp),target.world(tp)
                render(draw,{n:rotate(COORDINATES,p)for n,(p,q)in sw.items()},source_chains,(170,540),False,label='TS2 · IK de pies')
                render(draw,{n:p for n,(p,q)in tw.items()},CHAINS,(510,540),False,label='TS3 · retarget',color='#00735c')
                draw.text((15,570),f'{filename} · {time/1000:.2f}s',font=font(12),fill='#3b5063');gif.append(im)
        name='a_elanvrOFB_prototype_'+filename.split('_anim')[0].replace('-','_')
        instance,raw=make_clip(name,target,poses);(out/(filename+'.clip')).write_bytes(raw)
        gif[0].save(out/(filename+'.gif'),save_all=True,append_images=gif[1:],duration=100,loop=0)
        gif[len(gif)//2].save(out/(filename+'.png'))
        report.append(dict(source=filename,duration_ms=anim['duration_ms'],frames=count,instance=f'{instance:016X}',deferred=sorted(deferred),events=anim['events'],activated=False))
    (out/'prototypes.json').write_text(json.dumps(report,indent=2))
    print('1 static render, 3 diagnostic GIFs, 3 non-production CLIPs')

if __name__=='__main__':main()
