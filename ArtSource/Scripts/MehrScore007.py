# Original two-layer battle cue. Circular placement includes the release and early reflections.
from pathlib import Path
import numpy as np, wave
out=Path(r'D:\Projet\190627f\ArtSource\Exports\MehrB')
sr=32000
rng=np.random.default_rng(706)
tau=np.pi*2
N=sr*32
def save(name,a):
    a=np.tanh(a*1.95/(np.percentile(abs(a),99.994)+1e-6))
    with wave.open(str(out/(name+'.wav')),'wb') as w:
        w.setparams((2 if a.ndim==2 else 1,2,sr,0,'NONE',''))
        w.writeframes((a*29000).astype('<i2').tobytes())
def times(d):return np.arange(int(sr*d))/sr
def noise(n,k):
    return np.interp(np.arange(n),np.arange(0,n,k),rng.normal(size=(n+k-1)//k))
def add(at,w,p=0):
    i=(int(sr*at)+np.arange(len(w)))%N
    mix[i,0]+=w*np.sqrt(.5-.42*p)
    mix[i,1]+=w*np.sqrt(.5+.42*p)
def bow(at,note,d,g,p,pluck=False):
    t=times(d)
    f=55*2**(note/12)
    ph=tau*f*t+.023*np.sin(32*t)
    a=np.zeros_like(t)
    for shift in (-.003,0,.0026):
        for j in range(1,10):
            a+=np.sin(ph*j*(1+shift+.00005*j*j)+shift*540)*j**(-1.18)*np.exp(-(3.6 if pluck else .15)*t*j/d)
    env=(1-np.exp(-t/(.002 if pluck else min(.23,d*.17))))*np.minimum(1,(d-t)/(.25*d))
    add(at,g*a*env,p)
def drum(at,base,g,p):
    t=times(2)
    a=np.sin(tau*(base*t-2.1*np.exp(-t*32)))+.39*np.sin(tau*(base*1.566*t-1.42*np.exp(-24*t)))
    a+=noise(len(t),8)*np.exp(-22*t)*.55
    add(at,g*(1-np.exp(-t*970))*np.exp(-4.6*t)*a,p)
def wash(at,g):
    t=times(2.6)
    add(at,g*(noise(len(t),7)+noise(len(t),1)*.52)*np.exp(-abs(t-.81)*3.2))
for layer in ('Ramparts','WarDrums'):
    mix=np.zeros((N,2))
    for bar,root in enumerate([5,5,6,2,5,12,10,6,5,5,13,12,10,6,1,1]):
        s=2*bar
        if layer=='Ramparts':
            for n,p,g in [(0,0,.34),(7,-.65,.18),(12,.6,.23),(19,.32,.11)]:
                bow(s,root+n,2.38,g,p)
            for i,n in enumerate([0,7,12,0,7,0,12,7]):
                bow(s+i*.25,root+12+n,.32,.15 if i%3==0 else .094,-.5)
            if bar%2==0:
                wash(s-.81,.115)
                for n,q,d in [(24,0,.84),(31,.75,.32),(24,1,1.71)]:
                    bow(s+q,root+n,d,.135,.48)
            for j,n in enumerate([36,31,24,31,36,38,31,24]):
                if (bar+j)%3:bow(s+j*.25,root+n,.87,.134,.71,True)
        else:
            for i in [0,3,6,8,11,14,15]:
                drum(s+i/8,46 if i in (0,8) else rng.uniform(73,116),1.25 if i==0 else .55,rng.uniform(-.6,.6))
            for i in [1,3,4,6,7]:
                bow(s+i*.25,root+12,.28,.23,-.27)
            if bar%4==3:wash(s+1.19,.16)
    dry=mix.copy()
    for j in range(21):
        mix+=np.roll(dry[:,::(-1 if j%2 else 1)],int(sr*(.063*j+.041)),0)*.113*np.exp(-j*.125)
    save(layer,mix)
t=times(4.5)
save('Gates',np.sin(tau*(39*t-4*np.exp(-t*8)))*np.exp(-1.6*t)+.47*noise(len(t),11)*np.exp(-2*t)+np.sin(tau*(192*t-44*t**.87))*.22*np.exp(-t))
for j,(key,d,pitch) in enumerate([('Emergence',3,49),('Attack',1.08,64),('Rush',1.7,51),('Pain',.78,86),('Wound',1.43,72)]):
    for k in (1,2):
        t=times(d*(1 if k==1 else 1.14))
        u=t/t[-1]
        f=pitch*(1.15-k*.07)*(.71+.56*np.sin(np.pi*u**(.51 if j>=3 else .85))+.068*np.sin(64*t)+.092*noise(len(t),195))
        ph=tau*np.cumsum(f)/sr
        throat=.17*noise(len(t),9)+.32*np.sin(ph*.5)
        for h in range(1,27):
            throat+=np.sin(ph*h+.42*np.sin(19*t))*(.62/h+.24*np.exp(-((h*f-430-180*np.sin(t*7))/160)**2)+.052*np.exp(-((h*f-1000)/220)**2))
        throat=np.tanh(throat*1.24)*(.8+.24*noise(len(t),53))*(1-np.exp(-t*25))*(1-u**2)
        tail=np.pad(throat,(0,sr))
        for i in range(11):tail+=np.roll(np.pad(throat,(0,sr)),int(sr*(.05+.075*i)))*.18*np.exp(-.22*i)
        save(key+str(k),tail)
