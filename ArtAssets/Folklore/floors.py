"""Blender background build for modular gates and wall panels. Front is -Y."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
from meshkit import *
from joinery import fittings

lacquer='8a1020'; silk='cd1e26'; timber='461f1c'; ash='3b4245'; iron='202932'
def box(x,y,z,w,d,h,c):
    add([(x+u*w/2,y+v*d/2,z+t*h/2) for t in [-1,1] for u,v in [(-1,-1),(1,-1),(1,1),(-1,1)]],
        [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],c,False)
def disc(x,y,z,r,c):
    tube([(x,y+.01,z),(x,y-.01,z)],r,c,20)
def ring(x,y,z,r,c,w=.018):
    tube([(x+r*cos(a*pi/12),y,z+r*sin(a*pi/12)) for a in range(25)],w,c,6)
def lantern(x,y,z,c):
    c={silk:'ce2718','da7336':'f3a444','e8b96a':'f7c270'}.get(c,c)
    loft(x,y,[(z-.204,.107,.107),(z-.16,.175,.175),(z-.073,.211,.211),(z+.073,.211,.211),(z+.16,.175,.175),(z+.204,.107,.107)],c,20,.042)
    for s in [-1,1]:
        line((x,y,z+s*.188),(x,y,z+s*.234),.133,brass, )
        line((x,y,z+s*.169),(x,y,z+s*.181),.168,gold)
    for j in range(10):
        a=tau*j/10
        tube([(x+r*cos(a),y+r*sin(a),z+h) for r,h in [(.135,-.191),(.22,-.066),(.22,.066),(.135,.191)]],.006,gold,5)
    line((x,y,z-.204),(x,y,z-.48),[.026,.052],silk)
    line((x,y,z+.21),(x,y,2.661),.012,brass)
def joy(x,y,z,k,c):
    # Two linked 喜 in geometric seal script
    for s in [-1,1]:
        X=x+s*.235*k
        for h,w in [(.401,.435),(.27,.365),(.17,.345),(.025,.345),(-.112,.475),(-.213,.354),(-.407,.354)]:
            box(X,y,z+h*k,w*k,.014,.044*k,c)
        box(X,y,z+.364*k,.05*k,.016,.25*k,c)
        for d in [-1,1]:
            for h,dx,H in [(.099,.151,.15),(-.041,.097,.135),(-.31,.155,.19)]:
                box(X+d*dx*k,y,z+h*k,.045*k,.013,H*k,c)
def swag(y,z,depth,c):
    for s in [-1,1]:
        for row in range(4):
            tube([(s*1.45*u/16,y-.024*row,z-(depth+.045*row)*sin(pi*u/16)) for u in range(17)],.042,c if row!=3 else gold,6)
def flower(x,y,z):
    for j in range(10):
        a=tau*j/10
        ball(x+.094*cos(a),y,z+.094*sin(a),.071,.072,.071,silk,8)
    ball(x,y-.061,z,.079,.067,.084,gold,10)
def valve(x,y,z):
    ring(x,y,z,.258,red,.027)
    for j in range(6):line((x,y,z),(x+.254*cos(j*pi/3),y,z+.254*sin(j*pi/3)),.013,red)
    disc(x,y-.013,z,.067,brass)
def gate(i):
    # Authored once per storey, leaving the centre route open.
    if i==0:
        # Traditional entrance: walnut screen on one side, a pendant on the other
        for x in [-1.581,-1.063]:
            box(x,0,1.321,.071,.089,2.642,timber)
        box(-1.32,0,.422,.55,.091,.834,timber)
        for j in range(4):
            box(-1.515+j*.13,0,1.717,.024,.05,1.761,'764326')
        for z in [.146,.747,.836,1.052,1.168,2.26,2.398,2.576]:
            box(-1.322,-.029,z,.55,.066,.041,brass)
        for z in [2.574,2.689]:
            box(0,0,z,3.361,.17,.105,timber)
        lantern(1.128,-.086,2.11,'e8b96a')
    if i==1:
        # A decommissioned ward: suspended cable trays and a metal half-door
        for y in [-.47,.093]:
            box(0,y,2.62,3.478,.087,.105,grey)
        for j in range(12):box(-1.602+.294*j,-.189,2.665,.052,.615,.055,ash)
        for j in range(4):
            tube([(-1.589,-.15+j*.061,.072),(-1.589,-.15+j*.061,2.364),(-1.335,-.15+j*.061,2.702),(1.68,-.15+j*.061,2.702)],.032,iron if j!=1 else brass)
        box(.453,-.475,2.528,1.565,.254,.087,ash)
        box(.453,-.488,2.477,1.435,.194,.035,glow)
        box(1.39,0,1.172,.56,.129,2.341,'495e69')
        for j in range(9):box(1.381,-.069,.301+.053*j,.376,.028,.018,iron)
        box(1.371,-.074,1.681,.375,.049,.556,iron)
        box(1.371,-.105,1.681,.317,.027,.474,'789398')
        box(1.173,-.123,1.059,.166,.081,.034,brass)
    if i==2:
        # Circular timber opening with an open threshold
        for r,c,w in [(1.473,timber,.061),(1.397,brass,.017),(1.535,timber,.035)]:
            tube([(r*cos(-.618+j*4.378/44),0,1.108+r*sin(-.618+j*4.378/44)) for j in range(45)],w,c)
        for s in [-1,1]:
            box(s*1.36,0,.16,.485,.214,.32,timber)
            box(s*1.639,0,1.341,.062,.127,2.68,timber)
            for j in range(4):
                x=.842+.209*j
                z=1.12+max(0,1.543**2-x*x)**.5
                box(x*s,0,(2.716+z)*.5,.032,.064,2.716-z,brass)
        box(0,0,2.703,3.384,.14,.107,timber)
        lantern(-1.231,-.15,1.956,'da7336')
    if i==3:
        for j in range(3):
            y=.12-j*.225
            tube([((-1.538+j*.086),y,.01),((-1.538+j*.086),y,2.064),(-1.279,y,2.393+j*.115),(1.68,y,2.393+j*.115)],.101 if j==0 else .054,['39625b',brass,ash][j])
        valve(-1.406,-.52,1.031)
        for z in [.216,1.55,2.006]:box(-1.411,-.093,z,.366,.736,.055,grey)
        for x in [.636,1.03,1.43]:
            line((x,.062,2.39),(x,.172,2.39),.125,iron)
        box(1.273,0,.036,.624,2.977,.066,iron)
        for j in range(26):box(1.273,j*.111-1.387,.078,.601,.043,.014,grey)
    if i==4:
        # Faded velvet and an off-centre string of failed bulbs
        for j in range(8):
            x=-1.588+j*.094
            tube([(x,.014,.017),(-1.501+.034*j,-.082,1.151),(x+.157,0,2.612)],[.08,.05,.107],wine if j%2 else '76213b')
        box(-1.373,-.152,1.133,.368,.109,.109,gold)
        tube([(-1.617+j*.167,0,2.702-.374*sin(pi*j/20)) for j in range(21)],.019,ink)
        for j in range(13):
            x=-1.53+j*.254;z=2.639-.374*sin(pi*j/12)
            line((x,0,z+.068),(x,0,z),.026,brass)
            ball(x,0,z-.033,.045,.045,.055,yellow if j in (0,3,6,7,11) else grey,8)
        box(1.389,0,.439,.537,.242,.851,'603339')
        for x in [1.137,1.641]:box(x,0,1.31,.061,.098,2.62,brass)
        box(1.389,0,.908,.621,.382,.081,timber)
        for j in range(6):box(1.18+.084*j,0,1.62,.012,.02,1.39,brass)
        for j in range(7):box(1.155+.078*j,-.083,2.336,.077,.449,.257,bone if j%2 else wine)
    if i==5:
        for s in [-1,1]:
            box(1.553*s,0,1.324,.184,.186,2.648,'46312a')
            line((1.555*s,0,1.756),(.634*s,0,2.632),.098,'5c4031')
            box(s*1.553,0,.274,.223,.23,.528,ash)
        box(0,0,2.646,3.358,.195,.156,'4d3327')
        line((-.983,-.162,2.673),(-.983,-.162,2.061),.012,black)
        line((-.983,-.162,2.143),(-.983,-.162,2.012),[.046,.202],ash)
        ball(-.983,-.162,1.99,.058,.054,.069,'f7c270',10)
    if i==6:
        box(0,.031,2.673,3.167,.192,.153,lacquer)
        for s in [-1,1]:
            x=s*1.432
            tube([(1.26*s,0,.018),(1.466*s,0,1.207),(1.372*s,0,2.583)],[.278,.098,.236],silk,16)
            flower(x,-.151,1.199)
            lantern(1.042*s,-.158,2.015,silk)
            joy(1.042*s,-.384,2.018,.281,yellow)
        for s in [-1,1]:
            for j in range(25):
                x=s*(.56+.86*abs(sin(3.87*j)))
                y=1.52*cos(4.917*j+.26*s)
                plate([(x-.047,y,.024),(x+.01,y+.035,.024),(x+.061,y-.01,.024),(x,y-.041,.024)],silk if j%4 else gold)
        swag(-.06,2.68,.276,silk)
        flower(0,-.183,2.604)
        box(0,0,.008,1.812,3.498,.012,'911127')
        for s in [-1,1]:
            for x in [.762,.848]:box(x*s,0,.017,.021,3.494,.005,gold)
            for j in range(13):
                a=j*.265-1.61
                plate([(.687*s,a,.022),(.722*s,a+.061,.022),(.687*s,a+.117,.022),(.655*s,a+.061,.022)],gold)
    fittings(i,False,globals())
    finish(i+1,'Gate'+str(i+1))
def panel(i):
    if i==0:
        # Apothecary drawers
        box(0,-.08,.749,1.714,.381,1.49,timber)
        for j in range(6):
            for k in range(5):
                x=(j-2.5)*.27;z=.215+k*.272
                box(x,-.291,z,.246,.066,.244,'734332' if (j+k)%4 else '533023')
                box(x,-.328,z+.046,.092,.014,.047,'c1ab81')
                disc(x,-.342,z-.049,.027,brass)
        for x in [-.521,-.296,.467]:
            loft(x,-.103,[(1.502,.072,.072),(1.637,.103,.103),(1.699,.051,.051),(1.746,.055,.055)],'839482',12)
    if i==1:
        box(0,.031,1.608,2.663,.142,1.266,iron)
        box(0,-.052,1.608,2.49,.042,1.108,'557182')
        for j in range(13):
            box(0,-.093,1.149+j*.081,2.523,.054,.038,'455862')
        for x in [-.888,.847]:box(x,-.129,1.604,.014,.022,1.079,bone)
        box(0,-.145,.951,2.776,.427,.063,grey)
    if i==2:
        for j in range(3):
            x=(j-1)*.664
            box(x,.046,1.344,.661,.119,2.415,'88613f' if j!=1 else 'be8952')
            for k in range(5):box(x-.315+.157*k,-.036,1.344,.026,.067,2.407,timber)
            for h in [.15,.32,.55,1.806,1.932,2.061,2.415,2.554]:box(x,-.056,h,.664,.062,.037,timber)
    if i==3:
        box(0,.03,1.234,1.142,.166,1.692,iron)
        for j in range(11):box(0,-.109,.553+.087*j,1.031,.104,.041,ash)
        for x in [-.274,.274]:
            disc(x,-.159,1.766,.213,brass)
            disc(x,-.184,1.766,.184,bone)
            line((x,-.209,1.766),(x+.095,-.209,1.858),.009,black)
        for j in range(4):line((-.331+j*.199,0,.018),(-.331+j*.199,0,.444),.049,grey)
    if i==4:
        for j in range(3):
            x=(j-1)*.701
            box(x,.016,.419,.657,.141,.794,timber)
            box(x,-.136,.847,.646,.412,.131,'753342')
            box(x,-.023,1.191,.628,.147,.583,'833e4a')
            for s in [-1,1]:box(x+s*.331,-.157,.971,.041,.481,.055,brass)
    if i==5:
        box(-.42,-.125,.454,.852,.499,.91,iron)
        box(-.42,-.396,.476,.628,.068,.412,black)
        for j in range(7):box(-.657+.079*j,-.446,.461,.03,.048,.384,ash)
        line((-.42,-.146,.911),(-.42,-.146,2.702),.119,ash)
        for j in range(4):
            for k in range(5-j):
                x=.116+j*.085+k*.176;z=.101+j*.152
                line((x,.02,z),(x,-.453,z),.089,timber)
                disc(x,-.464,z,.069,brass)
    if i==6:
        # Side table with a tea service and paired candles
        box(0,-.172,.93,1.515,.494,.073,timber)
        box(0,-.375,.593,1.391,.059,.644,lacquer)
        box(0,-.414,.31,1.404,.019,.045,gold)
        for s in [-1,1]:
            x=.596*s
            box(x,-.21,.467,.106,.131,.934,timber)
            line((x,-.21,.964),(x,-.21,1.167),[.109,.041],brass)
            line((x,-.21,1.167),(x,-.21,1.551),.043,red)
            ball(x,-.21,1.601,.021,.02,.062,yellow,8)
        for x in [-.322,.322]:line((x,-.261,.964),(x,-.261,1.066),[.056,.085],bone)
        ball(0,-.171,1.079,.159,.123,.124,'88442b')
        line((.079,-.171,1.081),(.237,-.171,1.171),[.061,.023],brass)
        ring(-.145,-.171,1.092,.078,brass)
        disc(0,-.172,1.211,.043,gold)
    fittings(i,True,globals())
    finish(i+1,'Panel'+str(i+1))
for i in range(7):
    gate(i)
    panel(i)
bpy.context.scene.display.shading.color_type='VERTEX'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(home/'FloorKits.blend'))


