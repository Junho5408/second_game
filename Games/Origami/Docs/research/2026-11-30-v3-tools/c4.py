from m import *
from c1 import on, flapout, A, B
import c3
cand=dict(c3.cand); del cand["ddakji"]
cand["fish"]=D+[FL(on(C,(0,0),0.35)[:1]+(-1+0.35*1+0.5,),(0,0),C,2)] if False else D+[FL((-0.35-0.5,-0.35+0.5),(-0.35+0.5,-0.35-0.5),C,2)]
BL2=[("F",(-1,-1),(0,0)),("F",(1,1),(0,0)),("F",(1,-1),(0,0)),("F",(-1,1),(0,0))]
cand["butterfly"]=BL2+[flapout((-1,1),0.12),flapout((1,-1),0.12)]
cand["bird"]=KITE+[("F",(1,-1),(-1,1)), FL((-0.45,-0.45),(-0.45+0.3,-0.45-0.3),C,0,True)]
cand["cat"]=T+[FL(on(C,A,0.5),on(C,B,0.5),C), FL(on(A,C,0.25),on(A,B,0.25),A), FL(on(B,C,0.25),on(B,A,0.25),B)]
