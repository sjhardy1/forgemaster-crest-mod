"""Draws Assets/jet.png, the down attack's jet of flame: three frames, each running from the
nozzle (left) to the tip (right). Needs Pillow and NumPy."""
import os

import numpy as np
from PIL import Image
W,H,N=512,128,3; SS=2
w,h=W*SS,H*SS
rng=np.random.default_rng(7)
def noise(sx,sy):
    a=rng.random((sy+3,sx+3)); x=np.linspace(0,sx,w); y=np.linspace(0,sy,h)
    xi=x.astype(int); yi=y.astype(int); fx=x-xi; fy=(y-yi)[:,None]; fx=fx*fx*(3-2*fx); fy=fy*fy*(3-2*fy)
    g=lambda j,i:a[np.ix_(yi+j,xi+i)]
    return (g(0,0)*(1-fx)+g(0,1)*fx)*(1-fy)+(g(1,0)*(1-fx)+g(1,1)*fx)*fy
def smooth(a,b,x):
    t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
u=np.linspace(0,1,w)[None,:]; v=np.linspace(-1,1,h)[:,None]
frames=[]
for _ in range(N):
    n1=noise(14,3); n2=noise(34,7); n3=noise(70,12)
    # Slanted licks: shift the edge noise along the flow with distance from the centre.
    n=.5*n1+.32*n2+.18*n3
    half=.62+.5*(n-.5)                      # the same average width all the way down
    tip=np.sqrt(np.clip((1-u)/.085,0,1))      # rounded end
    root=smooth(0,.05,u)*.5+.5
    d=np.abs(v)/(half*tip*root+1e-4)
    body=1-smooth(.8,1.05,d)                  # crisp painted edge
    streak=.5*noise(6,14)+.5*noise(12,22)
    heat=np.clip(1.15-d*.95+(streak-.5)*.75-.15*u,0,1)
    stops=np.array([0,.22,.5,.78,1]); cols=np.array([[150,28,10],[226,72,16],[255,140,30],[255,208,96],[255,250,222]],float)
    rgb=np.stack([np.interp(heat,stops,cols[:,c]) for c in range(3)],-1)
    halo=np.exp(-np.clip(d-.8,0,9)**2*9)*.28*smooth(1,.8,np.abs(v))*smooth(1,.96,u+0*v)
    a=np.maximum(body*(.82+.18*heat),halo)
    rgb=np.where((body>halo)[...,None],rgb,[240,96,24])
    frames.append(np.dstack([rgb,a*255]))
im=Image.fromarray(np.clip(np.vstack(frames),0,255).astype('uint8'),'RGBA').resize((W,H*N),Image.LANCZOS)
im.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'jet.png'))
