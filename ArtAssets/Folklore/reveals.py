"""Original, shallow residential wall reliefs. Run with Blender 4.5 -b -P reveals.py.
The backing plane is Y=0. Blender -Y faces the room, Z is height above the floor.
"""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from meshkit import *
import meshkit
iron='202932'; slate='3b4245'; old='948570'; oak='53372b'; rim='ba8247'
silk='9b1b29'; dark='300f17'; trim='d5a254'

# Reserved transmittance band in FolkloreSkin. Only this export uses it.
def finish_mask(c):
    if c in ('f0ae63','496175','6a8fa4','7f9bb3','598384','395965'):return .16
    return rough(c)
meshkit.rough=finish_mask

def slab(x,z,w,h,c,y=.04,d=.035,b=.0):
    # Eight-sided moulding profile across the exposed corners.
    if b:
        loop=[(-w/2+b,-h/2),(w/2-b,-h/2),(w/2,-h/2+b),(w/2,h/2-b),
              (w/2-b,h/2),(-w/2+b,h/2),(-w/2,h/2-b),(-w/2,-h/2+b)]
    else:loop=[(-w/2,-h/2),(w/2,-h/2),(w/2,h/2),(-w/2,h/2)]
    rings([[(x+u,-v,z+t) for u,t in loop] for v in (y-d/2,y+d/2)],c,False)

def bar(x,z,u,v,r,c,y=.08,n=6):
    tube([(x,-y,z),(u,-y,v)],r,c,n)

def dial(x,z,r,c,y=.08,n=24):
    tube([(x,-y+.009,z),(x,-y-.009,z)],r,c,n)

def border(x,z,w,h,a,c,y):
    for s in (-1,1):
        slab(x+s*(w-a)*.5,z,a,h,c,y,a*.68)
        slab(x,z+s*(h-a)*.5,w-2*a,a,c,y,a*.68)

def lift():
    # Freestanding mechanical pointer, accordion grill, worn enamel call button.
    slab(0,1.20,2.12,2.36,oak,.023,.046,.04)
    slab(0,1.16,1.84,2.23,black,.052,.02)
    for s in (-1,1):
        slab(.444*s,1.15,.858,2.17,'423a33',.064,.012)
        border(.444*s,1.17,.78,2.02,.028,brass,.074)
        for i in range(4):slab((.13+.211*i)*s,1.15,.028,2.18,slate,.096,.025)
        slab(.033*s,1.15,.05,2.18,old,.115,.044)
        for k in range(3):
            x=(.13+.211*k)*s
            for j in range(4):
                h=.07+j*.54
                bar(x,h,x+s*.211,h+.54,.014,grey,.118)
                bar(x+s*.211,h,x,h+.54,.014,brass,.128)
                dial(x+s*.1055,h+.27,.021,old,.144,8)
        slab(s*.993,1.15,.084,2.28,brass,.074,.062)
        slab(s*.94,1.15,.012,2.28,trim,.081,.01)
    slab(0,2.339,2.25,.12,brass,.07,.105,.024)
    slab(0,2.4,1.07,.269,oak,.092,.041,.104)
    dial(0,2.417,.194,brass,.119)
    dial(0,2.417,.164,'b1986c',.133)
    for j in range(7):
        a=pi*j/6
        bar(.115*cos(a),2.417+.115*sin(a),.148*cos(a),2.417+.148*sin(a),.007,black,.15)
    bar(0,2.417,-.108,2.481,.013,wine,.17)
    dial(0,2.417,.026,brass,.182)
    slab(0,2.324,.41,.12,brass,.153,.052,.027)
    slab(-1.21,1.18,.155,.385,brass,.04,.067,.038)
    for z in (1.12,1.25):
        dial(-1.21,z,.048,black,.081)
        dial(-1.21,z,.031,'8e6444',.096)
    slab(-1.21,1.33,.047,.01,'68452e',.077,.01)
    # Broken-down lift. Crossed fabric straps wrap over the folding grille.
    for s in (-1,1):
        def strap(u,z):
            return (u,-.157-.012*s,1.18+u*s*.413+z)
        plate([strap(-.952,-.047),strap(.952,-.047),strap(.952,.047),strap(-.952,.047)],'c28b44')
        for j in range(-8,9):
            a=j*.101
            plate([(x,y-.004,z) for x,y,z in [strap(a-.034,-.047),strap(a+.009,-.047),
                    strap(a+.047,.047),strap(a+.004,.047)]],iron)

def louvre():
    # Dark observation glass with a jammed aluminium roller blind.
    slab(0,1.684,2.24,1.282,'16252d')
    border(0,1.684,2.35,1.395,.068,'708d8b',.052)
    border(0,1.684,2.227,1.265,.022,grey,.068)
    slab(0,1.664,.044,1.22,slate,.071)
    for s in (-1,1):
        x=.548*s
        slab(x,1.668,1.033,1.197,'598384' if s==1 else '395965',.067,.011)
        for i in range(3):slab(x-.071,2.106-i*.047,.77,.018,'8cafa5',.078,.007)
    for x in (-.79,.75):bar(x,2.24,x,1.34,.006,brass,.102)
    for j in range(16):
        z=2.25-j*.058
        if j==12:continue
        sag=.087 if j==13 else .023 if j==14 else 0
        rings([[(-1.095,-.091,z),(-1.095,-.127,z-.039),(-1.095,-.124,z-.044),(-1.095,-.088,z-.005)],
               [(1.094,-.091,z-sag),(1.094,-.127,z-.039-sag),(1.094,-.124,z-.044-sag),(1.094,-.088,z-.005-sag)]],
              ('788580','627275','405756')[j%3],False)
    slab(0,2.29,2.32,.093,'627275',.118,.087,.019)
    slab(0,.989,2.444,.064,grey,.085,.16)
    for x,h in [(-1.162,1.219),(-1.13,1.307)]:
        bar(x,2.29,x,h,.005,old,.153)
        bar(x,h,x,h-.067,.016,bone,.153)
    slab(.63,.79,.242,.134,slate,.038,.064,.02)
    for x in (.57,.69):dial(x,.79,.029,old,.08)

def paper():
    # Apartment transom with mortised fretwork and silhouettes of bamboo leaves.
    slab(0,1.67,2.39,1.378,'f0ae63')
    border(0,1.67,2.53,1.54,.092,oak,.051)
    for s in (-1,1):
        for k in range(2):
            x=s*(.25+.55*k)
            bar(x,1.01,x+.24*s,2.35,.015,'58422b',.067)
            for j in range(5):
                a=1.15+j*.206
                u=x+.18*s*(a-1)
                for sign in [-1,1]:
                    length=rng(.098,.216)*sign
                    plate([(u,-.071,a),(u+length*.55,-.071,a+.087),(u+length,-.071,a+.13),
                           (u+length*.44,-.071,a+.035)],'64522f')
    for k in range(5):
        x=(k-2)*.465
        border(x,1.67,.456,1.36,.031,'482624',.097)
        for s in (-1,1):
            border(x,1.67+s*.48,.284,.234,.023,oak,.098)
            slab(x,1.67+s*.335,.41,.029,rim,.108,.018)
            for d in (-1,1):bar(x+.17*d,1.67,x,1.67+.237*s,.013,brass,.112)
        dial(x,1.67,.043,'6c2824',.109,8)
    slab(0,.879,2.577,.086,oak,.083,.159)
    slab(0,2.436,2.58,.045,brass,.072,.111)
    for x in [-1.21,0,1.21]:slab(x,1.67,.032,1.48,brass,.127,.02)


def manifold():
    # Cistern pressure manifold with flanged joints, two scales and verdigris.
    for i,x in enumerate([-.81,-.43,.18,.78,1.01]):
        r=[.065,.047,.083,.037,.031][i]
        top=2.34 if i%2 else 2.25
        bar(x,.023,x,top,r,('527b75',brass,slate,'43635d',old)[i],.082,12)
        for z in (.348,.419,1.89,2.022):
            bar(x,z,x,z+.042,r+.021,brass if i%2 else grey,.082,12)
    for z in (.91,2.257):
        bar(-1.18,z,1.18,z,.081,slate,.094,12)
        for x in [-1.1,-.22,.425,1.08]:
            bar(x,z,x+.053,z,.101,'527b75',.094,12)
            for k in (-1,0,1):dial(x+.027,z+.069*k,.013,old,.187-.033*abs(k),6)
    for i,x in enumerate([-.648,.545]):
        z=1.41+i*.19
        bar(x,.93,x,z,.031,old,.126)
        dial(x,z,.219,iron,.154)
        dial(x,z,.207,brass,.169)
        dial(x,z,.178,'b7ad90',.181)
        for j in range(19):
            a=(j-9)*.252
            u,v=sin(a),cos(a)
            bar(x+u*.122,z+v*.122,x+u*.162,z+v*.162,.006,iron if j<14 else red,.197,4)
        bar(x,z,x+(.109 if i else -.079),z+.081,.012,black,.203)
        dial(x,z,.027,red,.214,10)
    for x in [-.81,.18]:
        slab(x,.655,.213,.118,'875435',.16,.03,.014)
        for s in (-1,1):bar(x+.061*s,.617,x+.025*s,.694,.009,bone,.18)

def boxoffice():
    # Closed ticket window. Scalloped sunshade, brass spokes and speaking port.
    slab(0,1.41,1.766,2.149,wine)
    border(0,1.41,1.748,2.119,.083,brass,.066)
    slab(0,1.57,1.38,1.075,'28212a',.071,.017)
    border(0,1.57,1.46,1.16,.047,rim,.101)
    for i in range(11):
        x=(i-5)*.124
        bar(x,1.072,x,2.104,.011,brass,.127)
    for j in range(13):
        a=pi*j/12
        bar(0,1.082,.653*cos(a),1.082+.871*sin(a),.011,rim,.131)
    for s in (-1,1):
        for k in range(7):
            dial(.805*s,.563+k*.249,.033,old if k%3 else 'c88c48',.095,10)
        border(.42*s,.657,.684,.45,.025,trim,.069)
        star(.42*s,.652,.17,trim,.089)
    dial(0,1.308,.154,brass,.149)
    dial(0,1.308,.128,iron,.162)
    for k in range(7):
        x=(k-3)*.032
        h=(.126**2-x*x)**.5
        bar(x,1.308-h,x,1.308+h,.009,old,.18)
    slab(0,.966,1.994,.071,rim,.106,.203,.024)
    for i in range(11):
        x=(i-5)*.181
        c='b69162' if i%2 else '852733'
        rings([[(x+t,-y,z) for y,z in [(.042,2.516),(.206,2.29),(.206,2.165),(.189,2.165),(.189,2.28),(.029,2.501)]]
               for t in [-.09,.09]],c,False)
        dial(x,2.165,.09,c,.197,16)
    for x in [-.67,0,.67]:star(x,.249,.072,brass,.066)

def star(x,z,r,c,y):
    for i in range(10):
        def pt(j):
            a=pi*j/5
            d=r*(.41 if j%2 else 1)
            return (x+d*sin(a),-y,z+d*cos(a))
        add([(x,-y-.025,z),pt(i),pt(i+1)],[(0,1,2)],c,False)

def lodge():
    # Deep spruce window, battered shutters, plank repairs and bent brackets.
    slab(0,1.62,1.61,1.82,'172337')
    for i in range(4):
        for k in range(3):
            x=(i-1.5)*.365
            z=1.62+(k-1)*.534
            slab(x,z,.347,.512,('496175','6a8fa4','7f9bb3')[k],.059,.009)
            if k:
                bar(x-.159,z-.083,x+.09,z+.201,.005,'7c8991',.066)
    for i in range(5):
        x=i*.365-.73
        slab(x,1.62,.044,1.62,oak,.078,.04)
    for z in [1.353,1.887]:slab(0,z,1.46,.042,oak,.078,.04)
    border(0,1.62,1.64,1.794,.087,'493327',.089)
    for s in [-1,1]:
        x=s*1.088
        slab(x,1.614,.49,1.816,'2c2925',.045,.067)
        for j in range(16):
            slab(x,.84+j*.101,.416,.087,['634637','604030','52372a'][j%3],.091,.04,.012)
        border(x,1.614,.518,1.816,.062,oak,.107)
        for z in [1.04,2.214]:
            slab(x-s*.086,z,.53,.071,slate,.147,.038,.023)
            for dx in [-.26,-.14,.093]:dial(x+s*dx,z,.014,old,.172,8)
    for k,(h,slope) in enumerate([(1.037,.114),(1.502,-.288),(2.22,.162)]):
        t=.151+.02*k
        rings([[(u,-y,h+u*slope+dz) for y,dz in [(t,-.079),(t+.024,-.079),(t+.024,.079),(t,.079)]]
               for u in [-.923,.91]],['895f42','714f34','977050'][k],False)
        for s in [-1,1]:
            for dz in (-.04,.04):dial(s*.758,h+.758*s*slope+dz,.013,iron,t+.027,7)
    slab(0,.675,1.93,.079,oak,.105,.209,.031)
    for x in (-.61,.61):bar(x,.398,x,.636,.044,brass,.092)

def wedding():
    # Low, pleated bridal swags supported by the parapet. No fabric across the skyline.
    slab(0,.926,2.681,.037,brass,.037,.049)
    for k in [-1,1]:
        for band in range(6):
            path=[]
            for j in range(29):
                t=j/28
                d=sin(pi*t)
                path.append((k*(.026+1.257*t),-.086-.042*d-.008*cos(band*3),
                             .921-(.224+band*.064)*d-.014*band))
            tube(path,[.021+.029*sin(pi*j/28) for j in range(29)],
                 ['771424','b32328','781223','c2292a','781320','ac1f29'][band],8)
        tube([(x,y-.031,z-.018) for x,y,z in path],.011,trim,6)
    for x in (-1.27,0,1.27):
        for j in range(10):
            a=j*tau/10
            u=x+.086*cos(a)
            v=.864+.086*sin(a)
            tube([(x,-.144,.864),(u,-.169,v),(u,-.18,v)],[.029,.049,.021],silk if j%2 else 'c8302a',7)
        dial(x,.864,.059,trim,.197,12)
        dial(x,.864,.041,red,.21,12)
        for k in (-1,1):
            u=x+k*.066
            bar(x,.813,u,.59,.008,rim,.147)
            tube([(u,-.147,.601),(u,-.147,.561),(u,-.147,.396)],[.013,.029,.039],silk,8)
            bar(u,.563,u,.551,.031,trim,.147)

for i,fn in enumerate([lift,louvre,paper,manifold,boxoffice,lodge,wedding],1):
    fn()
    assert all(abs(x)<1.45 and -.24<y<.025 and 0<z<(1.055 if i==7 else 2.69) for x,y,z in verts), fn.__name__
    finish(i,'Reveal'+str(i))
    ob=bpy.data.objects['Reveal'+str(i)]
    ob.location.x=(i-4)*3.5
    ob['wall_detail']=fn.__name__
    ob.data.calc_loop_triangles()
    print('RELIEF',ob.name,len(ob.data.loop_triangles))
bpy.context.scene.display.shading.color_type='VERTEX'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(home/'Reveals.blend'),compress=True)
