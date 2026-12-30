# The eye basalt: `python ojos.py ../../art/textures`. The stone with its eyes shut (EyeBasalt.png), what is behind their lids (EyeBasaltOpen.png: black, and its arteries) and
# where each of them is (EyeBasalt.txt: x, y from the bottom, half its width, its height, how it leans). The light in them, what they do and how they look about is drawn by the game (game/Eyes.cs).
# 512 x 512, and its sides meet
import zlib,struct,random,math,sys
W,H=512,512; random.seed(23)
def rgb(h): return tuple(int(h[i:i+2],16) for i in (0,2,4))
ST=[rgb(c) for c in '05040a 0c0a13 13111d 1b1828 242035 2e2942 3a3451 494263 5d5579 776e93'.split()]
def mix(a,b,k): return tuple(int(a[i]+(b[i]-a[i])*k) for i in range(3))
INK=rgb('030207'); SC=[rgb(c) for c in '3a3148 241d30 15101e 0b0811 050308'.split()]
BY=[[(v+.5)/16 for v in r] for r in ((0,8,2,10),(12,4,14,6),(3,11,1,9),(15,7,13,5))]
def noise(nx,ny):
    g=[[random.random() for _ in range(nx)] for _ in range(ny)]
    def at(x,y):
        fx,fy=x*nx/W,y*ny/H; i,j=int(fx),int(fy); fx-=i; fy-=j; fx=fx*fx*(3-2*fx); fy=fy*fy*(3-2*fy)
        a,b=g[j%ny],g[(j+1)%ny]; p=a[i%nx]+(a[(i+1)%nx]-a[i%nx])*fx; q=b[i%nx]+(b[(i+1)%nx]-b[i%nx])*fx
        return p+(q-p)*fy
    return at
wr=lambda a,n:(a+n/2)%n-n/2
def scatter(far,tries=5000):
    s=[]
    for _ in range(tries):
        x,y=random.random()*W,random.random()*H
        if all(wr(x-a,W)**2+wr(y-b,H)**2>far*far for a,b in s): s.append((x,y))
    return s
def cells(seeds,warp,far):
    nx,ny,mx,my=noise(32,32),noise(32,32),noise(86,86),noise(86,86); T=16
    own=[[0]*W for _ in range(H)]; edge=[[0.]*W for _ in range(H)]
    about=[[[(k,a,b) for k,(a,b) in enumerate(seeds) if abs(wr(a-(i+.5)*T,W))<far*2.4+T and abs(wr(b-(j+.5)*T,H))<far*2.4+T] for i in range(W//T)] for j in range(H//T)]
    for y in range(H):
        for x in range(W):
            X=x+(nx(x,y)-.5)*warp+(mx(x,y)-.5)*warp*.35; Y=y+(ny(x,y)-.5)*warp+(my(x,y)-.5)*warp*.35
            d0=d1=1e9; i=j=0
            for k,a,b in about[y//T][x//T]:
                dx=(X-a+W/2)%W-W/2; dy=(Y-b+H/2)%H-H/2; d=dx*dx+dy*dy
                if d<d0: d1,j=d0,i; d0,i=d,k
                elif d<d1: d1,j=d,k
            a,b=seeds[i]; c,e=seeds[j]
            own[y][x]=i; edge[y][x]=(d1-d0)/(2*math.hypot(wr(c-a,W),wr(e-b,H))+1e-9)
    return own,edge
stones=scatter(43); own,edge=cells(stones,15,43)
fac=scatter(19); fown,_=cells(fac,7,19); tilt=[(random.uniform(-.2,.2),random.uniform(-.2,.2),random.uniform(-1,1)) for _ in fac]
f1,f2,f3=noise(64,64),noise(128,128),noise(18,18)
height=[[0.]*W for _ in range(H)]
for y in range(H):
    for x in range(W):
        e=edge[y][x]
        a,b=fac[fown[y][x]]; tx,ty,lift=tilt[fown[y][x]]
        height[y][x]=(lambda k:k*k*(3-2*k))(min(1,e/11))*2.6+tx*wr(x-a,W)+ty*wr(y-b,H)+lift*1.3+f1(x,y)*2.2+f2(x,y)*.7
def crack(x,y,a,n,w):
    for k in range(n):
        i,j=int(x)%W,int(y)%H
        if edge[j][i]<5: return
        height[j][i]-=2.6
        if w and k<n*.6: height[j][(i+1)%W]-=1.8
        a+=random.uniform(-.55,.55); x+=math.cos(a); y+=math.sin(a)
        if k==n//2 and w: crack(x,y,a+random.choice((-1,1))*.9,n//3,0)
for _ in range(147): crack(random.random()*W,random.random()*H,random.uniform(.3,2.8),random.randrange(12,38),random.random()<.45)
for _ in range(1120):
    x,y,r=random.randrange(W),random.randrange(H),random.choice((1,1,1.5,2,2.6))
    if edge[y][x]<r+3: continue
    for v in range(-3,4):
        for u in range(-3,4):
            q=(u*u+v*v)/(r*r)
            if q<=1: height[(y+v)%H][(x+u)%W]-=(1-q*.6)*r
L=(-.55,-.7,.48); tone=[[0]*W for _ in range(H)]
for y in range(H):
    for x in range(W):
        gx=(height[y][(x+1)%W]-height[y][(x-1)%W])/2; gy=(height[(y+1)%H][x]-height[(y-1)%H][x])/2
        l=(-gx*L[0]-gy*L[1]+L[2])/math.sqrt(gx*gx+gy*gy+1)
        t=1.6+max(0,l)*5.6+(f3(x,y)-.5)*2.4+min(0,height[y][x]-4)*.25
        t-=max(0,1-edge[y][x]/6.5)**1.6*2.9
        tone[y][x]=max(1,min(9,int(t+(BY[y%4][x%4]-.5)*.55+.5)))
# lone dots are swept into what is about them
for _ in range(1):
    new=[r[:] for r in tone]
    for y in range(H):
        for x in range(W):
            n=[tone[(y+v)%H][(x+u)%W] for u,v in ((1,0),(-1,0),(0,1),(0,-1))]
            if tone[y][x] not in n: new[y][x]=sorted(n)[1]
    tone=new
# the eyes: each whole on its own stone, large first
class Eye: pass
eyes=[]
def fits(x,y,a,h,tl):
    i=own[y][x]
    for k in range(20):
        u,v=math.cos(k*math.pi/10)*(a+2),math.sin(k*math.pi/10)*(h*1.35+1)
        X,Y=int(x+u-v*tl)%W,int(y+v+u*tl)%H
        if own[Y][X]!=i or edge[Y][X]<1.5: return False
    return all((wr(x-e.x,W)/(1.95*(a+e.a)))**2+(wr(y-e.y,H)/(2.7*(h+e.h)))**2>1 for e in eyes)      # (their lights do not meet)
for a,h,many in ((24,13,5),(16,9,8),(11,6,15),(7,4,12)):
    for t in range(60000):
        if not many: break
        x,y,tl=random.randrange(W),random.randrange(H),random.uniform(-.22,.22)
        if fits(x,y,a,h,tl): e=Eye(); e.x,e.y,e.a,e.h,e.tl=x,y,a,h,tl; eyes.append(e); many-=1
VEINS=[rgb('b05ac8'),rgb('7c3a98'),rgb('4c2464')]
def web(e):
    if hasattr(e,'web'): return e.web
    d=random.Random(e.x*31+e.y+3); m={}; a,h=e.a,e.h
    def edge_(x): q=max(0,1-(x/a)**2); return -h*q**.62,h*.78*q**.8
    def grow(x,y,tx,ty,deep,free):
        px_,py_=round(x),round(y); path=[(px_,py_)]; n=0; phase=d.random()*6; w=d.uniform(.55,.95)
        while abs(px_-tx)>.5 and n<a:
            sx=1 if tx>px_ else -1; want=py_+(ty-py_)/max(1,abs(tx-px_))+math.sin(n*w+phase)*.8
            ny=py_+max(-1,min(1,round(want-py_))); nx=px_+sx
            top,bot=edge_(nx)
            if not top+.8<ny<bot-.8: ny=max(math.ceil(top+1),min(math.floor(bot-1),ny))
            if n>=free and any((nx+u,ny+v) in m and (nx+u,ny+v) not in path[-3:] for u in (-1,0,1) for v in (-1,0,1)): break      # it does not run into another
            path.append((nx,ny)); px_,py_=nx,ny; n+=1
        for k,p in enumerate(path): m[p]=min(m.get(p,9),min(2,deep+(1 if k>len(path)*.6 else 0)))
        return path
    for side in (-1,1):
        lanes=max(2,round(h*.46)); main=[]
        for k in range(lanes):
            ty=(-.72+1.3*(k+.5)/lanes)*h; mid=abs(ty)<h*.35
            n=side*(1 if mid else d.uniform(.72,.86)); x=n*a*.96; top,bot=edge_(x); y=0 if mid else (top+1 if ty<0 else bot-1)
            main.append(grow(x,y,side*a*.12,ty,0 if mid else 1,3))
        for p in main:                                    # twigs, up or down, between one and the next
            for k in range(2,len(p),2):
                if 1: v=d.choice((-1,1)); x,y=p[k]; grow(x,y+v,x-side*d.randrange(2,5),y+v*d.randrange(2,5),2,1)
    for _ in range(a*5):                                  # and fine ones where there is still room
        x=d.choice((-1,1))*d.uniform(.5,.95)*a; top,bot=edge_(x)
        if bot-top<4: continue
        y=d.uniform(top+1,bot-1); X,Y=round(x),round(y)
        if any((X+u,Y+v) in m for u in (-1,0,1) for v in (-1,0,1)): continue
        s_=1 if x>0 else -1; grow(X,Y,X-s_*d.randrange(3,7),Y+d.randrange(-3,4),2,0)
    e.web=m; return m
shut=[[ST[t] for t in r] for r in tone]; behind=[[(0,0,0)]*W for _ in range(H)]
for e in eyes:
    a,h,tl=e.a,e.h,e.tl
    for v in range(-a-6,a+7):
        for u in range(-a-6,a+7):
            X,Y=(e.x+u)%W,(e.y+v)%H; U=u+v*tl; V=v-u*tl; n=U/a
            if abs(n)>1: continue
            k=1-n*n; top=-h*k**.62; bot=h*.78*k**.8
            if top-1<=V<=bot+1:
                lv=3.9-n*n*2.6-max(0,V/h)*.6; c=SC[max(0,min(4,int(lv+(BY[Y%4][X%4]-.5)*.8+.4)))]
                vein=web(e).get((round(U),round(V))) if a>8 else None; behind[Y][X]=VEINS[vein] if vein is not None else c
            if bot-1<V<=bot+1.2 and abs(n)<.93: shut[Y][X]=INK                 # where it closes
            elif bot+1.2<V<=bot+2.4 and abs(n)<.8: shut[Y][X]=ST[min(9,tone[Y][X]+1)]
def png(path,px):
    h,w=len(px),len(px[0]); raw=b''.join(b'\0'+bytes(c for p in r for c in p) for r in px)
    def ch(t,d): return struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    open(path,'wb').write(b'\x89PNG\r\n\x1a\n'+ch(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+ch(b'IDAT',zlib.compress(raw,9))+ch(b'IEND',b''))
D=sys.argv[1].rstrip('/')+'/'
png(D+'EyeBasalt.png',shut); png(D+'EyeBasaltOpen.png',behind)
open(D+'EyeBasalt.txt','w',newline='\n').write(''.join('%d %d %d %d %.3f\n'%(e.x,H-1-e.y,e.a,e.h,e.tl) for e in eyes))
print({a:sum(e.a==a for e in eyes) for a in (24,16,11,7)},len(stones),'stones')
