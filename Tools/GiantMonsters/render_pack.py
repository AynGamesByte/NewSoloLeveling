"""Render presentation images from the real rigs, in a background Blender process."""
import bpy, os, math, re, json
from mathutils import Vector

OUT=r'C:\Users\user\NewSoloLeveling\Tools\GiantMonsters'
REVIEW=os.path.join(OUT,'Review')

def pick(owner,prop,text):
    values=[i.identifier for i in owner.bl_rna.properties[prop].enum_items]
    found=next((v for v in values if text in v),None)
    if found:return found
    try:setattr(owner,prop,'__GM_ENUM_DISCOVERY__')
    except (TypeError,ValueError) as ex:
        values=re.findall(r"['\"]([^'\"]+)['\"]",str(ex));found=next((v for v in values if text in v),None)
    if not found:raise RuntimeError('Cannot discover '+prop+' '+text)
    return found

def configure(scene):
    scene.render.engine=pick(scene.render,'engine','WORKBENCH')
    sh=scene.display.shading;sh.light=pick(sh,'light','STUDIO');sh.color_type=pick(sh,'color_type','MATERIAL')
    sh.show_shadows=True;sh.show_cavity=True;sh.cavity_type=pick(sh,'cavity_type','BOTH')
    sh.curvature_ridge_factor=1.15;sh.curvature_valley_factor=.75;sh.show_specular_highlight=False
    sh.background_type=pick(sh,'background_type','WORLD')
    world=scene.world or bpy.data.worlds.new(scene.name+'_World');scene.world=world;world.color=(.67,.71,.77)
    scene.render.resolution_x=640;scene.render.resolution_y=500;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format=pick(scene.render.image_settings,'file_format','PNG')
    scene.render.image_settings.color_mode=pick(scene.render.image_settings,'color_mode','RGBA');scene.render.film_transparent=False
    try:scene.display.render_aa=pick(scene.display,'render_aa','32')
    except RuntimeError:pass
    try:scene.view_settings.view_transform=pick(scene.view_settings,'view_transform','Standard')
    except RuntimeError:pass

def floor(scene):
    existing=scene.objects.get('_PREVIEW_GROUND')
    if existing:return existing
    me=bpy.data.meshes.new('_PREVIEW_GROUND_Mesh');me.from_pydata([(-60,-60,-.025),(60,-60,-.025),(60,60,-.025),(-60,60,-.025)],[],[(0,1,2,3)]);me.update()
    o=bpy.data.objects.new('_PREVIEW_GROUND',me);scene.collection.objects.link(o)
    mat=bpy.data.materials.get('_PREVIEW_FLOOR') or bpy.data.materials.new('_PREVIEW_FLOOR');mat.diffuse_color=(.67,.71,.77,1);me.materials.append(mat);return o

def camera(scene,points,direction=(7,-10,7)):
    obj=scene.objects.get('_PREVIEW_CAMERA')
    if not obj:obj=bpy.data.objects.new('_PREVIEW_CAMERA',bpy.data.cameras.new('_PREVIEW_CAMERA'));scene.collection.objects.link(obj)
    scene.camera=obj;data=obj.data;data.type=pick(data,'type','ORTHO');data.clip_start=.01;data.clip_end=500
    low=Vector(tuple(min(v[i] for v in points) for i in range(3)));high=Vector(tuple(max(v[i] for v in points) for i in range(3)))
    centre=(low+high)*.5;eye=Vector(direction).normalized();q=(-eye).to_track_quat('-Z','Y')
    obj.location=centre+eye*30;obj.rotation_euler=q.to_euler();right=q@Vector((1,0,0));up=q@Vector((0,1,0))
    width=max(v.dot(right) for v in points)-min(v.dot(right) for v in points);height=max(v.dot(up) for v in points)-min(v.dot(up) for v in points)
    data.ortho_scale=1;frame=data.view_frame(scene=scene);fw=max(v.x for v in frame)-min(v.x for v in frame);fh=max(v.y for v in frame)-min(v.y for v in frame)
    data.ortho_scale=max(width/fw,height/fh)*1.18
    return obj

def vertices(mesh):
    obj=mesh.evaluated_get(bpy.context.evaluated_depsgraph_get());me=obj.to_mesh();v=[obj.matrix_world@p.co for p in me.vertices];obj.to_mesh_clear();return v

def render_all():
    os.makedirs(REVIEW,exist_ok=True)
    scenes=sorted([s for s in bpy.data.scenes if s.get('gm_type')],key=lambda s:s.name)
    for scene in scenes:
        bpy.context.window.scene=scene;rig=next(o for o in scene.objects if o.type=='ARMATURE');mesh=next(o for o in scene.objects if o.type=='MESH')
        action=bpy.data.actions[scene.name+'__Idle'];rig.animation_data.action=action;rig.animation_data.action_slot=action.slots[0];scene.frame_set(1)
        configure(scene);floor(scene);camera(scene,vertices(mesh))
        scene.render.filepath=os.path.join(REVIEW,scene.name+'.png');bpy.ops.render.render(write_still=True,scene=scene.name)
        print('RENDERED',scene.name,flush=True)
    # A compact animated proof: six representative clips, sampled from their actual actions.
    samples=[('00_Giant_Spider','Walk'),('03_Mantis_Stalker','Skill'),('04_Dire_Wolf','Run'),('07_Dread_Bear','Attack'),('08_King_Cobra','Roar'),('11_Abyss_Serpent','Skill')]
    for sid,clip in samples:
        scene=bpy.data.scenes[sid];bpy.context.window.scene=scene;rig=next(o for o in scene.objects if o.type=='ARMATURE');mesh=next(o for o in scene.objects if o.type=='MESH' and not o.name.startswith('_PREVIEW'))
        action=bpy.data.actions[sid+'__'+clip];rig.animation_data.action=action;rig.animation_data.action_slot=action.slots[0]
        all_points=[]
        frames=[round(action.frame_range[0]+(action.frame_range[1]-action.frame_range[0])*i/15) for i in range(16)]
        for frame in frames:scene.frame_set(frame);all_points.extend(vertices(mesh))
        scene.render.resolution_x=400;scene.render.resolution_y=320;camera(scene,all_points)
        for i,frame in enumerate(frames):
            scene.frame_set(frame);scene.render.filepath=os.path.join(REVIEW,f'{sid}__{clip}_{i:02d}.png');bpy.ops.render.render(write_still=True,scene=sid)
        print('ANIMATION_PREVIEW',sid,clip,flush=True)
    print('ALL_RENDERS_COMPLETE',flush=True)

if __name__=='__main__':render_all()
