"""Warden's desk and double-sided enamel storey signs, front along -Y."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from meshkit import *
iron='202932'
oak='653d2c'
ply='966443'
teal='204d49'
warm='f7c270'
def box(x,y,z,w,d,h,c):
    add([(x+u*w/2,y+v*d/2,z+t*h/2) for t in [-1,1] for u,v in [(-1,-1),(1,-1),(1,1),(-1,1)]],
        [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],c,False)
def dial(x,y,z,r,c):
    tube([(x,y+.004,z),(x,y-.006,z)],r,c,20)
def frame(x,y,z,w,h,r,d,c):
    for side in [-1,1]:
        box(x+side*(w-r)/2,y,z,r,d,h,c)
        box(x,y,z+side*(h-r)/2,w-2*r,d,r,c)

# Steel desk with a worn oak lip and a pair of lockable drawer banks.
for side in [-1,1]:
    x=side*.809
    box(x,0,.456,.51,.695,.83,teal)
    box(x,0,.05,.45,.645,.092,iron)
    for i in range(3):
        z=.195+i*.257
        box(x,-.363,z,.465,.042,.238,'426158')
        box(x,-.389,z+.04,.142,.036,.02,brass)
        frame(x,-.386,z-.041,.119,.045,.006,.01,grey)
        box(x,-.388,z-.041,.104,.006,.032,bone)
        dial(x+.163,-.386,z+.047,.016,black)
    for y in [-.299,.3]:
        box(x+.26*side,y,.449,.022,.027,.835,grey)
box(0,.212,.514,1.273,.062,.6,oak)
box(0,0,.884,2.243,.877,.079,oak)
box(0,-.429,.887,2.232,.046,.061,ply)
box(0,0,.925,2.22,.87,.013,'77503b')
box(0,-.052,.937,1.079,.731,.008,'273f36')
# CRT, speaker grille, mechanical buttons and two cable loops.
box(0,0,.976,.59,.408,.064,black)
box(0,.108,1.264,.57,.384,.466,'414340')
box(0,-.114,1.267,.68,.197,.532,'726b56')
box(0,-.214,1.267,.655,.024,.506,'ac9871')
frame(0,-.233,1.289,.588,.406,.034,.037,iron)
frame(0,-.246,1.289,.535,.373,.014,.022,'606158')
box(0,-.242,1.289,.51,.011,.35,black)
for side in [-1,1]:
    for j in range(15):box(.31*side,-.225,1.112+.024*j,.018,.012,.008,'323126')
    for z in [1.041,1.496]:dial(side*.312,-.23,z,.008,iron)
for j in range(9):
    box((j-4)*.033,-.237,1.055,.026,.023,.019,'514e3f')
for x in [-.227,.22,.264]:
    dial(x,-.239,1.057,.019,iron)
    dial(x,-.246,1.057,.013,grey)
    box(x,-.254,1.062,.003,.003,.01,bone)
dial(-.267,-.236,1.055,.009,glow)
for i in range(2):
    side=(-1)**i
    tube([(side*.23,.175,1.096),(side*.376,.214,1.021),(side*.41,.085,.958),
          (side*.496,.193,.95),(side*.369,.31,.948),(side*.64,.411,.889)],.011,black)
# Mechanical matrix switcher and toggle guards.
box(0,-.311,.963,.473,.175,.041,iron)
for i in range(10):
    x=(i-4.5)*.044
    box(x,-.328,.993,.033,.059,.024,'966844' if i<3 else '6b7a70')
    box(x,-.329,1.006,.016,.004,.002,bone)
    ball(x,-.267,.99,.006,.006,.006,glow if i==0 else wine,8)
# Duty register, carbon copy sheets and two writing implements.
for i in range(2):
    x=.621+i*.19
    box(x,-.183,.95,.19,.303,.028,wine)
    box(x,-.18,.968,.18,.291,.026,'bca681')
    box(x,-.181,.982,.18,.284,.004,bone)
    for j in range(13):
        y=-.30+j*.019
        box(x,y,.985,.16,.0014,.001,'6c716b')
        if j%3!=1:
            for k in range(3):
                u=x-.071+k*.042
                line((u,y+.006,.986),(u+rng(.012,.028),y+.008,.986),.0014,blue)
    box(x-.035,-.181,.985,.001,.26,.001,wine)
for x in (.424,.448):
    line((x,-.287,.949),(x,.012,.949),.006,wine if x==.424 else ink)
    line((x,-.287,.949),(x,-.313,.949),[.006,.001],bone)
# Enamel tea mug and an articulated banker's lamp.
loft(-.586,-.261,[(.933,.065,.065),(.95,.058,.058),(1.085,.068,.068)],bone)
hoop(-.586,-.261,1.085,.067,.067,.005,blue)
line((-.586,-.261,1.086),(-.586,-.261,1.087),.059,'613820')
tube([(-.65-.054*sin(j*pi/13),-.261,1.014+.045*cos(j*pi/13)) for j in range(14)],.011,bone)
loft(-.826,.134,[(.932,.141,.141),(.957,.141,.141),(.993,.084,.084)],teal)
tube([(-.826,.134,.961),(-.946,.178,1.309),(-.813,.097,1.536),(-.663,-.063,1.543)],.019,brass)
for p in [(-.826,.134,1.00),(-.946,.178,1.309),(-.813,.097,1.536)]:
    ball(*p,.035,.035,.035,grey,10)
loft(-.663,-.063,[(1.395,.189,.16),(1.431,.18,.15),(1.528,.068,.064),(1.558,.042,.04)],teal)
hoop(-.663,-.063,1.395,.188,.16,.007,brass)
ball(-.663,-.063,1.394,.116,.094,.042,warm)
# Rear pinboard, paper tickets, looped key tags, mechanical clock.
box(0,.422,1.814,2.08,.053,1.216,oak)
box(0,.388,1.824,2.002,.018,1.131,'553e31')
frame(0,.383,1.814,2.07,1.202,.036,.028,ply)
for i in range(4):
    x=-.812+i*.257
    z=2.082-.092*(i%2)
    box(x,.364,z,.219,.012,.308,['c6b299','8b9f92','b5ae8e','bf905f'][i])
    box(x,.356,z+.094,.14,.003,.019,ink)
    for j in range(8):
        box(x,.356,z+.045-j*.021,rng(.087,.184),.003,.004,iron)
    dial(x,.353,z+.134,.009,wine)
for i in range(6):
    x=.158+i*.142
    dial(x,.346,1.826,.015,brass)
    line((x,.359,1.826),(x,.311,1.826),.008,grey)
    if i==3:continue
    tube([(x+.029*cos(tau*j/18),.327,1.794+.029*sin(tau*j/18)) for j in range(19)],.003,gold)
    box(x,.323,1.728,.043,.014,.074,'923625' if i%2 else teal)
    box(x+.026,.323,1.677,.012,.012,.102,gold)
    box(x+.041,.323,1.641,.022,.012,.017,gold)
dial(.56,.348,2.118,.193,black)
dial(.56,.34,2.118,.171,bone)
for j in range(12):
    a=j*tau/12
    line((.56+cos(a)*.137,.329,2.118+sin(a)*.137),(.56+cos(a)*.156,.329,2.118+sin(a)*.156),.005,black)
line((.56,.323,2.118),(.524,.323,2.237),.006,ink)
line((.56,.323,2.118),(.608,.323,2.186),.008,ink)
dial(.56,.314,2.118,.01,red)
finish(4,'PanelDuty')
bpy.context.scene.display.shading.color_type='VERTEX'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(home/'Duty.blend'))
