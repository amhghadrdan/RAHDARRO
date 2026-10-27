"""Blender: render supplied ZIP-textured models as UI icons; author a small bomb model."""
import bpy,math,json
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[1]; ART=ROOT/'Assets/EscapeWay/Art'

def clear():
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)

def material(name):
    m=bpy.data.materials.new(name); m.use_nodes=True; n=m.node_tree.nodes; l=m.node_tree.links; bs=n.get('Principled BSDF')
    def image(suffix,linear=False):
        p=ART/'Textures'/f'{name}_{suffix}.png'
        if not p.exists(): return None
        t=n.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(str(p)); t.image.colorspace_settings.name='Non-Color' if linear else 'sRGB'; return t
    t=image('BaseColor')
    if t:l.new(t.outputs['Color'],bs.inputs['Base Color'])
    t=image('Normal',True)
    if t:
        nm=n.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value=.6; l.new(t.outputs['Color'],nm.inputs['Color']); l.new(nm.outputs['Normal'],bs.inputs['Normal'])
    t=image('MetallicSmoothness',True)
    if t:
        sep=n.new('ShaderNodeSeparateColor'); l.new(t.outputs['Color'],sep.inputs['Color']); l.new(sep.outputs['Red'],bs.inputs['Metallic'])
        sub=n.new('ShaderNodeMath'); sub.operation='SUBTRACT'; sub.inputs[0].default_value=1; l.new(t.outputs['Alpha'],sub.inputs[1]); l.new(sub.outputs[0],bs.inputs['Roughness'])
    return m

def imported(name):
    bpy.ops.import_scene.fbx(filepath=str(ART/'Models'/f'{name}.fbx'))
    objs=[o for o in bpy.context.scene.objects if o.type=='MESH']
    m=material(name)
    for o in objs: o.data.materials.clear(); o.data.materials.append(m)
    return objs

def bounds(objs):
    pts=[o.matrix_world@Vector(c) for o in objs for c in o.bound_box]
    return Vector([min(p[i] for p in pts) for i in range(3)]),Vector([max(p[i] for p in pts) for i in range(3)])

def render(objs,path):
    scene=bpy.context.scene; lo,hi=bounds(objs); center=(lo+hi)/2; size=max(hi-lo)
    c=bpy.data.objects.new('IconCamera',bpy.data.cameras.new('IconCamera')); scene.collection.objects.link(c)
    c.location=center+Vector((1.4,-4,1.6))*size; c.rotation_euler=(center-c.location).to_track_quat('-Z','Y').to_euler(); c.data.type='ORTHO'; c.data.ortho_scale=size*1.16; scene.camera=c
    for name,loc,power,color in [('Key',(2,-3,4),500,(1,.95,.88)),('Fill',(-3,-1,2),320,(.56,.80,1)),('Rim',(1,3,3),600,(.3,.75,1))]:
        a=bpy.data.objects.new(name,bpy.data.lights.new(name,'AREA')); scene.collection.objects.link(a); a.location=center+Vector(loc)*size; a.rotation_euler=(center-a.location).to_track_quat('-Z','Y').to_euler(); a.data.energy=power*size*size; a.data.shape='DISK'; a.data.size=3*size; a.data.color=color
    scene.render.engine='CYCLES'; scene.cycles.samples=24; scene.render.resolution_x=scene.render.resolution_y=512; scene.render.resolution_percentage=100
    scene.render.film_transparent=True; scene.world.color=(.2,.2,.2); scene.view_settings.view_transform='Standard'
    scene.render.image_settings.file_format='PNG'; scene.render.filepath=str(path); bpy.ops.render.render(write_still=True)

def simple(name,color,metal=.6,rough=.3,emission=0):
    m=bpy.data.materials.new(name); m.use_nodes=True; p=m.node_tree.nodes.get('Principled BSDF'); p.inputs['Base Color'].default_value=(*color,1); p.inputs['Metallic'].default_value=metal; p.inputs['Roughness'].default_value=rough
    p.inputs['Emission Color'].default_value=(*color,1); p.inputs['Emission Strength'].default_value=emission
    return m

def bomb():
    objs=[]; dark=simple('Bomb_Metal',(.04,.07,.11)); gold=simple('Bomb_Brass',(.85,.42,.08)); ember=simple('Bomb_FuseGlow',(1,.20,.015),.1,.4,3)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12,radius=.42,location=(0,0,.44)); body=bpy.context.object; body.name='BombBody'; body.data.materials.append(dark); objs.append(body)
    for z,r in [(.44,.423),(.76,.20)]:
        bpy.ops.mesh.primitive_torus_add(major_segments=24,minor_segments=6,location=(0,0,z),major_radius=r,minor_radius=.026); o=bpy.context.object; o.data.materials.append(gold); objs.append(o)
    bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=.065,depth=.16,location=(0,0,.90)); o=bpy.context.object; o.data.materials.append(gold); objs.append(o)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=6,radius=.055,location=(0,0,1.01)); o=bpy.context.object; o.data.materials.append(ember); objs.append(o)
    for o in objs:
        for f in o.data.polygons:f.use_smooth=True
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=body
    bpy.ops.export_scene.fbx(filepath=str(ART/'Models/Bomb_Arcade.fbx'),use_selection=True,object_types={'MESH'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
    render(objs,ART/'UI/Icon_Bomb.png')
    triangles=sum(sum(len(f.vertices)-2 for f in o.data.polygons) for o in objs)
    (ROOT/'Documentation/Presentation/BombModel.json').write_text(json.dumps({'triangles':triangles,'source':'original Blender-authored mesh for approved concept','materials':['dark metal','brass','orange fuse']},indent=2))

for name in ['Character_Engineer','Character_Warrior','Character_Wizard','Character_King']:
    clear(); objs=imported(name); render(objs,ART/'UI'/f'{name}_Portrait.png')
clear(); objs=imported('Character_Engineer'); render(objs,ART/'UI/Icon_Move.png')
clear(); objs=imported('Wall_Neon_A'); render(objs,ART/'UI/Icon_Wall.png')
clear(); bomb()
print('ESCAPE_PRESENTATION_ART_DONE')
