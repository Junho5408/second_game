import random
P={'careful':((.75,.20,.0,.05),(.55,.30,.05,.10)),'median':((.45,.42,.08,.05),(.30,.40,.15,.15)),'rushed':((.15,.40,.27,.18),(.08,.32,.30,.30))}
def g(m,r):
    x=r.random();a=0
    for s,p in zip((3,2,1,0),m):
        a+=p
        if x<a: return s
    return 0
def fight(p,lamps,r,HP=9,SH=10):
    k,d=P[p]; hp=HP; sh=SH; n=0
    while hp>0:
        if sh==0 or lamps==0: return False,n
        sh-=1;n+=1; s=g(k,r)
        if s: hp-=s
        else: lamps-=1
    while True:
        if sh==0 or lamps==0: return False,n
        sh-=1;n+=1; s=g(d,r)
        if s>=2: return True,n
        if s==0: lamps-=1
r=random.Random(1)
for p in P:
    for L in (3,4):
        res=[fight(p,L,r) for _ in range(20000)]
        print(p,L,'win %.0f%%'%(100*sum(a for a,_ in res)/len(res)),'sheets %.1f'%(sum(b for _,b in res)/len(res)))
