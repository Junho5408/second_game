from m import *
from c1 import on, flapout, A, B
cand={}
cand["blintz"]=BL
k=0.12
cand["star"]=BL+[flapout((-1,1),k),flapout((1,1),k),flapout((1,-1),k),flapout((-1,-1),k)]
cand["ddakji"]=BL+[("F",(1,0),(0,0)),("F",(0,1),(0,0)),("F",(-1,0),(0,0)),("F",(0,-1),(0,0))]
cand["cup"]=T+[("F",A,(-0.17,-1)),("F",B,(-1,-0.17)),FL(on(C,A,0.42),on(C,B,0.42),C,1),FL(on(C,A,0.42),on(C,B,0.42),C,0,True)]
cand["fox"]=T+[FL(on(A,C,0.45),on(A,B,0.3),A),FL(on(B,C,0.45),on(B,A,0.3),B),FL(on(C,A,0.5),on(C,B,0.5),C)]
cand["sailboat"]=T+[FL(on(C,A,0.35),on(C,B,0.35),C,1)]
cand["hat"]=T+[FL(on(C,A,0.6),on(C,B,0.6),C)]
cand["icecream"]=KITE+[FL((0.2,0.8),(0.8,0.2),(1,1))]
cand["tie"]=KITE+[FL((-0.3,0.5),(0.5,-0.3),(1,1))]
cand["rocket"]=REF["plane"][:5]
cand["envelope"]=REF["plane"][:3]
cand["whale"]=KITE+[("F",(1,-1),(-1,1))]
cand["rabbit"]=T+[FL(on(A,C,0.2),on(A,B,0.55),A),FL(on(B,C,0.2),on(B,A,0.55),B)]
cand["pencil"]=H+[("F",(-1,-1),(-1,0)),("F",(1,0),(0.75,-0.25)),("F",(1,-0.5),(0.75,-0.25)),("F",(-1,0),(-0.8,0))]
q=on(C,(1,1),0.3)
cand["penguin"]=KITE+[FL((q[0]-0.3,q[1]+0.3),(q[0]+0.3,q[1]-0.3),C)]
cand["crown"]=H+[("F",(-1,-1),(-0.6,0.2)),("F",(1,-1),(0.6,0.2))]
cand["fish"]=D+[FL((0,-1),on(C,(0,0),0.5),C,2)]
