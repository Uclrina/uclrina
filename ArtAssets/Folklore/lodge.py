"""The knocking stag. Geometry in metres, looking down -Y."""
from tailor import *
from math import exp

hide='433334'
coat='35292d'
umber='685048'
ivory='d1bb98'
socket='100f16'
root=(0,.026,.853)
neck=(0,-.096,1.573)
jaw=(0,-.166,1.605)

def q(side,points):
    return [(side*x,y,z) for x,y,z in points]

def bone_arc(s,points,widths,c=ivory,n=9,steps=4):
    sweep(q(s,points),widths,c,n,steps)

def skull():
    start=len(verts)
    # The bridge joins the cranium in continuous sections. Recess the
    # orbits and the notch in the nose instead of stretching a sphere.
    rows=[]
    profile=[(1.409,.034,.049,-.378),(1.433,.061,.070,-.371),
        (1.481,.070,.084,-.356),(1.566,.088,.108,-.310),
        (1.637,.143,.151,-.232),(1.697,.169,.172,-.183),
        (1.772,.162,.169,-.159),(1.835,.133,.125,-.135),
        (1.877,.091,.089,-.124),(1.902,.018,.031,-.12)]
    for z,w,d,y in smooth(profile,4):
        row=[]
        for i in range(64):
            a=i*tau/64
            x=w*sin(a)
            u=abs(x)
            inset=exp(-((u-.098)/.061)**2-((z-1.708)/.071)**2)
            ridge=exp(-((u-.025)/.014)**2-((z-1.598)/.103)**2)
            row.append((x,y-d*cos(a)+max(cos(a),0)*(.128*inset-.016*ridge),z+.0025*cos(5*a+39*z)))
        rows.append(row)
    rings(rows,'decca9')
    for s in (-1,1):
        ball(.104*s,-.267,1.712,.065,.038,.064,socket,22)
        ball(.098*s,-.306,1.707,.009,.004,.007,'ff6434',12)
        ball(.097*s,-.309,1.708,.002,.002,.006,'441612',9)
        bone_arc(s,[(.008,-.341,1.749),(.073,-.339,1.754),(.14,-.307,1.789),(.17,-.265,1.745),
                    (.154,-.264,1.67),(.095,-.323,1.615),(.075,-.373,1.556)],
                    [.009,.019,.022,.019,.018,.013,.005],'d5c09d',12)
        bone_arc(s,[(.152,-.271,1.694),(.117,-.292,1.665),(.071,-.324,1.644),(.048,-.347,1.648)],
                 [.012,.014,.007,.003],'b09977')
        bone_arc(s,[(.152,-.268,1.68),(.161,-.205,1.61),(.127,-.188,1.57),(.083,-.31,1.532)],
                 [.015,.022,.02,.009],'bcab92')
        bone_arc(s,[(.019,-.339,1.774),(.044,-.373,1.66),(.051,-.407,1.575),
                    (.028,-.449,1.483),(.013,-.448,1.442)],[.012,.017,.014,.012,.003],bone)
        bone_arc(s,[(.026,-.448,1.431),(.041,-.438,1.466),(.051,-.421,1.52)],
                 [.012,.015,.001],socket,9)
        # Weathered cracks in the frontal plate
        bone_arc(s,[(.091,-.233,1.851),(.074,-.276,1.824),(.085,-.285,1.814),(.051,-.323,1.783)],
                 [.0006,.002,.0018,.0005],'74594a',5,2)
        for k in range(7):
            bone_arc(s,[(.048+.006*k,-.391+.020*k,1.455+.018*k),(.05+.006*k,-.39+.019*k,1.39+.016*k)],
                     [.013,.004],bone,7,2)
        crown(s)
    jawbone(start)

def crown(s):
    # Burrs and branching antlers grow from the temporal ridge.
    stem=[(.106,-.126,1.805),(.183,-.091,1.875),(.344,-.054,1.936),
          (.502,.02,2.031),(.563,.103,2.162),(.549,.162,2.311)]
    radii=[.055,.051,.039,.031,.019,.001]
    branches=[(1,-.018,-.175,.164),(2,-.046,-.11,.29),(2,.076,-.01,.341),
              (3,.166,.021,.173),(4,.092,.052,.176)]
    bone_arc(s,stem,radii,'91795d',13,6)
    for groove in range(5):
        p=[(x+r*.89*cos(groove*.72),y-r*.92*sin(groove*.72),z-.004) for (x,y,z),r in zip(stem,radii)]
        bone_arc(s,p,[.006,.007,.005,.004,.002,.0006],['80674f','987856'][groove%2],5,4)
    for j,(i,dx,dy,dz) in enumerate(branches):
        x,y,z=stem[i]
        h=dz*(1+.105*s*cos(j*3))
        if s<0 and j==4:h*=.42
        startp=(x,y,z)
        mid=(x+dx*.83,y+dy*.53,z+.41*h)
        end=(x+dx,y+dy,z+h)
        bone_arc(s,[startp,mid,end],[.032,.018,.008 if s<0 and j==4 else .0007],'b39a77',10)
        bone_arc(s,[(x,y-.021,z),(mid[0],mid[1]-.016,mid[2]),end],[.005,.003,.0005],ivory,5)
    for k in range(12):
        a=tau*k/12
        ball((.163+.042*sin(a))*s,-.115+.047*cos(a),1.855+.019*sin(a),.018,.015,.018,umber,7)

def jawbone(start):
    joint('Antlers',neck,start)
    start=len(verts)
    for s in (-1,1):
        bone_arc(s,[(.127,-.167,1.617),(.124,-.198,1.525),(.084,-.26,1.438),
                  (.048,-.35,1.384),(0,-.367,1.38)],[.019,.023,.017,.014,.013],'a68b70')
        for k in range(7):
            bone_arc(s,[(.042+.008*k,-.35+.019*k,1.383+.015*k),(.049+.008*k,-.37+.019*k,1.417+.013*k)],
                     [.01,.004],ivory,7,2)
    joint('Mandible',jaw,start)

def foreleg(s):
    side='R' if s==1 else 'L'
    shoulder=(.278*s,.025,1.405)
    elbow=(.437*s,.036,.955+.025*s)
    wrist=(.47*s,-.237+.046*s,.536+.021*s)
    start=len(verts)
    sweep([shoulder,(.36*s,.018,1.238),(.416*s,.073,1.074),elbow],[.103,.094,.056,.056],hide,15)
    ball(*elbow,.063,.062,.068,coat)
    for j in range(5):
        dx=(j-2)*.019
        sweep([shoulder,((.35+dx)*s,-.068,1.229),((.42+dx*.6)*s,-.005,1.07),elbow],
              [.023,.014,.009,.01],umber if j%2 else '55403c',6,3)
    joint('Reach'+side,shoulder,start)
    start=len(verts)
    vec=Vector(wrist)-Vector(elbow)
    sweep([elbow,Vector(elbow)+.27*vec+Vector((s*.026,0,0)),Vector(elbow)+.75*vec,wrist],
          [.051,.081,.046,.04],hide,14)
    for j in range(6):
        a=tau*j/6
        d=Vector((.062*cos(a),.052*sin(a),-.029*sin(a)))
        sweep([elbow,Vector(elbow)+.23*vec+d*1.21,Vector(elbow)+.74*vec+d*.67,Vector(wrist)+d*.51],
              [.014,.016,.009,.007],umber if j%2 else '95755a',7,3)
    ball(*wrist,.043,.046,.048,'514240',12)
    joint('Elbow'+side,elbow,start)
    start=len(verts)
    x,y,z=wrist
    sweep([wrist,(x,y-.023,z-.07),(x-.012*s,y-.031,z-.125)],[.038,.071,.051],coat,13)
    for k,length in enumerate([.215,.257,.229,.171]):
        u=x+s*(k-1.5)*.036
        tip=z-.113-length
        p=[(x+.54*(u-x),y-.061,z-.062),(u,y-.075,z-.119),
           (u+s*.013,y-.141,tip+.09),(u,y-.157,tip+.034),(u-s*.016,y-.212,tip+.017)]
        sweep(p,[.012,.019,.015,.011,.007],umber,8,3)
        for i in (1,2):ball(*p[i],.019,.019,.019,hide,8)
        sweep([p[3],p[4],(u-s*.039,y-.228,tip+.049)],[.013,.01,.001],ivory,8,3)
    sweep([(x-.041*s,y-.055,z-.05),(x-.097*s,y-.119,z-.099),(x-.106*s,y-.166,z-.146),
           (x-.084*s,y-.218,z-.137)],[.029,.024,.013,.001],umber)
    joint('Talons'+side,wrist,start)

def stag(portrait=None):
    # Fixed hooves and weight-bearing hindlegs. One foot is slightly behind.
    for s in (-1,1):
        y=.067*s
        knee=(.214*s,y-.128,.594)
        hock=(.205*s,y+.111,.272)
        ankle=(.213*s,y-.012,.097)
        sweep([(.106*s,.064,.88),(.156*s,y-.043,.726),knee,(.214*s,y-.077,.479),
               hock,ankle],[.094,.087,.052,.052,.033,.041],coat,15)
        ball(*knee,.06,.055,.061,hide)
        for j in range(4):
            offset=.024*j
            sweep([((.094+offset)*s,.013,.845),((.118+offset)*s,y-.127,.717),knee,
                   ((.189+offset*.56)*s,y+.067,.278),ankle],
                  [.026,.019,.023,.011,.01],umber if j==1 else hide,7)
        for u in (-1,1):
            loft(.21*s+.038*u,y-.087,[(.004,.038,.101),(.029,.039,.104),
                (.082,.036,.075,.021),(.112,.024,.05,.044)],'51403a',16)
        ball(*ankle,.064,.071,.047,hide)
        for j in range(23):
            a=j*tau/23
            dx=.105*cos(a);dy=.126*sin(a)
            x=.139+dx
            bone_arc(s,[(.082+.38*dx,.031+.35*dy,.938+.024*sin(3*a)),(x+.012,y*.51+dy*.88,.82+.038*cos(a)),
                        (x+.041,y+dy*.86-.094,.67+rng(-.038,.122))],
                     [.011,.023,.001],random.choice([umber,hide,'2e2022']),6,3)
        for j in range(15):
            u=rng(-.065,.065)
            sweep([(.213*s+u*.41,y+.04,.196),(.215*s+u,y-.064,.113),
                   (.216*s+u*1.14,y-.11,rng(.067,.114))],[.012,.015,.001],coat,5,2)
    loft(0,.02,[(.729,.059,.061),(.774,.123,.092),(.844,.18,.127),(.966,.121,.116),(1.14,.132,.146),
                (1.291,.173,.158),(1.4,.213,.175),(1.484,.156,.155)],coat,32)
    for s in (-1,1):
        bone_arc(s,[(.035,-.081,1.122),(.1,-.064,.985),(.16,-.067,.887),(.042,-.095,.794)],
                 [.017,.018,.032,.01],'533d31')
        for j in range(12):
            u=rng(.013,.178)
            bone_arc(s,[(u*.43,-.045,.912),(u,-.097,.847),(u*.85,-.106,rng(.683,.806))],
                     [.009,.014,.0006],random.choice(['2b2229',hide,'382825']),6,2)
    start=len(verts)
    sweep([(0,.02,1.22),(0,.05,1.436),(0,.034,1.546),neck,(0,-.141,1.7)],
          [.166,.207,.156,.118,.102],hide,19)
    sweep([(0,-.174,1.392),(0,-.19,1.297),(0,-.162,1.16),(0,-.145,.97)],
          [.024,.021,.017,.005],'8d6e55')
    for s in (-1,1):
        for j in range(8):
            z=1.435-j*.048
            w=.245-.008*j-.004*max(0,j-4)**2
            bone_arc(s,[(.038,.12,z),(w*.82,.099,z-.021),(w,-.012,z-.052),(w*.74,-.144,z-.092),
                        (.004,-.173+.004*j,z-.048-.009*j)],
                     [.014,.019,.017,.012,.006],['987c62','ac9073','88715d'][j%3],8,4)
        # Broken silhouette of the mantle. Broad clumps under finer tips.
        for j in range(185):
            a=rng(-1.38,1.65)
            t=rng(.38,1)
            x=.312*t*cos(a)
            y=.208*t*sin(a)+.047
            z=1.655-.16*t+.041*cos(a*2)+rng(-.035,.017)
            l=rng(.104,.33)*(.66+max(0,sin(a))*.75+.33*cos(a))
            shade=random.choice(['221d22','3c3030','49342c','534036','362728','302726'])
            r=.026 if j<84 else .013
            d=.111*cos(a)
            e=.078*sin(a)
            bone_arc(s,[(x,y,z),(x+.64*d,y+.48*e,z-.042),(x+d,y+e,z-l*.58),
                        (x+d+rng(-.017,.032),y+e*1.04,z-l)],[r*.63,r,r*.57,.0006],shade,5,2)
    joint('Withers',root,start)
    for s in (-1,1):foreleg(s)
    (portrait or skull)()
