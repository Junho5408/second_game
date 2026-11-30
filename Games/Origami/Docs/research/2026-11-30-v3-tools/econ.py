import math
BOOKS=[("B1",0,{"plane":6,"house":8,"envelope":5,"hat":5}),
       ("B2",30,{"pencil":10,"rocket":9,"crown":11,"cup":12}),
       ("B3",80,{"rabbit":15,"fox":16,"cat":17,"dog":18}),
       ("B4",150,{"sailboat":20,"fish":22,"whale":24,"boat":28}),
       ("B5",240,{"icecream":26,"tie":28,"penguin":30,"bird":34}),
       ("B6",360,{"blintz":30,"tulip":36,"star":44,"cicada":52})]
POP=["B1","B2","B1","B3","B2","B4","B3","B5","B4","B6","B5","B6"]  # night 1..12 popular book
QUOTA={3:60,6:200,9:450,12:800}
SHEETS=6; PAPER=2
PROF={"신중(1mm)":(0.80,0.20,0.0,0.0,0.3),"보통(2mm)":(0.45,0.45,0.05,0.05,0.5),"서두름(3mm)":(0.15,0.45,0.15,0.25,0.7)}
def mult(p): return p[0]*1.5+p[1]*1.0+p[2]*0.6
def run(name,verbose=False):
    p=PROF[name]; m=mult(p); learn=p[4]
    money=20; owned=1; first=True; log=[]
    for night in range(1,13):
        # buy next book in the morning if money - price >= reserve (next quota pressure)
        nxtq=min(q for n,q in QUOTA.items() if n>=night)
        while owned<len(BOOKS) and money-BOOKS[owned][1]>=10 and (BOOKS[owned][1]<=money*0.8):
            money-=BOOKS[owned][1]; owned+=1; newbook=True; log.append(f"n{night} buy {BOOKS[owned-1][0]}")
        # fold: best expected models; learning cost: first 1 sheet of night after buying wasted with prob learn
        cands=[]
        for bi in range(owned):
            for mid,bp in BOOKS[bi][2].items():
                pop=1.5 if BOOKS[bi][0]==POP[night-1] else 1.0
                cands.append(bp*pop)
        cands.sort(reverse=True)
        sheets=SHEETS; rev=0
        if night==1: sheets_paid=SHEETS-1
        else: sheets_paid=SHEETS
        waste=learn*(1 if any(l.startswith(f"n{night} ") for l in log) else 0.3)
        good=sheets-waste
        # assume player folds top model (repeating) but spreads 2 models
        val=(cands[0]*0.6+cands[min(1,len(cands)-1)]*0.4)*m*(1-p[3])
        rev=good*val
        money+=rev-sheets_paid*PAPER
        if night in QUOTA:
            if money<QUOTA[night]:
                return f"{name}: FAIL night {night} money {money:.0f} < {QUOTA[night]} | {log}"
            money-=QUOTA[night]
        log.append(f"n{night} end {money:.0f}")
    return f"{name}: CLEAR money {money:.0f} | "+" ".join(log)
for k in PROF: print(run(k))
