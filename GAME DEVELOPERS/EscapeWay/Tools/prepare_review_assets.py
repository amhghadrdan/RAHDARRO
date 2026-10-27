"""Blender 5.1: preserve supplied art, build the shared v0.4 review/game assets.

Run: blender -b --disable-autoexec --python Tools/prepare_review_assets.py
No source file is overwritten. Runtime art has explicit ground pivots and dimensions.
"""
import bpy,bmesh,math,json,hashlib,shutil
from pathlib import Path
from mathutils import Vector,Quaternion,Matrix

ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'SourceAssets/HelpAssets'
OUT=ROOT/'Assets/EscapeWay/Art/V04'
DOC=ROOT/'Documentation/V04Review'
for folder in [OUT/'Models',OUT/'Textures',DOC]:folder.mkdir(parents=True,exist_ok=True)
if not SOURCE.exists():shutil.copytree(ROOT/'help-asswt',SOURCE)
inventory=[{'path':str(p.relative_to(SOURCE)),'bytes':p.stat().st_size,'sha256':hashlib.sha256(p.read_bytes()).hexdigest()} for p in sorted(SOURCE.rglob('*')) if p.is_file()]
(DOC/'SourceInventory.json').write_text(json.dumps(inventory,indent=2))
records=[]; material_specs={}

def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.preferences.addon_enable(module='cycles')

def import_fbx(path):
    # Supplied FBXs also contain studio lights. Only meshes are exported;
    # bypass their obsolete Cycles properties in the 5.1 light converter.
    from io_scene_fbx import import_fbx as reader
    reader.blen_read_light=lambda *args:bpy.data.lights.new('UnusedSourceLight','POINT')
    bpy.ops.import_scene.fbx(filepath=str(path))

def material(name,color,metal=.5,rough=.3,glow=0):
    m=bpy.data.materials.get(name) or bpy.data.materials.new(name);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1)
    p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=rough
    p.inputs['Emission Color'].default_value=(*color,1);p.inputs['Emission Strength'].default_value=glow
    material_specs[name]={'color':list(color),'metallic':metal,'smoothness':1-rough,'emission':glow}
    return m

def palette():
    return {key:material('V04_'+key,*args) for key,args in {
        'Navy':((.035,.075,.14),.7,.30),'Steel':((.24,.37,.52),.7,.29),
        'Tile':((.13,.25,.40),.30,.45),'TileAlt':((.18,.32,.48),.30,.42),
        'Gold':((.82,.48,.12),.8,.23),'Cyan':((.06,.65,1),.35,.22,1.3),
        'Amber':((1,.49,.08),.35,.2,1.0),'Iron':((.07,.11,.17),.85,.32),
        'Brick':((.53,.15,.06),.12,.65),'Violet':((.35,.08,.70),.45,.23),
        'MagicGlow':((.62,.13,1),.3,.18,1.5),'Crystal':((.12,.65,.88),.6,.12),
        'Green':((.07,.38,.14),.25,.38),'LeafGlow':((.32,.85,.12),.2,.3,.5),
        'Fuse':((.55,.30,.10),.1,.65),'Ember':((1,.16,.015),.1,.3,2.0)
    }.items()}

def cube(name,loc,size,mat,bevel=.02):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=name;o.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(mat)
    if bevel:
        mod=o.modifiers.new('RoundedMachinedEdges','BEVEL');mod.width=bevel;mod.segments=2
        bpy.ops.object.modifier_apply(modifier=mod.name)
        mod=o.modifiers.new('WeightedNormals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
    return o

def bounds(objects):
    bpy.context.view_layer.update();pts=[o.matrix_world@Vector(v) for o in objects for v in o.bound_box]
    return Vector([min(v[i] for v in pts) for i in range(3)]),Vector([max(v[i] for v in pts) for i in range(3)])

def meshes():return [o for o in bpy.context.scene.objects if o.type=='MESH']

def freeze(objects):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)

def normalize(objects,size,uniform=False):
    lo,hi=bounds(objects);s=hi-lo
    scale=Vector([size[i]/max(.001,s[i]) for i in range(3)])
    if uniform:scale=Vector([min(scale)]*3)
    center=Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z))
    for o in objects:
        o.matrix_world=Matrix.Diagonal((*scale,1))@Matrix.Translation(-center)@o.matrix_world
    freeze(objects)

def export(name,objects=None,animated=False):
    objects=objects or meshes();bpy.ops.object.select_all(action='DESELECT')
    for o in objects:o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.export_scene.fbx(filepath=str(OUT/'Models'/f'{name}.fbx'),use_selection=True,
        object_types={'MESH','ARMATURE'} if animated else {'MESH'},add_leaf_bones=False,
        bake_anim=animated,bake_anim_use_all_actions=animated,bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=0,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True)
    ms=[o for o in objects if o.type=='MESH'];lo,hi=bounds(ms)
    records.append({'asset':name,'triangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in ms),
        'dimensions_blender_xyz':[round(v,4) for v in hi-lo],'materials':sorted({m.name for o in ms for m in o.data.materials if m}),
        'bones':sum(len(o.data.bones) for o in objects if o.type=='ARMATURE'),'animated':animated})

def recover_materials():
    # Read the packed images with a compatible Blender, never overwrite libraries.
    libraries={'Gold':'polished-deep-go','Steel':'brushed-tin','Iron':'steel-dark-used','Bronze':'hammered-antique','Crystal':'hammered-platinu'}
    recovered=[]
    for target,prefix in libraries.items():
        source=next((SOURCE/'assets/materials').glob(prefix+'*/*.blend'))
        bpy.ops.wm.open_mainfile(filepath=str(source),load_ui=False,use_scripts=False)
        for im in list(bpy.data.images):
            if im.source!='FILE':continue
            if im.packed_file:
                _=im.pixels[0] # Packed image buffers are loaded lazily in Blender 5.1.
            if not im.has_data:continue
            lower=im.name.lower();role=next((s for s in ['BaseColor','Metallic','Normal','Roughness'] if s.lower() in lower),None)
            if not role:continue
            copy=im.copy();copy.scale(1024,1024);copy.filepath_raw=str(OUT/'Textures'/f'V04_{target}_{role}.png');copy.file_format='PNG';copy.save()
            recovered.append({'library':str(source.relative_to(SOURCE)),'image':im.name,'runtime':Path(copy.filepath_raw).name,'packed':bool(im.packed_file)})
    (DOC/'RecoveredMaterials.json').write_text(json.dumps(recovered,indent=2))

def arena():
    clear();p=palette()
    cube('ThickArenaBody',(0,0,-.55),(10.45,10.45,1.20),p['Navy'],.12)
    cube('LowerBrassPlinth',(0,0,-1.12),(10.55,10.55,.12),p['Gold'],.06)
    cube('GridUnderlay',(0,0,-.035),(9.35,9.35,.12),p['Iron'],.04)
    for y in range(9):
        for x in range(9):
            cube(f'Cell_{x}_{y}',(x-4,y-4,.075),(.945,.945,.15),p['Tile' if (x+y)%2 else 'TileAlt'],.035)
    for i in range(10):
        v=i-4.5
        for side in [-1,1]:
            cube('SidePanel',(v,side*5.19,-.55),(.87,.08,.78),p['Steel'],.025)
            cube('SideWindow',(v,side*5.24,-.53),(.34,.025,.14),p['Cyan'],.01)
            cube('SidePanel',(side*5.19,v,-.55),(.08,.87,.78),p['Steel'],.025)
            cube('SideWindow',(side*5.24,v,-.53),(.025,.34,.14),p['Cyan'],.01)
    for i in range(10):
        v=i-4.5
        for side in [-1,1]:
            cube('RimSegment',(v,side*4.92,.095),(.96,.38,.30),p['Steel'],.045)
            cube('RimSegment',(side*4.92,v,.095),(.38,.96,.30),p['Steel'],.045)
    for side in [-1,1]:
        cube('GoldRim',(0,side*4.68,.115),(9.55,.045,.055),p['Amber'],.015)
        cube('GoldRim',(side*4.68,0,.115),(.045,9.55,.055),p['Amber'],.015)
        cube('CyanRail',(0,side*5.12,.20),(10.2,.035,.025),p['Cyan'],.009)
        cube('CyanRail',(side*5.12,0,.20),(.035,10.2,.025),p['Cyan'],.009)
    # Combine by material for mobile draw calls; all 81 physical top tiles remain.
    for mat in list(bpy.data.materials):
        selected=[o for o in meshes() if o.data.materials and o.data.materials[0]==mat]
        if not selected:continue
        bpy.ops.object.select_all(action='DESELECT')
        for o in selected:o.select_set(True)
        bpy.context.view_layer.objects.active=selected[0];bpy.ops.object.join();bpy.context.object.name='Arena_'+mat.name
    export('Arena_V04')

def equipment():
    bombs={'Standard':'bomb.fbx','Brick':'ajoribombblend.fbx','Plant':'flowerbomb.fbx','Magic':'magic bomb.fbx','Golden':'golden bomb .fbx','Piercing':'kheibarshekan.fbx'}
    for kind,filename in bombs.items():
        clear();import_fbx(SOURCE/'bomb'/filename);objects=meshes();p=palette()
        normalize(objects,(.8,.8,.9),True)
        for o in objects:
            key='Iron'
            if o.name.startswith('Sphere'):key={'Brick':'Brick','Plant':'Green','Magic':'Violet','Golden':'Gold','Piercing':'Iron'}.get(kind,'Iron')
            elif o.name.startswith('Icosphere'):key='Crystal'
            elif o.name.startswith('Cone'):key='Steel'
            elif 'Surf' in o.name:key='MagicGlow' if kind=='Magic' and '.00' in o.name else 'LeafGlow' if kind=='Plant' and '.00' in o.name else 'Fuse'
            elif 'Object' in o.name:key='Green'
            else:key='Gold'
            o.data.materials.clear();o.data.materials.append(p[key])
            bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00003);bm.to_mesh(o.data);bm.free()
            for f in o.data.polygons:f.use_smooth=True
            o.data.normals_split_custom_set([(0,0,0)]*len(o.data.loops))
            if o.name.startswith('Sphere'):
                points=[v.co for v in o.data.vertices];low=Vector([min(v[i] for v in points) for i in range(3)]);high=Vector([max(v[i] for v in points) for i in range(3)]);center=(low+high)/2;radius=(high-low)/2
                normals=[Vector([(v.co[i]-center[i])/max(.00001,radius[i]*radius[i]) for i in range(3)]).normalized() for v in o.data.vertices]
                o.data.normals_split_custom_set_from_vertices(normals)
            o.data.update()
        # A physical glowing fuse tip is shared by all six models.
        lo,hi=bounds(objects);tips=[o.matrix_world@v.co for o in objects for v in o.data.vertices if (o.matrix_world@v.co).z>hi.z-.015]
        tip=sum(tips,Vector())/len(tips);tip.z=hi.z+.008
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=6,radius=.026,location=tip)
        bpy.context.object.data.materials.append(p['Ember'])
        export('Bomb_'+kind)
    walls={'Standard':'normal wall.fbx','Iron':'iron wallfbx.fbx','Magic':'magic wall.fbx','Diamond':'diamond wall.blend'}
    for kind,filename in walls.items():
        clear()
        if filename.endswith('.blend'):
            bpy.ops.wm.open_mainfile(filepath=str(SOURCE/'wall'/filename),load_ui=False,use_scripts=False)
            if bpy.context.object is not None and bpy.context.object.mode!='OBJECT':bpy.ops.object.mode_set(mode='OBJECT')
        else:import_fbx(SOURCE/'wall'/filename)
        objects=meshes();p=palette()
        for o in objects:o.hide_set(False);o.hide_viewport=False
        # Source long axis is Y. Canonical wall length is X, height is Z.
        for o in objects:o.matrix_world=Matrix.Rotation(math.pi/2,4,'Z')@o.matrix_world
        normalize(objects,(1.65,.19,.69))
        for o in objects:
            o.data.materials.clear();o.data.materials.append(p[{'Standard':'Steel','Iron':'Iron','Magic':'Violet','Diamond':'Crystal'}[kind]])
            tris=sum(len(f.vertices)-2 for f in o.data.polygons)
            if tris>1500:
                dec=o.modifiers.new('MobileBudget','DECIMATE');dec.ratio=min(1,4500/max(1,sum(sum(len(f.vertices)-2 for f in q.data.polygons) for q in objects)));bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=dec.name)
        # Solid back/body gives the supplied sculpture depth and complete side faces.
        if kind in ['Standard','Magic']:cube('StructuralBody',(0,0,.40),(1.78,.16,.71),p['Violet' if kind=='Magic' else 'Tile'],.025)
        # Move source detail to the front of the body and keep a matching back face.
        for o in objects:
            o.location.y+=.045
        if kind=='Magic':
            for y in [-.151,.151]:
                for i in range(5):
                    gem=cube('MagicRune',((i-2)*.23,y,.42),(.075,.018,.075),p['MagicGlow'],.005)
                    gem.rotation_euler.y=math.pi/4
        cube('Foot',(0,0,.055),(1.90,.32,.11),p['Gold'],.025)
        cube('Top',(0,0,.795),(1.90,.32,.11),p['Steel'],.025)
        for side in [-1,1]:
            cube('EndPost',(side*.89,0,.425),(.12,.32,.78),p['Steel'],.025)
            cube('FrontTrim',(side*.81,-.153,.425),(.022,.014,.60),p['MagicGlow' if kind=='Magic' else 'Cyan'],.006)
            cube('BackTrim',(side*.81,.153,.425),(.022,.014,.60),p['MagicGlow' if kind=='Magic' else 'Cyan'],.006)
        for y in [-.153,.153]:cube('PowerRail',(0,y,.70),(1.60,.014,.027),p['Amber' if kind=='Standard' else 'MagicGlow' if kind=='Magic' else 'Cyan'],.006)
        export('Wall_'+kind)

def rig_character(role,body_fraction):
    clear();name='Character_'+role
    import_fbx(ROOT/'Assets/EscapeWay/Art/Models'/f'{name}.fbx');objects=meshes()
    normalize(objects,(1.10,1.10,1.50),True);lo,hi=bounds(objects);height=hi.z;body=height*body_fraction
    arm_data=bpy.data.armatures.new('EscapeWaySkeleton');arm=bpy.data.objects.new('Rig',arm_data);bpy.context.collection.objects.link(arm)
    bpy.context.view_layer.objects.active=arm;arm.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
    specs=[('Root',(0,0,0),(0,0,.12*body),None),('Hips',(0,0,.35*body),(0,0,.47*body),'Root'),('Chest',(0,0,.47*body),(0,0,.75*body),'Hips'),('Head',(0,0,.75*body),(0,0,height),'Chest')]
    for side,sign in [('L',1),('R',-1)]:
        specs += [(f'UpperArm_{side}',(sign*.18*body,0,.70*body),(sign*.39*body,0,.70*body),'Chest'),
                  (f'Forearm_{side}',(sign*.39*body,0,.70*body),(sign*.59*body,0,.70*body),f'UpperArm_{side}'),
                  (f'Thigh_{side}',(sign*.12*body,0,.36*body),(sign*.12*body,0,.19*body),'Hips'),
                  (f'Shin_{side}',(sign*.12*body,0,.19*body),(sign*.12*body,0,.045*body),f'Thigh_{side}'),
                  (f'Foot_{side}',(sign*.12*body,0,.045*body),(sign*.12*body,-.12*body,.03*body),f'Shin_{side}')]
    for key,head,tail,parent in specs:
        b=arm_data.edit_bones.new(key);b.head=head;b.tail=tail
        if parent:b.parent=arm_data.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    for o in objects:
        for group in list(o.vertex_groups):o.vertex_groups.remove(group)
        groups={key:o.vertex_groups.new(name=key) for key,*_ in specs}
        for v in o.data.vertices:
            x,y,z=v.co;side='L' if x>=0 else 'R';a=abs(x)/body;h=z/body
            if h>=.77:weights={'Head':1}
            elif a>.18 and h>.53:
                blend=max(0,min(1,(a-.34)/.12));arm_weight=max(0,min(1,(a-.18)/.14));arm_weight=arm_weight*arm_weight*(3-2*arm_weight)
                weights={'Chest':1-arm_weight,f'UpperArm_{side}':arm_weight*(1-blend),f'Forearm_{side}':arm_weight*blend}
            elif h<.35:
                if h<.09:weights={f'Foot_{side}':1}
                else:
                    blend=max(0,min(1,(h-.15)/.10));hip=max(0,min(1,(h-.28)/.07))
                    weights={f'Shin_{side}':(1-blend)*(1-hip),f'Thigh_{side}':blend*(1-hip),'Hips':hip}
            else:
                blend=max(0,min(1,(h-.36)/.25));weights={'Hips':1-blend,'Chest':blend}
            for key,value in weights.items():
                if value>0:groups[key].add([v.index],value,'REPLACE')
        o.parent=arm;mod=o.modifiers.new('RealSkeletalDeformation','ARMATURE');mod.object=arm
    arm.animation_data_create()
    def rotate(key,axis,angle):
        bone=arm.pose.bones[key];rest=bone.bone.matrix_local.to_quaternion()
        q=Quaternion(Vector(axis),math.radians(angle));bone.rotation_mode='QUATERNION';bone.rotation_quaternion=rest.inverted()@q@rest
    for clip in ['Idle','Walk','Interact','Throw','Win','Lose']:
        action=bpy.data.actions.new(name+'_'+clip);arm.animation_data.action=action
        for frame in range(0,25,2):
            t=frame/24;s=math.sin(t*math.tau)
            for b in arm.pose.bones:b.rotation_mode='QUATERNION';b.rotation_quaternion=Quaternion();b.location=(0,0,0)
            for side,sign in [('L',1),('R',-1)]:
                rotate('UpperArm_'+side,(0,1,0),sign*58)
                if clip=='Walk':
                    rotate('Thigh_'+side,(1,0,0),sign*s*26);rotate('Shin_'+side,(1,0,0),-max(0,-sign*s)*30)
                    b=arm.pose.bones['UpperArm_'+side];rest=b.bone.matrix_local.to_quaternion();q=Quaternion((1,0,0),math.radians(-sign*s*14))@Quaternion((0,1,0),math.radians(sign*58));b.rotation_quaternion=rest.inverted()@q@rest
                elif clip=='Win':rotate('UpperArm_'+side,(0,1,0),-sign*(45+12*s))
                elif clip=='Lose':rotate('UpperArm_'+side,(0,1,0),sign*75)
            if clip=='Idle':arm.pose.bones['Chest'].location.z=.004*s
            if clip=='Walk':arm.pose.bones['Root'].location.z=.025*abs(s)
            if clip in ['Interact','Throw']:
                swing=math.sin(t*math.pi)
                rotate('Chest',(1,0,0),10*swing)
                wind=math.sin(math.pi*t/.35) if t<.35 else 0
                release=math.sin(math.pi*max(0,min(1,(t-.25)/.75)))
                forward=-35*wind+90*release if clip=='Throw' else 40*swing
                lift=-58+70*(wind*.5+release) if clip=='Throw' else -58+20*swing
                bone=arm.pose.bones['UpperArm_R'];rest=bone.bone.matrix_local.to_quaternion()
                q=Quaternion((0,0,1),math.radians(forward))@Quaternion((0,1,0),math.radians(lift));bone.rotation_quaternion=rest.inverted()@q@rest
                rotate('Forearm_R',(0,0,1),25*wind-15*release if clip=='Throw' else 15*swing)
            if clip=='Win':arm.pose.bones['Root'].location.z=.12*max(0,s)
            if clip=='Lose':rotate('Head',(1,0,0),18);rotate('Chest',(1,0,0),15)
            for b in arm.pose.bones:
                b.keyframe_insert('rotation_quaternion',frame=frame);b.keyframe_insert('location',frame=frame)
        action.use_fake_user=True
    bpy.context.scene.render.fps=30;bpy.context.scene.frame_start=0;bpy.context.scene.frame_end=24
    arm.animation_data.action=None
    for b in arm.pose.bones:b.rotation_quaternion=Quaternion();b.location=(0,0,0)
    bpy.context.view_layer.update()
    export(name+'_Rigged',[arm]+objects,True)

recover_materials();arena();equipment()
for role,fraction in [('Engineer',.76),('Warrior',.76),('Wizard',.53),('King',.55)]:rig_character(role,fraction)
(DOC/'PreparedAssets.json').write_text(json.dumps(records,indent=2))
(DOC/'MaterialDefinitions.json').write_text(json.dumps({'materials':[dict(name=key,**value) for key,value in material_specs.items()]},indent=2))
print('ESCAPE_V04_ASSETS_READY',len(records),flush=True)
