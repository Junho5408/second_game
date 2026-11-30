import itertools
from m import *
import c8 as c5
allm=dict(REF); allm.update(c5.cand)
G=grid(0.01)
refs={k:d4(cmask(apply(s),G)) for k,s in allm.items()}
nf={k:sum(1 for x in s if x[0]=="F") for k,s in allm.items()}
best={k:(0,None) for k in allm}
for src,seq in allm.items():
    fi=[i for i,x in enumerate(seq) if x[0]=="F"]
    for r in range(1,len(fi)+1):
        for drop in itertools.combinations(fi,r):
            sub=[x for i,x in enumerate(seq) if i not in drop]
            n=len(fi)-r
            if n==0: continue
            try: st=apply(sub)
            except Exception: continue
            mm=cmask(st,G)
            for t in allm:
                if n>=nf[t]: continue
                v=iou(mm,refs[t])
                if v>best[t][0]: best[t]=(v,(src,drop,n))
for t,(v,w) in best.items(): print(f"{t:10s} folds {nf[t]} best-shorter {v:.3f} {w} {'BAD' if v>=0.91 else ''}")
