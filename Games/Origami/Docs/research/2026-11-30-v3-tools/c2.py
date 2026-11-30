from m import *
from c1 import on, flapout, A, B
cand={}
cand["strip"]=H+[("F",(-1,-1),(-1,0))]
cand["blintz"]=BL
k=0.12
cand["star"]=BL+[flapout((-1,1),k),flapout((1,1),k),flapout((1,-1),k),flapout((-1,-1),k)]
cand["ribbon"]=BL+[flapout((-1,1),k),flapout((1,1),k)]
p=-0.17
cand["cup"]=T+[("F",A,(p,-1)),("F",B,(-1,p)),FL(on(C,A,0.42),on(C,B,0.42),C,1),FL(on(C,A,0.42),on(C,B,0.42),C,0,True)]
cand["fox"]=T+[FL(on(A,C,0.45),on(A,B,0.3),A),FL(on(B,C,0.45),on(B,A,0.3),B),FL(on(C,A,0.5),on(C,B,0.5),C)]
cand["sailboat"]=T+[FL(on(C,A,0.35),on(C,B,0.35),C,1)]
cand["hat"]=T+[FL(on(C,A,0.6),on(C,B,0.6),C)]
cand["icecream"]=KITE+[FL((0.2,0.8),(0.8,0.2),(1,1))]
cand["tie"]=KITE+[FL((-0.25,0.55),(0.55,-0.25),(1,1)), FL(on(C,(1,1),0.12)[:1]+(-0.76,), (-0.76,-1+0.24*0), C)] if False else KITE+[FL((-0.3,0.5),(0.5,-0.3),(1,1))]
cand["rocket"]=REF["plane"][:5]
cand["envelope"]=REF["plane"][:3]
cand["whale"]=KITE+[("F",(1,-1),(-1,1))]
cand["bird"]=KITE+[("F",(1,-1),(-1,1)), FL((-0.55,-0.55+0.0),(-0.55+0.3,-0.55-0.3),C,0,True)]
cand["cat"]=T+[FL(on(C,A,0.45),on(C,B,0.45),C), FL(on(A,C,0.4),on(A,B,0.35),A), FL(on(B,C,0.4),on(B,A,0.35),B)]
cand["rabbit"]=T+[FL(on(A,C,0.2),on(A,B,0.55),A),FL(on(B,C,0.2),on(B,A,0.55),B)]
