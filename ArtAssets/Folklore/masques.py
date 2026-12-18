"""Fitted masks in local portrait millimetres. The original head stays intact."""
from math import sin, cos, tau, pi, exp, sqrt
from mathutils import Vector, Matrix
from tailor import add, ball, tube, smooth, sweep, verts
from portrait import blend
from camellia import paint

def fit(fox,cy,cz,scale,tilt,roll):
    first=len(verts)
    extent=76 if fox else 66
    def edges(x):
        u=abs(x)
        if fox:
            top=45-17*sin(min(1,u/70)*pi)**2+29*(u/76)**5
            low=-46+16*sin(u*pi/48)**2-7*sin(u*pi/74)**2+45*(u/76)**5
            return low,top
        return -97+77*(u/66)**2.48,60-41*(u/66)**2
    def point(x,z,lift=0):
        u=abs(x)
        def g(a,b,w,d):return exp(-((u-a)/w)**2-((z-b)/d)**2)
        depth=107-.0077*x*x+5*g(41,-17,23,14)+3*g(30,14,23,9)
        depth+=13*g(0,-14,12,29)+(17 if fox else 10)*g(0,-34,14,12)
        depth+=5*g(0,-62,27,22)-4*g(31,1,17,10)
        if fox:depth+=15*(u/76)**4+6*g(56,43,22,23)
        else:depth+=12*g(53,13,20,44)+7*g(21,41,15,30)+16*g(57,-30,17,27)
        return (x,-depth-lift,z)
    def socket(x):
        u=abs(x)
        if fox:
            t=max(0,min(1,(u-10)/44))
            h=-5+15*t**1.5
            half=8.5*sin(t*pi)**.76 if 0<t<1 else 0
        else:
            r=14 if x>0 else 12
            h=.8 if x>0 else -1.1
            half=(8.1 if x>0 else 6.9)*sqrt(max(0,1-((u-30)/r)**2))
        return h-half,h+half
    def coating(x,z):
        u=abs(x)
        lo,hi=socket(x)
        margin=max(z-hi,lo-z)
        bottom,top=edges(x)
        edge=min(top-z,z-bottom,extent-u)
        if fox:
            c=blend('fff2d9','b88163',.46*(u/extent)**4+.24*exp(-((z+21)/13)**2))
            c=blend(c,'b22524',max(0,1-margin/9)*min(1,max(0,(u-6)/7))*min(1,max(0,(60-u)/10)))
            c=blend(c,'45121b',max(0,1-edge/3))
        else:
            halo=exp(-((u-30)/22)**2-((z-1)/20)**2)
            patina=.53+.2*sin(.33*x+.1*z)*cos(.37*z)+.13*sin(.72*z+x)
            c=blend('ccc8a8','49615a',.15+.34*patina+.43*exp(-max(0,edge)/8))
            c=blend(c,'121b23',1.37*halo+.56*exp(-max(0,edge)/3))
            for j in range(3):
                a=22+9*j+1.2*sin(z/7+j)
                c=blend(c,'192629',.92*exp(-((u-a)/(2+j%2))**2-((z+15)/(23+7*j))**2))
        return c
    # Connected front with openings in the eye line. Bridge every boundary
    # to the lining, including the inside edges of the apertures.
    points=[];polys=[];indices={};rim={}
    def vertex(x,z):
        index=(x,round(z,6))
        if index not in indices:
            indices[index]=len(points)
            paint(first+len(points),coating(x,z),.49 if fox else .59)
            points.append(point(x,z))
        return indices[index]
    previous=None
    for x in range(-extent,extent+1,2):
        low,high=edges(x)
        lo,hi=socket(x)
        column=[vertex(x,low+(lo-low)*j/22) for j in range(23)]
        column+=[vertex(x,hi+(high-hi)*j/18) for j in range(19)]
        if previous:
            for j in range(len(column)-1):
                if j==22:continue
                face=(previous[j],column[j],column[j+1],previous[j+1])
                polys.append(face)
                for a,b in zip(face,face[1:]+face[:1]):
                    if (b,a) in rim:del rim[b,a]
                    else:rim[a,b]=True
        previous=column
    n=len(points)
    add(points+[(x,y+2.8,z) for x,y,z in points],
        polys+[tuple(i+n for i in reversed(q)) for q in polys]+[(b,a,a+n,b+n) for a,b in rim],
        '431e21' if fox else '172525')
    def cord(path,r,c,lift=.8):
        curve=smooth(path,4)
        tube([point(x,z,lift) for x,z in curve],r,c,6)
    def mark(path,widths,c,lift=1.2):
        knots=smooth([(*p,w) for p,w in zip(path,widths)],5)
        tube([point(x,z,lift) for x,z,w in knots],[max(.075,w) for x,z,w in knots],c,7)
    def oval(x,z,rx,rz,r,c,lift=1):
        tube([point(x+rx*cos(tau*k/48),z+rz*sin(tau*k/48),lift) for k in range(49)],r,c,8)
    for s in (-1,1):
        # Two ties return from the perimeter to behind the hair.
        for h in (1,10):
            sweep([point(s*(extent-3),h,0),(s*79,-46,h+1),(s*78,0,h-2),(s*64,41,h+4)],
                  [2.6,3.2,3.1,2.2],'681525' if fox else '252221',7)
        for i in (0,1):
            tube([point(s*x,edges(x)[i],.2) for x in range(0,extent+1,2)],1.35 if fox else 1.8,
                 '8d1d22' if fox else '403932',7)
        if fox:
            for i in (0,1):
                tube([point(s*x,socket(x)[i],.4) for x in range(10,55,2)],1.6 if i else 1.2,'270f19',8)
            # Red lacquer flames, with a narrow gilt inner edge.
            for path,r in [
                ([(6,9),(19,16),(40,18),(61,28),(75,66)],[.2,3.2,4.2,5,.1]),
                ([(38,19),(56,23),(63,36),(62,46)],[.4,2.4,2.4,.1]),
                ([(12,-17),(29,-21),(51,-14),(68,5)],[.1,2.5,3.6,.15]),
                ([(26,-28),(42,-26),(53,-20)],[.1,2.1,.15]),
                ([(48,-29),(53,-34),(54,-26),(65,-13)],[.2,1.85,2.5,.2])]:
                mark([(s*x,z) for x,z in path],r,'ad1722')
            cord([(s*11,18),(s*24,23),(s*46,25),(s*57,32)],.86,'da9647')
            mark([(s*6,4),(s*9,-8),(s*6,-21),(s*2,-32)],[.1,1.7,1.1,.1],'bd3027')
            for x,z,r in [(62,13,3.1),(66,19,1.6),(63,-5,1.6)]:
                ball(*point(s*x,z,1.4),r,r*.68,r,'d9a355',10)
            # Chips running in from the edge of the porcelain.
            cord([(s*42,edges(42)[0]),(s*39,-34),(s*40,-32),(s*34,-29),
                  (s*36,-25),(s*31,-24)],.46,'5e3727')
        else:
            r=14 if s>0 else 12
            for i in (0,1):
                tube([point(x*s,socket(x*s)[i],.48) for x in range(30-r,31+r,2)],2.2,'12191b',8)
            for j in range(3):
                x=s*(22+9*j)
                h=(-31,-54,-65)[j]+5*s
                mark([(x,-9),(x+s,-17),(x-2*s,h*.76),(x,h)],[2.6,2.3,1.1,.2],'1b2729',.72)
            for x,z in [(51,20),(56,-18),(43,-48),(24,-80),(26,37)]:
                oval(s*x,z,3.1,3.1,1,'734329')
                ball(*point(s*x,z,1.6),2.4,1.3,2.4,'413931',10)
                cord([(s*x-1.3,z-.8),(s*x+1.3,z+.8)],.49,'998567',3)
    if fox:
        # Split black nose, long vertical lacquered jewel and pointed gilding.
        for s in (-1,1):
            mark([(0,-41),(s*5,-37),(s*9,-35),(s*3,-35),(0,-36)],
                 [1.4,3.6,1.6,2,2.6],'271725',2)
            mark([(0,10),(s*6,23),(s*4,33),(0,42)],[.1,2.2,1.4,.2],'ae1723')
        ball(*point(0,26,1),3.9,2.6,9,'641927',14)
        ball(*point(0,26,3.4),1.15,.8,5,'f3a444',10)
        cord([(-29,29),(-24,34),(-20,32),(-12,38),(-8,36)],.5,'74452a')
    else:
        # A recessed black drain where the mouth should be. Broken vertical
        # bars have staggered tips, with oxidised brass and a split flange.
        ball(*point(0,-63,2),21,6,25,'0e1019',32)
        for k,c,r in [(0,'20201e',3.4),(2,'7e5034',1.9),(4,'374f49',1.3)]:
            oval(0,-63,20+k,24+k,r,c,6-k*.84)
        for j in range(-3,4):
            x=j*5.45
            dz=23*sqrt(1-(x/20)**2)
            for s in [-1,1]:
                gap=3+4*cos(2.1*j+s)**2
                path=[point(x,-63+s*dz,6),point(x+.9,-63+s*dz*.66,10),
                      point(x-.6,-63+s*gap,11)]
                sweep(path,[2,1.68,.53],'99866c' if j%2 else '725943',8)
        for x in [-9,9]:
            oval(x,-31,2.1,3.5,1,'46443c')
            ball(*point(x,-31,.9),2.1,1.2,3.2,'192123',9)
        cord([(-18,56),(-12,38),(-16,33),(-5,21),(-8,15),(-4,4),(-10,-5),(-6,-15)],1.05,'3a2927')
        cord([(-15,33),(-27,27),(-29,21),(-40,19),(-48,11)],.72,'302622')
        for x,z in [(-13,39),(-10,28),(-6,18),(-5,7)]:
            sweep([point(x-4,z-2),point(x-4,z-2,3),point(x+4,z+2,3),point(x+4,z+2)],
                  [1,1.1,1.1,1],'785338',7)
    rotation=Matrix.Rotation(tilt,3,'X') @ Matrix.Rotation(roll,3,'Y')
    for i in range(first,len(verts)):
        verts[i]=Vector((0,cy,cz))+rotation @ Vector(verts[i])*(.001*scale)
    return first
