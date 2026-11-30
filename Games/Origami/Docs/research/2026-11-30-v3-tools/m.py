import math, sys, itertools
import bc
from bc import REF, apply, grid, cmask, d4, iou, _refl_ab, _area
C=(-1,-1)
def FL(a,b,g,layers=0,mt=False):
    d=_refl_ab(g,a,b); return ("F",g,(round(d[0],6),round(d[1],6)),mt,layers)
def CL(a,b,g):
    d=_refl_ab(g,a,b); return ("C",g,(round(d[0],6),round(d[1],6)))
def P(ang,o=C,r=1.0): return (o[0]+r*math.cos(math.radians(ang)), o[1]+r*math.sin(math.radians(ang)))
T=[("F",(1,1),C)]
H=[("F",(-1,1),(-1,-1))]
D=T+[("F",(-1,1),C),("F",(1,-1),C)]
KITE=[("C",(1,-1),(-1,1)), FL(C,P(67.5),(-1,1)), FL(C,P(22.5),(1,-1))]
BL=[("F",(-1,-1),(0,0)),("F",(1,-1),(0,0)),("F",(1,1),(0,0)),("F",(-1,1),(0,0))]
M=dict(REF)
