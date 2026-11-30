from m import *
import c8 as c7
allm=dict(REF); allm.update(c7.cand)
G=grid(0.01)
ms={k:cmask(apply(s),G) for k,s in allm.items()}
R={k:d4(v) for k,v in ms.items()}
for a in allm:
    o=[(iou(ms[a],R[b]),b) for b in allm if b!=a]; v,b=max(o)
    s=allm[a]
    print(f"{a:10s} F{sum(1 for x in s if x[0]=='F')} C{sum(1 for x in s if x[0]=='C')} topN{sum(1 for x in s if x[0]=='F' and len(x)>4 and x[4])} mt{sum(1 for x in s if x[0]=='F' and len(x)>3 and x[3])} area {ms[a].sum()*1e-4:.2f} nearest {b} {v:.3f}")
import itertools
print("max", max(iou(ms[a],R[b]) for a,b in itertools.combinations(allm,2)), "pairs", len(list(itertools.combinations(allm,2))))
