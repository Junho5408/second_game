from m import *
from c1 import on
import c7, math
cand=dict(c7.cand)
TR=(1,1)
def ray(o,ang,r=1): return (o[0]+r*math.cos(math.radians(ang)), o[1]+r*math.sin(math.radians(ang)))
DK=KITE+[FL(TR,ray(TR,247.5),(1,-0.171573)), FL(TR,ray(TR,202.5),(-0.171573,1))]
cand["diamondk"]=DK
half=DK+[("F",(1,-1),(-1,1),True)]
cand["dragon"]=half+[FL((-0.55,-0.55),(-0.55+0.3,-0.55-0.3),C,0,True), FL((0.55,0.55),(0.55+0.3,0.55-0.3),TR,0,False)]
del cand["diamondk"]
