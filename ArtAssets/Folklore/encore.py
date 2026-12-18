"""Abandoned theatre. Pierrot costume, painted mask and three tethered balloons."""
from tailor import *

coat='21434a'
carmine='732533'
leather='592731'
lace='c5aa89'
canvas='d9cbb2'
sleeve='2a2631'
neck=(0,0,1.527)
waist=(0,0,.901)
grip=(.421,-.38,1.217)

def cuff(position,w,h,c):
    x,y,z=position
    for k in range(2):
        r=w-k*.009
        p=[]
        for j in range(65):
            a=tau*j/64
            p.append((x+r*cos(a),y+r*sin(a),z+k*.023+h*sin(16*a)))
        tube(p,.008,c,6)
    ball(x,y,z+.01,w*.93,w*.94,.031,canvas,16)

def shoes(s):
    x=.153*s
    y=s*.072
    loft(x,y,[(.006,.103,.191,-.068),(.013,.114,.214,-.087),(.046,.112,.216,-.086),
        (.058,.1,.21,-.081)],'271f27',32)
    for z in [.021,.049]:hoop(x,y-.086,z,.113,.212,.004,'85654b')
    loft(x,y,[(.048,.109,.206,-.084),(.094,.111,.196,-.087),(.124,.088,.15,-.046),
              (.163,.078,.097,.001),(.201,.073,.086,.009)],leather,32)
    ball(x,y-.22,.094,.108,.119,.075,'8a2d34',24)
    for j in range(5):
        t=j/4
        for a in (-1,1):
            u=x+a*.044
            ball(u,y-.15+.077*t,.126+.064*t,.009,.009,.009,brass,7)
            line((u,y-.15+.077*t,.126+.064*t),(x-a*.044,y-.135+.077*t,.144+.064*t),.004,'cca074')
    for j in range(9):
        z=.165+j*.042
        w=.063+.014*sin(j*.392)
        line((x,y,z),(x,y,z+.045),[w,.063+.014*sin((j+1)*.392)],ink if j%2 else lace)
    key=('leg',s)
    start=len(faces)
    drape(x,y,[(.475,.082,.093),(.55,.128,.144),(.707,.146,.159,-y*.36),
               (.796,.115,.131,-y*.83),(.86,.095,.119,-y),(.93,.064,.095,-y),
               (.958,.041,.061,-y)],coat if s==1 else carmine,12,.072)
    cloth_tree(key,start)
    for z in (.496,.521):piping(key,x,y,z,.006,brass)
    for j in range(3):
        trim(x-s*.025,y-.182,.598+j*.096,.043,.042,brass,4,key)
    cuff((x,y,.471),.104,.014,lace)

def sleeve_arm(s):
    side='R' if s>0 else 'L'
    shoulder=(s*.23,.001,1.353)
    elbow=(s*.357,.016 if s>0 else -.009,1.026)
    wrist=(s*.405,-.33,1.123) if s>0 else (-.395,-.233,.736)
    start=len(verts)
    sweep([shoulder,(.303*s,.01,1.238),elbow],[.071,.078,.061],sleeve,17)
    drape(s*.272,0,[(1.209,.087,.086),(1.259,.119,.111),(1.36,.129,.124),(1.424,.067,.071)],carmine if s==1 else coat,13,.083)
    hoop(s*.272,0,1.223,.102,.106,.007,brass)
    for j in range(9):
        a=tau*j/9
        x=s*.272
        sweep([(x+.066*cos(a),.071*sin(a),1.425),(x+.134*cos(a),.129*sin(a),1.34),
               (x+.095*cos(a),.095*sin(a),1.222)],[.003,.005,.003],lace,5,5)
    ball(*elbow,.067,.065,.063,sleeve,12)
    joint('Sleeve'+side,shoulder,start)
    start=len(verts)
    p=Vector(elbow);q=Vector(wrist)
    axis=(q-p).normalized()
    sweep([p,p.lerp(q,.32)+Vector((s*.018,0,0)),q],[.062,.081,.048],sleeve,16)
    for j in range(3):
        t=.77+.062*j
        a=p.lerp(q,t)
        tube([a,a+.013*axis],.063,brass if j==1 else carmine,18)
    cuff(wrist,.085,.016,canvas)
    if s==1:
        # Four curled fingers over a tapered palm, opposed by a thumb.
        sweep([wrist,(.419,-.356,1.182),(.429,-.359,1.241)],[.037,.059,.046],canvas,16)
        for k in range(4):
            z=1.248-.023*k
            x=.423-.006*k
            sweep([(x+.025,-.347,z-.011),(x+.044,-.391,z-.002),(x+.019,-.421,z),
                   (x-.015,-.42,z-.001),(x-.035,-.397,z-.003)],
                  [.016,.015,.014,.012,.01],white if k<3 else canvas,9)
        sweep([(.39,-.354,1.163),(.373,-.391,1.196),(.382,-.424,1.221),(.407,-.429,1.223)],
              [.024,.019,.016,.012],canvas,10)
        tube([grip,(.426,-.391,1.146),(.451,-.405,1.081),(.447,-.39,.997)],.0028,lace,6)
    else:
        sweep([wrist,(-.387,-.244,.689),(-.367,-.257,.633)],[.04,.057,.045],canvas,16)
        for j,length in enumerate([.103,.157,.149,.131]):
            x=-.374+.027*(j-1.5)
            tip=.626-length
            curve=.014*j
            sweep([(x,-.241,.666),(x,-.262,.626),(x+.021,-.278+curve,tip+.053),
                   (x+.045,-.298+curve,tip+.01),(x+.077,-.33+curve,tip+.015)],
                  [.017,.018,.014,.012,.007],canvas,9)
            sweep([(x+.047,-.3+curve,tip+.009),(x+.081,-.335+curve,tip+.016),
                   (x+.096,-.345+curve,tip+.039)],[.009,.007,.0008],'82634b',7)
        sweep([(-.348,-.258,.692),(-.313,-.28,.66),(-.298,-.295,.615),(-.297,-.32,.602)],
             [.024,.02,.014,.008],canvas)
    joint('Glove'+side,elbow,start)

def head():
    start=len(verts)
    face(-.04,1.703,.179,'cfc1a9',True)
    for s in (-1,1):
        # Hair falls down and out from the temples, away from the collar.
        for j in range(85):
            z=rng(1.611,1.85)
            y=rng(-.112,.115)
            p=Vector((s*.116,y,z))
            d=Vector((s*rng(.062,.111),.041*sin(j),.34*(z-1.687)))
            sweep([p,p+.72*d+Vector((0,-.006,.025)),p+d,p+d+Vector((s*.029,.025,-.083)),
                   p+d+Vector((s*rng(.037,.075),.006,rng(-.145,-.071)))],
                  [.012,.017,.011,.008,.0007],random.choice(['461c23','76222b','8e342a','58212a']),6,2)
        for k in range(31):
            p=Vector((s*rng(.006,.142),.081,rng(1.578,1.796)))
            sweep([p,p+Vector((s*.017,.05,.014)),p+Vector((s*.037,.06,-.059)),
                   p+Vector((s*.063,.065,-.091))],[.013,.022,.014,.001],'622127',6,2)
        x=.074*s
        ball(x,-.225,1.736,.008,.004,.009,yellow,10)
        sweep([(x,-.221,1.728),(.107*s,-.192,1.776),(.124*s,-.14,1.855)],
              [.026,.016,.001],ink)
        sweep([(x,-.222,1.72),(.083*s,-.22,1.68),(.078*s,-.215,1.648)],
              [.019,.011,.002],ink)
        for i in range(4):
            a=.11*i
            sweep([(.132*s,-.151,1.689+a*.08),(.102*s,-.199,1.667+a*.076),(.092*s,-.208,1.659+a*.067)],
                 [.0008,.002,.0008],'753332',5,2)
    ball(0,-.258,1.681,.039,.031,.036,'882433',22)
    for w,c,dy in [(.033,'68232e',0),(.021,black,-.012)]:
        tube([(j*.012,-.216+.067*(j/10)**2+dy,1.594+.064*(j/10)**2) for j in range(-11,12)],
            [w*(1-.88*(j/11)**2) for j in range(-11,12)],c)
    for j in range(-8,9):
        x=j*.012;z=1.594+.042*(j/8)**2;y=-.242+.041*(j/8)**2
        for k in (-1,1):
            line((x,y,z+k*.016),(x+.001,y-.005,z+k*rng(.001,.009)),[.0057,.0045],random.choice([bone,'b39873']))
    # Collapsed stovepipe hat with a worn band and a tarnished clasp.
    ball(-.048,.004,1.91,.165,.145,.021,ink,28)
    tube([(-.04,0,1.9),(-.06,0,1.945),(-.084,0,2.047),(-.089,0,2.068)],
         [.103,.096,.115,.119],ink,32)
    tube([(-.049,0,1.929),(-.058,0,1.957)],[.105,.103],carmine,32)
    for j in range(18):
        a=tau*j/18
        line((-.064+.101*sin(a),.101*cos(a),1.958),(-.085+.116*sin(a),.116*cos(a),2.044+.023*sin(a)),.002,brass)
    circ(-.063,-.105,1.939,.017,.021,.004,gold)
    joint('Mask',neck,start)

def clown(portrait=None):
    for s in (-1,1):shoes(s)
    start=len(verts)
    jacket=len(faces)
    drape(0,0,[(.808,.343,.258),(.866,.308,.23),(.956,.241,.195),(1.112,.171,.158),(1.31,.246,.174),
               (1.394,.225,.134),(1.483,.091,.08)],coat,13,.045)
    cloth_tree('tunic',jacket)
    for z in [.827,.848]:piping('tunic',0,0,z,.004,brass)
    for s in (-1,1):
        path=[]
        for k in range(40):
            z=.821+k*.012
            x=s*(.123+.066*((z-1.076)/.25)**2)
            p=patterns['tunic'].ray_cast((x,-.6,z),(0,1,0))[0]
            if p is not None:path.append(p)
        tube(path,.0035,brass,6)
    for s in (-1,1):
        sweep([(s*.203,-.073,1.385),(s*.121,-.153,1.268),(0,-.166,1.128)],
             [.039,.031,.007],brass)
        for k in range(4):
            z=1.046-.059*k
            u=.084+.017*k
            def seam(x,h):
                p=patterns['tunic'].ray_cast((x,-.6,h),(0,1,0))[0]
                return p-Vector((0,.004,0))
            tube([seam(s*u*j/10,z+.009*sin(j*.31)) for j in range(11)],.004,lace,6)
            ball(*seam(s*u,z),.011,.01,.011,gold,8)
    for j in range(3):
        ball(0,-.208+.009*j,.915+.108*j,.039,.039,.043,carmine,12)
        for k in range(22):
            a=tau*k/22
            p=Vector((0,-.208+.009*j,.915+.108*j))
            delta=Vector((.041*sin(a),rng(-.033,.008),.042*cos(a)))
            tube([p,p+delta*.85,p+delta],[.007,.009,.001],'8a2833',5)
    # Three layers of folded linen.
    for layer in range(3):
        rows=[]
        for k in range(5):
            t=k*.25;row=[]
            for j in range(144):
                a=tau*j/144
                r=.083+(.227-.052*layer)*t
                row.append((r*cos(a),.81*r*sin(a),1.482-.114*t+.031*layer+t*.03*sin(18*a+.55*layer)))
            rows.append(row)
        for k in range(4):
            add(rows[k]+rows[k+1],[(j,(j+1)%144,(j+1)%144+144,j+144) for j in range(144)],lace if k==3 else canvas)
    joint('Doublet',waist,start)
    for s in (-1,1):sleeve_arm(s)
    (portrait or head)()
    for j,(x,y,z,c) in enumerate([(.422,-.417,1.855,'ad8455'),(.716,-.336,2.011,'84232d'),(.845,-.233,1.678,'396365')]):
        start=len(verts)
        line(grip,(x,y,z-.159),.003,bone)
        line((x,y,z-.187),(x,y,z-.15),[.019,.005],c)
        loft(x,y,[(z+h,w,w*.99) for h,w in smooth([(-.172,.014),(-.134,.06),(-.063,.113),
            (.033,.133),(.124,.099),(.174,.042),(.179,.005)],4)],c,28)
        joint('String'+str(j),grip,start)
