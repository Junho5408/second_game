import sys
BOOKS=[(0,[6,8,5,5]),(30,[10,9,11,12]),(70,[15,16,17,18]),(130,[20,22,24,28]),(200,[26,28,30,34]),(280,[30,36,44,52])]
POP=[0,1,0,2,1,3,2,4,3,5,4,5]
SAT=[100,60,30]
Q={3:50,6:130,9:220,12:340}
SHEETS=6
PROF={'careful':(1.31,0.5,0.9),'median':(1.03,1.0,0.8),'rushed':(0.66,1.5,0.7)}
def night(owned,day,gm,eff):
    vals=[]
    for b in owned:
        for p in BOOKS[b][1]:
            pop=150 if POP[day-1]==b else 100
            for k,s in enumerate(SAT): vals.append(p*gm*pop/100*s/100*eff)
    vals.sort(reverse=True)
    return sum(vals[:SHEETS])
def run(name,verbose=True,margin=1.1):
    gm,loss,eff=PROF[name]; money=20; owned=[0]; out=[]
    for day in range(1,13):
        nextq=min(d for d in Q if d>=day)
        # buy in morning
        while len(owned)<6:
            b=len(owned); price=BOOKS[b][0]
            proj=sum(night(owned+[b],d,gm,eff) for d in range(day,nextq+1))-loss*20-2*SHEETS*(nextq-day+1)
            if money-price>=0 and money-price+proj>=Q[nextq]*margin and money>=price: owned.append(b); money-=price; tag='+B%d'%b
            else: break
        inc=night(owned,day,gm,eff)-2*SHEETS+(2 if day==1 else 0)
        if any(o for o in owned) and day>1: pass
        money+=inc
        s='d%d %d[%d]'%(day,money,len(owned))
        if day in Q:
            if money<Q[day]: out.append(s+' FAIL Q%d'%Q[day]); return out,False
            pre=money; money-=Q[day]; s+=' pay%d(x%.2f)->%d'%(Q[day],pre/Q[day],money)
        out.append(s)
    return out,True
for p in PROF: o,ok=run(p); print(p,ok,' | '.join(o))
