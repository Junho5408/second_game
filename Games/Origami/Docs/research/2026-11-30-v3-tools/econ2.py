from econ import BOOKS, POP, PROF, PAPER
import sys
SHEETS=6
QUOTA=dict(zip((3,6,9,12),(50,140,400,950)))
def nightval(owned,night,m,miss):
    c=[]
    for bi in range(owned):
        for mid,bp in BOOKS[bi][2].items():
            c.append(bp*(1.5 if BOOKS[bi][0]==POP[night-1] else 1.0))
    c.sort(reverse=True)
    return (c[0]*0.6+c[min(1,len(c)-1)]*0.4)*m*(1-miss)
def run(name):
    g3,g2,g1,miss,learn=PROF[name]; m=g3*1.5+g2+g1*0.6
    money=20; owned=1; rows=[]
    for night in range(1,13):
        due=min(n for n in QUOTA if n>=night)
        bought=""
        if owned<len(BOOKS):
            price=BOOKS[owned][1]
            # expected income until due with current books
            inc=sum(6*nightval(owned,n,m,miss)-12 for n in range(night,due+1))
            if money-price>=10 and money-price+inc*0.85>=QUOTA[due]:
                money-=price; owned+=1; bought=BOOKS[owned-1][0]
        waste=learn if bought else learn*0.3
        paid=SHEETS-1 if night==1 else SHEETS
        rev=(SHEETS-waste)*nightval(owned,night,m,miss)
        money+=rev-paid*PAPER
        q=""
        if night in QUOTA:
            if money<QUOTA[night]:
                rows.append(f"n{night}:{bought}+{rev:.0f}={money:.0f} FAIL<{QUOTA[night]}"); return name+" "+" ".join(rows)
            money-=QUOTA[night]; q=f"-Q{QUOTA[night]}"
        rows.append(f"n{night}:{bought}+{rev:.0f}{q}={money:.0f}")
    return name+" CLEAR "+" ".join(rows)
for k in PROF: print(run(k))
