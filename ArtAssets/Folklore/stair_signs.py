"""Enamel landing signs with embossed direction, individually exported in metres."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from meshkit import *
def box(x,y,z,w,d,h,c):
    add([(x+u*w/2,y+v*d/2,z+t*h/2) for t in [-1,1] for u,v in [(-1,-1),(1,-1),(1,1),(-1,1)]],
        [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],c,False)
# Index each stroke by corners on the upper, centre and lower bars.
paths=['','135','013245','01354','02315','102354','1024532','015']
def number(n,x,y,scale,c):
    # Corners 0/1 at the top, 2/3 at the waist, 4/5 at the foot.
    points=[]
    for k in range(6):
        points.append((x+(.07 if k%2 else -.07)*scale,y,(1-k//2)*.117*scale))
    path=paths[n]
    if n==1:
        line((x-.052*scale,y,.074*scale),(x,y,.117*scale),.019*scale,c)
        line((x,y,.117*scale),(x,y,-.117*scale),.019*scale,c)
        line((x-.058*scale,y,-.117*scale),(x+.058*scale,y,-.117*scale),.019*scale,c)
        return
    for a,b in zip(path,path[1:]):
        line(points[int(a)],points[int(b)],.019*scale,c)
    if n==3:line(points[2],points[3],.019*scale,c)
    for k in sorted(set(path)):
        ball(*points[int(k)],.019*scale,.019*scale,.019*scale,c,8)
for floor in range(1,8):
    for direction in [-1,1]:
        dest=floor+direction
        if dest<1 or dest>7:continue
        coat='164746' if direction>0 else '753524'
        lamp=glow if direction>0 else 'f7c270'
        box(0,0,0,1.423,.106,.414,'202932')
        box(0,-.047,0,1.392,.036,.385,coat)
        for side in [-1,1]:
            box(0,-.068,side*.168,1.306,.009,.009,bone)
            box(side*.65,-.068,0,.009,.009,.34,bone)
            # Bracket ears riveted into the two side walls.
            box(.998*side,0,.032,.614,.074,.065,grey)
            box(1.42*side,0,.032,.254,.255,.091,brass)
            for z in [-.129,.129]:
                line((.611*side,-.052,z),(.611*side,-.078,z),.016,brass)
            line((.591*side,.006,.214),(.591*side,.006,.39),.014,grey)
            box(side*.591,0,.391,.097,.103,.021,black)
        number(floor,-.401,-.078,.83,bone)
        number(dest,.391,-.082,1.03,lamp)
        # Angled flight and stair pictogram.
        for j in range(4):
            x=-.155+j*.064
            z=(-.079+j*.043)*direction
            box(x,-.074,z,.066,.014,.014,white)
            if j<3:box(x+.032,-.074,z+.0215*direction,.013,.014,.05,white)
        for a,b in [((-.145,.014),(.123,.127)),((.123,.127),(.1,.053)),((.123,.127),(.045,.145))]:
            line((a[0],-.087,a[1]*direction),(b[0],-.087,b[1]*direction),.011,lamp)
        first=len(verts)
        number(floor,0,.076,1.08,bone)
        for i in range(first,len(verts)):
            x,y,z=verts[i]
            verts[i]=(-x,y,z)
        for side in [-1,1]:box(side*.301,.062,0,.251,.014,.019,lamp)
        title='Landing'+str(floor)+str(dest)
        finish(4,title)
        ob=bpy.data.objects[title]
        ob.location.x=(floor-4)*3.2
        ob.location.z=direction*.49
bpy.context.scene.display.shading.color_type='VERTEX'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(home/'Landings.blend'))
