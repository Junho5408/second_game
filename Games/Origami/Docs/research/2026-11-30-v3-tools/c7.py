from m import *
from c1 import on, A, B
import c6
cand=dict(c6.cand)
cand["sailboat"]=T+[FL(on(C,A,0.68),on(C,B,0.68),C,1)]
cand["pencil"]=H+[("C",(-1,-1),(-1,0)),("F",(1,0),(0.5,-0.5)),("F",(1,-1),(0.5,-0.5)),("F",(-1,0),(-0.75,0))]
cand["cat"]=T+[FL(on(C,A,0.3),on(C,B,0.3),C,0,True), FL(on(A,C,0.3),on(A,B,0.18),A), FL(on(B,C,0.3),on(B,A,0.18),B)]
cand["pencil"]=H+[("F",(1,0),(0.5,-0.5)),("F",(1,-1),(0.5,-0.5)),("F",(-1,0),(-0.4,0),False,0)]
