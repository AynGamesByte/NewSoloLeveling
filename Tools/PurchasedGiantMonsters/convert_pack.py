"""Convert the purchased animated GLBs using Blender's native import/export.
The downloaded pack is read only. No geometry, rig or motion is authored here.
Run: blender --background --factory-startup --python convert_pack.py
"""
import bpy
import hashlib
import json
import math
import pathlib
import shutil
import struct
import xml.etree.ElementTree as ET
import numpy as np
from mathutils import Matrix, Vector, Quaternion

PROJECT = pathlib.Path(__file__).resolve().parents[2]
SOURCE = pathlib.Path(r'C:\Users\user\Downloads\Giant_Monsters_Pack_V1\Giant Monsters Pack V1')
WORK = PROJECT / 'Tools/PurchasedGiantMonsters'
ART = PROJECT / 'Assets/Game/Art/Monsters/GiantMonstersPackV1'
CLIPS = ['Idle', 'Walk', 'Run', 'Attack', 'Skill', 'Roar', 'Hit', 'Death', 'Spawn']
ORDER = ['GiantSpider', 'Broodmother', 'GiantScorpion', 'MantisStalker',
         'DireWolf', 'Hellhound', 'Basilisk', 'DreadBear', 'KingCobra',
         'GiantCentipede', 'Sandworm', 'AbyssSerpent']
for d in [WORK/'Source/GLB_Animated', WORK/'ConvertedBlender', ART/'Models', ART/'Textures', ART/'Icons']:
    d.mkdir(parents=True, exist_ok=True)
for f in ['README.md', 'MANIFEST.csv', 'SUPPORT_AND_REFUND.txt']:
    shutil.copy2(SOURCE/f, WORK/'Source'/f)

def read_glb(path):
    raw = path.read_bytes()
    size, kind = struct.unpack_from('<II', raw, 12)
    assert kind == 0x4e4f534a
    gltf = json.loads(raw[20:20+size])
    return raw, gltf, raw[28+size:]

def source_samples(gltf, binary, clips):
    """Evaluate the delivered glTF itself, independently from Blender and FBX."""
    component = {5126: '<f4', 5123: '<u2', 5125: '<u4', 5121: 'u1'}
    sizes = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}
    def accessor(index):
        a = gltf['accessors'][index]; v = gltf['bufferViews'][a['bufferView']]
        dtype = np.dtype(component[a['componentType']]); count = sizes[a['type']]
        offset = v.get('byteOffset', 0)+a.get('byteOffset', 0)
        return np.ndarray((a['count'], count), dtype=dtype, buffer=binary, offset=offset,
                          strides=(v.get('byteStride', count*dtype.itemsize), dtype.itemsize)).copy()
    parents = {}
    for i, node in enumerate(gltf['nodes']):
        for child in node.get('children', []): parents[child] = i
    result = []
    for clip in clips:
        animation = next(a for a in gltf['animations'] if a['name']==clip['name'])
        for fraction in [0., .35, .7, 1.]:
            time = clip['duration']*fraction
            props = [{'translation': n.get('translation', [0,0,0]), 'rotation': n.get('rotation', [0,0,0,1]),
                      'scale': n.get('scale', [1,1,1])} for n in gltf['nodes']]
            for channel in animation['channels']:
                sampler = animation['samplers'][channel['sampler']]
                assert sampler.get('interpolation', 'LINEAR') == 'LINEAR'
                times = accessor(sampler['input'])[:,0]; values = accessor(sampler['output'])
                hi = min(int(np.searchsorted(times, time, side='right')), len(times)-1)
                lo = max(0, hi-1)
                alpha = min(1., max(0., (time-float(times[lo]))/max(1e-10, float(times[hi]-times[lo]))))
                path = channel['target']['path']
                if path == 'rotation':
                    a, b = values[lo], values[hi]
                    q = Quaternion((a[3], *a[:3])).slerp(Quaternion((b[3], *b[:3])), alpha)
                    value = [q.x, q.y, q.z, q.w]
                else: value = values[lo]*(1-alpha)+values[hi]*alpha
                props[channel['target']['node']][path] = value
            worlds = {}
            def world(i):
                if i not in worlds:
                    p = props[i]; q = p['rotation']
                    matrix = Matrix.LocRotScale(Vector(p['translation']), Quaternion((q[3], *q[:3])), Vector(p['scale']))
                    worlds[i] = world(parents[i]) @ matrix if i in parents else matrix
                return worlds[i]
            bones = []
            for i in gltf['skins'][0]['joints']:
                v = world(i).translation
                bones.append({'name': gltf['nodes'][i]['name'], 'position': [v.x, v.y, -v.z]})
            result.append({'clip': clip['name'], 'fraction': fraction, 'bones': bones})
    return result

report = {'source': str(SOURCE), 'conversion': 'Blender native glTF to FBX, 60 fps, no geometry or animation edits',
          'models': [], 'issues': []}
for ident in ORDER:
    source = SOURCE/'GLB_Animated'/(ident+'_Animated.glb')
    raw, gltf, binary = read_glb(source)
    shutil.copy2(source, WORK/'Source/GLB_Animated'/source.name)
    shutil.copy2(SOURCE/'Icons'/(ident+'_Icon.png'), ART/'Icons'/(ident+'_Icon.png'))
    image = gltf['images'][0]
    view = gltf['bufferViews'][image['bufferView']]
    texpath = ART/'Textures'/(ident+'_Albedo.png')
    offset = view.get('byteOffset', 0)
    texpath.write_bytes(binary[offset:offset+view['byteLength']])
    source_clips = []
    for name in CLIPS:
        anim = next(a for a in gltf['animations'] if a['name'] == name)
        duration = max(gltf['accessors'][s['input']]['max'][0] for s in anim['samplers'])
        xml = ET.parse(SOURCE/'Animations'/ident/(ident+'_'+name+'.rbxmx'))
        loop = xml.find("./Item/Properties/bool[@name='Loop']").text.lower() == 'true'
        source_clips.append({'name': name, 'duration': duration, 'loop': loop})

    # A clean file for each model also prevents foreign Actions being exported.
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = 60
    bpy.ops.import_scene.gltf(filepath=str(source))
    rig = next(o for o in scene.objects if o.type == 'ARMATURE')
    mesh = next(o for o in scene.objects if o.type == 'MESH' and any(m.type == 'ARMATURE' for m in o.modifiers))
    rig.name = ident+'_Rig'
    mesh.name = ident+'_Mesh'
    for obj in list(bpy.data.objects):
        if obj not in [rig, mesh]:
            bpy.data.objects.remove(obj, do_unlink=True)
    for mat in mesh.data.materials:
        mat.name = ident
        for node in mat.node_tree.nodes:
            if node.type == 'TEX_IMAGE':
                node.image.filepath = str(texpath)
                node.image.name = ident+'_Albedo'
    ad = rig.animation_data
    ad.action = None
    for track in ad.nla_tracks:
        track.mute = True
    for bone in rig.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
    # glTF omits constant channels. FBX takes must explicitly restore these channels
    # so a preceding action cannot leak its body translation or jaw pose into another.
    for clip in source_clips:
        action = bpy.data.actions[clip['name']]
        export_end = math.ceil(clip['duration']*60-1e-5)
        slot = action.slots[0]
        bag = action.layers[0].strips[0].channelbag(slot)
        existing = {(fc.data_path, fc.array_index) for fc in bag.fcurves}
        for bone in rig.pose.bones:
            for prop, default in [('location', (0.,0.,0.)), ('rotation_quaternion', (1.,0.,0.,0.)), ('scale', (1.,1.,1.))]:
                path = bone.path_from_id(prop)
                for index, value in enumerate(default):
                    if (path,index) not in existing:
                        fc = bag.fcurves.new(path, index=index)
                        fc.keyframe_points.insert(0., value)
                        fc.keyframe_points.insert(clip['duration']*60, value)
        # Native FBX samples integer frames. Add the original terminal value at
        # the next frame, rather than dropping the last pose or wrapping a strip.
        for fc in bag.fcurves:
            value = fc.evaluate(clip['duration']*60)
            point = fc.keyframe_points.insert(export_end, value)
            point.interpolation = 'LINEAR'
        for track in ad.nla_tracks:
            for strip in track.strips:
                if strip.action == action:
                    strip.action_frame_start = 0
                    strip.action_frame_end = export_end
                    strip.frame_start = 0
                    strip.frame_end = export_end
                    strip.scale = 1
                    strip.repeat = 1
    scene.frame_set(0)
    bpy.context.view_layer.update()
    rest_vertices = [mesh.matrix_world @ v.co for v in mesh.data.vertices]
    mn = [min(v[i] for v in rest_vertices) for i in range(3)]
    mx = [max(v[i] for v in rest_vertices) for i in range(3)]
    assert len(bpy.data.actions) == 9, (ident, len(bpy.data.actions))
    assert all(v.groups for v in mesh.data.vertices), 'Unweighted source mesh'
    record = {'id': ident, 'source_sha256': hashlib.sha256(raw).hexdigest(),
              'vertices': len(mesh.data.vertices), 'triangles': sum(len(p.vertices)-2 for p in mesh.data.polygons),
              'bones': len(rig.data.bones), 'size': [mx[i]-mn[i] for i in range(3)],
              'clips': source_clips, 'samples': source_samples(gltf, binary, source_clips)}
    for bone in rig.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = rig
    for track in ad.nla_tracks:
        track.mute = False
    scene.frame_set(0)
    bpy.context.view_layer.update()
    fbxpath = ART/'Models'/(ident+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(fbxpath), use_selection=True,
        object_types={'ARMATURE', 'MESH'}, global_scale=1.0, apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
        use_mesh_modifiers=True, mesh_smooth_type='OFF', use_triangles=True,
        add_leaf_bones=False, use_armature_deform_only=False, primary_bone_axis='Y',
        secondary_bone_axis='X', bake_anim=True, bake_anim_use_nla_strips=True,
        bake_anim_use_all_actions=False, bake_anim_use_all_bones=True,
        bake_anim_force_startend_keying=True, bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0, path_mode='RELATIVE', embed_textures=False)
    for track in ad.nla_tracks:
        track.mute = True
    ad.action = bpy.data.actions['Idle']
    ad.action_slot = ad.action.slots[0]
    scene.frame_start = 0
    scene.frame_end = math.ceil(next(c['duration'] for c in source_clips if c['name']=='Idle')*60)
    scene.frame_set(0)
    scene.name = ident
    bpy.ops.wm.save_as_mainfile(filepath=str(WORK/'ConvertedBlender'/(ident+'.blend')))
    report['models'].append(record)
    (WORK/'manifest.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    print('CONVERTED', ident, record['vertices'], record['bones'], [c['name'] for c in source_clips], flush=True)
print('CONVERSION COMPLETE', len(report['models']), 'models', flush=True)
