import sys; sys.path.insert(0,'AgentScripts/mercenary')
import segment as S, numpy as np, colorsys
f=S.segment()
def hsv(a):
    a=a.astype(float)/255; mx=a.max(-1); mn=a.min(-1); d=mx-mn+1e-9
    r,g,b=a[...,0],a[...,1],a[...,2]
    h=np.where(mx==r,((g-b)/d)%6,np.where(mx==g,(b-r)/d+2,(r-g)/d+4))*60
    return h,d/(mx+1e-9),mx
for k,v in f.items():
    out=[]
    for im in v:
        a=np.array(im); al=a[...,3]>0
        ys=np.nonzero(al.any(1))[0]; top=ys.min()
        h,s,vv=hsv(a[...,:3])
        hair=al&(s>0.25)&(vv>0.12)&(vv<0.75)&((h<45)|(h>340))
        rows=np.nonzero(hair[:,:].sum(1)>=3)[0]
        t=rows.min() if len(rows) else top
        reg=hair.copy(); reg[t+30:]=False
        if reg.sum()<20: out.append('--'); continue
        hh=np.where(h[reg]>340,h[reg]-360,h[reg])
        out.append(f"{hh.mean():.0f}/{s[reg].mean():.2f}/{vv[reg].mean():.2f}")
    print(k,out)
