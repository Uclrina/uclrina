"""Curved profiles and fitted details, in metres. Repeatable, separate per asset."""
from meshkit import *

def smooth(P,steps=4):
    P=list(map(Vector,P))
    result=[]
    for i in range(len(P)-1):
        a,b,c,d=P[max(i-1,0)],P[i],P[i+1],P[min(i+2,len(P)-1)]
        for k in range(steps):
            t=k/steps
            result.append(b+.5*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*(b-c)+d-a))))
    return result+[P[-1]]

def sweep(P,R,c,n=9,steps=4):
    ps=smooth([(*p,r) for p,r in zip(P,R)],steps)
    tube([p.xyz for p in ps],[max(.0004,p.w) for p in ps],c,n)

def drape(x,y,P,c,frequency=14,amp=.063):
    profile=smooth([(*p,0) if len(p)==3 else p for p in P])
    rows=[]
    for z,w,d,cy in profile:
        row=[]
        for k in range(frequency*6):
            a=tau*k/(frequency*6)
            h=frequency*a+.5*sin(a*3+4*z)+.39*sin(6*a-3*z)
            f=1+amp*(cos(h)+.42*cos(2*h+.2)+.35*cos(7*a+z*7))
            row.append((x+w*f*cos(a),y+cy+d*f*sin(a),z+.008*cos(5*a+z*8)))
        rows.append(row)
    rings(rows,c)

def circ(x,y,z,w,h,r,c):
    tube([(x+w*cos(tau*k/48),y,z+h*sin(tau*k/48)) for k in range(49)],r,c,7)

from mathutils.bvhtree import BVHTree
patterns={}
def cloth_tree(key,start):
    patterns[key]=BVHTree.FromPolygons(verts,faces[start:])

def piping(key,x,y,z,r,c):
    path=[]
    for j in range(145):
        a=tau*j/144
        v=Vector((cos(a),sin(a),0))
        p=patterns[key].ray_cast(Vector((x,y,z)),v)[0]
        if p is not None:path.append(p+v*r*.45)
    if len(path)>2:tube(path,r,c,6)

def trim(x,y,z,w,h,c,turns=5,key=None):
    def contact(p):
        if key is not None:
            hit=patterns[key].ray_cast((p[0],-1,p[2]),(0,1,0))[0]
            if hit is not None:return hit-Vector((0,.002,0))
        return p
    path=[]
    for i in range(61):
        a=tau*i/60
        r=.73+.24*cos(a*turns)
        path.append(contact((x+r*w*sin(a),y-.004*cos(a*turns),z+r*h*cos(a))))
    tube(path,.0037,c,5)
    ball(*contact((x,y,z)),.011,.009,.011,gold,8)

def fringe(P,n,l,c,spread=.016):
    for j in range(n):
        u=j/n; a=Vector(P[0]).lerp(Vector(P[1]),u)
        a.y+=rng(-spread,spread)
        b=a+Vector((rng(-.016,.016),-.01,-l*rng(.74,1.19)))
        tube([a,a.lerp(b,.56)+Vector((.007,-.009,0)),b],[.004,.005,.001],c,5)

def suit(c,hem,collar=True):
    start=len(faces)
    drape(0,0,[(hem,.339,.239),(hem+.155,.306,.218),(.81,.216,.165),(.99,.182,.14),(1.14,.206,.16),(1.36,.254,.158),(1.426,.202,.133),(1.47,.104,.104)],c)
    cloth_tree("coat",start)
    for z in [hem+.026,hem+.043,hem+.122]:
        piping("coat",0,0,z,.005,brass)
    for s in [-1,1]:
        if collar:
            sweep([(s*.086,-.071,1.485),(s*.118,-.151,1.395),(-s*.087,-.173,1.17),(-s*.157,-.108,1.072)],[.029,.024,.021,.016],brass)
        for k in range(4):
            a=k*.34+.155
            trim(s*.296*sin(a),-.245*cos(a),hem+.083,.023,.031,brass,5,"coat")
    loft(0,0,[(1.006,.215,.167),(1.112,.221,.175)],'392127')
    for z in (1.019,1.102):hoop(0,0,z,.223,.174,.006,gold)
    for k in range(16):
        a=k*tau/16
        ball(.225*sin(a),-.178*cos(a),1.06,.014,.013,.015,brass,8)
    circ(0,-.189,1.061,.048,.038,.009,gold)
    ball(0,-.193,1.061,.035,.015,.027,'385452')

def face(y,z,w,c,clown=False):
    # Continuous skull, jaw and cheek planes. Negative relief at orbits and temples.
    rows=[]
    for t,r,d,offset in smooth([(-1,.16,.19,-.34),(-.89,.5,.54,-.26),(-.57,.69,.77,-.095),(-.25,.86,.89,-.03),(-.07,1,.97,0),(.19,.94,1,0),(.45,.99,.994,.03),(.76,.81,.827,.041),(.96,.432,.516,.048),(1.02,.028,.031,.04)]):
        row=[]
        for j in range(80):
            from math import exp
            a=tau*j/80; u=sin(a)*r
            def g(x,b,s,h):return exp(-((abs(u)-x)/s)**2-((t-b)/h)**2)
            depth=.29*g(.419,.167,.255,.19)-.12*g(.48,.378,.304,.084)-.14*g(.57,-.119,.28,.118)+.14*g(.58,-.376,.222,.154)-.19*g(0,-.015,.126,.33)-.085*g(.16,-.481,.267,.137)
            row.append((w*u,y+w*(offset-d*cos(a)+depth*max(cos(a),0)),z+w*1.26*t))
        rows.append(row)
    rings(rows,c)
    for s in (-1,1):
        x=.414*s*w
        ball(x,y-.828*w,z+.18*w,.264*w,.159*w,.206*w,'211d23')
        ball(x,y-.949*w,z+.18*w,.126*w,.075*w,.112*w,'806354' if clown else '98b39e')
        ball(x,y-1.021*w,z+.18*w,.05*w,.024*w,.064*w,yellow if clown else glow)
        for j in [-1,1]:
            sweep([(x+w*s*t,y-w*(1.03-t*.25-.095*abs(t)),z+w*(.176+j*.143*(1-(t/.254)**2)+t*.25)) for t in [-.257,-.127,0,.14,.26]],[.002,.007,.009,.006,.002],wine if clown else '435657',7,2)
        for j in range(4):
            sweep([(x+s*w*.069*j,y-w*(.962-.036*j),z+w*.053),(x+s*w*(.06*j-.036),y-w*(1.052-.029*j),z-.024),(x+s*w*(.053*j-.085),y-w*(.982-.052*j),z-rng(.044,.074))],[.004,.003,.0005],'392832' if clown else '46574d',6)
        ball(.955*w*s,y+.02,z,.022,.032,.049,c)
    ball(0,y-1.137*w,z-.022,.027,.035,.023,c)

def kilt():
    face(0,1.623,.144,'819183')
    for s in (-1,1):
        for i in range(14):
            x=s*rng(.107,.155)
            sweep([(x,.02,1.782),(x*1.11,.013,1.639),(x*1.07,-.028,1.534),(x*1.25,-.064,rng(1.33,1.485))],[.011,.012,.008,.001],'302931',6,2)
        for j in range(4):
            x=.33*s+(j-1.5)*.035
            sweep([(x,-.568,1.39),(x,-.642,1.38),(x,-.701,1.363),(x,-.73,1.323)],[.019,.016,.014,.01],'859583')
            sweep([(x,-.713,1.357),(x,-.752,1.31),(x-.011*s,-.769,1.254)],[.013,.009,.0006],'4b4239')
        sweep([(.291*s,-.553,1.38),(.255*s,-.61,1.351),(.251*s,-.646,1.336)],[.025,.017,.008],'859583')
        for r,c in [(.142,brass),(.121,'473230'),(.105,blue)]:
            circ(.33*s,-.515,1.337,r,r,.01,c)
        for j in range(7):
            a=tau*j/7
            trim(.33*s+.124*cos(a),-.531,1.337+.124*sin(a),.018,.018,gold)
    for j in range(42):
        a=tau*j/42
        sweep([(.034*sin(a),.034*cos(a),1.901),(.124*sin(a),.124*cos(a),1.87),(.212*sin(a),.212*cos(a),1.774)],[.007,.008,.003],'762326',5,2)
    charm=len(verts)
    for j in range(6):
        z=1.728-j*.038
        tube([(-.03,-.252,z),(.023,-.252,z-.009),(.016,-.252,z-.025),(-.022,-.252,z-.018)],.003,red,5)
    fringe([(-.036,-.244,1.481),(.048,-.244,1.481)],16,.034,'bc9256')

    joint("Charm",(0,-.231,1.768),charm)

def optics():
    optic=len(verts)
    rubber="222830";rust="c55626"
    for y,r,c in [(-.118,.253,grey),(-.162,.228,brass),(-.211,.206,grey),(-.247,.182,'948570'),(-.268,.157,grey),(-.28,.101,brass),(-.303,.078,black)]:
        circ(0,y,1.997,r,r,.006,c)
    for j in range(72):
        a=tau*j/72
        line((.244*cos(a),-.128,1.997+.244*sin(a)),(.224*cos(a),-.169,1.997+.224*sin(a)),.004,grey)
    ball(0,-.301,1.997,.069,.039,.069,'122735',26)
    ball(-.023,-.339,2.018,.017,.005,.009,white)
    joint("Optic",(0,0,1.997),optic)
    for s in [-1,1]:
        for k in range(4):
            sweep([(.178*s,.085,1.921),((.316+.052*k)*s,.118,1.962),((.42+.063*k)*s,.139,1.549),((.352+.056*k)*s,.142,.987-.089*k),(.113*s,.104,.994)],[.017,.016,.013,.012,.013],rubber if k%3 else '865332',8,7)
        for x,y,z,r in [(.241,0,1.641,.098),(.533,.015,1.052+.12*s,.067),(.215,-.127,.56,.066)]:
            for q,f,c in [(1,.86,grey),(1.11,.69,ink),(1.15,.43,rust),(1.22,.225,black)]:
                tube([(x*s,y,z),(x*s,y-r*q,z)],r*f,c,20)
            for j in range(6):
                a=j*pi/3
                ball(x*s+.73*r*cos(a),y-r*1.06,z+.73*r*sin(a),.007,.006,.007,bone,8)
        for a,b in [((.241*s,0,1.641),(.533*s,.015,1.052+.12*s)),((.533*s,.015,1.052+.12*s),(.448*s,-.243,.456+.12*s)),((.088*s,0,.985),(.215*s,-.127,.56)),((.215*s,-.127,.56),(.205*s,.065,.135))]:
            for u in (-1,1):
                A=Vector(a)+Vector((u*.044,-.04,0)); B=Vector(b)+Vector((u*.037,-.041,0))
                line(A,B,.013,grey)
                line(A.lerp(B,.16),A.lerp(B,.56),.021,'41444c')
                for q in [.17,.52,.81]: line(A.lerp(B,q),A.lerp(B,q+.023),.024,brass)
        for j in range(3):
            sweep([(.176*s,-.107,1.666),(.119*s,-.134,1.416),((.089+.018*j)*s,-.121,1.174),(.073*s,-.087,.956)],[.009,.011,.008,.007],grey if j!=1 else rust,8)
        for k in range(9):
            ball(.092*s,-.136,1.465+.023*k,.008,.009,.008,grey,8)

def plume(j):
    a=(j-4)*.512
    d=Vector((sin(a),0,cos(a))); u=Vector((cos(a),0,-sin(a)))
    root=Vector((0,.375,1.115)); curl=.36*sin(a)
    points=[(0,.13,.54),root+d*.39-u*(.038*sin(a))+Vector((0,.07,-.155)),root+d*.68-u*.089*curl,root+d*.9+u*.018*curl,root+d*1.061+u*.117*curl+Vector((0,-.088,.019)),root+d*1.133+u*.096*curl+Vector((0,-.131,.064))]
    path=smooth(points,6)
    widths=[p.x for p in smooth([(.084,0),(.099,0),(.153,0),(.131,0),(.062,0),(.002,0)],6)]
    fur=['713826','8e4928','ab6332','c48652']
    tube(path[:21],widths[:21],fur[1+j%2],16)
    tube(path[20:],widths[20:],'dfc8a5',16)
    for k in range(133):
        l=random.randint(6,26)
        t=k*2.39996
        v=u*cos(t)+Vector((0,sin(t),0))
        c=random.choice(fur[1:]) if l<rng(15,21) else random.choice(['c8ac85','e1caa5',bone])
        tube([path[l]+v*widths[l]*.83,path[l+2]+v*widths[l+2]*1.07,path[l+4]+v*(widths[l+4]+rng(.003,.015))+u*.016*curl],[.017,.022,.0006],c,5)

def mask():
    for s in [-1,1]:
        sweep([(.11*s,-.125,1.711),(.155*s,-.097,1.754),(.179*s,-.058,1.849),(.236*s,-.003,2.024)],[.028,.034,.023,.002],'9b422f')
        for j in range(9):
            sweep([(.127*s,-.141,1.703),(.196*s,-.103,1.72-.019*j),(.237*s,-.084,1.783-.032*j)],[.017,.021,.001],bone,6)
        for j in range(6):
            sweep([(.022*s,-.235,1.542+j*.004),(.141*s,-.221,1.563+j*.007),(.262*s,-.184,1.527+j*.019)],[.0024,.0017,.0004],brass,5)
        fringe([(.212*s,-.148,1.288),(.245*s,-.148,1.288)],12,.136,red)
        trim(.339*s,-.326,.87,.085,.091,gold,7,("fox",s))
        for j in range(6):trim(.33*s+.057*sin(j),-.317,.981+.042*j,.023,.032,brass,5,("fox",s))
        sweep([(.105*s,-.167,1.695),(.154*s,-.174,1.72),(.192*s,-.132,1.795)],[.014,.017,.001],ink)
        for j in range(4):
            a=j*.017
            sweep([(.075*s,-.111,1.786),((.179+a)*s,-.052,1.638),((.188+a)*s,-.147,1.424),((.29+a)*s,-.194,1.239)],[.035,.028,.019,.001],'271d22')
