"""Resident portraits. Design coordinates in mm, eye line at Z=0. Faces look down -Y."""
from tailor import *
from math import exp, sqrt, atan2
from mathutils import Matrix

# width, projection towards the viewer and occipital depth at each section
sections = smooth([
    (-112,5,73,-63),(-108,21,87,-37),(-98,39,92,-5),(-81,54,89,24),
    (-63,63,92,51),(-45,66,93,73),(-25,73,91,89),(-9,75,89,97),
    (6,74,87,100),(22,73,92,102),(47,76,88,100),(73,71,79,93),
    (94,59,61,80),(109,39,38,61),(117,20,14,36),(119,2,-9,14)],4)
# station, skin midtone, shadow around eyes, lip colour, socket depth, lower face width
traits = {
    1:('8e9581','39323a','483334',16,1.10),
    2:('c0b7a5','644c49','674644',12,1.04),
    3:('f1d7bd','b26962','922132',8,.88),
    4:('a1b1ad','393c47','51414d',13,.89),
    5:('e3d8c0','31242c','822435',11,1.15),
    6:('ac957b','382b2a','423034',15,.98),
    7:('dec4aa','996759','711528',9,.94),
}

def blend(a,b,t):
    t=min(1,max(0,t))
    return bytes(round(p+(q-p)*t) for p,q in zip(bytes.fromhex(a),bytes.fromhex(b))).hex()

def sculpt(role,cy,cz,scale,tilt=0,roll=0):
    start=len(verts)
    skin,socket,lip,recess,jaw=traits[role]
    def profile(z):
        for i,(h,w,f,b) in enumerate(sections[1:]):
            if h>=z:
                a=sections[i]
                t=(z-a.x)/(h-a.x)
                return a.lerp(sections[i+1],t)
        return sections[-1]
    def skull(x,z,p=None):
        _,w,f,b=profile(z) if p is None else p
        w*=1+(jaw-1)*max(0,min(1,-z/65))
        u=abs(x)
        # Forehead, hollow sockets, glabella, zygoma, buccal hollow,
        # nasolabial fold, muzzle, philtrum, mentolabial crease and chin.
        def g(a,h,r,d):return exp(-((u-a)/r)**2-((z-h)/d)**2)
        relief=(recess*g(32,0,21,14)-7*g(30,17-.055*u,25,8)
            -5*g(5,14,11,10)-8*g(43,-21,21,13)+5*g(53,-48,12,17)
            -7*g(0,-61,34,19)-6*g(0,-95,24,9)+2*g(0,-82,22,6)
            +2.8*g(21-.4*(z+44),-56,3.7,15)+1.7*g(0,-54,3,6)
            -15*g(0,-19,9,29)-20*g(0,-36,12,9)-10*g(12,-40,6.7,6.2))
        if role in (1,6):
            relief+=6*g(49,-49,17,19)-5*g(0,-19,8,27)-3*g(0,-94,26,12)
        return w,f,b,relief
    def surface(x,z):
        w,f,b,r=skull(x,z)
        ca=sqrt(max(0,1-(x/w)**2))
        return (b-f)*.5-(b+f)*.5*ca+r*ca
    def spot(x,z,lift=0):
        return (x,surface(x,z)-lift,z)
    def trace(p,widths,c,n=7):
        sweep([spot(*v) for v in p],widths,c,n,3)
    # Denser loops around lids and lips. Paint follows the volumes, including
    # the orbital rims and the greasepaint on the performer's cheeks.
    rows=[]
    N=112
    for h,w,f,b in sections:
        row=[]
        w*=1+(jaw-1)*max(0,min(1,-h/65))
        for j in range(N):
            a=tau*j/N
            x=w*sin(a)
            r=skull(x,h,(h,w,f,b))[3] if cos(a)>0 else 0
            row.append((x,(b-f)*.5-(b+f)*.5*cos(a)+r*cos(a),h))
        rows.append(row)
    k=len(faces)
    rings(rows,skin)
    for i,row in enumerate(rows[:-1]):
        for j,(x,y,z) in enumerate(row):
            if y>-25:continue
            u=abs(x)
            def stain(a,h,w,d):return exp(-((u-a)/w)**2-((z-h)/d)**2)
            shade=blend(skin,socket,.94*stain(32,-3,24,18)+.36*stain(54,-50,14,24)+.23*stain(0,-81,27,8))
            shade=blend(shade,'aa534f' if role in (3,5,7) else '774c51',.31*stain(45,-28,19,14)+.25*stain(12,-43,19,11))
            if role==5:
                shade=blend(shade,'67162b',.71*stain(35,-56+.36*(u-29),16,10))
            colors[k+1+i*N+j]=(shade,True)
    for s in (-1,1):
        # Alae and nostrils nest against the projected bridge.
        trace([(6*s,-44,1),(10*s,-43,1.4),(14*s,-43.5,1)],[.71,1.87,.57],'392832')
        if role==7:continue
        ball(s*74,1,-16,10,16,32,skin,14)
        sweep([(s*76,-8,-38),(s*82,3,-23),(s*83,8,5),(s*80,-5,12),(s*76,-15,1)],
              [2,3,3.4,3,1],skin)
        ball(s*81,-7,-12,3,6,12,socket,12)
        if role==2 and s==1:continue
        # Curved almond opening inset between two rolled eyelids.
        width={1:15.2,2:16.5,3:16,4:15.7,5:14.7,6:15.4}[role]
        height={1:4.9,2:6.6,3:4.6,4:6.4,5:5.3,6:4.8}[role]
        slope={1:-1.4,2:-2.1,3:5.1,4:-3,5:1.4,6:1.5}[role]
        cx={1:31,2:32,3:29,4:31,5:31,6:29}[role]*s
        def lid(u,v):
            x=cx+s*width*u
            z=slope*u+height*v*(1-u*u)**.67
            return spot(x,z,3+6.2*(1-u*u)*(1-.45*v*v))
        us=[j/12 for j in range(-12,13)]
        # Eyes are patches, with no back cap or exposed sphere.
        def sheet(grid,c):
            n=len(grid[0])
            add([v for row in grid for v in row],[(a,a+1,a+n+1,a+n) for r in range(len(grid)-1)
                 for a in range(r*n,r*n+n-1)],c)
        sheet([[lid(u,v/4) for u in us] for v in range(-4,5)],'b2aaa1' if role!=6 else '423332')
        ix,iy,iz=lid(-.078,.02)
        ball(ix,iy-1.2,iz,5.7,2.25,height*.99,'855429' if role==3 else '36282b',16)
        ball(ix,iy-3,iz,1.4 if role==3 else 3.55,1.3,height*.81,black,14)
        ball(ix-1.6,iy-4.1,iz+2,1.34,.73,1.27,yellow if role in (3,6) else bone,8)
        for v in (-1,1):
            edge=[lid(u,v) for u in us]
            tube(edge,[.75+(1-u*u)*(1.25 if v==1 else .78) for u in us],skin if v<0 else '38232a',7)
            trace([(s*x,z*v+slope*(x-32)/18,1.4) for x,z in [(15,5),(27,10),(39,10),(51,4)]],
                [.32,1.15,1.06,.29],socket)
        brow={1:14,2:21,3:14,4:23,5:27,6:11}[role]
        trace([(s*x,z,2.3) for x,z in [(11,brow),(24,17),(39,20+s),(51,19),(61,12)]],
              [1.2,3.8,3.1,2.2,.38],'35272a' if role!=1 else '51483e')
        if role in (1,6):
            for j in range(3):
                trace([(s*44,-13-j*2,1),(s*53,-14-j*4,1),(s*62,-9-j*5,.8)],[.19,.55,.18],blend(socket,skin,.64),5)
            trace([(s*18,-42,1),(s*26,-52,1),(s*33,-68,1),(s*35,-75,.3)],[.18,.8,.44,.2],blend(socket,skin,.52),5)
        if role==3:
            trace([(s*15,-2,3),(s*39,6,6),(s*55,12,3),(s*68,23,1)],[.8,2.2,2.6,.28],'571426')
            for j in range(3):
                trace([(s*(35+j*3),-29-j*6,1.8),(s*51,-24-j*6,1.9),(s*64,-16-j*5,1.7)],
                    [.4,2.1,.43],'a12524')
        if role==5:
            for sign in (-1,1):
                trace([(s*31,sign*9,3),(s*34,sign*19,2),(s*36,sign*29,2),(s*40,sign*43,1)],
                     [6.1,4,2.1,.3],'372431')
            trace([(s*23,-61,4),(s*40,-52,3),(s*50,-39,2),(s*52,-30,1)],
                 [4.2,3.6,1.5,.26],lip)
    if role==3:
        trace([(0,22,1),(0,31,1),(0,41,1)],[.21,3.4,.3],'99202a')
    if role==5:ball(0,-112,-34,16,15,14,'9e2731',20)
    # Lips following the actual maxilla, with paired peaks and a recessed seam.
    span={1:32,2:29,3:26,4:29,5:42,6:30,7:28}[role]
    opening={1:5,2:2,3:1.1,4:13,5:7,6:2,7:1.4}[role]
    smile={1:-4,2:-2,3:4,4:-6,5:15,6:-3,7:0}[role]
    def mouth(u):
        return -66+smile*u*u+.95*sin(5*u)+.65*sin(3*u)
    us=[j/20 for j in range(-20,21)]
    tube([spot(span*u,mouth(u),2.4) for u in us],[.6+opening*(1-u*u) for u in us],'251921',10)
    for v in (-1,1):
        edge=[]
        for u in us:
            z=mouth(u)+v*((opening+1.7)*(1-u*u)+(2*exp(-((abs(u)-.29)/.19)**2) if v==1 else 0))
            edge.append(spot(span*u,z,3.25))
        tube(edge,[.58+(3.3 if v<0 else 2.65)*(1-u*u) for u in us],lip,10)
    if role in (1,5):
        for j in range(-4,4):
            u=(j+.5)/5
            z=mouth(u)+opening*(1-u*u)-1
            length=(12 if role==1 and abs(j+.5)==2.5 else 3.4+sin(j)*1.3)
            x,y,z=spot(span*u,z,opening*(1-u*u)+2.25)
            tube([(x,y,z+1),(x,y-1,z-length)],[span*.124,.45 if length>7 else span*.11],'cbb891',8)
    if role==7:
        for j in range(5):
            x=-28+j*11
            for sign in (-1,1):
                trace([(x,-66+sign*9,3),(x+5,-66,7),(x+11,-66-sign*10,3)],[.96,1.2,1.03],'3b1721',6)
                ball(*spot(x,-66+sign*9,2),1.45,1.6,1.65,'671629',7)
    # Apply a rigid local placement, never stretch the completed head.
    rotation=Matrix.Rotation(tilt,3,'X') @ Matrix.Rotation(roll,3,'Y')
    for i in range(start,len(verts)):
        x,y,z=verts[i]
        x*={1:.99,2:.97,3:.93,4:.92,5:1.04,6:.93,7:.95}[role]
        z*={1:1.04,2:1.02,3:.98,4:1.06,5:.96,6:1.09,7:1}[role]
        verts[i]=Vector((0,cy,cz))+rotation @ Vector((x,y,z))*(.001*scale)
