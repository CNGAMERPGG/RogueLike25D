"""Bake projected single-sword poses from Moonwell's own joint and costume rig."""
import json
from pathlib import Path
from math import pi, cos, sin
from PIL import Image
import GenerateCombos as rig

k, lerp = rig.k, rig.curve
rest = rig.idle[1]
draw = k(-6,19,15,-21,18,-5,21,161,(-3,20,0),turn=.28,fz=1)
guard = k(-2,19,5,-18,23,16,18,-73,(15,14,0))
N = 13
SIZE = 2048

def between(keys, frame):
    for (ta,a),(tb,b) in zip(keys, keys[1:]):
        if ta <= frame <= tb:
            return lerp(a,b,(frame-ta)/(tb-ta))
    return keys[-1][1]

def pose(track, t):
    ph=t*pi/6
    if track==0:
        wave=cos(ph)
        return k(-2,28+wave,5,-18,17,12,19+wave,8+3*wave,(14,12,0))
    if track==1:
        stride=cos(ph)
        return k(0,23+abs(stride)*4,13,-7+25*stride,7-25*stride,
                 -12-7*stride,22,154+stride*11,(7+12*stride,14+7*stride,0),
                 bz=max(0,13*sin(ph)),fz=max(0,-13*sin(ph)))
    if track==31:
        return between([(0,rig.seq[1][0][2]),(4,k(0,22,7,-18,17,23,11,125,(-3,19,0))),
                        (8,k(-4,20,10,-19,18,12,17,152,(-3,19,0))),(12,draw)],t)
    if track>=29:
        # The blade exits the same scabbard used in the recovery and charge tracks.
        low=track==29
        return between([(0,draw),(3,draw),(4,k(-8,16,18,-24,12,5,21,161,(-7,19,0))),
            (5,k(-3,17,21,-31,23,18,19,64 if not low else -79,(-14,18,0),fz=7)),
            (6,k(10,16 if low else 29,23 if low else 6,-32,41,23,10 if low else 2,-6 if low else -52,(-23,14,0),bz=4)),
            (8,k(13,19 if low else 35,16 if low else -3,-31,42,15,15 if low else -10,26 if low else -104,(-25,18,0),bz=6)),
            (10,k(5,23,8,-18,33,13,16,55 if low else -40,(-4,10,0),bz=6)),(12,rest)],t)

    move,r=divmod(track-2,3)
    d=r*4
    if move==0:
        pre=k(-10-r*4,27-d,10-r*6,-25,24,-16,7,-161,(19,15,0),fz=d,turn=r*.25)
        hit=k(3+d,27-d,10+d,-21-d,24+d,22,12,-6,(-15-d,14,0),bz=d)
        post=k(7+d,24-d,14+d,-21,24+d,19,22,23+d,(-21,11,0),bz=3+r)
        return between([(0,rest),(3,pre),(4,k(-6,22-d,7,-24,23,-3,5,-122,fz=6)),
            (5,k(2,21,16,-23,28,17,10,-55)),(6,hit),(7,hit),(9,post),(12,rest)],t)
    if move==1:
        pre=k(-3-d,22-d,13,-17,24,0,22,110-r*12,(12,7,0),turn=.4,fz=d)
        hit=k(4+d,24,15+d,-22,27+d,18,12,1,(-15-d,14,0),bz=d)
        post=k(9,28+d,4,-20,27,12,1,-54-d,(-18,22,0),bz=3+r*2)
        return between([(0,rest),(3,pre),(5,k(0,19-d*.45,15,-23,24,20,25,44)),(6,hit),(7,hit),(9,post),(12,rest)],t)
    if move==2:
        pre=k(-4-d,17-r*3,17,-24,27,-3,28,48,(13,7,0),fz=d*.5)
        hit=k(4+d,30+d,5,-19,25,21,3,-41,(-16,24,0),bz=3+d)
        high=k(1,34+d,-3,-17,22,13,-9,-81-d,(-16,21,0),fz=3+d,bz=d)
        return between([(0,rest),(4,pre),(5,k(3,21,13,-20,28,22,17,15)),
                        (6,hit),(8,high),(10,k(0,29,3,-13,20,22,3,-45)),(12,rest)],t)
    if move==3:
        pre=k(-4-d,30+r*2,-2-r*3,-21,26,6,-10,-116-d,(7,-4,0),fz=4+d)
        hit=k(9,15-r*2,19,-25,32,14,10,12+r*3,(10,7,0),bz=3+r*2)
        return between([(0,rest),(3,pre),(4,k(0,31,6,-25,30,16,-6,-90,(12,-3,0))),
            (5,k(6,26,13,-26,33,21,3,-43,(18,3,0),bz=2)),(6,hit),(8,hit),
            (10,k(7,15,15,-23,30,11,15,19,(-2,14,0))),(12,rest)],t)
    if move==4:
        pre=k(-9-d,23-r*2,5,-22,12,-14,14,-12,(24,7,0),fz=8+r)
        hit=k(10+d,22-r*2,17+r*2,-21-d,34+d,26+d,5,0,(-21-d,10,0),bz=1+d)
        return between([(0,rest),(3,pre),(4,pre),(6,hit),(8,hit),
            (10,k(6,20,10,-16,24,11,15,8,(4,8,0),bz=6)),(12,rest)],t)
    if move==5:
        # Compression, tucked roll, then a sliding heel plant.
        pre=k(-6,14,14,-21,20,-12,20,162,(11,18,0))
        mid=k(4,11-r,19+r*3,-28,31,-15,11,173,(-4,19,0),bz=6+r*2,fz=4+r*3,turn=.12*r)
        post=k(6,12,19,-28,26,-17,15,166,(16,11,0),bz=5)
        return between([(0,rest),(3,pre),(5,mid),(7,mid),(9,post),(12,rest)],t)
    if move==6:
        pre=k(-4,13,19,-23,20,-11,19,149,(9,16,0))
        mid=k(1,25,10,-21,24,-9,-4,-133,(14,8,0),bz=8+d,fz=15+d)
        return between([(0,rest),(2,pre),(4,k(0,31,6,-17,17,-8,4,-128,(9,1,0))),
            (6,mid),(8,k(2,24,11,-22,23,18,5,-39,(-15,22,0),bz=13+d,fz=6+d)),(10,pre),(12,rest)],t)
    if move==7:
        impact=k(-6-d*.4,19-r*2,4,-23,25,14,14,-67-r*7,(13,12,0),fz=1)
        return between([(0,rest),(3,guard),(5,guard),(6,impact),(8,guard),
                        (10,k(-3,24,8,-17,23,18,12,-44)),(12,rest)],t)
    deep=k(-7-r*3,21-r*3,14+r*2,-24,22,-7,21,158,(-6,21,0),turn=.24+r*.08)
    return between([(0,rest),(2,k(0,22,10,-21,18,20,15,125,(-2,17,0))),
        (4,draw),(6,deep),(9,deep),(12,draw)],t)

def roll(t,view):
    # Solve each limb again in its projected plane as the knees tuck up
    # and the tail extends out of the rotation. Keep the scarf trailing.
    im=Image.new('RGBA',(rig.W,rig.H))
    rig.d=rig.ImageDraw.Draw(im)
    a=(t-2)/8*2*pi
    tuck=sin(a/2)
    c,s=cos(view),sin(view)
    base=31+7*tuck
    def p(x,y,lane=0):
        fwd=cos(a)*x-sin(a)*y
        z=sin(a)*x+cos(a)*y
        return (fwd*c-lane*s,z-base+.48*(fwd*s+lane*c))
    hip=p(-6,9)
    neck=p(7,-9+5*tuck)
    tail=[hip]+[p(-9-i*4,8+10*sin(i*.82-a*.6)) for i in range(1,8)]
    for color,width in [(rig.K,9),(rig.D,7),(rig.B,4)]:
        rig.line(color,width,*tail)
    scarf=[neck]+[(neck[0]-i*7*c+2*sin(a+i),neck[1]+8*sin(i*.58-a)-i*3*s) for i in range(1,8)]
    rig.ribbon(scarf,[4,5,6,6,6,5,2,0],(rig.R,rig.M,rig.S))
    for side in (-1,1):
        leg=p(-16+side*6,24-20*tuck,side*8)
        knee=p(13,17-tuck*8,side*8)
        rig.tube(hip,knee,7,5,rig.D,rig.B)
        rig.tube(knee,leg,5,4,rig.D,rig.B)
        rig.dot(rig.C,rig.mid(knee,leg,.63),4)
        rig.tube(leg,p(-10+side*6,27-20*tuck,side*8),4,3,rig.K,rig.D)
    rig.tube(hip,neck,10,10,rig.D,rig.B)
    rig.dot(rig.G,p(1,6,7),4)
    rig.dot(rig.R,neck,10)
    head=p(12,-16+5*tuck)
    if abs(s)>.92:
        rig.front_head(head,25*sin(a),s*cos(a)<0)
    else:
        rig.cathead(head,a*180/pi+18,.33 if s<0 else 0)
    wrist=p(11,3,9)
    rig.arm(neck,wrist,True,.8)
    angle=161+18*sin(a)-s*35
    rig.blade(1,wrist,angle)
    rig.fist(wrist)
    tip=rig.add(wrist,rig.vec(angle,53))
    box=im.getbbox()
    assert min(box[:2])>0 and box[2]<rig.W and box[3]<rig.H
    return im.crop(box),box[0]-rig.X,box[1]-rig.Y,list(map(round,(*wrist,*tip)))

def bake(out):
    out.mkdir(parents=True,exist_ok=True)
    sources=[]
    original=rig.sample
    try:
        for track in range(32):
            for view in range(-2,3):
                rig.sample=lambda w,j,t: pose(track,t)
                for t in range(N):
                    try:
                        img,dx,dy,anchors=roll(t,view*pi/4) if track==18 and 3<=t<=9 else rig.bake_pose(1,0,t,view*pi/4)
                    except AssertionError:
                        print('pose',track,view,t,flush=True)
                        raise
                    sources.append((img,dx,dy,anchors))
    finally:
        rig.sample=original
    table=[None]*len(sources)
    page=0
    sheet=Image.new('RGBA',(SIZE,SIZE))
    x=y=2
    high=0
    def save():
        sheet.crop((0,0,SIZE,y+high+2)).save(out/f'katana{page}.png')
    for j in sorted(range(len(table)),key=lambda i:-sources[i][0].height):
        tile,dx,dy,anchors=sources[j]
        w,h=tile.size
        if x+w+2>SIZE:
            x=2
            y+=high+3
            high=0
        if y+h+2>SIZE:
            save()
            page+=1
            sheet=Image.new('RGBA',(SIZE,SIZE))
            x=y=2
            high=0
        high=max(high,h)
        sheet.paste(tile,(x,y))
        table[j]=[page,x,y,w,h,dx,dy,*anchors]
        x+=w+3
    save()
    # Verify every crop and pivot survives the sort.
    pages=[Image.open(out/f'katana{i}.png') for i in range(page+1)]
    for (tile,dx,dy,anchors),(pg,x,y,w,h,ox,oy,*a) in zip(sources,table):
        assert [dx,dy,*anchors]==[ox,oy,*a]
        assert pages[pg].crop((x,y,x+w,y+h)).tobytes()==tile.tobytes()
    payload=dict(pages=page+1,stride=N*5,cells=[n for c in table for n in c])
    (out/'katana.json').write_text(json.dumps(payload,separators=(',',':'))+'\n',encoding='utf8')
    print('PASS',len(sources),'directional poses,',len(pages),'sheets')

if __name__=='__main__':
    import sys
    bake(Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[2]/'Assets'/'Resources'/'SwordDojo')
