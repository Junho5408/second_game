from m import *
from c1 import on, A, B
import c5
cand=dict(c5.cand); del cand["bat"]
cand["cup"]=T+[("F",A,(-0.17,-1)),("F",B,(-1,-0.17)),FL(on(C,A,0.42),on(C,B,0.42),C)]
cand["sailboat"]=T+[FL(on(C,A,0.8),on(C,B,0.8),C,1)]
pl=REF["plane"]
cand["rocket"]=[pl[0],pl[2],pl[3],pl[4]]
cand["pencil"]=H+[("F",(-1,-1),(-1,0)),("F",(1,0),(0.75,-0.25)),("F",(1,-0.5),(0.75,-0.25))]
cand["fish"]=[("F",(-1,1),C),("F",(1,-1),C),FL((-0.35-0.5,-0.35+0.5),(-0.35+0.5,-0.35-0.5),C,2)]
cand["cat"]=T+[FL(on(C,A,0.5),on(C,B,0.5),C), FL(on(A,C,0.3),on(A,B,0.2),A), FL(on(B,C,0.3),on(B,A,0.2),B)]
