"""Shafaq. The deck is the shared zero plane. +X runs toward the broken bank."""
from kit import *
from random import Random

def curve(x,z,r,rise,n):
    # Two-centred pointed vault, continuous spring line.
    return [(x+side*r*(1.24*cos(t)-.24),z+rise*sin(t)/.98109)
        for side in (-1,1) for i in (range(n+1) if side<0 else range(n-1,-1,-1))
        for t in [math.acos(.24/1.24)*i/n]]

def arch(m,x,y,w,d,bottom,spring,apex,ceiling,r,border=.18):
    l=m.l
    detailed=getattr(m,'master',False)
    n=24 if detailed else [10,6,3,2][l]
    path=curve(x,spring,r,apex-spring,n)
    profile=[(x-w/2,bottom),(x-r,bottom)]+path+[(x+r,bottom),(x+w/2,bottom),(x+w/2,ceiling),(x-w/2,ceiling)]
    m.prism(profile,y-d/2,y+d/2)
    if l>=2:return
    def band(offset1,offset2,out,style):
        def rim(q):
            return [(x-r-q,bottom)]+curve(x,spring,r+q,apex+q-spring,n)+[(x+r+q,bottom)]
        for s in (-1,1):
            outer,inner=rim(offset2),rim(offset1)
            rows=[[(a,y+s*(d/2+ext),b) for a,b in p] for p,ext in [(inner,0),(inner,out),(outer,out*.87),(outer,0)]]
            if l==1:rows=rows[1:3]
            # Tangent up along left jamb. Outward moulding goes left.
            m.patch(rows if s==-1 else rows[::-1],style,False)
    band(.003,border,.095,0)
    if l==0:
        band(border,border+.073,.055,1)
        if detailed:
            # Separate voussoirs follow both vault centres. Chips recede between stones.
            rand=Random(int((x+44)*1000+apex*130))
            inner=curve(x,spring,r+.013,apex+.013-spring,n)
            outer=curve(x,spring,r+border-.008,apex+border-.008-spring,n)
            def at(a,b,t):return (a[0]+t*(b[0]-a[0]),a[1]+t*(b[1]-a[1]))
            for i in range(0,n*2,2):
                p=[at(inner[i],inner[i+2],.013),at(inner[i],inner[i+2],.987),at(outer[i+2],outer[i],.016),at(outer[i+2],outer[i],.984)]
                for s in (-1,1):
                    e=y+s*(d/2+.088)
                    f=e+s*rand.uniform(.018,.056)
                    m.prism(p,min(e,f),max(e,f))
            band(border+.078,border+.106,.068,2)
            for side in (-1,1):
                for s in (-1,1):
                    for j in range(3):
                        m.box(x+side*(r+border*.53),y+s*(d*.5+.082),spring-.148+j*.066,border+.095+.047*j,.162+.032*j,.066,2 if j==1 else 0,b=.015)
        if r>2.6:
            for s in (-1,1):
                for sign in (-1,1):
                    m.disc(x+sign*(r-.04),y+s*(d*.5+.011),apex-.23,.29,s,16)
def abutment(m,x):
    l=m.l
    for side in (-1,1):
        cx=x+side*3.54
        if l<3:
            m.box(cx,0,-8.25,.92,8.35,2.1,b=.085)
            m.box(cx,0,-6.15,.92,7.89,1.08,b=.066)
        if l<2:
            m.box(cx,0,-5.07,.92,7.5,1.28,b=.046)
            m.box(cx,0,-3.79,.92,7.66,.19,b=.04)
        if l==0:
            m.box(cx,0,-6.21,.92,8.48,.21,b=.055)
            for s in (-1,1):
                for j in range(3):
                    m.box(cx,s*(4.31-.16*j),-8.05+.43*j,.915,.64,.43,b=.047)
def lower(m,x):
    arch(m,x,0,8,7,-8,-4.82,-.93,-.33,2.89,.243)
    abutment(m,x)
    m.box(x,0,-.33,8,7.42,.33)
    if m.l<2:
        for s in (-1,1):
            m.box(x,s*3.535,-.64,8,.21,.23,1)
            if m.l==0:m.box(x,s*3.574,-.421,8,.2,.052,2)
def span(m):
    l=m.l
    lower(m,0)
    for s in (-1,1):
        if l==3 and s==1:continue
        y=s*3
        for x in (-2,2):
            arch(m,x,y,4,.79,0,1.61,3.37,3.79,1.385,.127)
            if l==0:
                for a in (-1,1):
                    cx=x+a*1.76
                    m.box(cx,y,0,.465,1.035,.33,b=.04)
                    m.box(cx,y,1.47,.45,1.015,.15,b=.025)
                    m.box(cx,y+s*.407,.36,.15,.097,1.096,1)
                    m.disc(cx,y+s*.417,3.057,.185,s,12)
                    if getattr(m,'master',False):
                        for height in (.387,1.311,2.567):
                            m.box(cx,y+s*.42,height,.29,.161,.112,b=.021)
                        m.box(cx,y+s*.42,1.69,.13,.083,.792,3)
        if l<3:
            m.box(0,y,3.79,8,1.13,.28,1)
            m.box(0,y,4.07,8,1.34,.154 if l<2 else .576,b=.033)
            if l<2:
                m.box(0,y,4.224,8,.76,.32,b=.042)
                m.box(0,y,4.544,8,.88,.102,3)
                for x in (-3.82,0,3.82):
                    m.box(x,y,4.646,.36,.85,.23,b=.055)
        else:m.box(0,y,3.79,8,1.1,.81)
    if l<2:
        for s in (-1,1):m.box(0,s*2.35,.007,8,.249,.026,1)
def pavilion(m):
    l=m.l
    for x in (-4,4):lower(m,x)
    for s in (-1,1):
        y=s*4.38
        if l==3 and s==1:continue
        m.box(0,s*4.215,-.39,15.92,1.024,.39,b=.058)
        arch(m,0,y,8,1.11,0,3.56,7.425,8.65,2.87,.32)
        for side in (-1,1):
            x=side*6
            for z in (0,3.78):
                arch(m,x,s*3.83,4,1.77,z,z+1.54,z+3.09,z+3.78,1.31)
            if l<3:
                m.box(x,s*3.73,7.56,4.17,2.45,.31,1)
                m.box(x,s*3.71,7.87,4.27,2.74,.22,b=.056)
            if l<2:
                m.box(x,s*3.91,3.47,4.02,2.09,.254,1)
                m.box(x,s*3.91,3.724,4.19,2.26,.152,b=.028)
                if s<0:m.box(x,0,3.48,3.99,5.91,.29)
                m.box(x,s*4.518,3.88,2.69,.325,.365,b=.05)
                m.box(x,s*4.54,4.245,2.74,.4,.103,3)
                m.box(x,s*3.79,8.09,3.88,1.84,.379,b=.065)
                m.box(x,s*3.79,8.469,4.04,2.1,.128,3)
            if l==0:
                for j in range(3):
                    m.box(x,s*(3.71+.28*j),-.69-.32*(2-j),3.41-.34*(2-j),.94,.37,b=.052)
                for j in range(6):
                    m.box(x+(j-2.5)*.615,s*4.83,7.291,.246,.375,.265,b=.04)
                for j in range(4):
                    m.box(x+(j-1.5)*.81,s*3.83,8.597,.32,.96,.32,b=.058)
                for t in (-1,1):
                    for z in (.12,3.96):
                        m.box(x+t*1.743,s*4.692,z,.178,.105,3.26,1)
            # Faceted engaged corner shafts project beyond both levels.
            if l<3:
                n=[12,8,5][l]
                a=side*3.75
                m.solid([circle(n,r,z,a,y+s*.5) for z,r in [(0,.325),(8.64,.261)]],0,True)
                if l<2:
                    for z,r,h,k in [(0,.46,.437,0),(.437,.389,.137,2),(3.36,.355,.21,1),(7.98,.342,.166,2),(8.146,.421,.504,0)]:
                        m.solid([circle(n,r,z,a,y+s*.5),circle(n,r,z+h,a,y+s*.5)],k,True)
                    m.box(side*3.366,y+s*.553,.02,.22,.102,8.598,1)
                    m.disc(side*2.147,y+s*.568,7.603,.47,s)
                if l==0:
                    m.box(side*3.162,y+s*.562,.01,.067,.117,3.59,2)
                    for j in range(5):
                        m.box(side*(.6+j*.601),s*4.98,8.293,.186,.344,.33,b=.04)
        if l<3:
            m.disc(0,y+s*.571,8.02,.54,s,32 if l==0 else 12)
            m.box(0,y,8.65,8.42,1.73,.315,1)
            m.box(0,y,8.965,8.68,2.06,.231,b=.057)
            if l<2:
                m.box(0,y,9.194,8.34,1.36,.147,2)
                m.box(0,y,9.341,8.19,1.05,.41,b=.062)
                for side in (-1,1):
                    m.box(side*3.736,y,9.751,.624,1.226,.303,3,b=.042)
    m.box(0,0,8.642,8.01,7.65,.455)
    # A shallow, ribbed Persian cap. Narrow gilt finial is visible against the sky.
    n=96 if getattr(m,'master',False) else [48,28,16,10][l]
    profile=[(9.095,3.56),(9.63,3.56),(10.05,3.484),(10.43,3.23),(10.83,2.9),(11.25,2.39),(11.68,1.67),(12.079,.66),(12.41,.148)]
    if l>=2:profile=profile[::2]
    m.solid([circle(n,r,z) for z,r in profile],3,True)
    if l<2:
        m.solid([circle(n,r,z) for z,r in [(9.29,3.611),(9.83,3.611)]],1)
        m.solid([circle(n,r,z) for z,r in [(9.83,3.619),(9.93,3.61)]],2)
    if l==0:
        for i in range(24):
            t=tau*i/24
            rows=[]
            for z,r in profile[2:]:
                rows.append([((r+d)*sin(t+a),(r+d)*cos(t+a),z) for d,a in [(0,.009),(.047,0),(0,-.009)]])
            m.patch(rows,2,False)
    if l<3:
        m.solid([circle(10 if l==0 else 6,r,z) for z,r in [(12.28,.223),(12.5,.153),(12.674,.254),(12.934,.103),(13.79,.014)]],2,True)
def terminal(m):
    l=m.l
    # A pre-existing broken end. The mating face is exactly x=-4.
    edge=[(-4,-8),(-1.89,-8),(-1.88,-4.71),(-1.12,-3.33),(-.342,-2.729),(.24,-2.27),(.84,-2.41),(1.07,-1.69),(2.24,-1.62),(2.08,-1.09),(3.28,-.83),(3.56,-.39),(3.34,0),(-4,0)]
    m.prism(edge,-3.5,3.5)
    for s in (-1,1):
        y=s*3
        arch(m,-2,y,4,.79,0,1.61,3.37,3.79,1.385,.127)
        m.prism([(0,0),(1.02,0),(1.193,.578),(.736,.845),(.614,1.48),(.208,1.65),(0,1.324)],y-.395,y+.395)
        m.box(-2,y,3.79,4,1.13,.28,1)
        m.box(-2.154,y,4.07,3.692,1.34,.154,b=.036)
        m.box(-2.414,y,4.224,3.172,.76,.371,b=.031)
        if l<2:
            m.box(-.54,y,4.226,.202,.723,.219,3)
            m.box(-.636,s*3.54,-.58,6.728,.2,.224,1)
            m.box(-3.43,y,.01,.525,1,.28,b=.035)
        if l==0:
            rng=Random(87+s)
            for x,z in edge[3:12:2]:
                m.box(x-.28,s*3.378,z-.07,.82,.39,.39,b=.076)
            for j in range(11):
                x=rng.uniform(1,3.1);y0=s*rng.uniform(.72,2.98)
                w=rng.uniform(.16,.42);h=rng.uniform(.12,.48)
                m.prism([(x-w,-.09),(x+w,-.09),(x+w*.82,h*.38),(x+w*.08,h),(x-w*.77,h*.68)],y0-.18,y0+.17)
            for x in (.46,1.34,2.36):
                m.prism([(x-.44,-.92),(x-.25,-1.23),(x+.41,-.98),(x+.38,-.58),(x-.37,-.59)],s*3.48-.21,s*3.48+.21)
    m.box(-3.54,0,-8.25,.92,8.35,2.1,b=.07)
    m.box(-3.54,0,-6.15,.92,7.89,1.08,b=.06)
    for s in (-1,1):m.box(-.468,s*3.604,-.33,7.064,.208,.33)
def distant(m):
    pavilion(m)
    for x in [-36,-28,-20,-12,12,20,28]:
        m.off=x;span(m)
    m.off=36;terminal(m);m.off=0
def collider(m,k):
    if k=='Sunfall':
        m.solid([circle(8,r,z) for z,r in [(0,.931),(.45,.816),(1.03,.546),(3.38,.521),(3.98,.742),(5.16,.54)]])
    else:
        p=k=='Pavilion'
        w=16 if p else 7 if k=='Terminal' else 8
        m.box(w/2-(8 if p else 4),0,-.54,w,9.31 if p else 7.42,.54)
        for s in (-1,1):
            if p:
                for a in (-1,1):
                    m.box(a*3.67,s*4.29,0,1.66,1.48,8.6)
                    m.box(a*7.61,s*3.83,0,.78,1.75,7.62)
                    m.box(a*6,0,3.46,4,9.29,.34)
                if s<0:m.box(0,0,8.57,8,9.86,.52)
            else:
                for x in ([-3.63,0] if k=='Terminal' else [-3.63,0,3.63]):
                    m.box(x,s*3,0,.74 if x else 1.36,.86,3.78)
                m.box(-2 if k=='Terminal' else 0,s*3,3.39,4 if k=='Terminal' else 8,1.07,1.21)

