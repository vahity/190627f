"""Sunfall | parameterised stonework. Local +Z up, front towards -Y."""
from pipeline import *
from random import Random
from math import exp,sqrt
rng=Random(6013)
def blend(a,b,t): return a+(b-a)*t
def clamp(x): return min(1.,max(0.,x))
def samples(n): return [i/n for i in range(n+1)]
def jitter(p,f=1): return noise(p*f,noise_basis='PERLIN_NEW')
def form(t,r,z,order=2):
    if order!=2:
        r/= (abs(sin(t))**order+abs(cos(t))**order)**(1/order)
    return pt(t,r,z)
def worn(p,amount=1):
    # Profile-scale deviation and sparse spalls cut through multiple fillets.
    a=jitter(p,4.55)
    b=jitter(p,14.6)
    d=.005*a+.003*b-.035*max(0.,-b-.19)**1.25-.045*max(0.,a-.31)
    q=p+Vector((p.x,p.y,0)).normalized()*d*amount
    q.z+=min(1,p.z*60)*(.005*b+.003*jitter(p,7))*amount
    return q
def molding(group,name,profile,order=2,n=96,metal=False,wear=1):
    part=Part(name,'Electrum' if metal else 'Ivory')
    rows=[[worn(form(i*tau/n,r,z,order),wear) for i in range(n)] for r,z in profile]
    lower,upper=part.grid(rows)
    part.lid(lower,False)
    part.lid(upper)
    part.finish(group)

def shaft(group):
    drum=Part('11 | Twenty hollow reeds','Drum')
    rows=[]
    for h in samples(27):
        row=[]
        z=.72+3.03*h
        for i in range(240):
            t=tau*(i/240-.5)
            flute=(.5-.5*cos(20*t))**.58
            r=.511-.062*h+.016*sin(h*pi)-.038*flute*clamp(min(h,1-h)*14)
            row.append(worn(pt(t,r,z),.84))
        rows.append(row)
    ids,last=drum.grid(rows,drum=True)
    drum.lid(ids,False)
    drum.lid(last)
    drum.finish(group)
    line=Part('12 | Chased pinstripes','Electrum')
    for j in range(0,20,2):
        t=tau*j/20
        def rail(h):
            return worn(pt(t,.511-.062*h+.016*sin(h*pi)+.002,.72+3.03*h),.84)
        for a,b in [(.249,.338),(.683,.771)]:
            line.pipe([rail(blend(a,b,s)) for s in samples(10)],[.005*(.18+.82*sin(pi*s)**.4) for s in samples(10)],5)
    line.finish(group)

def broken(group):
    shell=Part('31 | Cleft architrave')
    n=160
    ts=[tau*i/n for i in range(n)]
    def cut(p):
        # Inclined rupture with a deep missing wedge and a second shear plane.
        x,y=p.x,p.y
        return (4.693+.59*x+.53*y
            -.36*exp(-((x-.19*y-.135)/.092)**2)*clamp((.26+y)*5)
            -.147*exp(-((y+.22+.58*x)/.081)**2)
            +.12*jitter(p,4.4)+.071*jitter(p,10.6)+.068*jitter(p,29))
    rim=[]
    rows=[]
    for s in [0,.08,.28,.49,.63,.79,.92,.975,1]:
        row=[]
        for t in ts:
            p=pt(t,.566+.026*cos(16*t),0)
            h=max(4.135,cut(p))
            r=.552+.024*cos(16*t)+.028*s+.035*jitter(p,6)*s
            r-=.062*clamp((s-.927)*14)*(.86+jitter(p,11))
            q=worn(pt(t,r,blend(4.043,h,s)),1.6)
            row.append(q)
        rows.append(row)
    low,high=shell.grid(rows)
    # Use physical elevation on the cut wall, keeping its density as the height changes.
    for f,ids in enumerate(shell.f):
        for k,idx in enumerate(ids):
            u,v=shell.uv[4*f+k]
            shell.uv[4*f+k]=(u,(shell.v[idx].z-4.043)/shell.tile+.075)
    shell.smooth[-n*3:]=[False]*(n*3)
    # Keep UV orientation even on the shortest side quads.
    # Tiny spalls may be taller than a gap between adjacent levels at the low end.
    for f,ids in enumerate(shell.f):
        a,b,c,d=shell.uv[4*f:4*f+4]
        if c[1]<=b[1] or d[1]<=a[1]:
            shell.uv[4*f:4*f+4]=[a,b,(c[0],max(c[1],b[1]+.0007)),(d[0],max(d[1],a[1]+.0007))]
    shell.lid(low,False)
    # Continuous fracture surface, planar UVs, hard edges on the exposed rubble.
    def fracture_uv(ids):
        # Rest plane for the split. Re-project near-vertical facets in their own plane.
        points=[shell.v[i] for i in ids]
        a,b,c=points
        n=(b-a).cross(c-a).normalized()
        axis=Vector((1,0,.59)).normalized()
        normal=Vector((-.59,-.53,1)).normalized()
        if n.dot(normal)<.46:
            normal=n
            axis=normal.orthogonal().normalized()
        other=normal.cross(axis)
        return [(p.dot(axis)/1.62,p.dot(other)/1.62) for p in points]
    outer=rows[-1]
    prior=high
    for j in range(1,19):
        ring=[]
        for i,t in enumerate(ts):
            p=outer[i]*(1-j/19)
            p.z=0
            h=cut(p)
            p.z=blend(outer[i].z,h,clamp(j*.65))+.045*jitter(p,24)*min(1,(19-j)/6)
            ring.append(shell.vert(p))
        for i in range(n):
            k=(i+1)%n
            for ids in ((prior[i],prior[k],ring[i]),(ring[i],prior[k],ring[k])):
                shell.face(ids,fracture_uv(ids),False)
        prior=ring
    center=shell.vert(pt(0,0,cut(Vector((0,0,0)))))
    for i in range(n):
        ids=[prior[i],prior[(i+1)%n],center]
        shell.face(ids,fracture_uv(ids),False)
    shell.finish(group)

def tendril(part,t0,path,radii,sides=6):
    part.pipe([pt(t0+u/r,r,z) for u,r,z in path],radii,sides)

def foliage(group,top):
    """Alternating carved blade and fan courses, scrollwork and solar cabochons."""
    blades=Part('22 | Folded sepals' if top else '07 | Folded sepals')
    gilt=Part('23 | Damascene' if top else '08 | Damascene','Electrum')
    vines=Part('24 | Ionic curls' if top else '09 | Ionic curls')
    # s runs from root to point, negative on the upper course
    z0=3.838 if top else .805
    sign=-1 if top else 1
    reach=1.008 if top else .99
    def surf(s):
        return (.469+.209*(1-s)**3+.012*s) if top else (.526+.109*(1-s)**3-.011*s)
    # Curved ground behind the raised carving.
    skin=[(surf(s)-.014-.075*clamp((s-.27)*4),z0+sign*reach*s) for s in samples(12) if s<.54]
    skin.append((.423 if top else .473,z0+sign*reach*.56))
    molding(group,'21 | Bell' if top else '07 | Bell',skin[::-1] if top else skin,wear=.64)
    def coord(t,s,u,off=0):
        return pt(t+u/surf(s),surf(s)+off,z0+sign*reach*s)
    def blade(t,length,width,offset,tip,slant=0,steps=14):
        rows=[]
        spine=[]
        for p in samples(steps):
            s=p*length
            w=width*(.039+sin(pi*(p**.83))**.85)*(1+.093*sin(7*pi*p))
            row=[]
            for x in [-1,-.72,-.34,-.13,0,.13,.34,.72,1]:
                crease=.026*(1-abs(x))+.011*cos(2*pi*x)+.017*exp(-(x/.14)**2)
                d=offset+tip*p**6+crease*(.14+.86*sin(pi*p)**.46)
                row.append(coord(t,s,slant*p+x*w,d))
            spine.append(row[4])
            rows.append(row if sign>0 else row[::-1])
        blades.grid(rows,False)
        # Close the backs, including the thin leaf edges.
        start=len(blades.v)-len(rows)*9
        for j,row in enumerate(rows):
            if j<steps:
                a=start+j*9
                blades.face([a,a+9,a+17,a+8],[(.1,j*.06),(.1,(j+1)*.06),(0,(j+1)*.06),(0,j*.06)])
        for k in (0,steps):
            ids=list(range(start+9*k,start+9*k+9))
            if k==0: ids.reverse()
            blades.face(ids,[(x*.001,(x-4)**2*.0004) for x in range(9)],False)
        if length>.6:
            gilt.pipe(spine,[.001+.006*sin(pi*s)**.65 for s in samples(steps)],6)
    for i in range(10):
        t=i*tau/10
        blade(t,1 if top else .79,.093,-.002,-.006)
        blade(t+pi/10,.59 if top else .48,.081,-.009,.025,steps=10)
        for side in (-1,1):
            # Scrolls turn back into the recessed channels between leaves.
            path=[]
            for p in samples(22):
                a=-1.52+tau*1.14*p
                r=.109*(1-p)**1.2+.008
                u=.147+r*cos(a)
                s=.323+r*sin(a)
                path.append(coord(t,s,side*u,.029+.008*p))
            vines.pipe(path,[.005+.019*sin(pi*s)**.47 for s in samples(22)],7)
            gilt.pipe([p+rad(t+side*.28)*.020 for p in path],[.001+.005*sin(pi*s) for s in samples(22)],5)
            # Hammered gold lancet set around the central bud.
            path=[coord(t,.09+.48*p,side*.091*sin(pi*p)**1.33,.044-.021*p) for p in samples(15)]
            gilt.pipe(path,[.003+.008*sin(pi*p)**.7 for p in samples(15)],6)
        for j in range(8):
            a=tau*j/8
            path=[coord(t,.285+cos(a)*p*.072,sin(a)*p*.065,.059+.006*sin(pi*p)) for p in samples(5)]
            vines.pipe(path,[.003+.013*sin(pi*p) for p in samples(5)],6)
        path=[coord(t,.285+.028*cos(p*tau),.028*sin(p*tau),.081) for p in samples(12)]
        gilt.pipe(path,.009,6)
    for part in (blades,gilt,vines): part.finish(group)

def fret(group,name,r,z,num,scale):
    stone=Part(name+' | Guilloche')
    gold=Part(name+' | Filament','Electrum')
    # Recessed bed behind both strands.
    molding(group,name+' | Frieze bed',[(r-.017,z-.055),(r-.006,z-.054),(r-.004,z+.054),(r-.017,z+.055)],n=112,wear=.48)
    for phase in (0,pi):
        path=[pt(tau*p,r+.009*scale*cos(tau*num*p+phase),z+.039*scale*sin(tau*num*p+phase)) for p in samples(num*14)]
        stone.pipe(path,.013*scale,6)
        path=[pt(tau*p,r+.006*scale,z+.048*scale*sin(tau*num*p+phase)) for p in samples(num*14)]
        gold.pipe(path,.0058*scale,5)
    for j in range(num*2):
        t=(j+.5)*pi/num
        path=[pt(t,r+.003,z-.018*scale),pt(t,r+.008,z),pt(t,r+.003,z+.018*scale)]
        gold.pipe(path,[.003,.018*scale,.003],6)
    stone.finish(group)
    gold.finish(group)

def moss(group):
    m=Part('40 | Cushion moss','Lichen')
    for j in range(66):
        if j<26: r,z,order=.788,.178,8
        elif j<42: r,z,order=.705,.422,2
        elif j<50: r,z,order=.637,.781,2
        else: r,z,order=.676,4.067,2
        a=rng.uniform(-pi,pi)
        for k in range(rng.randrange(4,13)):
            t=a+rng.gauss(0,.067)
            rr=r+rng.uniform(-.014,.014)
            p=worn(form(t,rr,z,order))
            w=rng.uniform(.012,.041)
            h=rng.uniform(.009,.032)
            rows=[]
            for s in [.03,.56,.91,1.42]:
                row=[]
                for l in range(7):
                    q=l*tau/7
                    row.append(p+(.73*rad(t)*cos(q)+tan(t)*sin(q))*w*cos(s)*rng.uniform(.68,1.28)+Z*(h*sin(s)*rng.uniform(.6,1.3)-.007))
                rows.append(row)
            lo,hi=m.grid(rows)
            for ids,rad_uv in [(hi,.14*w),(lo[::-1],w)]:
                m.face(ids,[(rad_uv/m.tile*cos(i*tau/7),rad_uv/m.tile*sin(i*tau/7)) for i in range(7)])
    m.finish(group)

def sun_seal(group):
    """The surviving house mark, a sun inside an elongated compass rose."""
    stone=Part('13 | Solar cartouche')
    gold=Part('14 | Meridian','Electrum')
    for t in (pi/10,pi+pi/10):
        z=2.245
        # The front of the seal follows a shallow convex arc.
        def point(x,y,d):
            return pt(t+1.14*x/.494,.506+d-.018*y,z+1.14*y)
        def disc(part,profile,n=48):
            rows=[]
            for r,d in profile:
                rows.append([point(r*cos(tau*i/n),r*sin(tau*i/n),d) for i in range(n)])
            a,b=part.grid(rows)
            for ids,rad,rev in ((a,profile[0][0],True),(b,profile[-1][0],False)):
                if rev: ids=ids[::-1]
                part.face(ids,[(rad*cos(tau*i/n)/part.tile,rad*sin(tau*i/n)/part.tile) for i in range(n)],False)
        disc(stone,[(.156,-.051),(.164,.006),(.158,.021),(.147,.027),(.134,.026),(.123,.018),(.114,.022),(.096,.035),(.064,.046)])
        disc(gold,[(.142,.022),(.145,.033),(.14,.039),(.134,.039),(.131,.031),(.128,.025)])
        disc(stone,[(.129,.026),(.128,.036),(.12,.042),(.116,.038),(.108,.036),(.066,.047)])
        disc(gold,[(.048,.04),(.056,.05),(.048,.059),(.032,.077),(.009,.082)],12)
        for i in range(16):
            a=i*tau/16
            ca,sa=cos(a),sin(a)
            length=(.56 if i%8==0 else .282 if i%4==0 else .232 if i%2==0 else .185)
            width=.053 if i%8==0 else .033 if i%2==0 else .016
            def along(r,x,d):
                return point(sa*r+ca*x,ca*r-sa*x,d)
            # Faceted relief with buried back and swept sides.
            rows=[]
            for p in (0,.16,.34,.72,.95,1):
                w=width*(.026+sin(pi*p**.56))
                r=blend(.127,length,p)
                depth=.015+.009*sin(pi*p)-.008*p
                rows.append([along(r,-w,-.006),along(r,0,depth),along(r,w,-.006),along(r,0,-.055)])
            lo,hi=stone.grid(rows,smooth=False)
            stone.face(lo[::-1],[(0,0),(.01,0),(.01,.01),(0,.01)],False)
            stone.face(hi,[(0,0),(.01,0),(.01,.01),(0,.01)],False)
            if i%2==0:
                gold.pipe([row[1] for row in rows],[.003,.007,.006,.003,.0015,.0005],6)
            gold.pipe([along(.05,0,.049),along(.077,0,.044),along(.112,0,.037)],[.005,.011 if i%2==0 else .006,.001],6)
    stone.finish(group)
    gold.finish(group)

def build():
    asset=collection('ARC | Sunfall')
    base=collection('01 | Stylobate',asset)
    middle=collection('02 | Shaft',asset)
    capital=collection('03 | Capital',asset)
    flora=collection('04 | Growth',asset)
    molding(base,'01 | Worn foundation',[(.827,0),(.86,.03),(.867,.047),(.867,.131),(.858,.149),(.829,.17),(.811,.175),(.738,.175)],8,144,wear=1.55)
    molding(base,'02 | Stepped socle',[(.74,.164),(.761,.184),(.76,.206),(.744,.22),(.716,.236),(.702,.264),(.704,.285),(.718,.305),(.728,.335),(.72,.35),(.686,.36)],8,112)
    molding(base,'03 | Square reveal',[(.71,.265),(.713,.273),(.715,.281),(.712,.288)],8,112,True)
    molding(base,'04 | Attic torus',[(.715,.345),(.749,.368),(.751,.387),(.742,.41),(.727,.42),(.685,.42),(.676,.435),(.662,.444),(.655,.56),(.67,.575),(.675,.6),(.657,.618),(.637,.625),(.635,.635),(.686,.656),(.709,.689),(.713,.715),(.696,.749),(.658,.773),(.608,.782),(.599,.801),(.591,.837),(.553,.899),(.51,.954),(.498,1.09)],n=128)
    molding(base,'05 | Torus piping',[(.663,.58),(.683,.591),(.682,.603),(.67,.612)],metal=True)
    molding(base,'06 | Foot chasing',[(.61,.797),(.641,.805),(.643,.818),(.64,.83),(.603,.839)],metal=True)
    fret(base,'10',.668,.507,14,1)
    shaft(middle)
    sun_seal(middle)
    foliage(base,False)
    foliage(capital,True)
    molding(capital,'25 | Echinus',[(.442,3.43),(.5,3.55),(.535,3.61),(.58,3.673),(.633,3.724),(.685,3.757),(.695,3.789),(.688,3.816),(.649,3.838),(.642,3.959),(.679,3.981),(.688,3.99),(.718,4.005),(.736,4.033),(.725,4.055),(.706,4.066),(.541,4.066)],n=128)
    molding(capital,'26 | Neck chasing',[(.683,3.767),(.705,3.778),(.708,3.795),(.702,3.804),(.683,3.81)],metal=True)
    molding(capital,'27 | Abacus chasing',[(.664,3.963),(.683,3.971),(.689,3.985),(.68,3.994)],metal=True)
    fret(capital,'28',.656,3.902,14,1)
    broken(capital)
    moss(flora)
    return asset

