"""Run with Blender 5.1: real beveled masonry for the approval-only tower prefab."""
from pathlib import Path
import bpy,math,json
root=Path(__file__).resolve().parents[1];out=root/'Assets/EscapeWay/Art/V04/TowerProposal';out.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def material(name,color,metallic=0):
 m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
 bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*color,1);bs.inputs['Metallic'].default_value=metallic;bs.inputs['Roughness'].default_value=.8
 return m
def cube(name,p,size,mat,bevel=.035):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.name=name;o.dimensions=size;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(mat)
 if bevel:
  mod=o.modifiers.new('Dressed stone edges','BEVEL');mod.width=bevel;mod.segments=1;bpy.ops.object.modifier_apply(modifier=mod.name)
  mod=o.modifiers.new('Stone face normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=mod.name)
 return o
stone=[]
for row in range(9):
 f=1-.65*(row/8)**1.3;stone.append(material(f'Tower_Stone_{row:02d}',(.115*f,.19*f,.27*f),.06))
mortar=material('Tower_Mortar',(.012,.024,.045));cyan=material('Tower_Cyan',(.05,.65,1),.2)
cube('MasonryCore',(0,0,-2.48),(10.05,10.05,4.9),mortar,.07)
height=.53
for row in range(9):
 z=-.12-(row+.5)*height;start=-4.75;end=4.75;step=9.5/9;offset=step/2 if row%2 else 0
 edges=[start]+[start+offset+i*step for i in range(11) if start+.04<start+offset+i*step<end-.04]+[end]
 edges=sorted(set(edges))
 for i,(a,b) in enumerate(zip(edges,edges[1:])):
  if b-a<.08:continue
  for side in [-1,1]:
   cube('StaggeredStone',((a+b)/2,side*5.10,z),(b-a-.025,.30,height-.025),stone[row])
   cube('StaggeredStone',(side*5.10,(a+b)/2,z),(.30,b-a-.025,height-.025),stone[row])
 for x in [-5.0,5.0]:
  for y in [-5.0,5.0]:cube('CornerQuoin',(x,y,z),(.50,.50,height-.018),stone[row],.065)
# Capstone and all four walls share precisely the same footprint: +/-5.25.
# First masonry course and cap joints use one module, so their seams agree.
for side in [-1,1]:
 for i in range(9):
  center=-4.75+(i+.5)*(9.5/9)
  cube('StructuralCapstone',(center,side*5.0,.10),(9.5/9-.018,.50,.36),stone[0],.035)
  cube('StructuralCapstone',(side*5.0,center,.10),(.50,9.5/9-.018,.36),stone[0],.035)
for x in [-5.0,5.0]:
 for y in [-5.0,5.0]:cube('CornerCapstone',(x,y,.10),(.50,.50,.36),stone[0],.05)
for side in [-1,1]:
 cube('CyanCornice' ,(0,side*5.266,-.10),(10.48,.035,.055),cyan,.012)
 cube('CyanCornice',(side*5.266,0,-.10),(.035,10.48,.055),cyan,.012)
 for x,row in [(-3.2,2),(1.1,5),(3.2,3)]:
  z=-.12-(row+.5)*height
  cube('LightRecess',(x,side*5.263,z),(.28,.035,.34),mortar,.02)
  cube('SmallBlueLantern',(x,side*5.281,z),(.075,.018,.18),cyan,.02)
  cube('LightRecess',(side*5.263,x,z),(.035,.28,.34),mortar,.02)
  cube('SmallBlueLantern',(side*5.281,x,z),(.018,.075,.18),cyan,.02)
# Eleven combined meshes keep the authored masonry practical on mobile.
for m in list(bpy.data.materials):
 objs=[o for o in bpy.context.scene.objects if o.type=='MESH' and o.data.materials and o.data.materials[0]==m]
 if not objs:continue
 bpy.ops.object.select_all(action='DESELECT')
 for o in objs:o.select_set(True)
 bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join();bpy.context.object.name=m.name
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(out/'TowerFoundation.fbx'),use_selection=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
print('TOWER_FOUNDATION_READY',sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in bpy.context.scene.objects if o.type=='MESH'))
