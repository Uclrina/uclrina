"""Human apparitions for the seven apartments. Blender 4.5, built separately from legacy assets."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from portrait import *
import meshkit, encore, lodge
import camellia
import masques

def hand(root,axis,thumb,back,c,nail,size=1,curl=.6):
    # Local +y follows the middle finger, z is the raised back of the hand.
    first=len(verts)
    loft(0,0,[(-.016,.032,.022),(0,.032,.022),(.024,.037,.024),(.061,.045,.026),
              (.087,.045,.021),(.104,.036,.015)],c,22)
    # The palm is lofted along Z. Fingers already use the local Y axis.
    for i in range(first,len(verts)):
        x,y,z=verts[i]
        verts[i]=(x,z,y)
    for j in range(4):
        u=(1.5-j)*.022
        h=[.181,.192,.184,.16][j]
        base=.092-.005*max(0,j-1)
        w=.0106-.00055*j
        x=u*(1.32+.15*curl)
        k=(1+.23*j)*curl
        p=[(u*.82,base-.032,.002),(u,base,0),(u*1.19,base+.038,-.011*k),
           (x,h-.018,-.027*k),(x,h,-.042*k),(x,h+.003,-.047*k)]
        sweep(p,[w,w*1.11,w*.98,w*.87,w*.72,.002],c,9,3)
        sweep([(u*.27,.008,.019),(u*.64,.048,.024),(u,base,.016),(u*1.16,base+.023,.008-.006*k)],
              [.001,.003,.004,.001],blend(c,'795446',.16),6,2)
        sweep([(x,h-.017,-.028*k+.007),(x,h-.009,-.034*k+.008),(x,h+.005,-.044*k+.006)],
              [.003,.005,.003],nail,7,2)
    sweep([(.022,.018,0),(.043,.048,-.01),(.063,.069,-.021),(.069,.093,-.038),(.066,.105,-.043)],
          [.018,.019,.014,.011,.004],c,11)
    for idx in range(first,len(verts)):
        x,y,z=verts[idx]
        verts[idx]=Vector(root)+size*(Vector(axis)*y+Vector(thumb)*x+Vector(back)*z)

def locks(y,z,width,length,palette,count=38,wet=False):
    # Overlapping locks follow the scalp and then fall behind the ears.
    for side in (-1,1):
        for j in range(count):
            u=j/(count-1)
            angle=.98+2.18*u+rng(-.05,.05)
            x=side*width*sin(angle)
            v=-width*1.23*cos(angle)
            a=side*rng(.001,.039)
            h=length*rng(.65,1.18)
            r=rng(.008,.019) if j%3 else .005
            if wet:r*=.78
            end=-.103 if wet else .09
            sweep([(.36*x,y+.35*v,z+.127),(.87*x,y+.9*v,z+.096),
                   (x*1.05,y+v,z+.028),(x*1.09+a,y+v+.023,z-.11),
                   (x*1.26+a,y+v+end*.6,z-.67*h),(x*1.34+a+side*.035,y+v+end,z-h)],
                  [.006,r,r,r*.72,r*.5,.0006],random.choice(palette),6,3)

def neckline(y,z,c,width=.063):
    sweep([(0,.014,z-.33),(0,y*.53,z-.17),(0,y,z-.056)],[width*1.22,width,width*1.04],c,20)
    for s in (-1,1):
        sweep([(s*.014,y*.36-.048,z-.247),(s*.046,y*.7-.035,z-.168),(s*.07,y+.008,z-.052)],
              [.003,.005,.004],c,10)

def stitch(key,points,r,c):
    path=[]
    for x,z in smooth(points,6):
        p=patterns[key].ray_cast((x,-1,z),(0,1,0))[0]
        if p is not None:path.append(p-Vector((0,r*.53,0)))
    if len(path)>1:tube(path,r,c,7)

def lapels(c,fox=False):
    # Silk ribbons lie against the coat rather than floating in front of it.
    loft(0,-.021,[(1.38,.11,.112),(1.439,.099,.111),(1.483,.084,.089)],c,36)
    hoop(0,-.021,1.48,.084,.089,.0035,'ac7c48')
    for s in (-1,1):
        edges=[]
        for k in (-1,1):
            points=[]
            for x,h in smooth([(.058,1.467),(.098,1.394),(.023,1.254),(-.089,1.17),(-.152,1.097)],7):
                u=s*(x+.019*k)
                point=patterns['coat'].ray_cast((u,-1,h),(0,1,0))[0]
                if point is not None:
                    point.y=min(point.y,-.12 if h>1.395 else point.y)-.009-.005*s
                    points.append(point)
            edges.append(points)
            tube(points,.0036,'c69d61',6)
        count=min(map(len,edges))
        add(edges[0][:count]+edges[1][:count],[(i,i+1,i+1+count,i+count) for i in range(count-1)],c)
        for j in range(3):
            x=s*(.107+j*.032)
            stitch('coat',[(x,1.326-j*.018),(x+s*.022,1.354),(x-.001,1.391),(x-s*.018,1.364)],
                   .003,'ae7840' if fox else '957245')

def official():
    skin='8e9581'
    boots('222938')
    suit('222e42',.245,False)
    lapels('373343')
    # Rank panel on the long robe with a pair of embroidered wings.
    for s in (-1,1):
        for j in (0,.012):
            a=.134-j
            for h in (.597+j,.86-j):
                stitch('coat',[(0,h),(s*.071,h),(s*a,h)],.0035,'95764c')
            stitch('coat',[(s*a,.6+j),(s*a,.714),(s*a,.86-j)],.0035,'95764c')
        for k in range(5):
            stitch('coat',[(.006*s,.687+k*.012),(.051*s,.681+k*.018),(.103*s,.752+k*.017),
                    (.056*s,.71+k*.016)],.003,'ae9467')
        for j in range(3):
            h=.623+j*.012
            stitch('coat',[(s*.012,h),(s*.051,h+.019),(s*.085,h),(s*.109,h+.021)],.0026,brass)
    stitch('coat',[(0,.674),(-.015,.73),(.012,.789),(0,.818),(-.04,.81)],.005,'d0b573')
    neckline(-.057,1.616,skin)
    sculpt(1,-.057,1.616,1.28,.043,.048)
    # Hairline, long temples, sparse moustache and beard.
    for s in (-1,1):
        for i in range(26):
            t=i/25
            x=s*(.092+.012*sin(pi*t))
            sweep([(s*.07,-.129+.153*t,1.696),(x,-.11+.153*t,1.639),
                   (x,-.093+.146*t,1.546),(.074*s,-.049+.1*t,1.461+rng(-.046,.04))],
                  [.005,.009,.006,.0003],random.choice(['292627','46423c','33312d']),6,2)
        for j in range(18):
            u=(j+.5)/18
            sweep([(s*.024*u,-.187,1.551),(.041*s*u,-.189,1.538),(.062*s*u,-.18,1.528-.041*u*u)],
                 [.002,.0026,.0003],'444138' if j%3 else '71685c',5,2)
            sweep([(.041*s*u,-.153,1.511),(.038*s*u,-.176,1.482),(.032*s*u,-.17,1.442),
                   (.024*s*u,-.145,1.45-rng(.047,.113))],
                 [.005,.006,.004,.0005],'383534' if j%3 else '787167',5,3)
        # Sleeves narrow from the old flared tubes. Fingers reach straight
        # ahead but the wrists relax at different heights.
        h=1.355+s*.024
        p=(s*.253,-.55,h)
        sweep([(s*.176,0,1.366),(s*.254,-.122,1.358),(s*.264,-.304,h-.026),p],
              [.101,.111,.102,.093],'243148',23,6)
        for j in range(12):
            a=j*tau/12
            sweep([(s*.24+.103*sin(a),-.146,1.36+.105*cos(a)),(.261*s+.107*sin(a),-.32,h-.021+.103*cos(a)),
                   (.253*s+.09*sin(a),-.512,h+.092*cos(a))],[.004,.009,.004],'303c51',6)
        for j in range(4):
            y=-.498-j*.016
            line((p[0],y,h),(p[0],y-.016,h),.102,('8e6a40','493231','b68b52','252333')[j])
        hand(p,(.11*s,-.99,0),(-s,0,0),(0,0,1),skin,'483432',1.18,1.26)
        for j in range(13):
            a=(j+.4)*pi/26
            ball(s*.182*sin(a),-.186,1.18+.259*(1-cos(a)),.013,.013,.013,'73322c',9)
    loft(0,-.04,[(1.672,.185,.19),(1.684,.192,.194),(1.699,.183,.184),
         (1.751,.136,.151),(1.784,.079,.094),(1.801,.028,.029)],'641e28',48,.024)
    hoop(0,-.04,1.676,.187,.19,.011,ink)
    for j in range(48):
        a=j*tau/48
        sweep([(0,-.04,1.803),(.119*sin(a),-.04+.121*cos(a),1.767),(.174*sin(a),-.04+.174*cos(a),1.703)],
             [.004,.009,.004],'942931' if j%2 else '813037',5,3)
    ball(0,-.04,1.821,.025,.025,.031,gold)
    # Off-centre talisman leaves at least one eye and both fangs readable.
    first=len(verts)
    def on(x,t):return (.034+.055*t+x,-.235+.016*t+.004*sin(t*6),1.69-.196*t+.07*x)
    for i in range(12):
        u=i/12;v=(i+1)/12
        plate([on(-.02,u),on(.02,u),on(.02,v),on(-.02,v)],'ccb06d')
    for i in range(7):
        t=.093+i*.117
        tube([Vector(on(x,t+k))-Vector((0,.002,0)) for x,k in [(-.012,0),(.01,.02),(-.007,.05),(.012,.075)]],.0018,'882522',5)
    line((.033,-.24,1.67),(.084,-.227,1.507),.002,'882522')
    joint('Charm',on(0,0),first)

def watcher():
    linen='898f89'
    skin='bcb39e'
    y=-.087;z=1.82
    for s in (-1,1):
        x=.137*s
        sweep([(.092*s,0,.956),(x,-.061,.651),(x,-.056,.54),(x,.014,.355),
               (x,.012,.125),(x,-.065,.071)],[.105,.078,.067,.077,.038,.049],skin,18)
        ball(x,-.087,.06,.066,.142,.049,skin)
        for j in range(5):
            ball(x+s*(j-2)*.023,-.213+j*.006,.036,.015,.032,.017,skin,9)
        for j in range(6):
            line((x,.003,.12+.033*j),(x,.004,.16+.033*j),.051+.003*j,('ac9e82','978f7e')[j%2])
        elbow=(s*.304,.032,1.143+.042*s)
        wrist=(s*.315,-.097,.832+.062*s)
        sweep([elbow,(.324*s,-.014,1.018+.04*s),wrist],[.059,.064,.037],skin,17)
        sweep([(.126*s,0,1.524),(.206*s,0,1.512),(s*.264,.007,1.465),(.292*s,.026,1.306+.02*s),elbow],
              [.076,.096,.093,.086,.074],linen,18)
        for k in (-1,0,1):
            sweep([(.156*s,-.056,1.542),((.228+.026*k)*s,-.092,1.49),
                  ((.26+.023*k)*s,-.075,1.414),((.293+.021*k)*s,-.057,1.303+.029*k)],
                  [.002,.005,.007,.001],'7f8683',6)
        line((elbow[0],elbow[1],elbow[2]+.035),elbow,.08,'47575a')
        for j in range(3):
            p=Vector(wrist).lerp(Vector(elbow),.062*j)
            line(p,p+Vector((0,.006,.019)),.047,'593937' if j==1 else '493737')
        hand(wrist,(0,-.16,-.986),(-s,0,0),(0,-.986,.16),skin,'69514b',1.24,.68)
        # A hose runs behind each shoulder to the collar. Only the lens is powered.
        for j in range(2):
            sweep([(s*.092,.02,1.613),(.322*s,.105,1.725-.043*j),(.397*s,.131,1.46),
                   (.372*s,.086,.91-.12*j),(.195*s,.12,.855)], [.013,.014,.012,.012,.009],ink if j else '765439',8,6)
    start=len(faces)
    drape(0,0,[(.57,.241,.194),(.696,.233,.177),(.914,.214,.147),(1.168,.168,.132),
              (1.438,.223,.151),(1.549,.222,.139),(1.602,.125,.09),(1.625,.083,.081)],linen,17,.041)
    cloth_tree('ward',start)
    for j in range(7):
        stitch('ward',[(.023+j*.002,.591),(.035+j*.002,1.142),(.024+j*.002,1.50),(.08,1.582)],.002,'60706a')
    for j in range(6):
        p=patterns['ward'].ray_cast((.036,-1,.857+j*.124),(0,1,0))[0]
        ball(*p,.009,.008,.009,'414137',9)
    for s in (-1,1):
        stitch('ward',[(.013*s,1.409),(.084*s,1.556),(.074*s,1.606)],.016,'495555')
    for t in (1.12,1.175):
        piping('ward',0,0,t,.017,'4b3731')
    for t in (1.12,1.175):
        for h in (t-.016,t+.016):
            line((-.089,-.157,h),(-.021,-.157,h),.004,'a68c6b')
        for x in (-.089,-.021):
            line((x,-.157,t-.016),(x,-.157,t+.016),.004,'a68c6b')
        line((-.02,-.163,t),(-.063,-.163,t),.003,brass)
    for j in range(3):
        stitch('ward',[(.069,1.248+j*.026),(.106,1.24+j*.026),(.154,1.263+j*.026)],.004,'4c5352')
    neckline(y,z,skin,.068)
    first=len(verts)
    sculpt(2,y,z,1.35)
    ball(0,y+.012,z+.119,.101,.115,.056,'b0a28b',28)
    for j in range(5):
        z0=z+.037+.021*j
        r=.113-.003*max(0,j-2)**2
        rows=[]
        for k in (-1,0,1):
            rows.append([(r*sin(a),y+.008-r*1.19*cos(a),z0+.014*k+.017*sin(a+.25*j)) for a in [i*tau/64 for i in range(64)]])
        # A strip needs side faces only, so no solid cap cuts the forehead.
        for k in range(2):
            add(rows[k]+rows[k+1],[(i,(i+1)%64,(i+1)%64+64,64+i) for i in range(64)],('c4b799','b6aa91')[j%2])
    x=.048
    for h,r,c in [(-.185,.064,'483431'),(-.211,.058,brass),(-.223,.053,'262631'),(-.241,.047,grey),(-.247,.044,ink)]:
        tube([(x,h+.026,z),(x,h,z)],r,c,40)
    for j in range(16):
        a=tau*j/16
        ball(x+.05*cos(a),-.243,z+.05*sin(a),.0027,.003,.0027,gold,8)
    sweep([(.094,-.192,z),(.13,-.123,z+.004),(.13,-.027,z+.031),(.056,.041,z+.062)],[.016,.017,.014,.013],ink,10)
    for k in (-1,1):
        sweep([(.091,-.166,z+.017*k),(.139,-.068,z+.027*k),(.132,.057,z-.1),(.05,.044,z-.159),(.023,.038,z-.24)],[.005,.006,.006,.007,.005],brass)
    joint('Optic',(0,y,z),first)
    first=len(verts)
    for j in range(12):
        a=tau*j/12
        line((x+.04*cos(a),-.25,z+.04*sin(a)),(x+.021*cos(a+.63),-.254,z+.021*sin(a+.63)),.002,'988474')
    circ(x,-.254,z,.023,.023,.003,fire)
    ball(x,-.253,z,.021,.009,.021,'1c282d',20)
    ball(x-.008,-.263,z+.009,.005,.003,.005,white,12)
    joint('Iris',(x,-.249,z),first)

def fox():
    for j in range(9):
        first=len(verts)
        plume(j)
        joint('Tail'+str(j),(0,.13,.54),first)
    y=-.043;z=1.603
    suit('601c2b',.032,False)
    lapels('81172b',True)
    neckline(y,z,'ead1b3',.053)
    head=(y,z,1.23,.048,-.037)
    camellia.portrait(3,*head)
    dark='1d1722'
    locks(y,z,.099,.516,[dark,'2b1e27','45313a','201821'])
    ball(0,.035,1.704,.119,.12,.118,dark,32)
    ball(0,-.029,1.701,.093,.109,.069,dark,32)
    # A pierced gilt comb and a suspended cabochon over the parting.
    for k in range(-3,4):
        a=.47*k
        def filigree(t):
            p=.018*(1-cos(t))
            return (p*sin(a)+.006*sin(t)*cos(a),-.16+.004*cos(t),
                    1.7+p*cos(a)-.006*sin(t)*sin(a))
        tube([filigree(tau*j/20) for j in range(21)],.0015,'e5b16d',6)
        ball(*filigree(pi),.003,.003,.0035,'ffe1a1',8)
    ball(0,-.166,1.696,.006,.004,.008,'cc2333',12)
    ball(-.0015,-.17,1.698,.0015,.001,.0015,'ffbb95',8)
    ball(0,.063,1.81,.071,.077,.063,dark,24)
    hoop(0,.065,1.816,.071,.08,.006,brass)
    for s in (-1,1):
        # Centre-parted black hair, iris-shaped gold combs and tufted ears.
        for j in range(24):
            u=j/23
            sweep([(-.004*s,-.159+u*.146,1.67+.113*sin(u*2.1)),(.045*s,-.153+.114*u,1.686+.09*sin(2*u)),
                   (.087*s,-.111+.087*u,1.649+.08*u),(.101*s,-.029+.084*u,1.574+.055*u)],
                  [.004,.014,.014,.004],random.choice([dark,'241c25','271e27']),9,4)
        # Tapered temple locks sweep back above the brow, then twist in front
        # of the collar. A few flyaways break up the edge of the hairline.
        for j in range(4):
            a=.004*j
            camellia.lock([(.006*s,-.16,1.672),(.039*s,-.163,1.672+a),
                ((.062+a)*s,-.141,1.648+a),((.077+a)*s,-.117,1.606),
                ((.066+a)*s,-.119,1.554),((.066+a)*s,-.144,1.507-.005*j),
                ((.085+a)*s,-.16,1.454-.012*j),((.078+a)*s,-.167,1.396-.014*j)],
                [1,7,10,8,6,4,2,.1],dark,'987384',.24)
        for j in range(2):
            q=.003*j
            camellia.lock([(.009*s,-.157,1.676),(.027*s,-.163,1.667+q),
                ((.052+q)*s,-.151,1.643+q),((.065+q)*s,-.137,1.615+q),
                ((.072+q)*s,-.123,1.573-.018*j)],[1,2.2,1.85,1.4,.72],'2f202a','997a7c')
        sweep([(.073*s,.006,1.69),(.12*s,.035,1.774),(.164*s,.046,1.875)],[.063,.048,.001],'b36b48',19)
        sweep([(.079*s,-.044,1.715),(.118*s,-.008,1.773),(.155*s,.031,1.851)],[.025,.027,.001],'734042',10)
        for j in range(11):
            t=j/10
            sweep([(.109*s,-.029+t*.075,1.725),(.146*s,-.012+t*.062,1.765),
                   ((.147+.032*t)*s,.019+.045*t,1.863-.073*t)],[.009,.011,.001],'dea776',5,2)
        line((.022*s,.013,1.748),(.227*s,-.024,1.808),.0035,gold)
        for x,z,r in [(.117,1.689,.031),(.146,1.71,.015),(.132,1.652,.013)]:
            for k in range(11):
                a=k*2.4
                size=r*(1-.049*k)
                def petal(t,v):
                    angle=a+(t-.5)*(1.1+.54*v)
                    d=size*(.08+.92*v)*(.9+.13*sin(pi*t))
                    y=-.117-.0011*k-.006*sin(v*pi)-.004*(2*t-1)**2
                    return (s*(x+d*sin(angle)),y,z+d*cos(angle)),blend('7b1527','fd7975',v**2),.44
                camellia.sheet(6,4,petal,s<0)
            for j in range(8):
                a=j*tau/8
                ball(s*(x+.19*r*sin(a)),-.134,z+.19*r*cos(a),.002,.002,.0025,'ffcd81',7)
        for j in range(2):
            u=s*(.119+.021*j)
            line((u,-.108,1.673),(u,-.12,1.455+j*.062),.0014,gold)
            for k in range(7):
                t=k/6
                ball(u,-.108-.012*t,1.657+t*(-.188+j*.062),.0036,.0036,.0045,'f5d5b2',8)
            ball(u,-.12,1.452+j*.062,.008,.008,.013,gold,11)
            fringe([(u-.007,-.121,1.442+j*.062),(u+.007,-.121,1.442+j*.062)],7,.075,'a42429',.005)
        wrist=(s*.218,-.229,1.026+s*.038)
        sweep([(.17*s,0,1.352),(.267*s,0,1.268),(.288*s,-.046,1.068),wrist],[.073,.096,.111,.074],wine,18)
        key=('gown',s)
        start=len(faces)
        drape(.283*s,-.094,[(.46,.134,.111),(.554,.141,.123),(1.021,.111,.128),(1.129,.086,.104)],'641c2c',11,.059)
        cloth_tree(key,start)
        for h in (.49,.513,.926):piping(key,.283*s,-.094,h,.005,brass)
        for h in (.637,.814):trim(s*.287,-.251,h,.061,.074,'c18b4a',7,key)
        line(wrist,Vector(wrist)+Vector((-.043*s,-.012,0)),.068,'c49561')
        hand((.185*s,-.24,wrist[2]),(-.96*s,-.15,-.24),(-.24*s,0,.97),(0,-1,0),'ecd4b9','811829',1.01,.39)
    return masques.fit(True,*head)

def drowned():
    # Face and shoulders emerge from the wet wrap. Four pairs of arms use
    # the old contact points and lift sequence, with grounded, spread fingers.
    skin='909d99'
    tar='293535'
    ball(0,.122,.397,.293,.56,.255,tar,28)
    sweep([(0,.291,.393),(0,-.098,.432),(0,-.323,.532),(0,-.396,.661)],
          [.164,.236,.202,.089],'58645e',22)
    for j in range(8):
        y=-.146+.093*j
        for s in [-1,1]:
            sweep([(0,y,.656),(.213*s,y-.03,.58),(.269*s,y-.081,.411),(.216*s,y-.16,.32)],
                  [.017,.028,.023,.004],'948879',9)
        ball(0,y,.641,.043,.06,.04,'797669',10)
    for s in (-1,1):
        for j in range(4):
            first=len(verts)
            y=-.36+j*.287
            a=Vector((s*.21,y,.462))
            b=Vector((s*(.564+.166*sin(j*.93)),y,.94-.122*j+.046*s))
            c=Vector((s*(.88-.063*j),y-.466+.121*j,.127))
            sweep([a.lerp(b,-.13),a,a.lerp(b,.33),a.lerp(b,.66),b],[.058,.089,.083,.074,.049],skin,17)
            ball(*a,.086,.097,.093,skin)
            ball(*b,.058,.06,.071,'817c73')
            sweep([b,b.lerp(c,.23)+Vector((.023*s,0,0)),b.lerp(c,.69),c],[.05,.077,.055,.036],skin,16)
            for k in range(3):
                shift=Vector((s*(k-1)*.022,-.055,.022))
                sweep([a,a.lerp(b,.43)+shift*1.4,b+shift*.97,b.lerp(c,.25)+shift*1.15,
                       b.lerp(c,.75)+shift*.81,c+shift*.58],[.012,.009,.011,.009,.006,.004],'767674',6,3)
            for k in range(4):
                t=.68+.054*k
                line(b.lerp(c,t),b.lerp(c,t+.055),.059-.004*k,'464843' if k%2 else '6e665b')
            # Extended metacarpals, with tips arcing onto the tiles.
            sweep([c,c+Vector((.014*s,-.05,-.05)),c+Vector((.018*s,-.128,-.072))],
                 [.039,.068,.045],skin,13)
            for k in range(5):
                x=c.x+s*(k-2)*.034
                y=c.y-.274+.023*abs(k-2)+(.051 if k==0 else 0)
                sweep([c+Vector((.01*s,-.049,-.036)),(x,c.y-.123,.064),
                       (x+.009*s,y+.055,.046),(x+.012*s,y,.017),(x+.014*s,y-.019,.014)],
                      [.021,.018,.015,.011,.005],skin,9,3)
                line((x+.012*s,y+.006,.026),(x+.012*s,y-.028,.009),[.008,.001],'493735')
            joint(('LegR' if s>0 else 'LegL')+str(j),tuple(a),first)
    sweep([(0,-.261,.442),(0,-.367,.613),(0,-.449,.734)],[.185,.117,.089],skin,23)
    head=(-.475,.769,1.49,-.025,.079)
    camellia.portrait(4,*head)
    ball(0,-.453,.868,.12,.147,.094,'192023',32)
    locks(-.475,.769,.122,.492,['172027','1d2226','292829','151a1e'],56,True)
    # An off-centre parting, with isolated damp strands stuck to the temples.
    for s in (-1,1):
        for j in range(24):
            u=j/23
            x=s*(.084+.037*u)
            h=.219+.194*u+.036*sin(3*j)
            sweep([(.019,-.399,.944),(.028,-.5,.96-.046*u),(.012+s*.04,-.59+.054*u,.915+.039*u),
                (s*.079,-.61+.072*u,.86+.034*u),(x,-.597+.08*u,.765),
                (1.13*x,-.632+.093*u,.576),(1.28*x+.015,-.71+.09*u,h)],
                [.004,.01,.011,.011,.007,.004,.0004],random.choice(['161e23','20292c','222b31']),6,3)
        for j in range(7):
            q=.004*j
            camellia.lock([(.019,-.56,.926),(.016+s*.016,-.614,.871+q),
                (s*(.047+q),-.611,.86+q+s*.006),(s*(.079+q),-.587,.792+q),
                (s*(.084+q),-.572,.733),(s*(.07+q),-.583,.63-.008*j),
                (s*(.093+q),-.649,.52-.011*j),(s*(.075+q),-.675,.35-.021*j)],
                [5,17,18,12,11,7,4,.1],'13191f','71849a',.28)
        for j in range(3):
            q=.004*j
            camellia.lock([(.018,-.598,.899),(.017+s*.01,-.62,.85+q),
                (s*(.039+q),-.621,.837+.008*s+q),(s*(.066+q),-.605,.796+q),
                (s*(.082+q),-.602,.733),(s*(.082+q),-.606,.65-.018*j)],
                [1,2.7,2.2,1.9,1.5,.68],'151925','6b7c8a')
    for j in range(2):
        x=.0045*j
        camellia.lock([(.016,-.587,.906),(.008+x,-.623,.85),(-.022+x,-.627,.82),
            (-.058+x,-.619,.784),(-.082+x,-.608,.727-.029*j)],
            [1,2.45,2.24,1.66,.93],'142126','778389')
    for s in (-1,1):
        for i in range(9):
            j=.013*i
            sweep([(.118*s,-.352,.586-j),(.185*s,-.401,.573-j),(.218*s,-.399,.525-j),(.31*s,-.334,.46-j)],
                  [.011,.014,.013,.004],'6c665d',6,2)
    return masques.fit(False,*head)


def pierrot():
    first=len(verts)
    neckline(-.053,1.696,'a28c72')
    sculpt(5,-.053,1.696,1.35,.017,-.049)
    for s in (-1,1):
        for j in range(114):
            t=j/113
            z=1.603+.194*t
            u=rng(-.1,.091)
            p=Vector((s*.087,u,z))
            v=Vector((s*rng(.037,.086),.023*sin(j),.34*(z-1.689)))
            sweep([p,p+.73*v+Vector((0,-.02,.023)),p+v,p+v+Vector((s*.015,.017,-.038)),
                   p+v+Vector((s*rng(.01,.039),.026,rng(-.12,-.052)))],
                  [.004,.007,.006,.004,.0005],random.choice(['482126','682431','80312a','391a24']),5,3)
    ball(-.035,-.018,1.85,.147,.146,.019,ink,32)
    hoop(-.035,-.018,1.85,.147,.146,.003,'63423a')
    tube([(-.031,0,1.835),(-.048,0,1.874),(-.071,.014,1.961),(-.08,.016,1.993)],
         [.082,.077,.086,.092],ink,28)
    tube([(-.037,0,1.853),(-.048,0,1.889)],[.086,.082],'652030',30)
    for j in range(22):
        a=tau*j/22
        line((-.05+.081*sin(a),.082*cos(a),1.887),(-.076+.092*sin(a),.009+.093*cos(a),1.98+.016*sin(a)),.0016,brass)
    circ(-.05,-.086,1.874,.012,.013,.0028,gold)
    joint('Mask',encore.neck,first)

def hart():
    # A woodsman wearing a broken jaw suspended beneath his own. The hanging
    # jaw retains its separate warning pose and follows the head, not the torso.
    first=len(verts)
    sculpt(6,-.172,1.726,1.41,.057,.054)
    ball(0,-.146,1.826,.101,.125,.089,'312727',28)
    for k in range(29):
        u=(k-14)/14
        sweep([(.072*u,-.304+.065*u*u,1.804-.04*u*u+.013*sin(k*.36)),(.094*u,-.284+.027*u*u,1.857-.031*u*u),
               (.085*u,-.17,1.908-.025*u*u),(.08*u,-.024,1.793)],[.0008,.011,.013,.008],
              random.choice(['312626','443535','393033','544436']),7,3)
    locks(-.152,1.728,.116,.32,['221d22','332425','423432','554234'],31)
    for s in (-1,1):
        lodge.crown(s)
        sweep([(.072*s,-.152,1.805),(.119*s,-.122,1.84),(.158*s,-.113,1.869)],
              [.038,.046,.031],'816653',12)
        for j in range(11):
            a=tau*j/11
            sweep([((.076+.027*cos(a))*s,-.127+.027*sin(a),1.827),
                   ((.115+.045*cos(a))*s,-.12+.05*sin(a),1.85),
                   ((.145+.041*cos(a))*s,-.112+.044*sin(a),1.865)],[.003,.005,.002],'b99d72',6,2)
        for j in range(31):
            u=(j+.5)/31
            x=.077*u*s
            y=-.288+.06*u*u
            sweep([(x,y-.003,1.607+.051*u*u),(x+.005*s,y-.03,1.57+.041*u*u),
                (.79*x,y-.019,1.541+.027*u*u),(.68*x,y-.038,1.478+.065*u*u+rng(-.037,.017))],
                [.004,.009,.008,.0004],random.choice(['3c2e28','644e40','342526']),5,3)
        # Loops around the ears suspend both ends of the bone.
        sweep([(.103*s,-.174,1.727),(.133*s,-.178,1.678),(.125*s,-.17,1.61)],[.005,.006,.005],brass,8)
    lodge.jawbone(first)

def bridal_silk():
    # Narrow human shoulders beneath the silk, separate overlapping hands.
    silk='9a1526'; brocade='601724';thread='c19555'
    start=len(faces)
    drape(0,0,[(.019,.366,.298,.045),(.154,.321,.269,.037),(.615,.214,.151),
        (.885,.178,.137),(1.025,.139,.112),(1.195,.161,.127),(1.302,.191,.134),
        (1.381,.184,.116),(1.421,.099,.091)],silk,19,.048)
    cloth_tree('wed',start)
    for z in (.073,.09,.178,.915,.958,.98):
        piping('wed',0,0,z,.006,thread)
    for s in (-1,1):
        stitch('wed',[(s*.092,1.4),(s*.128,1.28),(s*.077,1.155),(0,1.079)],.022,brocade)
        stitch('wed',[(s*.087,1.4),(s*.112,1.28),(s*.065,1.155),(0,1.093)],.004,thread)
        for x in (.03,.082):
            stitch('wed',[(s*x,.895),(s*x*1.45,.57),(s*x*2,.224),(s*x*2.52,.112)],.005,thread)
        for j in range(8):
            h=.219+j*.088
            trim(s*(.163-.011*j),-.312,h,.029,.031,'b37a43',5,'wed')
        h=1.016+.028*s
        p=(s*.141,-.211,h)
        sweep([(.154*s,.003,1.327),(.243*s,-.012,1.207),(.278*s,-.067,1.025),p],
             [.079,.091,.101,.076],silk,20)
        key=('bride',s)
        start=len(faces)
        drape(.256*s,-.059,[(.356,.126,.124),(.443,.141,.133),(.937,.109,.137),(1.077,.088,.086)],brocade,13,.065)
        cloth_tree(key,start)
        for v in (.397,.423,.901):piping(key,s*.256,-.059,v,.006,thread)
        for j in range(3):
            trim(.264*s,-.225,.539+j*.14,.057,.055,thread,7,key)
        fringe([(.152*s,-.151,.39),(.348*s,-.151,.39)],22,.103,thread)
        for k in range(3):
            a=Vector(p)+Vector((-.017*k*s,-.006*k,0))
            tube([a,a+Vector((-.016*s,-.006,0))],.065,thread if k!=1 else brocade,18)
        # The right hand rests across the other. The backs face the viewer.
        hand((s*.109,-.232-.016*s,h),(-.978*s,-.157,-.134),(-.137*s,0,.99),(0,-1,0),
             'dcc0a6','79313a',.91,.54)
    neckline(-.052,1.604,'c8ae94',.05)
    loft(0,-.046,[(1.36,.095,.098),(1.43,.083,.097),(1.482,.076,.089),(1.502,.073,.089)],brocade,42)
    for h in (1.46,1.482,1.495):hoop(0,-.046,h,.082,.096,.0035,thread)
    for s in (-1,1):
        for j in range(2):
            ps=[]
            for k in range(21):
                t=k/20
                ps.append((s*t*.148,-.169+.078*t*t,1.236+.043*j+.165*t*t))
            tube(ps,.0025,thread,6)
            for p in ps[1::2]:ball(*p,.006,.006,.007,'debd8c',8)
        for j in range(10):
            a=tau*j/10
            x=s*(.116+.039*cos(a))
            h=1.098+.044*sin(a)
            stitch('wed',[(.115*s,1.092),(x,h)],.0038,thread)
    for j in range(4):
        trim(.001,-.211,.255+.174*j,.038,.049,'c69655',6,'wed')
    first=len(verts)
    camellia.portrait(7,-.078,1.604,1.18)
    # Bias-cut wedding veil. The front edge sits between nostrils and upper lip.
    def silk_point(a,t):
        front=max(0,cos(a))
        lift=1/(1+((1-front)/.087)**5)
        hem=(1.158+.051*cos(4*a+.16)+.148*sin(a)**8+.017*sin(7*a))*(1-lift)+(1.542+.003*sin(8*a))*lift
        r=.151+.059*t+.016*t*sin(12*a+.65*t)+.011*t*sin(19*a-.76*t)
        return (r*sin(a)*(1+.16*t+.215*t**2*(1-front**3)),
               -r*cos(a)-.046+.011*t*(1-front**3)+.026*t*front**7,
               1.741+(hem-1.741)*t)
    n=192
    angles=[tau*j/n for j in range(n)]
    rows=[[(r*sin(a),-r*cos(a)-.046,h+.003*sin(5*a)) for a in angles]
          for h,r in [(1.863,.009),(1.855,.066),(1.836,.109),(1.804,.139),(1.772,.148)]]
    for t in [0,.14,.31,.53,.73,.86,.91,.922,.975,.988,1]:
        rows.append([silk_point(a,t) for a in angles])
    add(rows[0],[tuple(range(n))],silk)
    for j in range(len(rows)-1):
        c={11:'be8545',12:'76172b',13:'d2ab65',14:'681728'}.get(j,'b01722')
        add(rows[j]+rows[j+1],[(k,k+n,(k+1)%n+n,(k+1)%n) for k in range(n)],c)
    for s in (-1,1):
        def on(a,t):
            x,y,z=silk_point(a*s,t)
            return x+.002*sin(a)*s,y-.002*cos(a),z
        # Goldwork follows each fold. Seed pearls just clear the mouth.
        for j in range(3):
            for i in range(5):
                a=i*tau/5+.4*j
                points=[]
                for k in range(25):
                    t=k*tau/24
                    x=.34-.103*j+.054*((1-cos(t))*cos(a)+.53*sin(t)*sin(a))
                    v=.35+.18*j+.047*((1-cos(t))*sin(a)-.53*sin(t)*cos(a))
                    points.append(on(x,v))
                tube(points,.00125,'e9b768',5)
            ball(*on(.34-.103*j,.35+.18*j),.004,.004,.004,'ffe0ac',8)
        for j in range(12):
            x,y,z=on(.017+.032*j,1)
            ball(x,y,z-.001,.003,.003,.0035,'f7d4a1',8)
            if j in (7,9,11):
                h=.038+.006*(j-7)
                line((x,y,z),(x,y-.004,z-h),.0011,gold)
                ball(x,y-.004,z-h,.004,.004,.007,'fee4c1',10)
        for a in [.58,.95,1.29,1.72,2.12,2.66]:
            tube([on(a+.091*sin(t*tau*1.5),.076+t*.808) for t in [j/42 for j in range(43)]],.0019,brass,5)
            for j in range(4):
                t=.251+j*.181
                u=a+.091*sin((t-.076)/.808*tau*1.5)
                tube([on(u+(-1)**j*.127*sin(k*pi/14),t-.049*k/14+.024*sin(k*tau/14)) for k in range(15)],.002,thread,5)
        for j in range(12):
            a=.47+j*.217
            tube([on(a+.092*cos(k*pi/10),.95+.017*sin(k*pi/10)) for k in range(21)],.0018,gold,5)
        for j in range(3):
            x,y,z=on(.842+j*.111,1)
            line((x,y,z+.01),(x,y,z-.051),.003,gold)
            ball(x,y,z-.052,.008,.008,.012,thread,8)
            line((x,y,z-.063),(x+.011*s,y-.006,z-.148+.015*j),[.012,.006],silk)
    joint('Hood',(0,-.012,1.589),first)

def stage(folder):
    if not bpy.app.background:raise RuntimeError('Use a separate background Blender session')
    folder.mkdir(parents=True,exist_ok=False)
    meshkit.out=folder
    actors=(('Clerk',official),('Spout',watcher),('Fox',fox),('Kappa',drowned),
        ('Hollow',lambda:encore.clown(pierrot)),('Veil',lambda:lodge.stag(hart)),('Parasol',bridal_silk))
    for index,(key,make) in enumerate(actors,1):
        random.seed(317493+index)
        mask_start=make()
        actor=finish(index,key)
        if index in (3,4):
            # Source-only edit selection. Never add extra deform weights to the FBX.
            attr=actor.data.attributes.new('WornMask','BOOLEAN','POINT')
            attr.data.foreach_set('value',[i>=mask_start for i in range(len(actor.data.vertices))])
        assert len(actor.parent.pose.bones)==[2,3,10,9,10,10,2][index-1]
        assert all(len(v.groups)==1 and v.groups[0].weight==1 for v in actor.data.vertices)
    scene=bpy.context.scene
    scene.frame_end=145
    scene.frame_set(1)
    scene.display.shading.color_type='VERTEX'
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Residents.blend'))

if __name__=='__main__':
    stage(Path(sys.argv[sys.argv.index('--')+1]).resolve())

