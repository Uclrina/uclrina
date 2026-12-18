from tailor import *

def crawler():
    for s in [-1,1]:
        for j in range(4):
            y=-.36+j*.287;x=.564+.166*sin(j*.93)
            a=Vector((.21*s,y,.462)); b=Vector((s*x,y,.94-.122*j+.046*s)); c=Vector((s*(.88-.063*j),y-.466+.121*j,.127))
            leg=len(verts)
            for p,q in [(a,b),(b,c)]:
                v=Vector((.028*s,-.038,0))
                for k in range(5):
                    d=Vector((s*.051*cos(k*1.256),.054*sin(k*1.256),0))
                    sweep([p,p.lerp(q,.21)+d,p.lerp(q,.65)+d*.73,q],[.031,.029,.015,.006],'4b443f' if k%2 else '776b60',6,3)
                for t in [.13,.27,.46,.68]:
                    u=p.lerp(q,t)
                    tube([u,u+v,u+v*1.6+(p-q)*.133],[.022,.015,.001],bone,6)
            sweep([b,b+Vector((.042*s,0,.067)),b+Vector((.046*s,.048,.119))],[.049,.027,.001],'57433a')
            for k in range(4):
                u=(k-1.5)*.041
                ball(c.x+u,c.y-.119,.06,.019,.028,.023,'473832',8)
                sweep([(c.x+u,c.y-.12,.06),(c.x+1.5*u,c.y-.217,.043),(c.x+u*1.76,c.y-.25,.003)],[.016,.011,.001],'322629',7)
            joint(("LegR" if s>0 else "LegL")+str(j),(.21*s,y,.462),leg)
        sweep([(.207*s,-.499,.642),(.269*s,-.599,.548),(.257*s,-.691,.396),(.182*s,-.802,.337),(.121*s,-.848,.379)],[.053,.058,.043,.024,.001],'553c36',13)
        for j in range(5):
            y=-.741-.017*j
            line((s*(.244-j*.016),y,.374),(s*(.22-j*.016),y-.026,.429),[.009,.001],bone)
        for j in range(3):
            x=s*(.091+j*.052);z=.773-j*.034
            circ(x,-.594,z,.041,.043,.009,'6c4141')
            ball(x-.011,-.631,z+.014,.006,.005,.006,white,8)
        for j in range(10):
            x=s*.224
            sweep([(x,-.53,.55),(x*1.22,-.487,.67),(x*1.36,-.33,.802-.035*j)],[.017,.014,.001],'47433f',6)
    for j in range(49):
        a=j*tau/49
        def p(r,y,t=0):return (.152*r*cos(a+t),y,.496+.21*r*sin(a+t))
        sweep([p(1.39,-.588,-.088),p(1.13,-.666),p(.98,-.695)],[.021,.017,.008],random.choice(['582f31','744038','917161']),7,2)
        sweep([p(.892,-.714),p(.721,-.747),p(rng(.34,.61),-.773,.096)],[.009,.006,.001],'b9997c',6,2)
    circ(0,-.693,.496,.158,.212,.013,'6c4141')

def nuptial(cloth):
    for s in [-1,1]:
        hood=len(verts)
        # Gold couching follows the actual curved veil, including the raised lip.
        def on(a,t):
            x,y,z=cloth(a*s,t)
            return x+.003*sin(a)*s,y-.003*cos(a),z
        for a in [.56,.91,1.23,1.55,2.12,2.66]:
            path=[on(a+.095*sin(t*tau*1.6),.071+t*.806) for t in [j/50 for j in range(51)]]
            tube(path,.0022,brass,5)
            for j in range(5):
                t=.271+j*.149
                u=a+.095*sin((t-.071)/.806*tau*1.6)
                tube([on(u+(-1)**j*.121*sin(k*pi/16),t-.018*k/16+.021*sin(k*tau/16)) for k in range(17)],.0025,'c88c48',5)
        for j in range(12):
            a=.5+j*.209
            tube([on(a+.092*cos(k*pi/10),.95+.017*sin(k*pi/10)) for k in range(21)],.0023,gold,5)
        joint("Hood",(0,0,1.61),hood)
        for j in range(3):
            x=(.299+.047*sin(j*3))*s
            trim(x,-.241,.542+j*.158,.069,.066, 'c88c48',6,('sleeve',s))
            trim(x,-.244,.542+j*.158,.035,.032,gold,6,("sleeve",s))
        fringe([(.215*s,-.194,.384),(.39*s,-.191,.384)],26,.116,'b88034')
        for j in range(7):
            z=.203+j*.094
            trim(s*(.183-.013*j),-.282+.017*j,z,.034,.034,'c88c48',5,'skirt')
        for k in range(4):
            z=.973+k*.018+.018*s
            sweep([(.121*s,-.293,z),(.068*s,-.315,z+.002),(.024*s,-.32,z-.007),(-.012*s,-.312,z-.016)],[.011,.01,.008,.006],'cebbad',9)
            ball(-.006*s,-.322,z-.014,.009,.003,.005,'741324',8)
        sweep([(.137*s,-.272,1.033+.019*s),(.102*s,-.307,1.054+.019*s),(.064*s,-.309,1.043+.019*s)],[.016,.013,.009],'cebbad')
        hood=len(verts)
        for j in range(6):
            ball(s*(.015+j*.014),-.247,1.543+.022*sin(j+.4),.004,.004,.005,'52131a',8)
        joint("Hood",(0,0,1.61),hood)
    hood=len(verts)
    for k in [-1,1]:
        tube([(x*.007,-.248+.004*(x/12)**2,1.544+k*(.007+.002*sin(x))) for x in range(-12,13)],[.008*(1-abs(x)/13) for x in range(-12,13)],'782031',8)

    joint("Hood",(0,0,1.61),hood)
