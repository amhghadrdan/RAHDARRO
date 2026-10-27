"""Run with Blender 4.2: blender -b --python Tools/prepare_assets.py -- [asset name]

The high resolution originals stay outside Assets. Each FBX and portrait is
reproducible from the source manifest. Textures are extracted separately by
extract_textures.py, avoiding FBX embedded-image duplication.
"""
import bpy
import json
import math
from mathutils import Vector
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets/EscapeWay/Art"
SPECS = {
    "Character_Engineer": 28000, "Character_Warrior": 28000,
    "Character_Wizard": 28000, "Character_King": 28000,
    "Arena_Neon": 38000, "Wall_Neon_A": 2800, "Wall_Neon_B": 2800,
}


def bounds(objects):
    coords = [obj.matrix_world @ Vector(corner) for obj in objects for corner in obj.bound_box]
    return Vector([min(v[i] for v in coords) for i in range(3)]), Vector([max(v[i] for v in coords) for i in range(3)])


def render_preview(objects, path, character):
    scene = bpy.context.scene
    low, high = bounds(objects)
    center = (low + high) / 2
    size = max(high - low)
    camera_data = bpy.data.cameras.new("PreviewCamera")
    camera = bpy.data.objects.new("PreviewCamera", camera_data)
    scene.collection.objects.link(camera)
    # All sources use glTF Y-up, which Blender converts to Z-up on import.
    camera.location = center + Vector((1.8, -4, 1.9)) * size
    camera.rotation_euler = (center - camera.location).to_track_quat('-Z', 'Y').to_euler()
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = size * 1.35
    scene.camera = camera
    lights = []
    for name, location, energy, radius in [
        ("Key", (2, -3, 4), 450, 4), ("Fill", (-3, -1, 2), 280, 3), ("Rim", (1, 3, 3), 600, 3)]:
        light = bpy.data.objects.new(name, bpy.data.lights.new(name, 'AREA'))
        scene.collection.objects.link(light)
        light.location = center + Vector(location) * size
        light.rotation_euler = (center - light.location).to_track_quat('-Z', 'Y').to_euler()
        light.data.energy = energy * size * size
        light.data.shape = 'DISK'; light.data.size = radius * size
        lights.append(light)
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 12
    scene.cycles.device = 'CPU'
    scene.render.resolution_x = scene.render.resolution_y = 320
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.world.color = (0.25, 0.25, 0.25)
    scene.view_settings.view_transform = 'Standard'
    scene.render.image_settings.file_format = 'PNG'
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    for obj in [camera] + lights: bpy.data.objects.remove(obj, do_unlink=True)


def retopologize_wall(high, name):
    """Watertight low mesh plus selected-to-active PBR baking preserves neon art."""
    import numpy as np
    low = high.copy(); low.data = high.data.copy(); low.name = name + '_Mobile'
    bpy.context.scene.collection.objects.link(low)
    bpy.ops.object.select_all(action='DESELECT'); low.select_set(True); bpy.context.view_layer.objects.active = low
    remesh = low.modifiers.new('WatertightMobileSurface', 'REMESH'); remesh.mode = 'VOXEL'; remesh.voxel_size = .012
    remesh.use_smooth_shade = True
    bpy.ops.object.modifier_apply(modifier=remesh.name)
    triangles = sum(len(p.vertices) - 2 for p in low.data.polygons)
    dec = low.modifiers.new('MobileBudget', 'DECIMATE'); dec.ratio = min(1, 2600 / max(1, triangles)); dec.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=dec.name)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.02)
    bpy.ops.object.mode_set(mode='OBJECT')
    low.data.materials.clear(); material = bpy.data.materials.new(name + '_Baked'); material.use_nodes = True
    low.data.materials.append(material); nodes = material.node_tree.nodes
    target = nodes.new('ShaderNodeTexImage'); nodes.active = target
    scene = bpy.context.scene; scene.render.engine = 'CYCLES'; scene.cycles.samples = 1
    scene.render.bake.use_selected_to_active = True; scene.render.bake.cage_extrusion = .065
    scene.render.bake.margin = 8; scene.render.bake.use_pass_direct = False; scene.render.bake.use_pass_indirect = False; scene.render.bake.use_pass_color = True
    images = {}
    for suffix, kind in [('BaseColor', 'DIFFUSE'), ('Normal', 'NORMAL'), ('Roughness', 'ROUGHNESS'), ('Metallic', 'EMIT')]:
        image = bpy.data.images.new(name + '_' + suffix, width=1024, height=1024, alpha=False)
        image.colorspace_settings.name = 'sRGB' if suffix == 'BaseColor' else 'Non-Color'
        target.image = image; nodes.active = target
        restore = []
        if suffix == 'Metallic':
            for m in high.data.materials:
                if m is None or not m.use_nodes: continue
                tree = m.node_tree; output = next(n for n in tree.nodes if n.type == 'OUTPUT_MATERIAL'); principled = next(n for n in tree.nodes if n.type == 'BSDF_PRINCIPLED')
                old = output.inputs['Surface'].links[0].from_socket
                emit = tree.nodes.new('ShaderNodeEmission'); metallic = principled.inputs['Metallic']
                if metallic.is_linked: tree.links.new(metallic.links[0].from_socket, emit.inputs['Color'])
                else: emit.inputs['Color'].default_value = (metallic.default_value,) * 3 + (1,)
                tree.links.new(emit.outputs[0], output.inputs['Surface']); restore.append((tree, emit, old, output))
        bpy.ops.object.select_all(action='DESELECT'); high.select_set(True); low.select_set(True); bpy.context.view_layer.objects.active = low
        bpy.ops.object.bake(type=kind)
        for tree, emit, old, output in restore: tree.links.new(old, output.inputs['Surface']); tree.nodes.remove(emit)
        images[suffix] = image
        if suffix in ('BaseColor', 'Normal'):
            image.filepath_raw = str(OUT / 'Textures' / (name + '_' + suffix + '.png')); image.file_format = 'PNG'; image.save()
    pixels = np.empty(1024 * 1024 * 4, dtype=np.float32); images['Metallic'].pixels.foreach_get(pixels); packed = pixels.reshape(-1, 4).copy()
    images['Roughness'].pixels.foreach_get(pixels); packed[:, 3] = 1 - pixels.reshape(-1, 4)[:, 0]; packed[:, 1:3] = 0
    mask = bpy.data.images.new(name + '_MetallicSmoothness', width=1024, height=1024, alpha=True); mask.colorspace_settings.name = 'Non-Color'; mask.pixels.foreach_set(packed.ravel())
    mask.filepath_raw = str(OUT / 'Textures' / (name + '_MetallicSmoothness.png')); mask.file_format = 'PNG'; mask.save()
    ao = bpy.data.images.new(name + '_Occlusion', width=1024, height=1024, alpha=False); ao.generated_color = (1, 1, 1, 1)
    ao.filepath_raw = str(OUT / 'Textures' / (name + '_Occlusion.png')); ao.file_format = 'PNG'; ao.save()
    target.image = images['BaseColor']; material.node_tree.links.new(target.outputs['Color'], nodes.get('Principled BSDF').inputs['Base Color'])
    normal_tex = nodes.new('ShaderNodeTexImage'); normal_tex.image = images['Normal']; normal_map = nodes.new('ShaderNodeNormalMap')
    material.node_tree.links.new(normal_tex.outputs['Color'], normal_map.inputs['Color']); material.node_tree.links.new(normal_map.outputs[0], nodes.get('Principled BSDF').inputs['Normal'])
    nodes.get('Principled BSDF').inputs['Roughness'].default_value = .5
    bpy.data.objects.remove(high, do_unlink=True); low.name = name
    return low


def process(name, target):
    bpy.ops.wm.read_factory_settings(use_empty=False)
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
    source = ROOT / "SourceAssets/Models" / (name + "_Source.glb")
    bpy.ops.import_scene.gltf(filepath=str(source))
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    for o in meshes:
        # Bake complete glTF node transforms before simplifying.
        matrix = o.matrix_world.copy(); o.parent = None; o.matrix_world = matrix
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes: o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.object.join()
    obj = bpy.context.object; obj.name = name
    low, high = bounds([obj])
    height = high.z - low.z
    factor = (1 / height) if name.startswith('Character') else (1 / max(high - low))
    obj.scale = (factor,) * 3
    obj.location -= Vector(((low.x + high.x) / 2, (low.y + high.y) / 2, low.z)) * factor
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    validation = ROOT / "Documentation/Presentation/AssetPreviews"
    validation.mkdir(parents=True, exist_ok=True)
    render_preview([obj], validation / (name + "_Before.png"), name.startswith('Character'))
    before = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    if name.startswith('Wall'): obj = retopologize_wall(obj, name)
    current = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    decimate = obj.modifiers.new("MobileTriangleBudget", 'DECIMATE')
    decimate.ratio = min(1.0, target / max(current, 1)); decimate.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=decimate.name)
    if name.startswith('Wall'):
        # Weld AI-generated detached slivers; loop UV seams remain intact.
        import bmesh
        for tolerance in (.0008, .002, .005, .012, .022, .035):
            count = sum(len(p.vertices) - 2 for p in obj.data.polygons)
            if count <= target: break
            bm = bmesh.new(); bm.from_mesh(obj.data)
            bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=tolerance)
            bmesh.ops.dissolve_degenerate(bm, edges=list(bm.edges), dist=tolerance / 5)
            unseen = set(bm.verts)
            while unseen:
                seed = unseen.pop(); component = {seed}; pending = [seed]
                while pending:
                    vertex = pending.pop()
                    for edge in vertex.link_edges:
                        other = edge.other_vert(vertex)
                        if other in unseen: unseen.remove(other); component.add(other); pending.append(other)
                faces = {f for v in component for f in v.link_faces}
                if sum(f.calc_area() for f in faces) < .0003:
                    bmesh.ops.delete(bm, geom=list(component), context='VERTS')
            bm.to_mesh(obj.data); bm.free(); obj.data.update()
            count = sum(len(p.vertices) - 2 for p in obj.data.polygons)
            modifier = obj.modifiers.new('FinalMobileBudget', 'DECIMATE')
            modifier.ratio = min(1, target * .96 / max(count, 1)); modifier.use_collapse_triangulate = True
            bpy.ops.object.modifier_apply(modifier=modifier.name)
    for polygon in obj.data.polygons: polygon.use_smooth = True
    after = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    if after > target: raise RuntimeError(f'{name}: triangle budget exceeded ({after} > {target})')
    render_preview([obj], validation / (name + "_After.png"), name.startswith('Character'))
    if name.startswith('Character'):
        import shutil
        shutil.copy(validation / (name + "_After.png"), OUT / "UI" / (name + "_Portrait.png"))
    # Materials are recreated in Unity from extracted, correctly packed PBR maps.
    obj.data.materials.clear()
    bpy.ops.object.select_all(action='DESELECT'); obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(OUT / "Models" / (name + ".fbx")), use_selection=True,
                             object_types={'MESH'}, add_leaf_bones=False, bake_anim=False,
                             axis_forward='-Z', axis_up='Y', path_mode='STRIP', use_mesh_modifiers=True)
    stats = {"asset": name, "source_triangles": before, "mobile_triangles": after,
             "budget": target, "bounds": [list(v) for v in bounds([obj])], "blender": bpy.app.version_string}
    (validation / (name + ".json")).write_text(json.dumps(stats, indent=2))
    print("ESCAPE_ASSET_DONE", json.dumps(stats), flush=True)


names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else list(SPECS)
for asset in names: process(asset, SPECS[asset])
