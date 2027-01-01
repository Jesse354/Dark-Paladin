"""
verify_paladin_fbx.py
Re-imports paladin_game_v001.fbx into a fresh factory-startup Blender scene
and verifies bones, Root unweighted status, triangle count, materials, UVs, and floor contact.
"""

import os
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
FBX_PATH = os.path.join(HERE, "paladin_game_v001.fbx")

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=FBX_PATH)

arms = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE']
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
assert len(arms) == 1, f"Expected 1 armature, got {len(arms)}"
assert len(meshes) == 1, f"Expected 1 mesh, got {len(meshes)}"

arm = arms[0]
mesh_obj = meshes[0]
mesh_obj.data.calc_loop_triangles()

# Check world-space min/max Z
zs = [(mesh_obj.matrix_world @ v.co).z for v in mesh_obj.data.vertices]
min_z, max_z = min(zs), max(zs)

# Check Root weights
root_vg = mesh_obj.vertex_groups.get("Root")
root_verts = 0
if root_vg is not None:
    for v in mesh_obj.data.vertices:
        for g in v.groups:
            if g.group == root_vg.index and g.weight > 1e-6:
                root_verts += 1

print("=== FBX RE-IMPORT VERIFICATION ===")
print(f"Armature: {arm.name}, Bones: {len(arm.data.bones)}")
print(f"Mesh: {mesh_obj.name}, Tris: {len(mesh_obj.data.loop_triangles):,}, Verts: {len(mesh_obj.data.vertices):,}")
print(f"Materials: {[m.name for m in mesh_obj.data.materials]}")
print(f"UV layers: {[u.name for u in mesh_obj.data.uv_layers]}")
print(f"Vertex groups: {len(mesh_obj.vertex_groups)}, Root weighted verts: {root_verts}")
print(f"World Z range: [{min_z:.5f}, {max_z:.5f}] m")

assert len(arm.data.bones) == 66, f"Expected 66 bones, got {len(arm.data.bones)}"
assert root_verts == 0, f"Root has {root_verts} weighted verts!"
assert abs(min_z) < 0.002, f"Soles not on floor! min_z={min_z}"
assert len(mesh_obj.data.materials) == 3, f"Expected 3 materials, got {len(mesh_obj.data.materials)}"
print("ALL CHECKS PASSED!")
