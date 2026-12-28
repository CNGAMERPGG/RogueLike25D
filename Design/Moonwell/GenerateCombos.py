#!/usr/bin/env python3
"""Generate the Moonwell combo sheets with Pillow. Run from any directory."""
from PIL import Image, ImageDraw
import math, json, sys
from math import sin,cos,radians,hypot,pi
from pathlib import Path

W,H=380,320
X,Y=180,196
def add(a,b):return a[0]+b[0],a[1]+b[1]
def sub(a,b):return a[0]-b[0],a[1]-b[1]
def mul(a,t):return a[0]*t,a[1]*t
def vec(a,l): return cos(radians(a))*l,sin(radians(a))*l
def mix(a,b,t):return a+(b-a)*t
def mid(a,b,t=.5):return add(a,mul(sub(b,a),t))
def unit(p):return mul(p,1/max(.01,hypot(*p)))
def norm(p):return -p[1],p[0]
def rot(p,a):return add(vec(a,p[0]),vec(a+90,p[1]))
def pt(a):return (round(a[0]+X),round(a[1]+Y))
def col(c):return '#'+c
def poly(c,*ps,stroke=None):
    d.polygon([pt(p) for p in ps],fill=col(c),outline=col(stroke) if stroke else None)
def line(c,width,*ps):d.line([pt(p) for p in ps],fill=col(c),width=width,joint='curve')
def dot(c,o,r,ry=None):
    x,y=pt(o);ry=r if ry is None else ry
    d.ellipse([x-r,y-ry,x+r,y+ry],fill=col(c))
def frame(o,a=0,m=1):
    u,v=vec(a,m),vec(a+90,1)
    def P(x,y):return (o[0]+u[0]*x+v[0]*y,o[1]+u[1]*x+v[1]*y)
    def F(c,*args,s=None): poly(c,*[P(x,y) for x,y in zip(args[::2],args[1::2])],stroke=s)
    return P,F
K='100f26';D='211e38';B='373550';L='5b5c79';E='8e92ac'
R='7d2144';M='d73446';S='ff6752';G='ffbf5c';A='b36839';I='fff1ca';C='f5dcc0'
colors=['ff6577','a5baff','6eedff','4ef5ba','ffb643']
def ik(a,b,r,side):
    v=sub(b,a);h=min(r*.82, max(0,r*r-hypot(*v)**2/4)**.5)
    return add(mid(a,b),mul(norm(unit(v)),h*side))
def ribbon(ps,ws,cs):
    edges=[add(p,mul(norm(unit(sub(ps[min(i+1,len(ps)-1)],ps[max(0,i-1)]))),w)) for i,(p,w) in enumerate(zip(ps,ws))]
    edges2=[sub(mul(p,2),q) for p,q in zip(ps,edges)]
    poly(cs[0],*edges,*edges2[::-1],stroke=K)
    for i in range(len(ps)-1):
        poly(cs[1],mid(edges[i],ps[i],.33),mid(edges[i+1],ps[i+1],.33),ps[i+1],ps[i])
    line(cs[2],1,*[mid(p,q,.44) for p,q in zip(edges,ps)])
def tube(a,b,r,q,base,hi):
    u=unit(sub(b,a));n=norm(u)
    if n[1]<0:n=mul(n,-1)
    def corners(t):return sub(a,mul(n,r+t)),sub(b,mul(n,q+t)),add(b,mul(n,q+t)),add(a,mul(n,r+t))
    poly(K,*corners(1));dot(K,a,r+1);dot(K,b,q+1)
    poly(base,*corners(0));dot(base,a,r);dot(base,b,q)
    v,w,h,k=corners(0);poly(hi,v,w,mid(w,h,.32),mid(v,k,.47))
def leg(a,b,near):
    k=ik(a,b,17,-1)
    tube(a,k,7,6,D if near else K,B if near else D)
    tube(k,b,5,4,D,B if near else D)
    for t,c in [(.42,C),(.53,I),(.66,A)]:
        p=mid(k,b,t);n=mul(norm(unit(sub(b,k))),4.5);line(c,2,sub(p,n),add(p,n))
    p,f=frame(b)
    f(D,-5,-1,2,-3,6,0,10,2,11,5,-6,5,s=K)
    f(B,-3,0,1,-1,7,2,0,2);line(K,2,p(-5,5),p(10,5));line(L,1,p(6,2),p(8,2))
def arm(a,b,near,side):
    elbow=ik(a,b,15,side)
    tube(a,elbow,7,5,D if near else K,B if near else D)
    tube(elbow,b,5,3,D,B if near else D)
    for t,c,w in [(.78,K,6),(.74,C,4),(.7,I,2)]:
        p=mid(a,elbow,t);n=mul(norm(unit(sub(elbow,a))),5);line(c,w,sub(p,n),add(p,n))
    for t,c in [(.27,A),(.36,G),(.76,A),(.84,G)]:
        p=mid(elbow,b,t);n=mul(norm(unit(sub(b,elbow))),4);line(c,2,sub(p,n),add(p,n))
def fist(b):
    p,f=frame(b)
    f(B,-4,-2,-1,-5,3,-4,5,0,3,4,-3,4,-5,1,s=K)
    f(L,-3,-2,-1,-4,2,-3,3,0,1,0)
    line(D,1,p(-2,0),p(-1,3));line(D,1,p(1,0),p(2,3))
def cathead(o,angle,turn):
    flip=-1 if turn>.5 else 1
    p,f=frame(o,angle,flip)
    f(D,2,-9,10,-20,15,-24,16,-5,12,2,s=K)
    f(R,9,-10,14,-20,14,-9)
    f(D,-15,-4,-19,-11,-11,-9,-14,-14,-5,-10,3,-13,11,-10,16,-6,18,2,16,7,10,12,-2,12,-11,9,-16,5,-20,2,-15,1,-21,-4,s=K)
    f(B,-17,-5,-8,-7,-6,-10,5,-11,12,-8,15,-4,9,-7,10,-5,0,-7,4,-4,-6,-5,-4,-2,-11,-3)
    f(B,-12,-4,-15,-15,-15,-24,-11,-22,-2,-14,1,-8,s=K)
    f('a44a57',-12,-7,-13,-20,-3,-10,-7,-11,-6,-8)
    f(S,-12,-19,-6,-12,-11,-14)
    line(L,1,p(-14,-21),p(-13,-13));line(L,1,p(-2,-10),p(3,-11))
    f(B,-16,1,-10,0,-5,2,-11,2,-7,6,-14,4)
    if turn<.23 or turn>.85:
        f(K,-3,-5,1,-4,12,2,11,7,4,6,0,2)
        f('e2872a',0,-2,10,2,10,5,6,5,3,3)
        f('ffee76',2,-1,9,2,9,4,6,4,4,3)
        line(I,1,p(4,1),p(6,3));dot('ffffff',p(7,2),1)
        line(K,1,p(8,2),p(9,4));line(G,1,p(15,0),p(16,2))
        f(K,11,6,18,4,16,8)
        line(L,1,p(8,9),p(12,9));line(K,1,p(9,9),p(16,8))
    else:
        f(B,1,-8,10,-10,16,-3,13,1,15,5,5,3,-4,-2)
        line(L,1,p(3,-8),p(10,-9))
def blade(w,o,a,short=1):
    c=colors[w];p,f=frame(o,a,short)
    pole=w==2;heavy=w>2
    back=[-7,-8,-30,-10,-10][w]; guard=[6,7,40,17,35][w]
    f(A,back,-2,guard,-2,guard,2,back,2,s=K)
    line(G,1,p(back,-1),p(guard,-1))
    for k in range(back,guard,5):line(D,2,p(k,-1),p(k+1,1))
    f(G,back-3,-3,back+1,-3,back+1,3,back-3,3,s=K)
    if w==4:
        f(B,34,-16,50,-16,54,-12,54,11,51,16,34,16,31,11,31,-12,s=K)
        f(A,34,-11,51,-11,50,-7,34,-7);f(G,32,-14,52,-14,52,-11,32,-11)
        f(A,33,9,52,9,52,14,33,14);f(G,33,9,52,9,52,11,33,11)
        f(L,33,-6,51,-6,47,0,36,1)
        f(c,42,-7,49,0,42,7,35,0);f(R,42,-4,46,0,42,4,38,0);dot(I,p(42,0),1)
        line(I,1,p(35,-14),p(50,-14));line(G,1,p(53,-10),p(53,10))
        return
    if pole:
        f(M,43,-1,38,9,28,12,32,8,23,8,34,3,s=K)
        line(S,1,p(31,7),p(39,4))
    t=[36,53,70,76][w];r=[3,4,5,9][w];b=guard
    f('526394',b-1,-r+1,t-11,-r,t,0,t-11,r,b-1,r-1,s=K)
    f(c,b,-r+2,t-11,-r+1,t-1,0,b,0)
    f('daeaff',b,r-2,t-11,r-2,t-2,0,t-11,r-1,b,r-1)
    line('ffffff',1,p(b,-r+1),p(t-11,-r+1),p(t-1,0))
    if w==3:
        f('203959',b+3,-4,t-22,-2,t-12,0,t-22,3,b+3,4)
        for x in [27,37,47]:f(c,x-4,0,x,-2,x+4,0,x,2)
    q=r+4
    f(G,b-3,-q,b+2,-q-1,b+1,-3,b+5,0,b+1,3,b+2,q+1,b-3,q,b-2,0,s=K)
    dot(A,p(b,0),3);dot(c,p(b,0),2);dot(I,p(b,-1),1)

def k(x,h,l,b,f,u,v,a,off=(10,17,-12),bz=0,fz=0,turn=0,scale=1,jump=0):
    return (x,h,l,b,bz,f,fz,u,v,a,*off,turn,scale,jump)
# Keys use hip travel, stance, heel lifts, shoulder offset and two independent wrist targets.
idle=[
 k(-4,25,11,-22,14,-12,24,162,(19,12,-32)),
 k(-2,29,5,-18,17,12,20,7,(14,12,0)),
 k(-4,25,9,-24,20,-14,23,-14),
 k(-4,27,4,-23,15,7,18,-64),
 k(-5,24,9,-24,19,0,19,12)]
# prepare, contact, extension, transition to next anticipation
seq=[
 [
 (k(-9,21,15,-23,8,-20,13,169,(7,16,-72),fz=6),
 k(2,24,15,-23,21,-14,21,157,(28,7,-13),bz=2),
 k(5,21,16,-18,21,-9,8,-123,(17,19,27),bz=6)),
 (k(3,24,8,-8,21,-14,0,-110,(16,20,45),bz=8),
 k(10,26,13,1,26,23,11,14,(-8,19,143),fz=2),
 k(8,21,14,1,29,14,21,39,(-20,13,174))),
 (k(4,19,14,0,25,8,23,42,(3,16,-65),fz=5),
 k(12,17,19,-9,34,-16,16,173,(27,14,-8),bz=3),
 k(13,16,19,-12,34,-20,12,176,(20,17,3))),
 (k(6,18,11,-12,27,4,0,-74,(7,27,55),fz=4),
 k(15,29,13,-15,41,23,-4,28,(20,21,-28),bz=5,jump=6),
 k(17,19,16,-12,41,18,23,59,(20,-3,-51)))
 ],
 [
 (k(-10,28,0,-21,9,-15,9,-162,(21,12,0),fz=7),
 k(3,27,10,-21,24,22,12,-6,(-15,14,0)),
 k(7,24,14,-21,24,19,22,23,(-21,11,0),bz=3)),
 (k(1,20,13,-16,24,-2,29,29,(7,8,0)),
 k(4,32,5,-9,24,19,4,-41,(-16,24,0),bz=5),
 k(2,34,0,-10,23,17,-10,-77,(-11,24,0),fz=5)),
 (k(-9,23,4,-21,13,-12,14,-12,(24,7,0),fz=9),
 k(10,22,17,-21,34,26,5,0,(-21,10,0),bz=1),
 k(12,20,19,-21,34,27,7,0,(-22,6,0),bz=3))
 ],
 [
 (k(-12,24,4,-26,17,-24,18,-8,fz=4),
 k(1,26,13,-26,24,3,9,0),
 k(4,23,16,-26,24,4,10,2,bz=2)),
 (k(-5,21,9,-20,19,-22,21,-11,fz=8),
 k(15,20,18,-17,40,8,12,-4,bz=3),
 k(18,17,21,-15,40,9,13,-4,bz=6)),
 (k(4,22,1,-19,34,-19,16,13,turn=.20,scale=.66),
 k(7,13,18,-25,32,-3,18,7,turn=.04,scale=.94),
 k(1,14,13,-25,32,4,20,-4,scale=.53))
 ]]

def curve(a,b,t):
    t=max(0,min(1,t))
    return tuple(mix(x,y if i not in (9,12) or abs(y-x)<180 else y-360*(1 if y>x else -1),t*t*(3-2*t)) for i,(x,y) in enumerate(zip(a,b)))

# Key times in base combat ticks. Each arc has an anticipation, drive, bind, follow-through and exit.
sword=[
(0,k(-4,28,5,-23,18,3,9,-149)),
(4,k(-11,20,1,-23,18,-2,5,-164)),
(7,k(-10,21,-5,-23,25,2,-4,-151,fz=7)),
(8,k(-5,25,-4,-23,31,3,-9,-139,fz=4)),
(9,k(1,26,0,-23,34,5,-11,-125)),
(10,k(5,27,3,-23,34,9,-10,-99,bz=2)),
(11,k(8,25,9,-23,34,13,-4,-58,bz=3)),
(12,k(10,21,15,-23,34,15,3,-6,bz=4)),
(16,k(10,21,15,-23,34,15,3,-6,bz=4)),
(18,k(13,16,18,-23,34,13,10,13,bz=5)),
(21,k(14,13,19,-23,34,11,9,16,bz=5)),
(26,k(12,15,18,-23,34,9,10,13,bz=3)),
(32,k(8,18,13,-18,34,5,11,9,bz=5,scale=.83,turn=.13)),
(38,k(3,21,2,-10,34,-2,11,-21,scale=.37,turn=.48)),
(40,k(0,22,-4,-10,34,-7,12,-91,scale=.17,turn=.69)),
(42,k(-3,23,-7,-10,31,-10,10,-160,scale=.62,turn=.88,fz=4)),
(46,k(-6,21,-12,-10,25,-11,12,-178,turn=1,fz=7)),
(49,k(-5,18,-12,-10,25,-11,10,-174,turn=1,fz=9)),
(51,k(1,19,-10,-10,34,-15,9,-181,turn=.87,fz=4)),
(52,k(6,21,-5,-10,40,-16,9,-189,turn=.7)),
(53,k(11,22,2,-10,40,-12,9,-199,turn=.46,bz=2,scale=.88)),
(54,k(14,23,7,-10,40,-6,9,-223,turn=.22,bz=4,scale=.53)),
(55,k(16,22,11,-10,40,7,8,-321,turn=.07,bz=5,scale=.58)),
(56,k(17,21,14,-10,40,15,8,-363,bz=6)),
(61,k(17,21,14,-10,40,15,8,-363,bz=6)),
(64,k(19,17,18,-10,40,12,3,-378,bz=7,scale=.82,turn=.14)),
(68,k(17,16,15,-10,40,5,-1,-395,bz=5,scale=.62,turn=.18)),
(72,k(12,18,10,-10,40,8,1,-397,bz=2,scale=.75)),
(76,k(5,25,4,-21,40,10,2,-432,bz=4,scale=.94)),
(79,k(-1,29,1,-23,29,6,2,-476,fz=6)),
(83,k(-4,28,5,-23,18,3,9,-509))]
hammer=[
(0,k(-5,24,7,-24,19,-12,20,169)),
(5,k(-13,17,0,-24,19,-13,18,175,turn=.1)),
(9,k(-13,16,-8,-24,23,-15,15,178,fz=4,turn=.19)),
(10,k(-9,17,-8,-24,29,-15,14,178,fz=4,turn=.21)),
(11,k(-4,20,-4,-24,32,-16,12,175,turn=.18)),
(12,k(1,22,0,-24,32,-14,9,166,scale=.91,turn=.12)),
(13,k(6,23,6,-24,32,-8,11,139,scale=.68,bz=2)),
(14,k(10,23,12,-24,32,3,12,29,scale=.76,bz=3)),
(15,k(12,24,14,-24,32,12,10,-6,bz=4)),
(20,k(12,24,14,-24,32,12,10,-6,bz=4)),
(22,k(14,24,13,-24,32,14,5,-18,bz=5)),
(25,k(16,27,9,-23,32,16,2,-37,bz=6)),
(31,k(12,25,7,-15,32,14,5,-44,bz=5)),
(36,k(6,17,10,-14,32,11,11,-35)),
(41,k(4,13,13,-14,32,9,15,-25)),
(45,k(4,14,12,-14,32,10,10,-38)),
(49,k(6,28,2,-14,32,9,-4,-73,bz=2,fz=3)),
(52,k(7,31,-4,-12,30,6,-9,-110,bz=5,fz=10,jump=9)),
(55,k(7,30,-8,-11,27,3,-10,-136,bz=7,fz=14,jump=17)),
(57,k(7,28,-9,-12,29,3,-10,-143,bz=7,fz=15,jump=18)),
(58,k(8,27,-9,-12,33,3,-11,-142,bz=5,fz=12,jump=16)),
(59,k(10,27,-6,-14,36,5,-12,-134,bz=4,fz=8,jump=11)),
(60,k(11,27,-2,-16,38,7,-12,-116,bz=3,fz=3,jump=5)),
(61,k(12,25,6,-16,38,10,-10,-88)),
(62,k(13,21,13,-16,38,14,-4,-51)),
(63,k(14,15,18,-16,38,12,10,7)),
(69,k(14,15,18,-16,38,12,10,7)),
(72,k(16,10,21,-16,38,5,7,-3)),
(75,k(15,12,20,-16,38,7,8,0)),
(78,k(12,16,16,-16,38,10,11,6)),
(80,k(10,18,14,-16,38,8,13,7)),
(83,k(7,21,9,-24,38,2,14,33,bz=2,scale=.68)),
(85,k(2,22,7,-24,31,-5,14,95,scale=.34,fz=5)),
(88,k(-4,23,6,-24,21,-11,18,163,fz=2,scale=.86)),
(90,k(-5,24,7,-24,19,-12,20,169))]
def pose(w,t):
    frames=sword if w==3 else hammer
    if t<0:return frames[0][1]
    for idx,(ti,b) in enumerate(frames):
        if t<=ti:
            if idx==0:return b
            ta,a=frames[idx-1]
            z=(t-ta)/(ti-ta)
            if ti-ta>=4:z=z*z*(3-2*z)
            return tuple(mix(u,v,z) for u,v in zip(a,b))
    return frames[-1][1]

# Base ticks, contact, protected drive, protected bind.
tracks=[[[14,2,2,1],[13,3,2,1],[11,3,2,1],[19,6,3,2]],[[25,6,3,2],[23,6,3,2],[31,10,4,2]],[[27,7,3,2],[26,6,3,2],[34,11,4,3]],[[38,12,4,4],[45,18,5,5]],[[41,15,5,5],[49,22,5,6]]]


def sample(w,j,i):
    length,hit,drive,hold=tracks[w][j]
    if w>=3:
        return pose(w,i+(tracks[w][0][0] if j else 0))
    pre,impact,post=seq[w][j]
    if i<hit:
        z=i/hit
        key=curve(pre,impact,z**1.55)
    elif i<=hit+hold:
        key=impact
    else:
        z=(i-hit-hold)/(length-hit-hold)
        if z<.28:
            key=curve(impact,post,z/.28)
        else:
            nxt=seq[w][j+1][0] if j+1<len(seq[w]) else idle[w]
            z=(z-.28)/.72
            key=list(curve(post,nxt,z))
            for foot in (3,5):
                if abs(post[foot]-nxt[foot])>6:
                    key[foot+1]+=sin(z*pi)*4
    return key


def joint(w,key):
    x,h,l,b,bz,f,fz,u,v,a,U,V,A2,turn,sq,jump=key
    hip=(x,-h-jump);neck=(x+l,-h-24+.021*l*l-jump)
    wrist=add(neck,(u,v))
    front=add(neck,(U,V)) if w<2 else add(wrist,vec(a,[0,0,26,11,14][w]*sq))
    return hip,neck,wrist,front
def projected(key, view, w):
    if view == 0:
        return key
    x,h,l,b,bz,f,fz,u,v,a,U,V,a2,turn,sq,jump=key
    c,s=cos(view),sin(view)
    # Project the stance into the court before solving elbows, knees and grips.
    stride=.36+.64*c
    def angle(ang):
        ax,ay=vec(ang,1)
        dx=ax*c-.62*ay*s
        dy=ay+ax*.85*s
        return math.degrees(math.atan2(dy,dx))
    return (x*stride,h-x*s*.49,l*stride,b*stride-5*abs(s),bz-b*s*.49,
            f*stride+5*abs(s),fz-f*s*.49,u*c-6*s,v+u*s*.74+l*s*.48,angle(a),
            U*c+6*s,V+U*s*.74+l*s*.48,angle(a2),turn,sq,jump)


def front_head(o, angle, back):
    p,g=frame(o,angle)
    for sign in [-1,1]:
        _,ear=frame(o,angle,sign)
        ear(B,3,-10,14,-24,16,-19,15,-3,s=K)
        if not back:
            ear(R,6,-9,13,-20,14,-6)
            ear(S,11,-15,13,-20,13,-11)
    g(D,-19,-4,-13,-6,-9,-10,-3,-10,-1,-13,2,-10,10,-11,15,-5,19,-4,15,-2,19,2,13,4,10,8,3,12,-4,12,-13,7,-18,2,-15,1,s=K)
    g(B,-14,-5,-6,-9,1,-8,8,-10,14,-5,10,-5,14,-2,3,-5,4,-3,-7,-6,-4,-3)
    if back:
        g(B,-14,2,-4,4,3,3,14,1,9,6,-8,7)
        return
    for sign in [-1,1]:
        _,eye=frame(o,angle,sign)
        eye(K,2,4,13,-3,11,4,6,6)
        eye(G,4,3,11,-1,9,4,6,4)
        dot(I,p(8*sign,2),1)
        line(K,1,p(7*sign,2),p(7*sign,4))
    g(K,-3,6,3,6,0,8)


def motion_trail(w,step,tick,view):
    length,hit,drive,hold=tracks[w][step]
    if w<3 or tick<hit-2 or tick>=hit+hold:
        return
    def tip(at,dist):
        time=(tracks[w][0][0] if step else 0)+at
        key=projected(pose(w,time),view,w)
        wrist=joint(w,key)[2]
        return add(wrist,vec(key[9],dist*key[14]))
    reach=76 if w==3 else 53
    end=min(tick,hit)
    span=3.25*(1-max(0,tick-hit)/hold)
    for i in range(16,0,-1):
        a=end-span*i/16
        b=end-span*(i-1)/16
        inner=reach-(1-i/17)*13
        poly(colors[w],tip(a,inner),tip(a,reach),tip(b,reach),tip(b,inner))
        line(I,1,tip(a,reach),tip(b,reach))


def bake_pose(w,step,tick,view):
    global d
    source=(pose(w,0) if w>=3 else idle[w]) if tick<0 else sample(w,step,tick)
    key=projected(source,view,w)
    im=Image.new('RGBA',(W,H));d=ImageDraw.Draw(im)
    x,h,l,b,bz,f,fz,u,v,a,U,V,A2,turn,sq,jump=key
    motion_trail(w,step,tick,view)
    hip,n,ha,hb=joint(w,key)
    if view==0:
        limit=max(0,sin(radians(a))*[36,53,70,76,54][w]*sq)+abs(cos(radians(a)))*[3,4,5,8,16][w]
        lift=max(0,ha[1]+limit-1)
        ha=add(ha,(0,-lift))
        if w>=2:hb=add(hb,(0,-lift))
        if w==0:hb=(hb[0],min(hb[1],-max(1,36*sin(radians(A2)))))
    prev=sample(w,step,max(0,tick-5))
    lag=source[0]+source[2]-prev[0]-prev[2]
    _,hit,_,hold=tracks[w][step]
    z=tick-hit
    delay=max(0,min(1,(z+2)/5))*max(0,1-max(0,z-hold)/9)
    t=tick+sum(q[0] for q in tracks[w][:step])
    beat=sin(t*.21+w)
    tail=[add(hip,p) for p in [(-4,1),(-17,6),(-28,4),(-33,-2),(-34,-10+4*beat),(-29,-16+4*beat),(-22,-15+4*beat)]]
    for c,wd in [(K,9),(D,7),(B,4)]:line(c,wd,*tail);dot(c,tail[-1],wd//2)
    line(L,1,*[add(z,(-2,-2)) for z in tail[3:]])
    leg(add(hip,(4,1)),(f,-5-fz-jump),False)
    leg(add(hip,(-4,1)),(b,-5-bz-jump),True)
    # Silk streams behind the neck, with delayed recoil at the tips.
    for i in (1,0):
        ps=[]
        for q in range(10):
            z=q/9
            ps.append(add(n,(-7-z*(55-9*i+lag*.30-delay*17),-3+z*(-11+20*i-abs(lag)*.26-19*delay)+z*6*sin(8*z-t*.19+i*2))))
        ribbon(ps,[3,5,5,6,6,6,5,4,3,0],(R,M,S))
    near=add(n,(-6+9*turn,6));far=add(n,(7-9*turn,6))
    behind=view<-.5 and math.sin(radians(a))<-.25
    if behind:
        blade(w,ha,a,sq)
    if w<2:
        arm(far,hb,False,max(-1,min(1,(U-6)/10)))
        if w==0:blade(0,hb,A2)
        fist(hb)
    tube(hip,n,9,round(8+3*abs(cos(pi*turn))),D,B)
    p,g=frame(hip,l*2)
    g(D,-9,-4,4,-2,-2,18,-28,9,-20,5,s=K)
    g('d9c9bf',-14,3,-3,4,-4,16,-25,9)
    g(B,-12,4,-4,7,-8,12,-17,8,-10,10,-8,8)
    line(C,4,p(6,-22),p(-5,-4));line(K,1,p(4,-22),p(-7,-4))
    g(R,-11,-4,10,-4,11,1,-11,1,s=K);line(M,2,p(-9,-3),p(8,-3))
    g(M,1,-2,5,0,4,13,-1,17,0,10,s=K)
    dot(K,p(1,-2),5);dot(G,p(1,-2),4);dot(A,p(1,-2),2);dot(I,p(0,-3),1)
    if w>=2: arm(far,hb,False,max(-1,min(1,(hb[0]-far[0])/9)))
    tube(add(n,(-7,-2)),add(n,(8,1)),5,5,R,M)
    line(S,2,add(n,(-8,-4)),add(n,(5,0)),add(n,(10,-2)))
    head=add(n,(5-10*turn,-11))
    if behind:
        arm(near,ha,True,max(-1,min(1,(u+8)/10)))
        if w>=2:fist(hb)
        fist(ha)
    if abs(view)>1.4:
        front_head(add(n,(0,-11)),l*.25,(view<0)!=(turn>.55))
    else:
        cathead(head,1+l*.45-4*turn+3*delay,turn if view>=0 or turn>.2 else .35)
    if not behind:
        arm(near,ha,True,max(-1,min(1,(u+8)/10)))
        blade(w,ha,a,sq)
        if w>=2:fist(hb)
        fist(ha)
    box=im.getbbox()
    assert min(box[:2])>0 and box[2]<W and box[3]<H,(w,step,tick,view,box)
    tip=add(ha,vec(a,[36,53,70,76,46][w]*sq))
    return im.crop(box),box[0]-X,box[1]-Y,list(map(round,(*ha,*tip)))


def generate(out):
    out.mkdir(exist_ok=True,parents=True)
    data=[]
    width=2048
    for w,kind in enumerate(('Twins','Magic','Spear','Greatsword','Hammer')):
        frames=[]
        for view in [-2,-1,0,1,2]:
            frames.append(bake_pose(w,0,-1,view*pi/4))
            for j,(length,*_) in enumerate(tracks[w]):
                for i in range(length+1):
                    frames.append(bake_pose(w,j,i,view*pi/4))
        # Stable height-sorted shelves. Leave padding between mipmapped crops.
        sheet=Image.new('RGBA',(width,4096))
        boxes=[None]*len(frames)
        x=y=4
        height=0
        for i in sorted(range(len(frames)),key=lambda n:-frames[n][0].height):
            src,dx,dy,_=frames[i]
            if x+src.width+4>width:
                y+=height+8
                x=4
                height=0
            assert y+src.height+4<=4096
            sheet.paste(src,(x,y))
            boxes[i]=[x,y,src.width,src.height,dx,dy]
            x+=src.width+8
            height=max(height,src.height)
        name='Combo'+kind
        high=(y+height+7)//4*4
        sheet.crop((0,0,width,high)).save(out/(name+'.png'))
        data.append(dict(name=name,rows=high,timing=sum(tracks[w],[]),boxes=sum(boxes,[]),anchors=[n for frame in frames for n in frame[3]]))
        print(name,len(frames),width,high,flush=True)
    (out/'ComboFrames.json').write_text(json.dumps(dict(clips=data),separators=(',',':'))+'\n',encoding='utf8')


if __name__=='__main__':
    generate(Path(__file__).resolve().parents[2]/'Assets'/'Resources'/'Moonwell')
