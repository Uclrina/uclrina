"""Blender 4.5. Build 3 working service stations and a concierge lightbox.
x is screen-right on the face, z is height, y is depth toward the viewer.
Outputs to a new review directory. Do not bake runtime poses into the FBX.
"""
import sys
from pathlib import Path
from math import radians
sys.path.insert(0,str(Path(__file__).resolve().parent))
import meshkit as kit
from meshkit import bpy, Vector, verts, rings, tube, ball, plate, finish, sin, cos, tau

out=Path(sys.argv[sys.argv.index('--')+1]).resolve()
out.mkdir(parents=True,exist_ok=False)
steel='404846'; edge='88816d'; dark='202932'; base='10181a'; gild='a47745'; bone='e3d5b0'
gold='ebae53'; mint='5cc8ae'; rose='df6852'; blue='88f5f1'; white='ffeabe'
wire='623826'; red='933c2a'; copper='a25e39'; rubber='201d20'; paint='485749'
def rough(c):
    if c in (gold,mint,rose,blue,white,'e087d9','87ef91','92ffbf','ffd286'):return 0
    if c in (edge,gild,copper,steel,'91845e','8a7663'):return .29
    if c in (base,dark,rubber):return .70
    return .54
kit.rough=rough
pieces=[]
def part(name,pivot=(0,0,0)):
    x,y,z=pivot
    p=Vector((x,-y,z))
    verts[:]=[Vector(v)-p for v in verts]
    obj=finish(4,name,export=False)
    obj.location=p
    pieces.append(obj)
    return obj
def write(name,offset):
    for obj in pieces:obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,
        bake_anim=False,add_leaf_bones=False,colors_type='SRGB',apply_scale_options='FBX_SCALE_ALL')
    holder=bpy.data.objects.new(name,None)
    bpy.context.collection.objects.link(holder)
    holder.empty_display_size=.13
    for obj in pieces:
        obj.select_set(False)
        obj.parent=holder
    holder.location.x=offset
    pieces.clear()

def panel(x,z,w,h,c,y,d=.025,b=.008):
    w/=2;h/=2;b=min(b,w*.8,h*.8)
    def outline(v,inset):
        u=w-inset;t=h-inset;r=b*.7
        return [(x+dx,-v,z+dz) for dx,dz in [(-u+r,-t),(u-r,-t),(u,-t+r),(u,t-r),
            (u-r,t),(-u+r,t),(-u,t-r),(-u,-t+r)]]
    cut=min(b*.44,d*.28)
    rings([outline(y-d/2,0),outline(y+d/2-cut,0),outline(y+d/2,cut)],c,False)
def rod(path,r,c,n=10):
    tube([(x,-y,z) for x,y,z in path],r,c,n)
def disc(x,z,r,c,y,d=.018,n=24):
    rod([(x,y-d/2,z),(x,y+d/2,z)],r,c,n)
def circle(x,z,r,c,y,a=.012,n=40,lo=0,hi=tau):
    rod([(x+r*sin(lo+(hi-lo)*j/n),y,z+r*cos(lo+(hi-lo)*j/n)) for j in range(n+1)],a,c,8)
def screw(x,z,y,s=.013):
    disc(x,z,s,gild,y,.013,6)
    disc(x,z,s*.52,dark,y+.008,.006,6)
def bolts(w,h,z,y,x=0):
    for i in (-1,1):
        for j in (-1,1): screw(x+i*w*.5,z+j*h*.5,y)
def cable(x,z,u,v,y,c,r=.014):
    rod([(x,y,z),(x,y+.024,z-.07),(x+(u-x)*.20,y+.084,z-.15),(u-(u-x)*.17,y+.063,v+.13),
         (u,y+.009,v+.06),(u,y,v)],r,c,8)
def pad(x,z,w,h,c,y):
    panel(x,z,w,h,base,y,.042,.035)
    panel(x,z,w-.035,h-.035,c,y+.026,.026,.024)
    bolts(w-.085,h-.085,z,y+.042,x)

def case(key,tint):
    # Palm switch in the technician's reach. A 21 mm throw follows the
    # leading surface of the glove at frames 470 and 476 of the field rig.
    x=.256
    z=1.155
    if key=='A':
        panel(x,z,.17,.206,steel,.444,.165,.02)
        for i in (-1,1):screw(x,z+.087*i,.532,.009)
    elif key=='B':
        disc(x,z,.084,copper,.453,.175,8)
        circle(x,z,.068,edge,.541,.012,24)
    else:
        panel(x,z,.194,.204,steel,.41,.236,.019)
        bolts(.156,.16,z,.535,x)
    disc(x,z,.075,rubber,.542,.038,28)
    circle(x,z,.066,gild,.56,.009,28)
    part('Socket'+key)
    disc(x,z,.042,edge,.566,.08)
    disc(x,z,.060,rubber,.602,.034,32)
    circle(x,z,.052,tint,.615,.006,32)
    disc(x,z,.044,paint if key=='A' else red if key=='B' else dark,.619,.017,24)
    for line in (-1,0,1):
        panel(x,z+line*.013,.056,.005,edge,.628,.003)
    part('Plunger'+key,(x,.628,z))
    # Fixed brass contacts and the empty cradle remain after recovery.
    panel(0,.665,.657,.143,dark,.39,.31,.026)
    for side in [-1,1]:
        panel(side*.309,.544,.043,.375,edge,.367,.27,.016)
        panel(side*.303,.764,.044,.075,gild,.436,.186)
    panel(0,.455,.655,.071,steel,.42,.322)
    for k in range(8):
        panel((k-3.5)*.061,.505,.029,.039,gild,.50,.13)
    part('Dock'+key)
    panel(0,.635,.55,.264,'554c36',.471,.195,.037)
    panel(0,.635,.579,.195,'89714c',.50,.158,.022)
    panel(0,.637,.571,.022,base,.556,.061)
    panel(0,.642,.18,.135,dark,.588,.018)
    for k in range(3):
        panel(0,.603+.039*k,.12,.012,tint,.603,.012)
    for s in (-1,1):
        x=.205*s
        panel(x,.63,.075,.204,base,.588,.014)
        panel(x,.651,.064,.122,edge,.603,.022)
        panel(x,.616,.035,.038,gild,.621,.012)
        screw(x,.691,.621)
    rod([(-.128,.483,.76),(-.128,.483,.826),(-.097,.483,.852),(.097,.483,.852),(.128,.483,.826),(.128,.483,.76)],.016,edge)
    rod([(-.086,.483,.852),(.086,.483,.852)],.022,rubber)
    part('Record'+key,(0,.47,.63))

def power():
    panel(0,1.078,2.14,2.074,'504830',-.04,.60,.04)
    panel(0,1.12,2.085,1.965,paint,.242,.135,.036)
    panel(0,1.184,1.962,1.76,'343b31',.298,.083,.028)
    for s in (-1,1):
        for h in [.346,1.06,1.857]:panel(s*1.024,h,.051,.196,edge,.327,.064)
        panel(.87*s,1.4,.084,.948,steel,.372,.064)
        for j in range(6):screw(.87*s,1.018+.155*j,.408,.019)
        pad(.684*s,.57,.55,.672,'575444',.348)
        for j in range(9):panel(.684*s,.353+.05*j,.412,.027,base,.393,.023)
    for j in range(3):
        x=.54*(j-1)
        pad(x,1.421,.478,1.013,'856533',.356)
        panel(x,1.392,.309,.779,base,.404,.028,.029)
        panel(x,1.392,.071,.71,edge,.426,.025)
        for k in range(7):
            h=1.096+.099*k
            panel(x+.107,h,.069 if k%3==0 else .043,.012,bone,.427,.01)
            panel(x-.111,h,.051,.013,gild,.427,.01)
        for s in [-1,1]:
            cable(x+.11*s,1.925,x+.158*s,1.724,.391,red if s==1 else rubber)
            disc(x+.116*s,1.852,.045,bone,.416,.058)
            screw(x+.116*s,1.852,.454,.019)
        disc(x,1.833,.047,dark,.421)
    for k in range(13):
        x=-.912+.152*k
        panel(x,2.004,.105,.058,'c78e29' if k%2 else dark,.34)
    part('BakeliteSwitchboard')
    for j in range(3):
        x=.54*(j-1)
        panel(x,1.096,.242,.12,edge,.461,.044)
        panel(x,1.096,.176,.096,rubber,.503,.101,.02)
        panel(x,1.096,.143,.028,gold,.559,.01)
        for k in [-1,1]:screw(x+k*.108,1.096,.489)
        part('Load'+str(j),(x,.461,1.096))
    case('A',gold)
    write('BayA',-2.78)

def pipe(x,z,r,h,y,c):
    rod([(x,y,z-h*.5),(x,y,z+h*.5)],r,c,20)
    for dz in [-h*.26,h*.26]:
        rod([(x,y,z+dz-.041),(x,y,z+dz+.041)],r+.037,gild,16)
        for j in range(8):
            a=tau*j/8
            px=x+(r+.014)*cos(a);py=y+(r+.014)*sin(a)
            rod([(px,py,z+dz-.053),(px,py,z+dz+.053)],.011,edge,6)

def manifold():
    panel(0,1.071,2.122,2.078,'193936',-.202,.243,.021)
    for z in [.261,1.356,1.927]:
        panel(0,z,2.08,.113,steel,.001,.232)
    for s in [-1,1]:
        pipe(s*.839,1.07,.116,2.03,.167,'3e7366')
        pipe(s*.63,1.174,.038,1.716,.064,copper)
        for k in range(2):
            z=.38+k*1.39
            rod([(s*.626,.126,z),(s*.62,.25,z),(s*.45,.288,z),(s*.42,.211,z-.09)],.038,copper)
            disc(.629*s,z,.061,edge,.147,.071,8)
        panel(s*.852,1.035,.34,.18,'245549',.303,.044)
        bolts(.246,.093,1.035,.33,.852*s)
    for h in [.204,.938,1.394]:
        rod([(-.83,.175,h),(.83,.175,h)],.083,'407065',18)
        for s in [-1,1]:
            x=.453*s
            rod([(x-.032,.175,h),(x+.032,.175,h)],.123,edge,12)
    # Handwheel and strainer.
    x=-.754;z=.662
    disc(x,z,.113,steel,.316,.194,16)
    circle(x,z,.214,red,.506,.032)
    for j in range(6):
        a=tau*j/6
        rod([(x,.446,z),(x+.12*cos(a),.484,z+.12*sin(a)),(x+.214*cos(a),.506,z+.214*sin(a))],.016,'b14635')
    disc(x,z,.063,red,.465,.114)
    disc(x,z,.038,edge,.532,.024,6)
    pad(.766,.655,.279,.559,edge,.337)
    panel(.766,.655,.131,.432,base,.383)
    panel(.768,.586,.046,.254,mint,.4)
    for j in range(8):panel(.696,.48+.051*j,.051,.011,bone,.405)
    # Cast pressure dial with a 240 degree scale.
    h=1.451
    disc(0,h,.531,'275449',.17,.369,64)
    disc(0,h,.493,steel,.353,.045,64)
    circle(0,h,.485,gild,.397,.038,64)
    disc(0,h,.449,'d6c89b',.387,.028,64)
    circle(0,h,.435,base,.407,.009,64)
    for j in range(51):
        a=radians((j-25)*4.8)
        d=.31 if j%5==0 else .36
        rod([(d*sin(a),.413,h+d*cos(a)),(.396*sin(a),.413,h+.396*cos(a))],
            .009 if j%5==0 else .0047,red if j>=44 else base,6)
    for x in [-.13,-.08,-.03,.02,.07,.12]:
        panel(x,1.193,.029,.058,'8a7663',.415,.009)
    for i in range(12):
        a=i*tau/12
        screw(.493*cos(a),h+.493*sin(a),.431,.017)
    part('PressureManifold')
    rod([(0,.454,h-.109),(0,.454,h+.013),(0,.454,h+.385)],[.023,.022,.005],'bb3218')
    rod([(0,.459,h+.23),(0,.459,h+.383)],[.012,.005],rose)
    disc(0,h,.06,base,.47,.032)
    disc(0,h,.038,gild,.493,.021)
    part('Needle',(0,.454,h))
    circle(0,h,.297,mint,.419,.017,18,-radians(14.4),radians(14.4))
    part('SafeArc',(0,.419,h))
    case('B',mint)
    write('BayB',0)

def glyph(i,x,h,y,c):
    a=.065
    def line(x1,h1,x2,h2):
        rod([(x+x1,y,h+h1),(x+x2,y,h+h2)],.012,c,8)
    if i==0:circle(x,h,a,c,y,.012,24)
    if i==1:
        line(-a,0,a,0)
        line(0,-a,0,a)
    if i==2:
        for s in [-1,1]:
            for t in [-1,1]:line(s*a,0,0,t*a)
    if i==3:
        for s in [-1,0,1]:line(s*.049,-a,s*.049,a)

def relay():
    panel(0,1.063,2.129,2.09,'51302c',-.123,.36,.031)
    for x in [-.981,.981]:
        panel(x,1.072,.124,2.064,steel,.184,.31)
        for j in range(16):
            panel(x,.171+.118*j,.059,.049,base,.344)
    for z in [.176,.871,1.348,1.841,2.012]:
        panel(0,z,1.953,.079,edge,.206,.268)
        for s in [-1,1]:screw(s*.862,z,.351)
    for s in [-1,1]:
        for k in range(6):
            x=s*(.374+.093*k)
            for h in [.314,.755]:disc(x,h,.033,bone,.279,.098,12)
            cable(x,.753,s*(.8-.073*k),.314,.334,[red,wire,'2e5149',rubber][k%4])
        pad(.63*s,.527,.52,.078,dark,.439)
    for k in range(8):
        x=(k-3.5)*.22
        pad(x,1.106,.206,.341,'624135',.231)
        for j in range(5):
            panel(x,1.048+j*.039,.119,.023,copper,.288,.025)
        for s in [-1,1]:
            panel(x+.068*s,1.133,.016,.209,edge,.31,.044)
            disc(x+.034*s,.977,.012,bone,.292,.055,9)
        panel(x,1.27,.138,.027,edge,.311)
        panel(x,1.939,.171,.056,'debf90',.282)
        for j in range(4):panel(x-.059+j*.018,1.941,.006,.029,base,.304,.009)
    for k in range(4):
        x=(k-1.5)*.439
        pad(x,1.601,.426,.426,'384341',.256)
        disc(x,1.601,.176,base,.315,.023,40)
        circle(x,1.601,.154,gild,.346,.012,40)
    part('RelayCage')
    for k,c in enumerate([gold,blue,'e087d9','87ef91']):
        x=(k-1.5)*.439
        disc(x,1.601,.133,c,.351,.027,36)
        glyph(k,x,1.601,.377,base)
        part('Key'+str(k),(x,.351,1.601))
    case('C',rose)
    write('BayC',2.78)

def sign():
    # Two-sided hanging enamel box. The front carries the turn into the lobby.
    for x in [-.456,.456]:
        rod([(x,0,.16),(x,0,.52)],.018,steel)
        for h in [.214,.467]:disc(x,h,.026,gild,0,.041,8)
        panel(x,.488,.122,.036,steel,0,.139)
    panel(0,0,1.34,.474,steel,0,.129,.047)
    panel(0,0,1.297,.429,gild,.065,.032,.034)
    panel(0,0,1.275,.409,'12332d',.081,.019,.029)
    bolts(1.199,.33,0,.099)
    for z in [-.172,.172]:panel(0,z,1.106,.01,edge,.097,.008)
    # Use the familiar security camera silhouette also used at the interaction point.
    ink='92ffbf'
    panel(-.354,.003,.301,.194,ink,.103,.018,.023)
    panel(-.354,.003,.248,.147,'143631',.118,.013)
    plate([(-.179,-.111,.037),(-.064,-.111,.095),(-.064,-.111,-.087),(-.179,-.111,-.033)],ink)
    panel(.009,0,.009,.231,gild,.109,.018)
    rod([(.108,.111,0),(.496,.111,0)],.024,ink)
    rod([(.365,.111,-.117),(.502,.111,0),(.365,.111,.117)],.024,ink)
    # Back face is a camera marker without a reversed arrow.
    panel(0,0,1.26,.391,'193730',-.075,.041,.028)
    panel(-.06,0,.269,.18,ink,-.101,.014)
    panel(-.06,0,.217,.13,'193730',-.115,.009)
    plate([(.097,.114,.037),(.203,.114,.092),(.203,.114,-.09),(.097,.114,-.034)],ink)
    part('DutyArrow')
    write('DeskGuide',5.08)
    bpy.data.objects['DeskGuide'].location.z=2.326

def roll_call():
    # Eight brass ferrules over the CRT. Unity colours the badge strip and
    # lights the individual glass lens from the authoritative room snapshot.
    panel(0,.081,.645,.146,paint,0,.178,.017)
    panel(0,.082,.636,.132,edge,.088,.014)
    panel(0,.082,.617,.117,dark,.097,.012)
    for x in (-.244,.244):
        panel(x,.009,.076,.018,rubber,.006,.148)
    for i in range(8):
        x=(3.5-i)*.073
        disc(x,.098,.032,base,.104)
        disc(x,.098,.027,gild,.117,.019,12)
        circle(x,.098,.022,copper,.129,.003,24)
        disc(x,.098,.020,rubber,.127)
        panel(x,.048,.056,.023,gild,.107,.014)
    for x in (-.30,.30):
        for z in (.04,.12):screw(x,z,.106,.006)
    for i in range(13):
        panel((i-6)*.034,.154,.017,.003,rubber,-.01,.092,.0007)
    part('ReturnRelay')
    for i in range(8):
        x=(3.5-i)*.073
        disc(x,.098,.018,white,.138,.011)
        part('Glass'+str(i+1))
        panel(x,.048,.049,.016,white,.116,.006,.002)
        part('Badge'+str(i+1))
    write('ReturnBoard',0)

roll='--roll' in sys.argv
if roll: roll_call()
else:
    power()
    manifold()
    relay()
    sign()
scene=bpy.context.scene
scene.display.shading.color_type='VERTEX'
scene.display.shading.light='STUDIO'
scene.display.shading.show_cavity=True
scene.display.shading.cavity_type='BOTH'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/('ReturnBoard.blend' if roll else 'Switchgear.blend')))
