"""Blender rigid part animation for the seven residents, metres, 24 fps.
Each generated vertex belongs to exactly one rigid bone, including trim and wires.
"""
from math import sin, cos, tau, radians
import bpy
from mathutils import Vector

parts={}

def tag(name,pivot,first,end):
    origin,indices=parts.setdefault(name,(pivot,[]))
    assert origin==pivot and end>first
    indices.extend(range(first,end))

def angles(name,t):
    cycle=t*tau
    def wave(delay=0,harmonic=1):
        return sin(cycle*harmonic-delay)
    def step(start,end):
        u=max(0,min(1,(t-start)/(end-start)))
        return u*u*(3-2*u)
    def gate(a,b,c,d):return step(a,b)*(1-step(c,d))
    # Timed actions start with the six-tick warning. Onset is at 6/13
    # (6/14 for the bride). Outside the action the rig holds its first pose.
    if name=='Charm':
        lift=gate(.06,.42,.48,.65)
        return (-5-14*lift-5*gate(.67,.78,.81,.97),2*wave(0,2),0)
    if name=='Optic':
        return (3*wave(.31,2),0,14*gate(.08,.17,.26,.35)-11*gate(.49,.55,.76,.82))
    if name=='Iris':
        return (0,24*gate(.14,.22,.25,.32)-17*gate(.52,.58,.72,.85),0)
    if name.startswith('Tail'):
        j=int(name[-1])-4
        return (2.4*wave(j*.37),3.2*wave(j*.48)+.27*j*wave(0,2),1.4*wave(j*.7))
    if name.startswith('Leg'):
        side=1 if name[3]=='R' else -1
        j=int(name[-1])
        # Front legs rise in unison before the lunge. Opposite pairs then
        # take the weight in sequence. Keep the tips above the floor.
        u=(t*2-.5*(j%2)-(.5 if side>0 else 0))%1
        lift=max(0,sin(tau*u))**2
        rear=gate(.05,.42,.49,.66)*[15,7,1,0][j]
        step_lift=lift*(1-step(.78,1))*step(.34,.57)
        return (0,-side*(rear+7*step_lift),side*(4*step_lift*cos(tau*u)-.38*rear))
    if name=='Mask':
        return (2*wave(),-7*gate(.25,.36,.56,.69),-12*gate(.49,.59,.74,.82)+3*wave(.2))
    if name=='Doublet':return (-1.7+1.4*wave(.2),1.25*wave(),3*wave(.55))
    if name=='SleeveL':return (-8*gate(.25,.48,.57,.83),3*wave(.54),2*wave(0,2))
    if name=='GloveL':return (-13*gate(.38,.48,.65,.88),4*wave(.9),-6*wave(.25))
    if name=='SleeveR':return (1.9*wave(.43,2),2*wave(.13),0)
    if name=='GloveR':return (3.6*wave(.85),0,2.1*wave(.2))
    if name.startswith('String'):
        j=int(name[-1])
        # Compensate the carrying arm so the tethers stay nearly vertical.
        return (1.7-1.4*wave(.2)-1.9*wave(.43,2)-3.6*wave(.85)+2*wave(.52*j),
                2*wave(.41*j)+.7*wave(.53*j,2),0)
    # Shoulders lead a short reach. The wrists lag and curl back before
    # the weight comes off the forearms. Neither hoof follows the torso.
    if name=='Withers':
        return (-1.5+1.4*wave(.3)-5*gate(.17,.31,.39,.6),1.8*wave(.8),4*wave(.2))
    if name=='Antlers':
        return (3*wave(.3)+8*gate(.17,.32,.41,.57),2*wave(.8),13*gate(.12,.21,.4,.48)-10*gate(.72,.81,.85,.94))
    if name=='Mandible':
        return (4+11*gate(.19,.26,.3,.35)+8*gate(.35,.4,.43,.49)+2*wave(.2,2),0,0)
    if name.startswith(('Reach','Elbow','Talons')):
        side=1 if name[-1]=='R' else -1
        lead=gate(.09,.23,.35,.57) if side==1 else gate(.49,.63,.78,.97)
        if name.startswith('Reach'):return (-7*lead+2*wave(.5*side),-3*side*lead,0)
        if name.startswith('Elbow'):return (-16*lead+2*wave(side),0,2*side*lead)
        return (10*lead+4*wave(side,2),5*side*lead,-5*wave(.8*side))
    if name=='Hood':
        glance=gate(.03,.37,.46,.62)
        return (1.3*wave()-2*glance,2.4*glance,-11*glance+3*gate(.61,.75,.8,.99))
    raise ValueError(name)

# A separate response pose. Frame 121 is used for blending in the player.
# The extra recovery keys are for scrubbing the response in Blender.
response={
    'Withers':(12,0,0),'Antlers':(-9,0,0),'Mandible':(21,0,0),
    'ReachR':(-26,-4,3),'ElbowR':(-22,0,2),'TalonsR':(16,6,6),
    'ReachL':(-14,2,-5),'ElbowL':(-13,0,0),'TalonsL':(9,-5,0),
    'Doublet':(9,-2,3),'Mask':(-12,8,-4),
    'SleeveL':(-41,10,-4),'GloveL':(-18,0,-3),
    'SleeveR':(-2,-1,0),'GloveR':(0,0,0),
    'String0':(-7,4,0),'String1':(-6,3,0),'String2':(-7,2,0)
}

def bind(ob):
    if not parts:return None
    scene=bpy.context.scene
    scene.render.fps=24
    scene.frame_start=1
    loop_end=121 if ob.name=='Kappa' else 97
    scene.frame_end=145 if ob.name in ('Veil','Hollow') else loop_end
    scene.frame_set(1)
    arm=bpy.data.armatures.new(ob.name+' joints')
    actor=bpy.data.objects.new(ob.name+'Rig',arm)
    bpy.context.collection.objects.link(actor)
    actor.select_set(True)
    bpy.context.view_layer.objects.active=actor
    bpy.ops.object.mode_set(mode='EDIT')
    def bone(name,pivot):
        b=arm.edit_bones.new(name)
        b.head=pivot
        b.tail=Vector(pivot)+Vector((0,.125,0))
        return b
    base=bone('Anchor',(0,0,0))
    for key,(pivot,_) in parts.items():
        bone(key,pivot).parent=base
    parents={'Iris':'Optic','Antlers':'Withers','Mandible':'Antlers','Mask':'Doublet'}
    for i in range(3):parents['String'+str(i)]='GloveR'
    for s in 'RL':
        parents.update({'Reach'+s:'Withers','Elbow'+s:'Reach'+s,'Talons'+s:'Elbow'+s})
        parents.update({'Sleeve'+s:'Doublet','Glove'+s:'Sleeve'+s})
    for child,parent in parents.items():
        if child in parts:arm.edit_bones[child].parent=arm.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    body=set(range(len(ob.data.vertices)))
    for key,(_,indices) in parts.items():
        assert len(indices)==len(set(indices)) and body.issuperset(indices)
        body.difference_update(indices)
        ob.vertex_groups.new(name=key).add(indices,1.0,'REPLACE')
    ob.vertex_groups.new(name='Anchor').add(list(body),1.0,'REPLACE')
    ob.parent=actor
    ob.modifiers.new('Rigid motion','ARMATURE').object=actor
    for key in parts:
        pose=actor.pose.bones[key]
        pose.rotation_mode='XYZ'
        for frame in range(1,scene.frame_end+1,2):
            xyz=angles(key,(min(frame,loop_end)-1)/(loop_end-1))
            if frame>loop_end:
                t=1-abs(frame-121)/24
                blend=t*t*(3-2*t)
                xyz=tuple(a+(b-a)*blend for a,b in zip(xyz,response[key]))
            pose.rotation_euler=tuple(map(radians,xyz))
            pose.keyframe_insert(data_path='rotation_euler',frame=frame,group=key)
    actor.animation_data.action.name=ob.name+'Watch'
    scene.frame_set(1)
    print('MOTION',ob.name,len(parts),len(ob.data.vertices),scene.frame_end)
    parts.clear()
    return actor
