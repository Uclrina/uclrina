"""Three female portraits. Local coordinates in mm. Front is -Y, eyes at z=0."""
from portrait import blend
from tailor import *
from math import sqrt, exp
from mathutils import Matrix
from bisect import bisect_left

def paint(index,c,r=.66):
    pigment[index]=(*(component/255 for component in bytes.fromhex(c)),r)

def sheet(nx,ny,sample,reverse=False):
    # Open patches run from inner to outer corner, then from lower to upper rim.
    points=[]
    quads=[]
    for j in range(ny+1):
        for i in range(nx+1):
            k=len(points)
            p,c,r=sample(i/nx,j/ny)
            paint(len(verts)+k,c,r)
            points.append(p)
            if i and j:
                q=(k-nx-2,k-nx-1,k,k-1)
                quads.append(q[::-1] if reverse else q)
    add(points,quads,'ead5ca')

def portrait(role,cy,cz,scale,tilt=0,roll=0):
    start=len(verts)
    wet=role==4
    bride=role==7
    base,rose,shade={
        3:('ffe8df','fc8074','af4351'),
        4:('e2dfdf','c27480','70465f'),
        7:('ffe7d7','f87b66','a65656')}[role]
    # Separate mental eminence, mandibular angle, cheek and temples.
    sections=smooth([(-101,3,78,-67),(-99,12,86,-53),(-93,23,91,-25),
        (-83,34,92,21),(-71,44,93,48),(-56,54,94.5,69),(-37,63,95,84),
        (-23,68,94,95),(-10,69,92,99),(3,68,91,101),(23,69,93,103),
        (51,72,87,100),(77,65,76,92),(99,49,56,72),(114,26,25,50),(119,2,-5,18)],6)
    heights=[p.x for p in sections]
    def profile(z):
        i=min(len(sections)-1,max(1,bisect_left(heights,z)))
        return sections[i-1].lerp(sections[i],(z-heights[i-1])/(heights[i]-heights[i-1]))
    def relief(x,z):
        u=abs(x)
        def g(a,h,w,d):return exp(-((u-a)/w)**2-((z-h)/d)**2)
        return ((4.2 if wet else 3.4)*g(30,1,22,13)-2*g(27,14,22,10)
            -6.4*g(39,-19,24,20)-4.2*g(0,-56,27,17)-2.1*g(0,-88,21,9)
            +1.4*g(0,-74,15,6)+.85*g(0,-46,2.6,7)-.9*g(4,-49,2.9,6)
            -9*g(0,-15,8.7,29)-13*g(0,-30,9.5,9.4)-6*g(10,-35,5.7,5)
            -.68*g(31,-8,14,3.8)+.18*g(31,-12,15,3.7))
    def spot(x,z,lift=0):
        _,w,f,b=profile(z)
        return (x,(b-f)*.5+sqrt(max(0,1-(x/w)**2))*(relief(x,z)-(b+f)*.5)-lift,z)
    rows=[]
    n=144
    for z,w,f,b in sections:
        row=[]
        for j in range(n):
            a=tau*j/n
            x=w*sin(a)
            u=abs(x)
            depth=(b-f)*.5-(b+f)*.5*cos(a)
            if cos(a)>0:
                depth+=relief(x,z)*cos(a)
                def g(px,h,r,d):return exp(-((u-px)/r)**2-((z-h)/d)**2)
                c=blend(base,rose,.43*g(42,-17,22,14)+.26*g(0,-32,12,7)+.43*g(0,-59,20,9))
                c=blend(c,shade,(.46 if wet else .35)*g(35,1,24,10)+.39*g(46,2,13,7)+.09*g(31,-11,15,3))
                c=blend(c,'9e645f',.19*g(9,-18,5,16)+.19*g(0,-38,14,3)+.14*g(0,-70,13,4))
                c=blend(c,'fff9ee',.56*g(30,-8,11,1.9)+.46*g(0,-27,3,5)+.28*g(0,-10,3,12))
                paint(len(verts)+len(rows)*n+j,c)
            row.append((x,depth,z))
        rows.append(row)
    rings(rows,base)
    for s in [-1,1]:
        # Nostrils beneath the alar rim, with a soft edge.
        def ala(t,v):
            x=5.5+5.4*t
            z=-37.5+sin(pi*t)*(.65+1.22*v)+.76*t
            return spot(s*x,z,.62),blend('82413d',base,.58*v),.66
        sheet(10,3,ala,s<0)
        if bride:continue
        ball(s*67,0,-19,10,13,26,base,16)
        def lids(t):
            ridge=max(.001,sin(pi*t))**.76
            line=-2.1+(1.35 if wet else 4.4)*t
            return 13.8+33*t,line-4.85*ridge*(1.16-.32*t),line+6.3*ridge*(1.07-.14*t)
        def eye(t,v):
            u,lo,hi=lids(t)
            z=lo+(hi-lo)*v
            x=s*(u-28.8)
            h=z-(.27 if wet else 1.25)
            radius=sqrt(x*x+h*h)
            c=blend('fff6f0','ae797e',.62*(2*t-1)**4+.67*v**5)
            if radius<7.65:
                pigment_ring=.46-.07*h+.07*sin(16*x/(radius+.001))
                iris=blend('201827','92c1c6' if wet else 'f8a342',pigment_ring*(1-v**4))
                iris=blend(iris,'281b2b',(radius-5.7)*.78)
                pupil=radius/3.83 if wet else sqrt((x/2.92)**2+(h/5.24)**2)
                iris=blend(iris,'140f1c',(1.27-pupil)*4)
                iris=blend(iris,'fff8ef',1.6*exp(-((x+2.6)**2+(h-1.65)**2)/1.96))
                iris=blend(iris,'ffe6b8',1.28*exp(-((x-2.75)**2+(h+3.4)**2)/.95))
                c=blend(c,iris,(7.65-radius)*1.75)
            return spot(s*u,z,1+2.24*sin(t*pi)*sin(v*pi)),c,.245
        sheet(56,23,eye,s<0)
        for edge in ('lash','lower','fold','brow'):
            def rim(t,v):
                u,lo,hi=lids(t)
                wave=sin(t*pi)**.66
                c='291925' if not wet else '22232c'
                if edge=='lash':
                    # Extend the outer canthus, taper to a hairline.
                    u=13.8+(37 if wet else 39)*t
                    k=(u-13.8)/33
                    if k<=1: z=lids(k)[2]
                    else:z=lids(1)[2]+(k-1)*(7 if wet else 23)
                    z+=(v-.3)*(.12+2.38*wave*(.42+1.22*t))
                elif edge=='lower':
                    z=lo+(v-.57)*(.08+.86*wave)
                    c=blend('d17e79',c,t*t)
                elif edge=='fold':
                    z=hi+1.9+1.74*wave+v*.75*wave
                    c=blend(base,shade,.7*wave)
                else:
                    u=11.5+43*t
                    z=(19.7-5.6*t if wet else 17.6+.2*t)+4.8*sin(pi*t**1.38)
                    z+=(v-.5)*(4.2-1.98*t)*min(1,(1-t)*3.45+.025)
                    c=blend('37212c',base,.91*(1-t)**5+.13*v+.13*t**3)
                return spot(s*u,z,1.29 if edge!='brow' else .86),c,.68
            sheet(44,3,rim,s<0)
        for i in range(13):
            u,lo,hi=lids(.42+.046*i)
            reach=1.62+i*.26
            sweep([spot(s*u,hi+.55,1.4),spot(s*(u+reach*.45),hi+1,3.1),
                   spot(s*(u+reach),hi+3.45+.62*sin(i*2),4.4)],[.42,.27,.035],'251622',5,2)
    # Cupid's bow, vermilion and moist lower lip share a thin recessed opening.
    width=21 if bride else 18.7 if wet else 19.6
    def mouth(u):
        return (-64.8 if bride else -57.3)+(4.68 if role==3 else 1.75)*u*u+.63*exp(-((abs(u)-.34)/.23)**2)
    def lip(t,v):
        u=2*t-1
        fade=max(.004,1-u*u)
        bow=5.5+1*exp(-((abs(u)-.3)/.24)**2)-.65*exp(-(u/.15)**2)
        sep=(1.13 if wet else .38)*fade
        tint='c76978' if wet else 'e22d41' if bride else 'f04a5b'
        if .45<=v<=.55:
            z=mouth(u)+(v-.5)*20*sep
            depth=2.65*fade
            c='532030'
        else:
            top=v>.55
            f=(v-.55)/.45 if top else (.45-v)/.45
            z=mouth(u)+(1 if top else -1)*(sep+f*(bow if top else 7.34)*fade**.84)
            depth=(2.65*(1-f)+1.84*sin(f*pi))*fade
            c=blend('831b38' if not wet else '722d48',tint,(.56+.45*sin(f*2.15))*(.8 if top else 1))
            c=blend(c,base,.72*f**3.7+.17*abs(u)**4)
            if not top:c=blend(c,'fff0dc',.72*exp(-((f-.49)/.104)**2-((u+.16)/.26)**2))
        return spot(u*width,z,depth+.48),c,.395
    sheet(44,20,lip)
    if bride:
        for j in range(-2,3):
            p=j*7.4
            h=mouth(p/width)
            path=[]
            for k in range(17):
                t=k/16
                x=p+(-1)**j*4*(t-.5)
                z=h+(t-.5)*(20-2*abs(j))
                path.append(spot(x,z,.95+4.72*sin(t*pi)**.76*(1-.13*abs(j))))
            tube(path,.5,'4f1523',7)
            for pt in [path[0],path[-1]]:ball(*pt,1.22,.96,1.07,'852032',8)
    if role==3:
        for a in (0,.82,-.82,1.56,-1.56):
            size=10-3.2*abs(a)
            def petal(t,v):
                return spot(sin(a)*size*v+(t-.5)*3.8*sin(pi*v)**.7,22+cos(a)*size*v+.92*v,1),blend('9e1830','e7443b',v),.44
            sheet(4,9,petal)
        ball(*spot(0,20,1.5),1.42,1,1.42,'c73032',10)
        ball(*spot(41,-12,.86),.88,.78,.88,'652730',9)
    rotation=Matrix.Rotation(tilt,3,'X') @ Matrix.Rotation(roll,3,'Y')
    for i in range(start,len(verts)):
        x,y,z=verts[i]
        if not bride:z+=max(0,-z-61)*(.126 if wet else .15)
        if wet:
            x*=1-.088*exp(-((z+68)/26)**2)
        verts[i]=Vector((0,cy,cz))+rotation @ Vector((x,y,z))*(.001*scale)

def lock(path,widths,tone,highlight,shine=.31):
    """A tapered lock of hair. World Y is depth. Widths are radii in mm."""
    spline=smooth([(*p,w*.001) for p,w in zip(path,widths)],6)
    rows=[]
    for j,q in enumerate(spline):
        t=j/(len(spline)-1)
        tangent=spline[min(len(spline)-1,j+1)].xyz-spline[max(0,j-1)].xyz
        side=Vector((-tangent.z,0,tangent.x)).normalized()
        row=[]
        for k in range(16):
            a=k*tau/16
            w=max(.00023,q.w)
            pos=q.xyz+w*(side*sin(a)+Vector((0,-.53*cos(a),0)))
            sheen=(.58+.38*cos(18*t+sin(a)))*max(0,cos(a+.55))**3
            paint(len(verts)+16*j+k,blend(tone,highlight,shine*sheen+.045*(k%3)),.58)
            row.append(pos)
        rows.append(row)
    rings(rows,tone)
