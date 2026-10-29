"""Authored cubic creature pack. Run in Blender 5.2; no external assets/add-ons required."""
import bpy, math, os, json, hashlib
from mathutils import Vector, Euler, Quaternion, Matrix

ROOT = r'C:\Users\user\NewSoloLeveling'
OUT = os.path.join(ROOT, 'Tools', 'GiantMonsters')
PACK = os.path.join(OUT, 'Giant_Monsters_12.blend')
FBX = os.path.join(ROOT, 'Assets', 'Game', 'Art', 'Monsters', 'GiantMonsters')
REVIEW = os.path.join(OUT, 'Review')
NAMES = ['Giant_Spider','Broodmother','Giant_Scorpion','Mantis_Stalker','Dire_Wolf','Hellhound','Basilisk','Dread_Bear','King_Cobra','Giant_Centipede','Sandworm','Abyss_Serpent']
CLIPS = {'Idle':(72,6),'Walk':(48,3),'Run':(30,2),'Attack':(42,2),'Skill':(66,3),'Roar':(60,3),'Hit':(24,2),'Death':(72,3),'Spawn':(66,3)}
MODELS=[]
MATS={}

def enum_value(owner, prop, value):
    return next(i.identifier for i in owner.bl_rna.properties[prop].enum_items if i.identifier == value)

def mode(value):
    items=bpy.ops.object.mode_set.get_rna_type().properties['mode'].enum_items
    bpy.ops.object.mode_set(mode=next(i.identifier for i in items if i.identifier==value))

def material(key, color, emission=0):
    if key in MATS:return MATS[key]
    name='GM_'+key
    m=bpy.data.materials.get(name) or bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*color,1)
    node=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    node.inputs['Base Color'].default_value=(*color,1);node.inputs['Roughness'].default_value=.82
    if 'Metallic' in node.inputs:node.inputs['Metallic'].default_value=0
    if 'Emission Color' in node.inputs:node.inputs['Emission Color'].default_value=(*color,1)
    if 'Emission Strength' in node.inputs:node.inputs['Emission Strength'].default_value=emission
    m['gm_emission']=emission;MATS[key]=m;return m

PALETTE={
    'coal':((.075,.067,.059),0),'charcoal':((.12,.105,.09),0),'carapace':((.19,.15,.115),0),'edge':((.29,.235,.17),0),
    'bronze':((.48,.30,.15),0),'ivory':((.89,.83,.60),0),'teeth':((.97,.90,.71),0),'mouth':((.055,.018,.022),0),
    'eye_red':((1,.075,.025),1.8),'purple':((.15,.09,.19),0),'purple_plate':((.25,.17,.30),0),'lime':((.55,.92,.08),1.1),
    'egg':((.86,.89,.57),0),'grey':((.36,.375,.365),0),'grey_dark':((.235,.25,.24),0),'grey_light':((.52,.53,.49),0),
    'amber':((1,.58,.045),1.3),'lava':((1,.22,.015),2),'black':((.035,.039,.035),0),'green':((.25,.39,.16),0),
    'green_light':((.40,.53,.235),0),'green_dark':((.14,.25,.105),0),'crest':((.65,.15,.09),0),
    'bear':((.20,.135,.105),0),'bear_light':((.32,.235,.18),0),'violet_eye':((.69,.27,1),1.8),
    'gold':((.64,.48,.15),0),'gold_light':((.84,.69,.29),0),'rust':((.36,.135,.065),0),'rust_light':((.57,.25,.10),0),
    'orange':((.91,.38,.08),0),'sand':((.65,.49,.285),0),'sand_light':((.84,.69,.43),0),'sand_dark':((.44,.32,.17),0),
    'gum':((.54,.21,.19),0),'abyss':((.055,.115,.16),0),'abyss_light':((.09,.21,.26),0),'ice':((.40,.83,.90),.3),
    'cyan':((.12,.90,1),1.8),'fin':((.10,.39,.49),0)
}

def init_pack():
    os.makedirs(OUT,exist_ok=True);os.makedirs(REVIEW,exist_ok=True);os.makedirs(FBX,exist_ok=True)
    if bpy.data.filepath!=PACK:
        if os.path.exists(PACK):raise FileExistsError('The authored pack already exists; open it instead of overwriting manual edits.')
        # The original file was copied to a separate safety backup before this function.
        bpy.ops.wm.save_as_mainfile(filepath=PACK)
        old_scenes=list(bpy.data.scenes);old_objects=list(bpy.data.objects)
        scene=bpy.data.scenes.new('00_PACK_GALLERY');bpy.context.window.scene=scene
        for s in old_scenes:bpy.data.scenes.remove(s)
        for o in old_objects:bpy.data.objects.remove(o,do_unlink=True)
        for group in (bpy.data.meshes,bpy.data.armatures,bpy.data.materials,bpy.data.collections):
            for item in list(group):
                if item.users==0:group.remove(item)
    for key,(col,glow) in PALETTE.items():material(key,col,glow)
    bpy.context.scene.render.fps=30

class Creature:
    def __init__(self,index,family,body_z):
        self.index=index;self.name=f'{index:02d}_{NAMES[index]}';self.family=family;self.body_z=body_z
        self.verts=[];self.faces=[];self.materials=[];self.face_mats=[];self.groups={};self.bones=[];self.roles={};self.actions={}
        self.bone('Root',(0,0,0),(0,.35,0),None)
        self.bone('Body',(0,0,body_z),(0,.35,body_z),'Root')
        self.scene=bpy.data.scenes.new(self.name);self.scene.render.fps=30;self.scene['gm_type']=family
        self.collection=bpy.data.collections.new(self.name+'_ASSET');self.scene.collection.children.link(self.collection)
    def bone(self,name,head,tail=None,parent='Body'):
        h=Vector(head);t=Vector(tail) if tail is not None else h+Vector((0,.25,0))
        if (t-h).length<.001:t=h+Vector((0,.1,0))
        self.bones.append((name,h,t,parent));return name
    def slot(self,key):
        m=MATS[key]
        if m not in self.materials:self.materials.append(m)
        return self.materials.index(m)
    def shape(self,points,faces,key,bone):
        start=len(self.verts);self.verts.extend(tuple(v) for v in points)
        self.faces.extend(tuple(start+i for i in face) for face in faces);self.face_mats.extend([self.slot(key)]*len(faces))
        self.groups.setdefault(bone,[]).extend(range(start,start+len(points)))
    def box(self,center,size,key,bone='Body',rot=(0,0,0)):
        c=Vector(center);sx,sy,sz=[v*.5 for v in size];q=Euler(rot).to_quaternion() if not isinstance(rot,Quaternion) else rot
        points=[c+q@Vector((x*sx,y*sy,z*sz)) for x,y,z in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
        self.shape(points,[(0,3,2,1),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7)],key,bone)
    def beam(self,a,b,width,key,bone='Body',depth=None):
        a=Vector(a);b=Vector(b);d=b-a;q=d.to_track_quat('Y','Z')
        self.box((a+b)*.5,(width,d.length,depth or width),key,bone,q)
    def spike(self,a,b,width,key,bone='Body'):
        a=Vector(a);b=Vector(b);d=b-a;q=d.to_track_quat('Y','Z');points=[]
        for y,w in ((0,width*.5),(d.length,width*.12)):
            points.extend(a+q@Vector((x*w,y,z*w)) for x,z in ((-1,-1),(1,-1),(1,1),(-1,1)))
        self.shape(points,[(0,3,2,1),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7)],key,bone)
    def chain(self,prefix,points,parent='Body',width=.2,key='coal',bands=None):
        names=[]
        for i in range(len(points)-1):
            name=self.bone(prefix+f'.{i+1:02d}',points[i],points[i+1],parent);names.append(name)
            self.beam(points[i],points[i+1],width if isinstance(width,(float,int)) else width[i],key,name)
            if bands:
                a=Vector(points[i]);b=Vector(points[i+1]);self.beam(a.lerp(b,.15),a.lerp(b,.32),(width if isinstance(width,(float,int)) else width[i])*1.12,bands,name)
            parent=name
        return names
    def finish(self):
        bpy.context.window.scene=self.scene
        mesh=bpy.data.meshes.new(self.name+'_Mesh');mesh.from_pydata(self.verts,[],self.faces);mesh.update()
        self.mesh=bpy.data.objects.new(self.name+'_Skin',mesh);self.collection.objects.link(self.mesh)
        for m in self.materials:mesh.materials.append(m)
        for p,idx in zip(mesh.polygons,self.face_mats):p.material_index=idx;p.use_smooth=False
        arm=bpy.data.armatures.new(self.name+'_Skeleton');self.rig=bpy.data.objects.new(self.name+'_Rig',arm);self.collection.objects.link(self.rig)
        bpy.context.view_layer.objects.active=self.rig;self.rig.select_set(True);mode('EDIT')
        for name,h,t,parent in self.bones:
            b=arm.edit_bones.new(name);b.head=h;b.tail=t
            if parent:b.parent=arm.edit_bones[parent]
        mode('OBJECT')
        for name,indices in self.groups.items():self.mesh.vertex_groups.new(name=name).add(indices,1,'REPLACE')
        mod=self.mesh.modifiers.new('Rigid block skin','ARMATURE');mod.object=self.rig
        self.mesh.parent=self.rig;self.rig.show_in_front=True
        for p in self.rig.pose.bones:p.rotation_mode=enum_value(p,'rotation_mode','QUATERNION')
        self.rig['gm_type']=self.family;self.rig['gm_index']=self.index;self.rig['gm_roles']=json.dumps(self.roles);self.rig['gm_body_z']=self.body_z
        self.restq={b.name:b.matrix_local.to_quaternion() for b in arm.bones}
        self.scene.frame_start=1;self.scene.frame_end=72
        self.mesh['gm_style']='Rigid cubic blocks; one bone influence per vertex'
        MODELS.append(self)
        print(self.name,'created',len(self.verts),'verts',len(self.bones),'bones')
        return self

def eye_pair(c,y,z,x=.28,color='amber',bone='Head',size=.12):
    for side in (-1,1):c.box((side*x,y,z),(size,.055,size),color,bone)

def jaw(c,pivot,size,center,key='carapace',parent='Head',name='Jaw'):
    c.bone(name,pivot,parent=parent);c.box(center,size,key,name);c.roles['jaw']=name;return name

def add_four_legs(c,spread,front,back,height,key,pawkey=None,thick=.25):
    legs=[]
    for pair,y in enumerate((front,back)):
        for s in (-1,1):
            root=(s*spread,y,height);knee=(s*(spread+.06),y+(.12 if pair else .02),height*.53)
            ankle=(s*(spread+.06),y+(.00 if pair else -.08),.24);toe=(s*(spread+.06),ankle[1]-.26,.12)
            name=f'Leg.{"F" if pair==0 else "H"}.{"L" if s<0 else "R"}'
            chain=c.chain(name,[root,knee,ankle,toe],width=[thick,thick*.83,thick*.90],key=key)
            c.box(toe,(thick*1.55,.46,.23),pawkey or key,chain[-1]);legs.append({'bones':chain,'side':s,'pair':pair})
            for j in range(3):c.box((toe[0]+(j-1)*thick*.36,toe[1]-.23,.08),(.07,.14,.07),'teeth',chain[-1])
    c.roles['legs']=legs

def save_progress():
    bpy.ops.wm.save_as_mainfile(filepath=PACK)
    meta={'models':[{'id':m.name,'family':m.family,'vertices':len(m.verts),'bones':len(m.bones),'actions':list(m.actions)} for m in MODELS]}
    with open(os.path.join(OUT,'progress.json'),'w') as f:json.dump(meta,f,indent=2)

def spider(index=0):
    brood=index==1;c=Creature(index,'brood' if brood else 'spider',1.72)
    base='purple' if brood else 'carapace';plate='purple_plate' if brood else 'charcoal';accent='lime' if brood else 'bronze'
    c.bone('Abdomen',(0,.50,1.9));c.bone('Head',(0,-1.20,1.45));c.roles.update(head='Head',abdomen='Abdomen')
    c.box((0,-.25,1.62),(1.45,1.65,.78),base)
    c.box((0,.80,1.90),(2.35 if brood else 2.15,2.4,1.05),base,'Abdomen')
    c.box((0,.8,2.48),(2.10,2.15,.20),plate,'Abdomen')
    for y in (.05,.52,1.02,1.55):c.box((0,y,2.60),(1.80,.12,.12),'edge' if not brood else plate,'Abdomen')
    c.box((0,-1.38,1.40),(1.05,.85,.72),base,'Head');c.box((0,-1.83,1.22),(.70,.20,.35),'mouth','Head')
    for x in (-.34,-.12,.12,.34):c.box((x,-1.82,1.58),(.14,.07,.14),'lime' if brood else 'eye_red','Head')
    for x in (-.23,.23):c.box((x,-1.84,1.33),(.12,.07,.12),'lime' if brood else 'eye_red','Head')
    mandibles=[]
    for s in (-1,1):
        name=c.bone('Fang.'+str(s),(s*.35,-1.67,1.20),parent='Head');mandibles.append(name)
        c.beam((s*.35,-1.67,1.2),(s*.48,-2.00,.78),.20,'ivory' if brood else 'bronze',name)
        c.spike((s*.48,-2.00,.78),(s*.23,-2.15,.60),.19,'teeth',name)
    c.roles['mandibles']=mandibles;legs=[]
    for j,y in enumerate((-.95,-.28,.48,1.15)):
        for s in (-1,1):
            spread=2.55+(.12 if j in (1,2) else -.1);sweep=(j-1.5)*.43
            pts=[(s*.62,y,1.65),(s*1.55,y+sweep*.48,2.02),(s*spread,y+sweep,.38),(s*(spread+.17),y+sweep-.10,.10)]
            names=c.chain(f'Leg.{j+1}.{"L" if s<0 else "R"}',pts,width=[.20,.16,.13],key=plate,bands=accent)
            legs.append({'bones':names,'side':s,'pair':j})
    c.roles['legs']=legs
    if brood:
        for i,(x,y,z) in enumerate([(-.62,.25,2.78),(0,.15,2.88),(.61,.33,2.79),(-.43,.95,2.88),(.26,.91,3.00),(.68,1.22,2.78),(-.22,1.55,2.77)]):
            c.box((x,y,z),(.37,.39,.35),'egg','Abdomen',rot=(0,0,i*.32))
            c.box((x-.05,y-.20,z),(.12,.025,.10),'lime','Abdomen')
        for s in (-1,1):c.spike((s*.7,-.10,2.35),(s*1.0,-.33,2.97),.22,'ivory','Abdomen')
    else:
        for i in range(5):c.box(((-1 if i%2 else 1)*.24,.15+i*.30,2.75),(.56,.07,.055),'eye_red','Abdomen',rot=(0,0,(-1 if i%2 else 1)*.45))
    return c.finish()

def scorpion():
    c=Creature(2,'scorpion',.95);c.box((0,.1,1.02),(1.65,2.50,.66),'charcoal')
    for i in range(7):c.box((0,-.92+i*.34,1.4),(1.74,.23,.13),'carapace')
    c.bone('Head',(0,-1.03,.93));c.roles['head']='Head';c.box((0,-1.28,.96),(1.2,.70,.40),'carapace','Head');eye_pair(c,-1.65,1.1,.18,'amber','Head',.11)
    legs=[]
    for j,y in enumerate((-.65,.25,1.05)):
        for s in (-1,1):
            names=c.chain(f'Leg.{j}.{"L" if s<0 else "R"}',[(s*.65,y,.96),(s*1.55,y+.15,1.10),(s*2.14,y+.37,.15)],width=[.21,.16],key='charcoal',bands='bronze')
            legs.append({'bones':names,'side':s,'pair':j})
    c.roles['legs']=legs;arms=[];fingers=[]
    for s in (-1,1):
        names=c.chain('Claw.'+str(s),[(s*.55,-1.22,.95),(s*1.22,-2.0,.70),(s*1.20,-2.8,.45)],width=[.36,.33],key='charcoal',bands='bronze');arms.append(names)
        palm=names[-1];c.box((s*1.2,-3.08,.44),(.64,.75,.34),'carapace',palm)
        for k,off in enumerate((-.27,.27)):
            b=c.bone(f'Pincer.{s}.{k}',(s*1.2+off,-3.15,.44),parent=palm);fingers.append((b,s,k))
            c.beam((s*1.2+off,-3.15,.44),(s*1.2+off,-3.73,.41),.21,'charcoal',b)
            c.box((s*1.2+off*.6,-3.75,.41),(.27,.24,.23),'charcoal',b)
    c.roles['arms']=arms;c.roles['fingers']=fingers
    tailpts=[(0,1.13,1.16),(0,1.63,1.65),(0,1.93,2.32),(0,1.88,3.08),(0,1.40,3.68),(0,.73,3.94),(0,.12,3.82),(0,-.12,3.40)]
    c.roles['tail']=c.chain('Tail',tailpts,width=[.40,.37,.34,.32,.28,.23,.18],key='charcoal')
    c.box((0,-.12,3.40),(.29,.34,.31),'lime',c.roles['tail'][-1]);c.spike((0,-.1,3.4),(0,-.25,3.06),.18,'lime',c.roles['tail'][-1])
    return c.finish()

def mantis():
    c=Creature(3,'mantis',2.25)
    c.box((0,.55,2.4),(.90,2.62,.48),'green',rot=(.12,0,0));c.box((0,.65,2.69),(1.02,2.5,.14),'green_light',rot=(.12,0,0))
    c.bone('Thorax',(0,-.75,2.48));c.box((0,-.90,2.63),(.55,1.30,.52),'green_dark','Thorax',rot=(-.18,0,0))
    c.bone('Head',(0,-1.47,2.95),parent='Thorax');c.roles['head']='Head';c.box((0,-1.58,3.09),(.92,.56,.50),'green_light','Head')
    for s in (-1,1):
        c.box((s*.44,-1.82,3.13),(.27,.24,.30),'amber','Head');c.box((s*.46,-1.95,3.14),(.09,.025,.10),'black','Head')
        c.beam((s*.26,-1.65,3.34),(s*.67,-2.11,3.96),.045,'green_dark','Head')
    jaw(c,(0,-1.69,2.95),(.47,.30,.16),(0,-1.8,2.88),'green_dark')
    arms=[]
    for s in (-1,1):
        names=c.chain('Scythe.'+str(s),[(s*.35,-.91,2.65),(s*.97,-1.53,2.40),(s*.86,-2.12,2.00),(s*.50,-2.53,1.29)],width=[.17,.16,.18],key='green')
        blade=set(c.groups[names[-1]])
        for face_index,face in enumerate(c.faces):
            if c.face_mats[face_index]==c.slot('green') and all(v in blade for v in face):c.face_mats[face_index]=c.slot('ivory')
        c.spike((s*.86,-2.12,2.0),(s*.50,-2.53,1.29),.30,'ivory',names[-1]);c.box((s*.88,-1.95,2.15),(.19,.42,.18),'green_light',names[1]);arms.append(names)
    c.roles['arms']=arms;legs=[]
    for j,y in enumerate((.08,1.37)):
        for s in (-1,1):
            names=c.chain(f'Leg.{j}.{s}',[(s*.37,y,2.30),(s*1.22,y+.22,1.44),(s*1.67,y+.57,.12)],width=[.13,.12],key='green',bands='green_dark')
            legs.append({'bones':names,'side':s,'pair':j})
    c.roles['legs']=legs
    for y in (.25,1.2):
        for s in (-1,1):c.box((s*.33,y,2.76),(.20,.28,.06),'crest')
    return c.finish()

def canine(index=4):
    hell=index==5;c=Creature(index,'hellhound' if hell else 'wolf',1.48)
    base='coal' if hell else 'grey';shade='black' if hell else 'grey_dark';light='carapace' if hell else 'grey_light'
    c.box((0,.05,1.52),(1.15,2.52,1.12),base)
    c.box((0,-.75,1.58),(1.28,.90,1.31),base);c.box((0,.83,1.57),(1.05,.87,1.08),shade)
    c.bone('Neck',(0,-.87,1.68));c.box((0,-1.06,1.80),(.86,.80,1.08),light,'Neck',rot=(-.20,0,0))
    c.bone('Head',(0,-1.34,2.05),parent='Neck');c.roles['head']='Head';c.box((0,-1.58,2.08),(.92,.94,.75),base,'Head')
    c.box((0,-2.14,1.93),(.71,.68,.40),shade,'Head');c.box((0,-2.49,2.02),(.53,.17,.25),'black','Head')
    j=jaw(c,(0,-1.69,1.83),(.63,.89,.18),(0,-2.02,1.71),base)
    c.box((0,-2.09,1.83),(.59,.77,.035),'lava' if hell else 'mouth','Head')
    for s in (-1,1):
        c.spike((s*.26,-2.18,1.85),(s*.26,-2.18,1.59),.12,'teeth','Head')
        c.box((s*.34,-2.19,2.23),(.19,.08,.13),'lava' if hell else 'amber','Head')
        c.box((s*.36,-1.50,2.56),(.24,.36,.58),shade,'Head',rot=(.03,s*.18,s*.16))
        c.box((s*.37,-1.70,2.55),(.10,.035,.28),light,'Head')
    add_four_legs(c,.43,-.87,.92,1.35,base,shade,.26)
    tailpts=[(0,1.12,1.69),(0,1.88,1.54),(0,2.53,1.22),(0,2.97,1.36)]
    c.roles['tail']=c.chain('Tail',tailpts,width=[.30,.37,.23] if not hell else [.22,.20,.15],key=base)
    if hell:
        for i,y in enumerate((-.80,-.30,.22,.72,1.12)):
            c.spike((0,y,2.14),(0,y+.16,2.88-i*.055),.25,'ivory')
        for s in (-1,1):
            c.spike((s*.42,-1.1,2.00),(s*.63,-1.02,2.75),.22,'ivory','Neck')
            for i,y in enumerate((-.45,.08,.62)):
                c.box((s*.59,y,1.73),(.035,.075,.61),'lava',rot=(.15,0,s*.12))
            c.box((s*.47,-1.54,2.02),(.025,.18,.18),'lava','Head')
        c.spike(tailpts[-2],(0,3.27,1.44),.26,'ivory',c.roles['tail'][-1])
    else:
        for s in (-1,1):
            c.box((s*.54,-.83,2.16),(.20,.50,.29),'grey_dark',rot=(0,s*.33,0))
            c.box((s*.54,-.53,2.12),(.20,.45,.23),'grey_dark',rot=(0,s*.33,0))
        c.box((0,-1.11,1.20),(.79,.60,.51),'grey_light','Neck')
    return c.finish()

def basilisk():
    c=Creature(6,'basilisk',.72)
    c.box((0,.20,.84),(1.18,3.0,.80),'green')
    c.box((0,.0,1.29),(.95,2.65,.15),'green_dark')
    c.bone('Neck',(0,-1.14,.87));c.box((0,-1.30,.88),(.95,.80,.57),'green','Neck')
    c.bone('Head',(0,-1.70,.83),parent='Neck');c.roles['head']='Head'
    c.box((0,-1.99,.85),(1.02,1.28,.57),'green','Head');c.box((0,-2.69,.69),(.79,.77,.35),'green_dark','Head')
    j=jaw(c,(0,-1.94,.67),(.83,1.41,.16),(0,-2.29,.53),'green_light')
    for s in (-1,1):
        c.box((s*.50,-2.15,1.01),(.045,.27,.17),'amber','Head');c.box((s*.525,-2.18,1.015),(.025,.055,.16),'black','Head')
        for y in (-2.15,-2.51,-2.86):c.spike((s*.34,y,.67),(s*.34,y,.48),.075,'teeth','Head')
    c.box((0,-2.18,1.25),(.63,.70,.12),'crest','Head',rot=(-.18,0,0))
    legs=[]
    for j,y in enumerate((-.68,1.1)):
        for s in (-1,1):
            names=c.chain(f'Leg.{j}.{s}',[(s*.45,y,.74),(s*.89,y+.13,.42),(s*1.06,y-.14,.10)],width=[.23,.18],key='green')
            c.box((s*1.06,y-.22,.12),(.32,.45,.18),'green_dark',names[-1]);legs.append({'bones':names,'side':s,'pair':j})
            for k in range(3):c.box((s*1.06+(k-1)*.10,y-.45,.08),(.07,.17,.07),'ivory',names[-1])
    c.roles['legs']=legs
    pts=[(0,1.37,.79),(0,2.03,.67),(.13,2.62,.56),(.28,3.18,.43),(.39,3.70,.32),(.35,4.14,.22),(.19,4.51,.18)]
    c.roles['tail']=c.chain('Tail',pts,width=[.81,.64,.49,.35,.24,.13],key='green')
    for i,y in enumerate((-.80,-.30,.20,.70,1.20)):
        c.spike((0,y,1.28),(0,y+.13,1.77-i*.045),.28,'crest')
    for i,b in enumerate(c.roles['tail'][:-1]):
        p=Vector(pts[i]);c.spike(p+Vector((0,0,.28-i*.04)),p+Vector((0,.12,.65-i*.07)),.21-i*.025,'crest',b)
    return c.finish()

def bear():
    c=Creature(7,'bear',1.45)
    c.box((0,.15,1.65),(1.87,2.60,1.72),'bear');c.box((0,-.80,1.73),(1.95,.88,1.82),'bear')
    c.box((0,.38,2.55),(1.73,2.2,.22),'bear_light');c.box((0,.50,2.72),(1.38,1.91,.17),'bear')
    c.bone('Neck',(0,-1.02,1.73));c.box((0,-1.15,1.95),(1.34,.68,1.24),'bear_light','Neck')
    c.bone('Head',(0,-1.41,1.95),parent='Neck');c.roles['head']='Head'
    c.box((0,-1.68,1.94),(1.29,1.02,1.13),'bear','Head');c.box((0,-2.25,1.71),(.94,.59,.60),'bear_light','Head');c.box((0,-2.57,1.86),(.43,.09,.24),'black','Head')
    jaw(c,(0,-1.77,1.48),(.88,.77,.17),(0,-2.08,1.40),'bear')
    for s in (-1,1):
        c.box((s*.44,-2.20,2.17),(.19,.055,.13),'violet_eye','Head')
        c.box((s*.51,-1.50,2.57),(.33,.36,.38),'bear_light','Head')
        c.spike((s*.33,-2.33,1.57),(s*.33,-2.33,1.31),.13,'teeth','Head')
    add_four_legs(c,.70,-.92,1.00,1.38,'bear','bear_light',.39)
    for i,y in enumerate((-.68,-.12,.49,1.04)):
        for s in (-1,1):c.spike((s*.59,y,2.73),(s*.73,y-.18,3.20-i*.04),.23,'ivory')
    c.bone('Tail',(0,1.47,1.65));c.box((0,1.60,1.65),(.40,.35,.39),'bear','Tail');c.roles['tail']=['Tail']
    for s in (-1,1):c.box((s*.96,-.48,1.95),(.035,.42,.12),'crest',rot=(0,0,.2))
    return c.finish()

def cobra():
    c=Creature(8,'cobra',.36)
    pts=[(0,-1.1,.37),(.30,-.38,.35),(.52,.38,.34),(.36,1.08,.32),(-.02,1.78,.30),(-.43,2.43,.28),(-.63,3.06,.25),(-.47,3.66,.22),(-.15,4.16,.18),(.18,4.60,.14)]
    tails=[];parent='Body'
    for i in range(len(pts)-1):
        b=c.bone(f'Tail.{i+1:02d}',pts[i],pts[i+1],parent);tails.append(b);a=Vector(pts[i]);d=Vector(pts[i+1])-a;w=.70-i*.057
        q=d.to_track_quat('Y','Z');c.box(a+d*.5,(w,d.length*.93,.54-i*.043),'coal',b,q)
        c.box(a+d*.77,(w+.025,.12,.56-i*.043),'gold',b,q);parent=b
    c.roles['tail']=tails
    neck=[(0,-1.1,.38),(0,-1.46,1.03),(0,-1.69,1.69),(0,-1.88,2.31),(0,-2.02,2.70)]
    names=[];parent='Body'
    for i in range(len(neck)-1):
        b=c.bone(f'Neck.{i+1}',neck[i],neck[i+1],parent);names.append(b);a=Vector(neck[i]);d=Vector(neck[i+1])-a;q=d.to_track_quat('Y','Z')
        c.box(a+d*.5,(.73-i*.045,d.length*.95,.51),'coal',b,q)
        c.box(a+d*.45+Vector((0,-.235,0)),(.50,.06,.52),'gold_light',b);parent=b
    c.roles['neck']=names
    h=c.bone('Head',(0,-1.98,2.64),parent=names[-1]);c.roles['head']='Head';c.box((0,-2.27,2.78),(1.01,1.0,.47),'coal',h)
    c.box((0,-2.82,2.72),(.77,.28,.28),'charcoal',h)
    jaw(c,(0,-2.22,2.60),(.81,.79,.16),(0,-2.47,2.46),'gold')
    for s in (-1,1):
        c.box((s*.39,-2.79,2.88),(.17,.05,.12),'amber',h)
        c.spike((s*.28,-2.65,2.56),(s*.28,-2.65,2.18),.12,'teeth',h)
    c.spike((0,-2.08,3.01),(0,-1.89,3.63),.21,'ivory',h)
    hood=[]
    for s in (-1,1):
        b=c.bone('Hood.'+str(s),(s*.29,-1.66,1.61),parent=names[1]);hood.append((b,s))
        c.box((s*.77,-1.67,1.94),(.70,.22,1.38),'coal',b,rot=(0,s*-.35,0))
        c.box((s*.77,-1.80,1.87),(.49,.045,.76),'gold',b,rot=(0,s*-.35,0))
    c.roles['hood']=hood
    return c.finish()

def centipede():
    c=Creature(9,'centipede',.46);points=[]
    for i in range(16):points.append((math.sin(i*.42)*.21,-3.65+i*.49,.48-math.sin(i*.18)*.05))
    spine=[];parent='Body';legs=[]
    for i in range(15):
        b=c.bone(f'Spine.{i+1:02d}',points[i],points[i+1],parent);spine.append(b)
        a=Vector(points[i]);d=Vector(points[i+1])-a;q=d.to_track_quat('Y','Z');w=.69-(max(i-8,0))*.04
        c.box(a+d*.5,(w,.46,.43),'rust',b,q);c.box(a+d*.5+Vector((0,0,.24)),(w+.05,.36,.09),'rust_light',b,q)
        c.box(a+d*.05,(w+.06,.06,.45),'carapace',b,q)
        c.spike(a+d*.55+Vector((0,0,.25)),a+d*.67+Vector((0,0,.55)),.13,'orange',b)
        for s in (-1,1):
            p=a+d*.5;n=c.chain(f'Leg.{i:02d}.{s}',[(p.x+s*w*.42,p.y,p.z),(p.x+s*(w*.5+.36),p.y+.10,.25),(p.x+s*(w*.5+.62),p.y-.08,.07)],parent=b,width=[.075,.055],key='orange')
            legs.append({'bones':n,'side':s,'pair':i})
        parent=b
    c.roles['spine']=spine;c.roles['legs']=legs
    c.bone('Head',(0,-3.69,.48));c.roles['head']='Head';c.box((0,-3.86,.46),(.73,.75,.49),'carapace','Head');eye_pair(c,-4.25,.57,.23,'amber','Head',.10)
    m=[]
    for s in (-1,1):
        b=c.bone('Mandible.'+str(s),(s*.25,-4.05,.35),parent='Head');m.append(b)
        c.beam((s*.25,-4.05,.35),(s*.35,-4.48,.25),.11,'orange',b);c.spike((s*.35,-4.48,.25),(s*.13,-4.61,.23),.12,'teeth',b)
        c.chain('Antenna.'+str(s),[(s*.23,-3.99,.70),(s*.53,-4.31,1.07),(s*.89,-4.58,1.02)],parent='Head',width=[.045,.033],key='orange')
    c.roles['mandibles']=m
    return c.finish()

def sandworm():
    c=Creature(10,'sandworm',.70);points=[]
    for i in range(15):points.append((math.sin(i*.29)*.28,-2.28+i*.56,.91-(i/14)*.57))
    spine=[];parent='Body'
    for i in range(14):
        b=c.bone(f'Spine.{i+1:02d}',points[i],points[i+1],parent);spine.append(b);a=Vector(points[i]);d=Vector(points[i+1])-a;q=d.to_track_quat('Y','Z');w=1.26-i*.043;h=1.04-i*.042
        c.box(a+d*.5,(w,.53,h),'sand',b,q)
        c.box(a+d*.06,(w+.055,.085,h+.045),'sand_dark',b,q)
        c.box(a+d*.5+Vector((0,0,h*.48)),(w+.025,.39,.08),'sand_light',b,q)
        parent=b
    c.roles['spine']=spine
    c.bone('Head',(0,-2.23,.99));c.roles['head']='Head';c.box((0,-2.57,1.02),(1.33,.66,1.18),'sand','Head')
    c.box((0,-2.94,1.03),(1.09,.045,.96),'gum','Head');c.box((0,-2.97,1.03),(.79,.035,.73),'mouth','Head')
    mouth=[]
    for name,pivot,center,size in [('Top',(0,-2.84,1.55),(0,-3.02,1.65),(1.42,.34,.23)),('Bottom',(0,-2.84,.46),(0,-3.02,.39),(1.42,.34,.23)),('Left',(-.64,-2.84,1.0),(-.72,-3.02,1.01),(.23,.34,1.18)),('Right',(.64,-2.84,1.0),(.72,-3.02,1.01),(.23,.34,1.18))]:
        b=c.bone('Mouth.'+name,pivot,parent='Head');mouth.append(b);c.box(center,size,'sand_light',b)
        if name in ('Top','Bottom'):
            z=1.41 if name=='Top' else .64
            for x in (-.43,0,.43):c.box((x,-3.13,z),(.18,.16,.30),'teeth',b)
        else:
            x=-.51 if name=='Left' else .51
            for z in (.78,1.19):c.box((x,-3.13,z),(.28,.16,.19),'teeth',b)
    c.roles['mouth']=mouth
    return c.finish()

def abyss_serpent():
    c=Creature(11,'abyss',.47);pts=[]
    for i in range(18):pts.append((math.sin(i*.35)*.34,-3.2+i*.47,.83-math.sin(min(i/17,1)*math.pi*.5)*.43))
    spine=[];fins=[];parent='Body'
    for i in range(17):
        b=c.bone(f'Spine.{i+1:02d}',pts[i],pts[i+1],parent);spine.append(b);a=Vector(pts[i]);d=Vector(pts[i+1])-a;q=d.to_track_quat('Y','Z');w=.84-i*.032;h=.63-i*.024
        c.box(a+d*.5,(w,.45,h),'abyss',b,q)
        for s in (-1,1):c.box(a+d*.5+Vector((s*w*.505,0,.07)),(.022,.15,.13),'cyan',b,q)
        if i%2==0:
            f=c.bone(f'Fin.{i:02d}',a+d*.5,parent=b);fins.append(f)
            c.spike(a+d*.5+Vector((0,0,h*.4)),a+d*.78+Vector((0,0,h*.4+.48-i*.012)),.15,'ice',f)
        parent=b
    c.roles['spine']=spine;c.roles['fins']=fins
    c.bone('Head',(0,-3.20,.88));c.roles['head']='Head';c.box((0,-3.58,.95),(1.05,1.05,.62),'abyss','Head');c.box((0,-4.15,.83),(.85,.40,.34),'abyss_light','Head')
    jaw(c,(0,-3.50,.72),(.84,.87,.16),(0,-3.80,.62),'abyss_light')
    eye_pair(c,-4.12,1.08,.36,'cyan','Head',.16)
    for s in (-1,1):
        c.spike((s*.39,-3.25,1.21),(s*.75,-2.93,1.71),.22,'ice','Head')
        c.spike((s*.45,-3.6,1.19),(s*.65,-3.48,1.51),.15,'ice','Head')
        for y in (-3.8,-4.09):c.spike((s*.30,y,.72),(s*.30,y,.48),.10,'teeth','Head')
    end=Vector(pts[-1]);last=spine[-1]
    c.box(end+Vector((0,.10,.42)),(.15,.65,1.04),'fin',last,rot=(-.20,0,0))
    for s in (-1,1):c.spike(end,end+Vector((s*.66,.45,.27)),.17,'ice',last)
    return c.finish()

def smooth(x):
    x=max(0,min(1,x));return x*x*(3-2*x)
def beat(u,center,width):return smooth(max(0,1-abs(u-center)/width))

def animation_pose(c,clip,u):
    """Species-specific animation beats, expressed as world-rest-axis joint rotations."""
    r={};loc=Vector((0,0,0));scale=1.;extra_scale={};tau=math.tau;f=c.family;idx=c.index
    def rot(n,x=0,y=0,z=0):
        if not n:return
        old=r.setdefault(n,[0.,0.,0.]);old[0]+=x;old[1]+=y;old[2]+=z
    def role(k,x=0,y=0,z=0):rot(c.roles.get(k),x,y,z)
    legs=c.roles.get('legs',[]);tail=c.roles.get('tail',[]);spine=c.roles.get('spine',[]);head=c.roles.get('head')
    phase=tau*u
    if clip=='Idle':
        loc.z=.018*math.sin(phase);rot('Body',x=.006*math.sin(phase),y=.01*math.sin(phase))
        rot(head,x=.018*math.sin(phase+.4),z=.018*math.sin(phase))
        for i,b in enumerate(tail):rot(b,z=.025*math.sin(phase-i*.50))
        for i,b in enumerate(spine):rot(b,z=.014*math.sin(phase-i*.4))
        if f=='brood':extra_scale['Abdomen']=(1+.025*math.sin(phase),1+.035*math.sin(phase),1+.04*math.sin(phase))
        if f=='scorpion':
            for i,b in enumerate(tail):rot(b,x=.024*math.sin(phase-i*.4))
        if f=='mantis':
            for k,arm in enumerate(c.roles['arms']):rot(arm[0],x=.045*math.sin(phase+k),z=(-1 if k==0 else 1)*.025*math.sin(phase))
        if f in ('cobra','abyss'):rot(head,x=-.02*math.sin(phase+.3))
    elif clip in ('Walk','Run'):
        fast=clip=='Run';amp=1.35 if fast else 1.;p=phase
        if f in ('wolf','hellhound','bear','basilisk'):
            for j,leg in enumerate(legs):
                s=leg['side'];pair=leg['pair'];a=leg['bones']
                offset=(pair*.5+(0 if s<0 else .07))*tau if fast else (j*.25)*tau
                t=p+offset;sw=math.sin(t);lift=max(0,sw)
                rot(a[0],x=.39*amp*sw);rot(a[1],x=-.50*amp*lift+.07*sw)
                if len(a)>2:rot(a[2],x=.18*amp*lift)
            loc.z=(.075 if fast else .025)*math.cos(p*2);rot('Body',x=(.10 if fast else .025)*math.sin(p),y=.035*math.sin(p))
            if f=='bear':loc.z*=1.25;rot('Body',y=.055*math.sin(p));rot(head,x=-.06*math.sin(p))
            if f=='hellhound':rot(head,x=.04*math.cos(p));role('jaw',x=.12 if fast else .04)
            if f=='basilisk':rot('Body',z=.04*math.sin(p));loc.z*=.45
            for i,b in enumerate(tail):rot(b,z=.065*amp*math.sin(p-i*.55))
        elif f in ('spider','brood','scorpion','mantis','centipede'):
            for j,leg in enumerate(legs):
                s=leg['side'];pair=leg['pair'];a=leg['bones']
                offset=(pair*.5+(0 if s<0 else .5))*tau
                if f=='brood':offset=pair*.77+(0 if s<0 else math.pi)
                if f=='centipede':offset=pair*.57+(0 if s<0 else math.pi)
                t=p+offset;sw=math.sin(t);lift=max(0,math.cos(t))
                rot(a[0],y=-s*.23*amp*lift,z=s*.19*amp*sw)
                rot(a[1],y=s*.36*amp*lift,z=-s*.07*amp*sw)
                if len(a)>2:rot(a[2],y=-s*.08*lift)
            loc.z=(.050 if fast else .022)*math.cos(p*2)
            if f=='brood':loc.z*=1.4;rot('Abdomen',x=.035*math.sin(p));rot('Body',y=.025*math.sin(p))
            if f=='mantis':
                rot('Body',x=.035*math.cos(p))
                for j,a in enumerate(c.roles['arms']):rot(a[0],x=.10*math.sin(p+j*math.pi));rot(a[1],x=-.08*math.sin(p+j*math.pi))
            if f=='scorpion':
                for i,b in enumerate(tail):rot(b,x=.03*math.sin(p-i*.5))
                for j,a in enumerate(c.roles['arms']):rot(a[0],z=(-1 if j==0 else 1)*.025*math.sin(p))
            if f=='centipede':
                for i,b in enumerate(spine):rot(b,z=.038*amp*math.sin(p-i*.45))
        else:
            wave=1.4 if fast else 1.
            for i,b in enumerate(spine or tail):
                rot(b,x=(.055 if f=='sandworm' else .013)*wave*math.sin(p-i*.51),z=(.015 if f=='sandworm' else .065)*wave*math.sin(p-i*.49))
            loc.z=(.025 if f=='sandworm' else .04)*math.sin(p)
            if f=='cobra':
                for i,b in enumerate(c.roles['neck']):rot(b,x=.018*math.cos(p),z=.022*math.sin(p-i*.3))
            for i,b in enumerate(c.roles.get('fins',[])):rot(b,y=.09*math.sin(p-i*.6))
    elif clip=='Attack':
        wind=beat(u,.21,.21);hit=beat(u,.48,.15);second=beat(u,.69,.13)
        loc.y=.10*wind-.35*hit;loc.z=.035*wind
        rot('Body',x=-.04*wind+.08*hit)
        if f in ('spider','brood'):
            for b in c.roles['mandibles']:rot(b,x=-.22*wind+.65*hit,z=.14*wind)
            for j,leg in enumerate(legs):
                if leg['pair']==0:rot(leg['bones'][0],x=-.65*wind+.8*hit,y=leg['side']*.25*wind)
            rot('Abdomen',x=-.09*wind+.08*hit)
        elif f=='scorpion':
            for j,a in enumerate(c.roles['arms']):
                g=hit if j==0 else second;rot(a[0],z=(-1 if j==0 else 1)*(.35*wind-.5*g),x=-.18*wind+.25*g)
                rot(a[1],x=.13*wind-.23*g)
            for b,s,k in c.roles['fingers']:rot(b,z=(1 if k==0 else -1)*(.24*wind-.55*(hit if s<0 else second)))
        elif f=='mantis':
            for j,a in enumerate(c.roles['arms']):
                g=hit if j==1 else second;rot(a[0],x=-.9*wind+1.15*g,z=(-1 if j==0 else 1)*.15*g);rot(a[1],x=.65*wind-.95*g);rot(a[2],x=.32*g)
        elif f in ('wolf','hellhound','basilisk'):
            role('jaw',x=.65*wind-.10*hit+.25*second);rot(head,x=-.14*wind+.22*hit)
            if f=='hellhound':rot('Neck',x=.12*hit);loc.y-=.12*second
        elif f=='bear':
            loc.z=.13*wind-.08*hit;role('jaw',x=.18*wind)
            for j,leg in enumerate(legs):
                if leg['pair']==0:rot(leg['bones'][0],x=-.90*wind+.8*(hit if leg['side']<0 else second),y=-leg['side']*.22*hit)
        elif f=='cobra':
            for i,b in enumerate(c.roles['neck']):rot(b,x=-.10*wind+.27*hit)
            role('jaw',x=.65*wind-.10*hit);loc.y-=.10*hit
        elif f=='centipede':
            for b in c.roles['mandibles']:rot(b,z=(1 if '.-1' in b else -1)*(.30*wind-.6*hit))
            rot(head,x=-.25*wind+.25*hit)
            for i,b in enumerate(spine[:4]):rot(b,x=.06*wind-.06*hit)
        elif f=='sandworm':
            rot(head,x=-.25*wind+.42*hit);loc.z=.18*wind
            for i,b in enumerate(c.roles['mouth']):rot(b,x=(1 if i==0 else -1 if i==1 else 0)*(.30*wind-.30*hit),z=(1 if i==2 else -1 if i==3 else 0)*(.25*wind-.25*hit))
        elif f=='abyss':
            role('jaw',x=.7*wind-.05*hit);rot(head,x=-.18*wind+.28*hit,z=.18*wind-.22*hit)
            for i,b in enumerate(spine[:5]):rot(b,z=.055*wind-.05*hit)
    elif clip=='Skill':
        wind=beat(u,.21,.21);surge=beat(u,.53,.22);echo=beat(u,.72,.16);hold=smooth(u/.22)*(1-smooth((u-.76)/.24))
        if f=='spider':
            loc.z=.35*wind-.18*surge;rot('Body',x=-.14*wind+.24*surge);extra_scale['Abdomen']=(1+.08*surge,1+.10*surge,1+.12*surge)
            for leg in legs:rot(leg['bones'][0],y=-leg['side']*.35*wind,z=leg['side']*.2*surge)
        elif f=='brood':
            loc.z=-.20*hold;rot('Abdomen',x=.20*hold);extra_scale['Abdomen']=(1+.15*surge,1+.17*surge,1+.17*surge)
            for leg in legs:rot(leg['bones'][0],z=leg['side']*.23*hold,y=-leg['side']*.20*surge)
            rot(head,x=-.16*echo)
        elif f=='scorpion':
            for i,b in enumerate(tail):rot(b,x=-.16*wind+.27*surge*(1-i*.07),z=.04*echo*math.sin(i))
            for j,a in enumerate(c.roles['arms']):rot(a[0],z=(-1 if j==0 else 1)*.28*hold)
            loc.z=.07*wind-.07*surge
        elif f=='mantis':
            rot('Body',z=.70*surge-.32*echo);loc.z=.24*wind
            for j,a in enumerate(c.roles['arms']):
                rot(a[0],x=-.85*wind+.95*surge,z=(-1 if j==0 else 1)*(.50*hold));rot(a[1],x=.7*wind-.8*surge);rot(a[2],x=.5*surge)
        elif f=='wolf':
            loc.z=-.20*wind+.50*surge;loc.y=-.45*surge;rot('Body',x=.17*wind-.18*surge);role('jaw',x=.55*surge+.3*echo)
            for leg in legs:rot(leg['bones'][0],x=(-.55 if leg['pair']==0 else .45)*surge);rot(leg['bones'][1],x=.48*wind)
        elif f=='hellhound':
            loc.z=-.13*hold;rot('Body',x=.035*math.sin(u*math.tau*7)*hold);role('jaw',x=.78*hold);rot(head,x=.02*hold,z=.06*math.sin(u*math.tau)*hold)
            for leg in legs:rot(leg['bones'][0],y=leg['side']*.12*hold)
        elif f=='basilisk':
            role('jaw',x=.47*hold);rot(head,x=-.18*hold,z=.13*math.sin(u*math.tau)*hold);loc.z=.08*hold
            for i,b in enumerate(tail):rot(b,z=.07*hold*math.sin(i*.6))
        elif f=='bear':
            loc.z=.48*wind-.16*surge;rot('Body',x=-.22*wind+.28*surge);role('jaw',x=.55*hold)
            for leg in legs:
                if leg['pair']==0:rot(leg['bones'][0],x=-1.15*wind+.65*surge);rot(leg['bones'][1],x=.3*wind)
        elif f=='cobra':
            for b,s in c.roles['hood']:rot(b,y=-s*.31*hold)
            for i,b in enumerate(c.roles['neck']):rot(b,x=-.08*wind+.14*surge+.09*echo)
            role('jaw',x=.70*hold);rot(head,z=.11*math.sin(u*math.tau)*hold)
        elif f=='centipede':
            for i,b in enumerate(spine):rot(b,z=.13*hold*math.sin(i*.27),x=.07*surge*math.cos(i*.35))
            for leg in legs:rot(leg['bones'][0],y=-leg['side']*.28*hold)
            loc.z=.12*surge
        elif f=='sandworm':
            loc.z=-.18*wind+.85*surge;rot(head,x=-.22*hold)
            for i,b in enumerate(spine):rot(b,x=.09*surge*math.sin(i*.47))
            for i,b in enumerate(c.roles['mouth']):rot(b,x=(1 if i==0 else -1 if i==1 else 0)*.45*hold,z=(1 if i==2 else -1 if i==3 else 0)*.40*hold)
        elif f=='abyss':
            for i,b in enumerate(spine):rot(b,z=.12*hold*math.sin(i*.35-u*math.tau),x=.02*hold)
            for i,b in enumerate(c.roles['fins']):rot(b,y=.38*surge*(-1 if i%2 else 1))
            role('jaw',x=.72*hold);rot(head,x=-.22*wind+.16*surge)
    elif clip=='Roar':
        hold=smooth(u/.22)*(1-smooth((u-.74)/.26));shake=math.sin(u*math.tau*5)*hold
        rot(head,x=-(.48 if f in ('wolf','hellhound','bear') else .20)*hold,z=.035*shake)
        role('jaw',x=(.66 if f!='basilisk' else .42)*hold);loc.z=.09*hold
        if f=='wolf':rot('Neck',x=-.16*hold)
        if f=='hellhound':
            rot(head,x=.27*hold);rot('Neck',x=.07*hold);rot('Body',x=.06*hold);role('jaw',x=.13*hold)
            for leg in legs:rot(leg['bones'][0],y=leg['side']*.12*hold)
        if f=='bear':
            rot('Body',x=-.12*hold);loc.z+=.1*hold
            for leg in legs:
                if leg['pair']==0:rot(leg['bones'][0],x=-.22*hold)
        if f=='brood':
            rot('Abdomen',x=.15*hold);extra_scale['Abdomen']=(1+.045*hold,1+.055*hold,1+.06*hold)
        if f in ('spider','brood'):
            rot('Body',x=-.14*hold)
            for b in c.roles['mandibles']:rot(b,x=.65*hold)
            for leg in legs:
                if leg['pair']==0:rot(leg['bones'][0],y=-leg['side']*.55*hold,z=leg['side']*.24*hold)
        if f=='scorpion':
            for j,a in enumerate(c.roles['arms']):rot(a[0],x=-.5*hold,z=(-1 if j==0 else 1)*.35*hold)
            for i,b in enumerate(tail):rot(b,x=-.06*hold)
        if f=='mantis':
            for j,a in enumerate(c.roles['arms']):rot(a[0],x=-.3*hold,z=(-1 if j==0 else 1)*.55*hold);rot(a[2],x=.25*hold)
        if f=='cobra':
            for b,s in c.roles['hood']:rot(b,y=-s*.4*hold)
            for b in c.roles['neck']:rot(b,x=-.07*hold)
        if f=='centipede':
            for b in c.roles['mandibles']:rot(b,z=(1 if '.-1' in b else -1)*.35*hold)
            for b in spine[:4]:rot(b,x=.055*hold)
        if f=='sandworm':
            for i,b in enumerate(c.roles['mouth']):rot(b,x=(1 if i==0 else -1 if i==1 else 0)*.32*hold,z=(1 if i==2 else -1 if i==3 else 0)*.26*hold)
            loc.z=.28*hold+.025*shake
        if f=='abyss':
            for i,b in enumerate(c.roles['fins']):rot(b,y=.25*hold*(-1 if i%2 else 1))
    elif clip=='Hit':
        g=beat(u,.30,.30);loc.y=.15*g;rot('Body',x=-.12*g,z=(.07 if idx%2 else -.07)*g);rot(head,x=-.23*g);role('jaw',x=.15*g)
        for i,b in enumerate(tail[:3]):rot(b,z=.12*g*(-1 if idx%2 else 1))
        for leg in legs[:2]:rot(leg['bones'][0],x=.15*g)
    elif clip=='Death':
        t=smooth(u/.82);tremble=math.sin(u*math.tau*5)*(1-t)*beat(u,.35,.35)
        rolls=[.4,-.55,.18,1.35,1.25,-1.28,.35,1.2,0,.7,.75,.72]
        drops=[-1.3,-1.15,-.75,-1.85,-1.18,-1.2,-.50,-1.3,-.18,-.40,-.48,-.43]
        loc.z=drops[idx]*t;rot('Body',y=rolls[idx]*t,z=.035*tremble);rot(head,x=.28*t)
        role('jaw',x=.22*t)
        for leg in legs:
            a=leg['bones'];s=leg['side']
            if f in ('spider','brood','scorpion','centipede','mantis'):rot(a[0],y=-s*.8*t,z=s*.22*t);rot(a[1],y=s*.85*t)
            else:rot(a[0],x=.75*t,y=s*.25*t);rot(a[1],x=-.95*t)
        if f=='scorpion':
            for b in tail:rot(b,x=.26*t)
        if f=='cobra':
            for b in c.roles['neck']:rot(b,x=.35*t)
            for b,s in c.roles['hood']:rot(b,y=s*.28*t)
        if f=='mantis':
            for a in c.roles['arms']:rot(a[0],x=.65*t);rot(a[1],x=-.4*t)
        for i,b in enumerate(spine):rot(b,z=.025*t*math.sin(i*.6),x=.018*t*math.sin(i*.4))
        for b in c.roles.get('fins',[]):rot(b,y=.38*t)
    elif clip=='Spawn':
        t=smooth(u/.74);settle=beat(u,.70,.22)
        if f in ('spider','mantis','wolf'):
            loc.z=(2.3 if f!='wolf' else 1.3)*(1-smooth(u/.42))-.10*settle
        elif f in ('brood','hellhound','bear','basilisk','centipede','sandworm','abyss'):
            loc.z=-(2.2 if f=='sandworm' else 1.1 if f in ('brood','bear') else .55)*(1-t)+(.48 if f=='sandworm' else .1)*settle
            scale=.20+.80*t if f in ('brood','hellhound') else 1
        else:loc.z=-.20*(1-t)
        rot('Body',x=(-.15 if f in ('spider','mantis','wolf') else .12)*(1-t),y=(.65 if f=='bear' else .08)*(1-t))
        for leg in legs:
            if f in ('spider','brood','scorpion','centipede','mantis'):
                rot(leg['bones'][0],y=-leg['side']*.5*(1-t));rot(leg['bones'][1],y=leg['side']*.6*(1-t))
            else:rot(leg['bones'][0],x=-.55*(1-t));rot(leg['bones'][1],x=.8*(1-t))
        if f=='cobra':
            for b in c.roles['neck']:rot(b,x=.30*(1-t))
            for b,s in c.roles['hood']:rot(b,y=s*.35*(1-t))
        for i,b in enumerate(spine):rot(b,z=.06*(1-t)*math.sin(i*.5),x=.03*(1-t)*math.sin(i*.4))
        for b in c.roles.get('fins',[]):rot(b,y=.35*(1-t))
        role('jaw',x=.30*settle)
    return r,loc,scale,extra_scale

def action_curves(action):
    return [f for layer in action.layers for strip in layer.strips for bag in strip.channelbags for f in bag.fcurves]

def animate_creature(c):
    bpy.context.window.scene=c.scene;c.rig.animation_data_create()
    lengths={
        'Walk':[42,56,50,46,38,40,44,58,48,44,60,54][c.index],
        'Run':[24,36,30,26,24,22,28,34,30,24,42,30][c.index],
        'Attack':[36,48,44,38,32,38,40,48,30,36,54,44][c.index],
        'Skill':[66,78,66,60,54,84,72,72,66,78,84,78][c.index]}
    report=[]
    for clip,(default,step) in CLIPS.items():
        length=lengths.get(clip,default+(c.index%3)*6 if clip=='Idle' else default)
        a=bpy.data.actions.new(c.name+'__'+clip);a.use_fake_user=True;c.rig.animation_data.action=a
        a['gm_clip']=clip;a['gm_model']=c.name;a['gm_loop']=clip in ('Idle','Walk','Run');a['gm_fps']=30
        frames=list(range(1,length+2,step))
        if frames[-1]!=length+1:frames.append(length+1)
        for frame in frames:
            c.scene.frame_set(frame);u=(frame-1)/length
            rotations,location,body_scale,scales=animation_pose(c,clip,u)
            for pb in c.rig.pose.bones:
                pb.location=(0,0,0);pb.scale=(1,1,1)
                angles=rotations.get(pb.name,(0,0,0));delta=Euler(angles).to_quaternion();rest=c.restq[pb.name]
                pb.rotation_quaternion=rest.inverted()@delta@rest
            body=c.rig.pose.bones['Body'];body.location=location;body.scale=(body_scale,)*3
            for name,values in scales.items():c.rig.pose.bones[name].scale=values
            bpy.context.view_layer.update()
            # Rigid FK feet are kept above the floor; deliberate emergence is allowed in Spawn.
            if clip!='Spawn' or u>.83:
                ev=c.mesh.evaluated_get(bpy.context.evaluated_depsgraph_get());mesh=ev.to_mesh()
                low=min(v.co.z for v in mesh.vertices);ev.to_mesh_clear()
                if low<.015:body.location.z+=.015-low
            for pb in c.rig.pose.bones:pb.keyframe_insert(data_path='rotation_quaternion',frame=frame,group=pb.name)
            body.keyframe_insert(data_path='location',frame=frame,group='Body');body.keyframe_insert(data_path='scale',frame=frame,group='Body')
            if 'Abdomen' in c.rig.pose.bones:c.rig.pose.bones['Abdomen'].keyframe_insert(data_path='scale',frame=frame,group='Abdomen')
        for fc in action_curves(a):
            for k in fc.keyframe_points:
                k.interpolation=enum_value(k,'interpolation','BEZIER')
                k.handle_left_type=enum_value(k,'handle_left_type','AUTO_CLAMPED');k.handle_right_type=enum_value(k,'handle_right_type','AUTO_CLAMPED')
        c.actions[clip]=a;report.append((clip,length/30,len(action_curves(a))))
    # Each muted track preserves one action. Export temporarily unmutes them and writes 9 takes.
    for clip,a in c.actions.items():
        tr=c.rig.animation_data.nla_tracks.new();tr.name=clip;strip=tr.strips.new(clip,1,a);strip.name=clip;tr.mute=True
        if len(a.slots):strip.action_slot=a.slots[0]
    c.rig.animation_data.action=c.actions['Idle']
    if len(c.actions['Idle'].slots):c.rig.animation_data.action_slot=c.actions['Idle'].slots[0]
    c.scene.frame_start=1;c.scene.frame_end=round(c.actions['Idle'].frame_range[1]);c.scene.frame_set(1)
    print(c.name,'9 animation actions:',report)

def reset_idle(c):
    c.rig.animation_data.action=c.actions['Idle'];c.rig.animation_data.action_slot=c.actions['Idle'].slots[0]
    c.scene.frame_start=1;c.scene.frame_end=int(c.actions['Idle'].frame_range[1]);c.scene.frame_set(1)

def validate_pack():
    issues=[];rows=[];global_signatures={}
    for c in MODELS:
        bpy.context.window.scene=c.scene
        if set(c.actions)!=set(CLIPS):issues.append(c.name+': missing animation')
        unweighted=[v.index for v in c.mesh.data.vertices if len(v.groups)!=1 or abs(sum(g.weight for g in v.groups)-1)>1e-5]
        if unweighted:issues.append(c.name+': invalid rigid weights')
        hashes=set();clips=[]
        for clip,a in c.actions.items():
            curves=action_curves(a);start,end=a.frame_range
            values=[(fc.data_path,fc.array_index,[(round(k.co.x,5),round(k.co.y,5)) for k in fc.keyframe_points]) for fc in curves]
            signature=hashlib.sha256(json.dumps(values).encode()).hexdigest()
            if signature in hashes:issues.append(c.name+': duplicate clip '+clip)
            hashes.add(signature)
            if signature in global_signatures:issues.append(c.name+': same motion curves as '+global_signatures[signature])
            global_signatures[signature]=c.name+' '+clip
            loop_error=max(abs(fc.evaluate(start)-fc.evaluate(end)) for fc in curves)
            if clip in ('Idle','Walk','Run') and loop_error>.0002:issues.append(c.name+': nonmatching loop ends '+clip)
            if clip in ('Idle','Walk','Run'):
                for fc in curves:
                    if not any(mod.type=='CYCLES' for mod in fc.modifiers):
                        types=fc.modifiers.bl_rna.functions['new'].parameters['type'].enum_items
                        fc.modifiers.new(type=next(i.identifier for i in types if i.identifier=='CYCLES'))
            c.rig.animation_data.action=a;c.rig.animation_data.action_slot=a.slots[0]
            worst=999;motion=[]
            for u in (0,.25,.5,.75,1):
                c.scene.frame_set(round(start+(end-start)*u));ev=c.mesh.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh()
                xyz=[tuple(v.co) for v in me.vertices];worst=min(worst,min(v[2] for v in xyz));motion.append(hashlib.sha256(str(xyz[::max(1,len(xyz)//30)]).encode()).hexdigest());ev.to_mesh_clear()
                if any(not math.isfinite(x) for v in xyz for x in v):issues.append(c.name+': nonfinite pose '+clip)
            if len(set(motion))<2:issues.append(c.name+': static animation '+clip)
            if clip!='Spawn' and worst<-.08:issues.append(c.name+': ground penetration '+clip+' '+str(worst))
            clips.append({'name':clip,'duration':round((end-start)/30,5),'loop':clip in ('Idle','Walk','Run'),'loop_error':loop_error,'min_z':round(worst,5),'signature':signature})
        reset_idle(c)
        evaluated=c.mesh.evaluated_get(bpy.context.evaluated_depsgraph_get());me=evaluated.to_mesh();mins=[min(v.co[i] for v in me.vertices) for i in range(3)];maxs=[max(v.co[i] for v in me.vertices) for i in range(3)];evaluated.to_mesh_clear()
        triangles=sum(len(p.vertices)-2 for p in c.mesh.data.polygons)
        rows.append({'id':c.name,'family':c.family,'vertices':len(c.mesh.data.vertices),'triangles':triangles,'bones':len(c.rig.data.bones),'size':[round(b-a,4) for a,b in zip(mins,maxs)],'clips':clips})
    report={'model_count':len(MODELS),'action_count':sum(len(c.actions) for c in MODELS),'total_triangles':sum(r['triangles'] for r in rows),'issues':issues,'models':rows}
    with open(os.path.join(OUT,'validation.json'),'w') as f:json.dump(report,f,indent=2)
    palette=[{'name':'GM_'+key,'r':col[0],'g':col[1],'b':col[2],'emission':glow} for key,(col,glow) in PALETTE.items()]
    with open(os.path.join(OUT,'manifest.json'),'w') as f:json.dump({'models':rows,'materials':palette},f,indent=2)
    print('VALIDATION:',len(MODELS),'models;',report['action_count'],'actions;',report['total_triangles'],'triangles; issues:',issues)
    return report

def export_creature(c):
    bpy.context.window.scene=c.scene;reset_idle(c)
    for o in c.scene.objects:o.select_set(False)
    c.rig.select_set(True);c.mesh.select_set(True);bpy.context.view_layer.objects.active=c.rig
    for t in c.rig.animation_data.nla_tracks:t.mute=False
    props=bpy.ops.export_scene.fbx.get_rna_type().properties
    def ex(prop,value):return next(i.identifier for i in props[prop].enum_items if i.identifier==value)
    try:
        bpy.ops.export_scene.fbx(filepath=os.path.join(FBX,c.name+'.fbx'),use_selection=True,
            object_types={ex('object_types','ARMATURE'),ex('object_types','MESH')},
            axis_forward=ex('axis_forward','-Z'),axis_up=ex('axis_up','Y'),global_scale=1.,apply_unit_scale=True,
            apply_scale_options=ex('apply_scale_options','FBX_SCALE_UNITS'),use_space_transform=True,
            add_leaf_bones=False,use_armature_deform_only=True,armature_nodetype=ex('armature_nodetype','NULL'),
            bake_anim=True,bake_anim_use_all_bones=True,bake_anim_use_nla_strips=True,bake_anim_use_all_actions=False,
            bake_anim_force_startend_keying=True,bake_anim_step=1.,bake_anim_simplify_factor=.10,
            path_mode=ex('path_mode','AUTO'),mesh_smooth_type=ex('mesh_smooth_type','FACE'))
    finally:
        for t in c.rig.animation_data.nla_tracks:t.mute=True
        reset_idle(c)
    print('EXPORTED',c.name,os.path.getsize(os.path.join(FBX,c.name+'.fbx')))

def gallery():
    scene=bpy.data.scenes['00_PACK_GALLERY'];bpy.context.window.scene=scene
    for c in MODELS:reset_idle(c)
    for o in list(scene.objects):bpy.data.objects.remove(o,do_unlink=True)
    for i,c in enumerate(MODELS):
        instance=bpy.data.objects.new(c.name+'_DISPLAY',None);scene.collection.objects.link(instance)
        instance.instance_type=enum_value(instance,'instance_type','COLLECTION');instance.instance_collection=c.collection;instance.location=((i%4)*9,(i//4)*10,0)
        text=bpy.data.curves.new(c.name+'_Label','FONT');text.body=f'{i:02d}  '+NAMES[i].replace('_',' ');text.size=.48;text.align_x=enum_value(text,'align_x','CENTER')
        label=bpy.data.objects.new(c.name+'_LABEL',text);scene.collection.objects.link(label);label.location=((i%4)*9,(i//4)*10-5.2,.025)
    scene.frame_start=1;scene.frame_end=90;scene.render.fps=30
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            region=area.spaces.active.region_3d;region.view_location=(13.5,9.5,1);region.view_distance=38;region.view_rotation=Euler((math.radians(58),0,math.radians(25))).to_quaternion()
            area.spaces.active.shading.type=enum_value(area.spaces.active.shading,'type','MATERIAL')
    note=bpy.data.texts.get('README - Giant Monsters') or bpy.data.texts.new('README - Giant Monsters');note.clear()
    note.write('GIANT MONSTERS: 12 original cubic creatures, 108 actions.\n\nChoose a numbered creature scene in the Scene selector to edit it at the origin.\nSelect its Rig and use the Action Editor to choose Idle, Walk, Run, Attack, Skill, Roar, Hit, Death or Spawn.\nThe 9 muted NLA tracks preserve these actions; the active Action is shown in the viewport.\nIdle/Walk/Run have seamless endpoint poses and Cycles modifiers.\nAll meshes use one rigid bone influence per vertex. Root stays in place.\nUnity FBX exports contain 9 separate animation takes each.\nNo gameplay scripts, audio, VFX particles or textures are required.\n')
    print('Gallery ready. Individual scenes remain editable.')
