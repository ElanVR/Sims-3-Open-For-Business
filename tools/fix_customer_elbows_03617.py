"""0.36.17: restaurant customer elbows out of the torso.

0.36.16 made every forearm a pure TS3 hinge but kept the TS2 elbow positions.
In the podium menu clips the TS2 elbow sits in front of the belly midline, so
the TS3 upper arm (thicker torso than TS2) passes through the body: skinned
with the native TS3 body meshes, arm vertices end up 18-52 mm inside the torso
cross-section. Native clips that hold something in front of the body
(a2o_book_readBook_standing_loopRead_x, a2o_glassBar_drink_chairDining_x,
a2o_trashPile_carry_x) have 0 mm: the elbows hang at the sides of the torso.

Fix, per frame and per arm: swivel the elbow about the shoulder-wrist axis
(rotate the upper arm by psi about unit(W-S); the forearm rides along, so its
local stays a pure hinge and the wrist does not move) by the smallest psi that
puts every arm vertex outside the torso of the native female, male (adult) or
child body mesh; the hand is re-expressed so its world orientation (the menu,
the glass) is unchanged. psi is smoothed in time with the clip endpoints kept
at their per-pose value, so clips that chain (begin/loop/end) still meet.
Twist helpers (0.36.15 rule) are rebuilt afterwards.

usage: fix_customer_elbows_03617.py INDIR OUTDIR
"""
import sys,io,json,math,hashlib
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
import fix_customer_limbs_03616 as base
from fix_customer_limbs_03616 import RIG,age_of,aa,write,frames,contract
from animation_retarget import multiply,inverse,unit,rotate
from clip_verify import read_clip
from restore_hand_orientation_0369 import local
import twist_helpers_03615 as twist
import preview_restaurant_models_0367 as pm
KINDS={'a':('adult','staff'),'c':('child',)}
def kinds(name,age):
    # The male chef jacket's skirt covers the lap: native seated clips read 23-28 mm 'inside' it,
    # so seated clips are measured on the female body only (native seated clips: 0 mm on it).
    return KINDS[age] if 'podium' in name or age=='c' else ('adult',)
ARM=('UpperArm','Forearm','Wrist','ShoulderTwist','Elbow')
TORSO=('Spine','Pelvis','Neck')
def qmat(q):
    x,y,z,w=q;return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
_mesh={}
def mesh(kind,age):
    """per outfit part: positions, (bone name per slot), weights, slots; masks: torso, arm L/R."""
    if (kind,age) in _mesh:return _mesh[(kind,age)]
    names,bw=pm.bind_inverse(age);parts=[]
    for m in pm.outfit(kind):
        slots=[names.get(h) for h in m['bone_hashes']];P=np.array(m['positions'],float);Wt=np.array(m['weights'],float);Bn=np.array(m['bones'])
        wt=np.zeros(len(P));wa={'L':np.zeros(len(P)),'R':np.zeros(len(P))}
        for i,n in enumerate(slots):
            if not n:continue
            w=(Wt*(Bn==i)).sum(1)
            if any(k in n for k in ARM):wa['L' if '_L_' in n else 'R']+=w
            elif any(k in n for k in TORSO) or n=='b__ROOT_bind__':wt+=w
        parts.append(dict(P=P,W=Wt,B=Bn,slots=slots,torso=wt>0.9,arm={s:wa[s]>0.6 for s in 'LR'}))
    _mesh[(kind,age)]=(parts,bw);return _mesh[(kind,age)]
def skin_np(kind,age,tw):
    parts,bw=mesh(kind,age);out=[]
    for p in parts:
        X=np.zeros_like(p['P'])
        for i,n in enumerate(p['slots']):
            if not n:continue
            w=(p['W']*(p['B']==i)).sum(1);sel=w>0
            if not sel.any():continue
            bp,bq=np.array(bw[n][0],float),np.array(bw[n][1],float);pp,pq=np.array(tw[n][0],float),np.array(tw[n][1],float)
            M=qmat(unit(multiply(pq,np.array([-bq[0],-bq[1],-bq[2],bq[3]]))))
            X[sel]+=((p['P'][sel]-bp)@M.T+pp)*w[sel,None]
        out.append(X)
    return out,parts
def hull(pts):
    pts=sorted(set(map(tuple,np.round(pts,4))))
    if len(pts)<3:return None
    def cr(o,a,b):return (a[0]-o[0])*(b[1]-o[1])-(a[1]-o[1])*(b[0]-o[0])
    lo=[];up=[]
    for q in pts:
        while len(lo)>=2 and cr(lo[-2],lo[-1],q)<=0:lo.pop()
        lo.append(q)
    for q in reversed(pts):
        while len(up)>=2 and cr(up[-2],up[-1],q)<=0:up.pop()
        up.append(q)
    h=np.array(lo[:-1]+up[:-1]);
    if len(h)<3:return None
    e=np.roll(h,-1,0)-h;n=np.stack([e[:,1],-e[:,0]],1);n/=np.linalg.norm(n,axis=1)[:,None]
    return h,n
SL=0.02
def torso_slices(V,ymin):
    """{slice index: (hull points, outward normals)} of torso vertices V (all kinds merged)."""
    out={}
    k=np.floor(V[:,1]/SL).astype(int)
    for i in np.unique(k):
        if (i+1)*SL<ymin:continue
        sel=np.abs(V[:,1]-(i+.5)*SL)<SL  # 2-slice window
        h=hull(V[sel][:,[0,2]]) if sel.sum()>=6 else None
        if h is not None:out[i]=h
    return out
def depth(sl,A):
    """max penetration (m) of points A (N,3) into the torso slices; 0 if outside."""
    k=np.floor(A[:,1]/SL).astype(int);d=0.
    for i in np.unique(k):
        if i not in sl:continue
        h,n=sl[i];Q=A[k==i][:,[0,2]]
        dist=-((Q[:,None,:]-h[None,:,:])*n[None,:,:]).sum(2)   # >0 inside each edge (ccw hull)
        ins=dist.min(1);d=max(d,float(ins.max()))
    return d
# Native elbow pole (unit offset of the elbow from the shoulder-wrist line, body frame out/up/fwd),
# mean of 20 native TS3 clips (book reading standing, glass/idle seated, carry; adult and child):
# out +0.2..+0.8, up -0.2..-0.7, fwd -0.2..-0.9. The TS2 podium clips have out -0.25..-0.99 (elbow bent into the belly).
POLE=np.array([0.42,-0.43,-0.78]);POLE=POLE/np.linalg.norm(POLE)
def body_axes(w):
    lat=np.array(w['b__L_UpperArm__'][0],float)-np.array(w['b__R_UpperArm__'][0],float);lat[1]=0;lat/=np.linalg.norm(lat)
    up=np.array([0,1.,0]);return lat,up,np.cross(lat,up)
def arm_geo(w,s):
    P=lambda b:np.array(w[b][0],float);S,E,Wr=P('b__%s_UpperArm__'%s),P('b__%s_Forearm__'%s),P('b__%s_Hand__'%s)
    k=unit(Wr-S);o=(E-S)-np.dot(E-S,k)*k
    flex=180-math.degrees(math.acos(float(np.clip(np.dot(S-E,Wr-E)/np.linalg.norm(S-E)/np.linalg.norm(Wr-E),-1,1))))
    lat,up,fwd=body_axes(w);out=lat if s=='L' else -lat
    return S,E,Wr,k,o,flex,out,up,fwd
def pole_psi(w,s):
    """signed swivel (deg, about k) taking the elbow offset onto the native pole; weight fades for near-straight arms."""
    S,E,Wr,k,o,flex,out,up,fwd=arm_geo(w,s);t=POLE[0]*out+POLE[1]*up+POLE[2]*fwd;tp=t-np.dot(t,k)*k
    if np.linalg.norm(o)<1e-4 or np.linalg.norm(tp)<1e-4:return 0.,0.,0.
    o=unit(o);tp=unit(tp);psi=math.degrees(math.atan2(float(np.dot(k,np.cross(o,tp))),float(np.dot(o,tp))))
    return psi,float(np.clip((flex-10)/20,0,1)),float(np.dot(o,out))
TOL=0.003
def rot_about(k,psi):return qmat(aa(k,psi))
def solve_frame(sk,l,age,prev=None,kk=None):
    w=sk.world(l);ymin=float(w['b__Pelvis__'][0][1])
    tv=[];arms={'L':[],'R':[]}
    for kind in (kk or KINDS[age]):
        X,parts=skin_np(kind,age,w)
        for x,p in zip(X,parts):
            tv.append(x[p['torso']])
            for s in 'LR':arms[s].append(x[p['arm'][s]&(x[:,1]>ymin)])
    sl=torso_slices(np.vstack(tv),ymin);res={}
    for s in 'LR':
        S,E,Wr,k,o,flex,out,up,fwd=arm_geo(w,s);A=np.vstack(arms[s])-S
        d0=depth(sl,A+S);psi0,wgt,out0=pole_psi(w,s)
        if prev is not None:psi0+=360*round((prev[s]-psi0)/360)   # continuous in time
        cand=psi0*wgt;d=depth(sl,A@rot_about(k,cand).T+S)
        if d>TOL:
            best=None
            for delta in sorted(np.arange(-60,61,3.0),key=abs):
                dd=depth(sl,A@rot_about(k,cand+delta).T+S)
                if dd<=TOL:best=(cand+delta,dd);break
                if best is None or dd<best[1]-1e-4:best=(cand+delta,dd)
            cand,d=best
        res[s]=(cand,d0,d,out0,flex)
    return res
def smooth(x,sig=2.0,keep=4):
    n=len(x)
    if n<3:return np.array(x,float)
    r=int(3*sig);k=np.exp(-0.5*(np.arange(-r,r+1)/sig)**2);k/=k.sum()
    pad=np.concatenate([[x[0]]*r,x,[x[-1]]*r]);g=np.convolve(pad,k,'valid')
    for i in range(min(keep,n//2)):   # endpoints exactly at their per-pose value (clips that chain still meet)
        t=i/keep;g[i]=x[0]*(1-t)+g[i]*t;g[n-1-i]=x[-1]*(1-t)+g[n-1-i]*t
    return g
def analyze(raw,age,step=2,kk=None):
    sk=RIG[age];c=read_clip(raw);n=frames(raw);L=[local(sk,c,f) for f in range(n)]
    keyf=sorted(set(list(range(0,n,step))+[n-1]));req={'L':{},'R':{}};prev=None
    stat={s:dict(depth_before_mm=0.,depth_after_mm=0.,psi_max=0.,pole_out_before=1.,bent=False,needed=False) for s in 'LR'}
    for f in keyf:
        r=solve_frame(sk,L[f],age,prev,kk);prev={s:r[s][0] for s in 'LR'}
        for s in 'LR':
            psi,d0,d,out0,flex=r[s];req[s][f]=psi;st=stat[s]
            st['depth_before_mm']=max(st['depth_before_mm'],d0*1000);st['depth_after_mm']=max(st['depth_after_mm'],d*1000)
            if flex>15:st['pole_out_before']=min(st['pole_out_before'],out0);st['bent']=True
    # a straight arm cannot be swivelled (adult glass breathe: arm hanging by the seat)
    for s in 'LR':stat[s]['needed']=bool(stat[s]['bent'] and (stat[s]['depth_before_mm']>5 or stat[s]['pole_out_before']<0.1))
    return dict(L=L,n=n,keyf=keyf,req=req,stat=stat)
def ramp(n,zero_start,zero_end,m=12):
    r=np.ones(n)
    for i in range(min(m,n)):
        t=i/m;v=t*t*(3-2*t)
        if zero_start:r[i]=min(r[i],v)
        if zero_end:r[n-1-i]=min(r[n-1-i],v)
    return r
def apply(raw,age,an,zero_start=False,zero_end=False):
    sk=RIG[age];L,n,keyf,req,stat=an['L'],an['n'],an['keyf'],an['req'],an['stat']
    if not any(stat[s]['needed'] for s in 'LR'):return raw,False
    rots={};rp=ramp(n,zero_start,zero_end)
    for s in 'LR':
        if not stat[s]['needed']:continue
        x=np.interp(np.arange(n),keyf,[req[s][f] for f in keyf]);psi=smooth(x)*rp;stat[s]['psi_max']=float(np.abs(psi).max())
        U,F,H='b__%s_UpperArm__'%s,'b__%s_Forearm__'%s,'b__%s_Hand__'%s;parent=sk.bones[U]['parent'];rots[U],rots[H]=[],[]
        for f in range(n):
            l=L[f];w=sk.world(l);S,Wr=np.array(w[U][0],float),np.array(w[H][0],float);Qp,Qu,Qh=(np.array(w[b][1],float) for b in (parent,U,H))
            Qu2=unit(multiply(aa(unit(Wr-S),psi[f]),Qu));lU=unit(multiply(inverse(Qp),Qu2));lF=np.array(l[F][1],float)
            lH=unit(multiply(inverse(multiply(Qu2,lF)),Qh));rots[U].append(lU);rots[H].append(lH)
    return write(raw,rots),True
# Chains: which ends of a clip meet another clip of its family (graph order: pullout->loop->putaway,
# begin->loop->end, glass start->loop01/loop02/breathe->stop). The swivel is a function of the pose,
# so two changed clips meet exactly; a changed clip next to an unchanged one ramps to 0 at that end.
FAMILIES=[('restaurantMenu_',{'pullout':(False,True),'loop':(True,True),'putawayReversed':(True,False)}),
          ('podium_browse_menu_general_',{'begin':(False,True),'loop':(True,True),'end':(True,False)}),
          ('glasswareBlueGlass_drinkDN_',{'start':(False,True),'loop01':(True,True),'loop02':(True,True),'breathe':(True,True),'stop':(True,False)})]
def family(name):
    for pre,parts in FAMILIES:
        if pre in name:
            head,rest=name.split(pre,1);part,variant=rest.split('_',1)
            return (head,pre,variant),part,parts[part]
    return None,None,(False,False)
def check(raw_old,raw_new,age):
    """wrist/hand world drift and forearm local unchanged."""
    sk=RIG[age];a=read_clip(raw_old);b=read_clip(raw_new);n=frames(raw_old);dp=dq=df=0
    for f in range(n):
        la,lb=local(sk,a,f),local(sk,b,f);wa,wb=sk.world(la),sk.world(lb)
        for s in 'LR':
            H='b__%s_Hand__'%s;F='b__%s_Forearm__'%s
            dp=max(dp,np.linalg.norm(np.array(wa[H][0])-np.array(wb[H][0]))*1000)
            dq=max(dq,2*math.degrees(math.acos(min(1,abs(float(np.dot(unit(np.array(wa[H][1])),unit(np.array(wb[H][1])))))))))
            df=max(df,2*math.degrees(math.acos(min(1,abs(float(np.dot(unit(np.array(la[F][1])),unit(np.array(lb[F][1])))))))))
    return dict(wrist_mm=round(dp,2),hand_deg=round(dq,2),forearm_local_deg=round(df,2))
if __name__=='__main__':
    src,out=Path(sys.argv[1]),Path(sys.argv[2]);out.mkdir(parents=True,exist_ok=True)
    only=sys.argv[3] if len(sys.argv)>3 else None
    prior={r['name']:r for r in json.loads((src/'twist_helpers.json').read_text(encoding='utf8'))}
    clips=[p for p in sorted(src.glob('*.clip')) if not only or only in p.stem];an={}
    for p in clips:
        name=p.stem;age=age_of(p.name);an[name]=analyze(p.read_bytes(),age,kk=kinds(name,age))
        print('analyzed',name,flush=True)
    needed=lambda nm:any(an[nm]['stat'][s]['needed'] for s in 'LR')
    fams={}
    for nm in an:
        k,part,_=family(nm)
        if k:fams.setdefault(k,[]).append(nm)
    rows=[]
    for p in clips:
        name=p.stem;age=age_of(p.name);raw=p.read_bytes();k,part,(s_in,e_in)=family(name)
        whole=k is not None and all(needed(m) for m in fams[k]) and len(fams[k])==len(dict(FAMILIES)[k[1]])
        zs=bool(s_in and not whole);ze=bool(e_in and not whole)
        new,changed=apply(raw,age,an[name],zs,ze);st=an[name]['stat'];steps=list(prior[name]['steps'])
        if changed:
            new,tw=twist.apply(new,age);steps+=['elbow_pole_swivel'+('_ramped' if zs or ze else ''),'twist_helpers'];ck=check(raw,new,age)
            assert ck['wrist_mm']<1 and ck['hand_deg']<0.5 and ck['forearm_local_deg']<0.05,(name,ck)
        else:tw=dict(frames=prior[name]['frames'],twist=prior[name]['twist'],added_tracks=[]);ck=None
        assert contract(new)==contract(raw),('event/actor/frames contract',name)
        (out/p.name).write_bytes(new)
        rows.append(dict(prior[name],name=name,source=str(p),source_sha256=hashlib.sha256(raw).hexdigest(),sha256=hashlib.sha256(new).hexdigest(),steps=steps,swivel=st,swivel_ramp=[zs,ze],swivel_check=ck,twist=tw['twist']))
        print('%-50s %s ramp%s %s'%(name.replace('elanvrOFB_','')[:50],'  '.join('%s pen %3.0f->%3.0fmm pole-out %+.2f psi %4.0f'%(s,st[s]['depth_before_mm'],st[s]['depth_after_mm'],st[s]['pole_out_before'],st[s]['psi_max']) for s in 'LR'),'SE' if zs and ze else 'S' if zs else 'E' if ze else '-',ck or 'unchanged'),flush=True)
    (out/'twist_helpers.json').write_text(json.dumps(rows,indent=1)+chr(10),encoding='utf8')
