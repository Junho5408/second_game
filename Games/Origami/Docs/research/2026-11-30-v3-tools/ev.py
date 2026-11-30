import sys, importlib
from m import *
mods=sys.argv[1:]
cand={}
for mn in mods: cand.update(importlib.import_module(mn).cand)
allm=dict(REF); allm.update(cand)
G=grid(0.01)
st={}; ms={}; bad=[]
for k,s in allm.items():
    try:
        st[k]=apply(s)
    except Exception as e:
        print("ERR",k,e); continue
    ms[k]=cmask(st[k],G)
ks=list(ms)
refs={k:d4(ms[k]) for k in ks}
for k in ks:
    print(f"{k:10s} area {ms[k].sum()*1e-4:.3f} pieces {len(st[k].f)}")
mx={}
for i,a in enumerate(ks):
    for b in ks[i+1:]:
        v=iou(ms[a],refs[b]); mx[(a,b)]=v
for (a,b),v in sorted(mx.items(),key=lambda x:-x[1])[:25]:
    print(f"{v:.3f} {a}-{b}")
