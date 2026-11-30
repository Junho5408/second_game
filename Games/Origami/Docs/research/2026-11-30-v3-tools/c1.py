from m import *
def on(a,b,t): return (a[0]+(b[0]-a[0])*t, a[1]+(b[1]-a[1])*t)
A=(-1,1); B=(1,-1)
# star: blintz then flaps out (top 1 layer) — each tip at center pushed beyond its edge
def flapout(corner, k):  # corner flap tip at (0,0); fold line parallel to its outer edge at fraction k from edge toward center
    e1=(corner[0],0); e2=(0,corner[1])
    a=on(e1,(0,0),k); b=on(e2,(0,0),k)
    return FL(a,b,(0,0),1)
cand={}
cand["strip"]=H+[("F",(-1,-1),(-1,0))]
cand["blintz"]=BL
cand["star"]=BL+[flapout((-1,1),0.35),flapout((1,1),0.35),flapout((1,-1),0.35),flapout((-1,-1),0.35)]
cand["windmill2"]=BL+[flapout((-1,1),0.35),flapout((1,-1),0.35)]
p=-0.17
cand["cup"]=T+[("F",A,(p,-1)),("F",B,(-1,p)),FL(on(C,A,0.42),on(C,B,0.42),C,1),FL(on(C,A,0.42),on(C,B,0.42),C,0,True)]
# fox: ears up beyond hypotenuse
def ear(cor, legpt, hyppt): return FL(legpt,hyppt,cor)
cand["fox"]=T+[FL(on(A,C,0.45),on(A,B,0.3),A),FL(on(B,C,0.45),on(B,A,0.3),B),FL(on(C,A,0.5),on(C,B,0.5),C)]
cand["sailboat"]=T+[FL(on(C,A,0.35),on(C,B,0.35),C,1)]
cand["icecream"]=KITE+[FL((0.2,0.2+0.6),(0.2+0.6,0.2),(1,1))]
cand["kite"]=KITE
cand["rocket"]=REF["plane"][:5]
cand["whale"]=KITE+[("F",(1,-1),(-1,1)) ]
cand["cat"]=T+[FL(on(A,C,0.55),on(A,B,0.25),A),FL(on(B,C,0.55),on(B,A,0.25),B)]
