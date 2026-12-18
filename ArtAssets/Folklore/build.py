"""Legacy non-human cast only. Use residents.py to export the current seven models.
This historical generator overwrites Residents.blend, even in --bride-only mode.
"""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from anatomy import *

# 1. Night clerk
boots(blue);suit('243048',.29)
loft(0,0,[(1.74,.235,.22),(1.78,.21,.205),(1.878,.11,.11),(1.9,.03,.03)],wine)
hoop(0,0,1.75,.234,.22,.018,ink)
ball(0,0,1.919,.04,.04,.044,gold)
ball(0,-.142,1.56,.09,.029,.04,black)
for s in [-1,1]:

    line((s*.045,-.17,1.58),(s*.043,-.18,1.506),[.016,.002],bone)
    sweep([(s*.19,0,1.369),(s*.304,-.19,1.366),(s*.33,-.48,1.337)],[.116,.142,.156],blue,18)
    line((s*.33,-.46,1.34),(s*.33,-.51,1.337),.16,brass)
    ball(s*.33,-.544,1.38,.078,.123,.046,'799888')

    for j in range(10):
        a=.15+j*.12
        ball(s*.195*cos(a),-.183,1.438-.25*sin(a),.021,.023,.022,'91322c',10)
charm=len(verts)
plate([(-.041,-.231,1.768),(.04,-.231,1.768),(.051,-.242,1.48),(-.034,-.243,1.48)],'dfb864')
for j in range(6):
    z=1.73-j*.036
    line((-.025,-.24,z),(.026,-.24,z-.012),.0055,red)
line((0,-.236,1.748),(.008,-.244,1.512),.005,red)
joint("Charm",(0,-.231,1.768),charm)
kilt()
finish(1,'Clerk')

# 2. Closed circuit. Ceramic shell, camera iris and suspended cable loops.
shell='c4bda9';rust='c55626';rubber='222830'

for s in [-1,1]:
    tube([(.088*s,0,.985),(.215*s,-.127,.56),(.205*s,.065,.135),(.234*s,-.168,.044)],[.096,.068,.041,.056],rubber)
    line((.193*s,-.096,.506),(.2*s,.037,.226),[.072,.048],shell)
    ball(.215*s,-.127,.56,.068,.083,.064,rust)
    for j in [-1,0,1]:
        line((.23*s,-.1,.081),(.23*s+.051*j,-.298,.026),[.033,.013],shell)
    shoulder=(.241*s,0,1.641)
    elbow=(.533*s,.015,1.052+.12*s)
    hand=(.448*s,-.243,.456+.12*s)
    line(shoulder,elbow,[.077,.044],shell)
    ball(*shoulder,.111,.12,.11,rubber)
    ball(*elbow,.075,.078,.079,rubber)
    line(elbow,hand,[.047,.032],rubber)
    line(Vector(elbow).lerp(Vector(hand),.14),Vector(elbow).lerp(Vector(hand),.75),[.079,.05],shell)
    for u in [.21,.25,.29]:
        line(Vector(elbow).lerp(Vector(hand),u),Vector(elbow).lerp(Vector(hand),u+.025),.079,rust)
    claws(*hand,s,rubber,.266)

loft(0,0,[(.847+j*.062,.072,.072) for j in range(19)],ink)
for i in range(7):
    hoop(0,0,.963+i*.064,.089,.086,.013,grey)
loft(0,0,[(1.228,.106,.088),(1.504,.216,.144),(1.649,.26,.146),(1.709,.125,.093)],shell)
loft(0,0,[(.842,.098,.071),(.934,.165,.117),(1.043,.098,.081)],shell)
for k in range(5):
    line((-.063,-.146,1.502+k*.028),(.063,-.146,1.502+k*.028),.009,black)
for j in range(3):
    ball((j-1)*.044,-.139,1.427,.012,.016,.012,fire)
optic=len(verts)
ball(0,0,1.997,.264,.211,.277,shell,32)
for y,r,c in [(-.103,.251,rubber),(-.154,.224,rust),(-.202,.211,ink),(-.243,.179,grey),(-.263,.157,black),(-.29,.093,fire),(-.305,.054,black)]:
    line((0,y+.052,1.997),(0,y,1.997),r,c) if r<.1 else tube([(0,y+.059,1.997),(0,y,1.997)],r,c,48)
joint("Optic",(0,0,1.997),optic)
iris=len(verts)
for j in range(12):
    a=tau*j/12
    ball(.193*cos(a),-.245,1.997+.193*sin(a),.009,.009,.009,bone,8)
    line((.151*cos(a),-.267,1.997+.151*sin(a)),(.095*cos(a+.46),-.27,1.997+.095*sin(a+.46)),.007,grey)
ball(-.029,-.307,2.025,.014,.009,.014,white)
joint("Iris",(0,0,1.997),iris)
optics()
finish(2,'Spout')
# 3. Nine-tailed fox
for j in range(9):
    tail=len(verts)
    plume(j)
    joint("Tail"+str(j),(0,.13,.54),tail)
suit('661c27',.029)
for s in [-1,1]:
    start=len(faces)
    drape(.316*s,0,[(.701,.152,.162,-.169),(.81,.148,.144,-.14),(1.12,.112,.117,-.061),(1.32,.104,.092,0)],wine,12,.042)
    cloth_tree(("fox",s),start)
    for z in [.724,.748,.757]:
        piping(("fox",s),.316*s,-.16,z,.006,gold)
    sweep([(.18*s,0,1.352),(.283*s,0,1.305),(.307*s,-.046,1.191)],[.09,.116,.098],wine,17)
    sweep([(s*.11,0,1.751),(s*.179,.005,1.871),(s*.242,0,2.04)],[.096,.078,.002],bone,16)
    plate([(s*.126,-.082,1.793),(s*.226,-.025,1.982),(s*.215,-.08,1.811)],red)
loft(0,-.04,[(1.465,.052,.06,-.117),(1.59,.179,.146,-.027),(1.733,.206,.156),(1.825,.16,.117),(1.862,.065,.06)],white)
ball(0,-.241,1.54,.036,.028,.021,ink)
for s in [-1,1]:
    eye(.099*s,-.181,1.686,s,.89,yellow)
    for k in range(3):
        line((.074*s,-.215,1.625-k*.021),((.189-.015*k)*s,-.137,1.679-.03*k),[.012,.003],red)
    line((.178*s,-.089,1.58),(.23*s,-.146,1.335),.008,gold)
    ball(.23*s,-.146,1.32,.045,.045,.049,gold)
for i in range(3):
    ball(0,-.21,1.774-.035*i,.018,.008,.016,red)
mask()
finish(3,'Fox')

# 4. Cistern crawler
ash='88867d';tar='24252b'
ball(0,.168,.436,.327,.617,.278,tar)
for j in range(9):
    y=-.265+j*.113
    ball(0,y,.62+.076*sin(j*.41),.076,.082,.069,ash)
    for s in [-1,1]:
        tube([(0,y,.658+.067*sin(j*.41)),(.236*s,y,.618),(.32*s,y-.062,.419),(.208*s,y-.142,.31)],[.034,.039,.026,.006],ash)
for s in [-1,1]:
    for j in range(4):
        y=-.36+j*.287;x=.564+.166*sin(j*.93)
        knee=(s*x,y,.94-.122*j+.046*s)
        foot=(s*(.88-.063*j),y-.466+.121*j,.127)
        leg=len(verts)
        tube([(.21*s,y,.462),knee,foot],[.086,.057,.031],ash)
        ball(*knee,.065,.059,.069,tar)
        ball(*foot,.077,.083,.064,ash)
        for k in range(4):
            dx=(k-1.5)*.041
            tube([(foot[0],foot[1],.129),(foot[0]+dx,foot[1]-.124,.058),(foot[0]+dx*1.7,foot[1]-.246,.009)],[.022,.016,.003],ash)
        joint(("LegR" if s>0 else "LegL")+str(j),(.21*s,y,.462),leg)
ball(0,-.431,.598,.273,.215,.291,'b2ae9c')
ball(0,-.583,.496,.174,.127,.237,tar)
ball(0,-.653,.496,.141,.078,.201,black)
for j in range(35):
    a=j*tau/35
    r=.47+.299*sin(7*a)**2
    line((.15*cos(a),-.701,.496+.207*sin(a)),(.15*r*cos(a+.109),-.745,.496+.207*r*sin(a+.109)),[.014,.001],bone)
for s in [-1,1]:
    for j in range(3):
        x=s*(.091+j*.052);z=.773-j*.034
        ball(x,-.586,z,.039,.046,.036,black)
        ball(x,-.632,z,.012,.01,.012,glow)
crawler()
finish(4,'Kappa')

# 5. Last encore and 6. The knocking stag
from pair import build_pair
build_pair()
random.seed(317500)

# 7. The sealed bride. Existing Parasol resource key keeps its Unity GUID.
silk='ae1225';vermilion='da2936';brocade='711226';thread='c88c48';pearl='f8dfb8'
start=len(faces)
drape(0,0,[(.017,.461,.355,.076),(.183,.402,.31,.053),(.87,.177,.136),(1.01,.171,.145),(1.351,.238,.141),(1.429,.112,.102)],silk,19,.062)
cloth_tree("skirt",start)
for z,w,d in [(.074,.46,.36),(.113,.445,.349),(.211,.406,.309),(.893,.187,.152),(.959,.185,.158)]:
    piping("skirt",0,0,z,.008,thread)
for s in [-1,1]:
    plate([(s*.108,-.164,.93),(s*.255,-.248,.141),(s*.014,-.307,.076),(s*.016,-.168,.94)],brocade)
    for j in range(2):
        line((s*(.01+.089*j),-.173,.913),(s*(.014+.23*j),-.311+.046*j,.106),.009,gold)
    for j in range(7):
        z=.24+.086*j
        x=s*(.097-.007*j);y=-.293+.017*j
        tube([(x,y,z),(x+s*.053,y+.002,z+.033),(x+s*.027,y,z+.065),(x,y,z+.044)],[.004,.011,.008,.002],thread,6)
    tube([(.096*s,-.079,1.438),(.191*s,-.151,1.31),(.139*s,-.178,1.201),(0,-.17,1.078)],[.032,.066,.052,.025],brocade)
    for j in range(9):
        x=.175*(1-j/10)
        ball(s*x,-.212,1.311-j*.026,.013,.011,.012,gold,8)
    # Wide cloud sleeves, hands folded at the waist
    sweep([(.178*s,0,1.333),(.343*s,-.006,1.057),(.198*s,-.237,1.021)],[.099,.128,.101],silk,24)
    start=len(faces)
    drape(.305*s,-.071,[(.348,.143,.153),(.468,.158,.146),(.92,.134,.142),(1.102,.096,.092)],brocade,13,.081)
    cloth_tree(("sleeve",s),start)
    for z in [.391,.426,.962]:
        piping(("sleeve",s),.305*s,-.071,z,.007,gold)
    for j in range(6):
        x=s*(.212+.032*j)
        line((x,-.183,.407),(x,-.205,.264-.048*sin(j)),.006,gold)
    line((.208*s,-.227,1.017),(.153*s,-.251,1.008),.107,thread)
    ball(.091*s,-.27,1.006+.024*s,.094,.046,.041,bone)

# Red bridal silk. The face under the veil carries no eyes or jewellery.
line((0,0,1.35),(0,0,1.646),.098,brocade)
hood=len(verts)
loft(0,-.09,[(1.488,.058,.069,-.05),(1.503,.11,.093,-.044),(1.555,.132,.11,-.039),(1.635,.151,.119,-.011),(1.769,.146,.109)],'cebbad',32)
ball(0,-.237,1.543,.097,.013,.022,'540f1e')
for j in range(6):
    x=-.09+j*.03
    for k in [-1,1]:
        line((x,-.253,1.544+k*.028),(x+.03,-.253,1.544-k*.028),.0048,vermilion)
for s in [-1,1]:
    tube([(.09*s,-.251,1.544),(.131*s,-.233,1.539),(.15*s,-.197,1.499)],[.006,.005,.003],vermilion)
# Draped crown, raised centre hem and long corners over both shoulders.
def cloth(a,t):
    front=max(0,cos(a))
    lift=1/(1+((1-front)/.091)**4)
    edge=(1.202-.056*cos(4*a+.13)+.117*sin(a)**8+.013*sin(7*a))*(1-lift)+(1.598+.005*sin(8*a))*lift
    r=.226+.084*t+.026*t*sin(12*a+.65*t)+.016*t*sin(19*a-.76*t)
    x=r*sin(a)*(1+.17*t+.24*t**2*(1-front**3))
    y=-r*cos(a)-.017+.018*t*(1-front**3)+.043*t*front**7
    z=1.87+(edge-1.87)*t
    return (x,y,z)
N=216
angles=[tau*j/N for j in range(N)]
rows=[]
for h,r in [(2.031,.012),(2.023,.09),(2.001,.163),(1.957,.207),(1.914,.221)]:
    rows.append([(r*sin(a),-r*cos(a)-.017,h+.004*sin(5*a)) for a in angles])
for t in [0,.14,.31,.53,.73,.86,.91,.922,.975,.988,1]:
    rows.append([cloth(a,t) for a in angles])
add(rows[0],[tuple(range(N))],silk)
for j in range(len(rows)-1):
    c={11:'b88034',12:'79101c',13:'d3a44e',14:'731425'}.get(j,'bd1420')
    add(rows[j]+rows[j+1],[(k,k+N,(k+1)%N+N,(k+1)%N) for k in range(N)],c)
for s in [-1,1]:
    for j in range(3):
        x,y,z=cloth(s*(.763+j*.111),1)
        line((x,y,z+.01),(x,y,z-.062),.004,gold)
        ball(x,y,z-.06,.011,.011,.014,thread,8)
        line((x,y,z-.071),(x+.014*s,y-.006,z-.17+.016*j),[.017,.009],silk)
joint("Hood",(0,0,1.61),hood)
nuptial(cloth)
finish(7,'Parasol')
bpy.context.scene.frame_end=145
bpy.context.scene.frame_set(1)
bpy.context.scene.display.shading.color_type='VERTEX'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(home/'Residents.blend'))
