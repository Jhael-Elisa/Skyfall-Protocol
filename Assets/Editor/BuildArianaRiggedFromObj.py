import bpy
import os


PROJECT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CHARACTERS = os.path.join(PROJECT, "Assets", "03_Models", "Characters")
ANIM_FBX = os.path.join(CHARACTERS, "Ariana@Standard Walk.fbx")
OBJ_MODEL = os.path.join(CHARACTERS, "Ariana.obj")
OUTPUT = os.path.join(CHARACTERS, "Ariana_Rigged.fbx")

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=ANIM_FBX, use_anim=True)

armature = next((obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE"), None)
weighted_mesh = next(
    (obj for obj in bpy.context.scene.objects if obj.type == "MESH" and obj.vertex_groups),
    None,
)
if armature is None or weighted_mesh is None:
    raise RuntimeError("The Mixamo FBX must contain an armature and a skinned mesh.")

action = armature.animation_data.action if armature.animation_data else None
if action is None:
    raise RuntimeError("The Mixamo FBX has no active walk animation.")

weighted_mesh_data = weighted_mesh.data
source_groups = list(weighted_mesh.vertex_groups)
source_weights = []
for vertex in weighted_mesh_data.vertices:
    entries = []
    for membership in vertex.groups:
        if membership.group < len(source_groups):
            entries.append((source_groups[membership.group].name, membership.weight))
    source_weights.append(entries)

bpy.ops.wm.obj_import(filepath=OBJ_MODEL)
obj_mesh = next(
    (obj for obj in bpy.context.scene.objects if obj.type == "MESH" and obj.name.startswith("Ariana")),
    None,
)
if obj_mesh is None or len(obj_mesh.data.vertices) != len(source_weights):
    raise RuntimeError("The OBJ and Mixamo skinned mesh no longer have matching vertex order.")

# The two meshes have identical vertex order and coordinates after accounting
# for the Mixamo FBX's 0.01 object scale, so transfer skin weights by index.
for group_name in (group.name for group in source_groups):
    obj_mesh.vertex_groups.new(name=group_name)
for vertex_index, entries in enumerate(source_weights):
    for group_name, weight in entries:
        obj_mesh.vertex_groups[group_name].add([vertex_index], weight, "REPLACE")

# The Mixamo export is at 1/100 scale. Match the OBJ's one meter character
# scale while retaining the original action and its root bone hierarchy.
armature.scale = (1.0, 1.0, 1.0)
bpy.context.view_layer.update()

obj_mesh.parent = armature
obj_mesh.matrix_parent_inverse = armature.matrix_world.inverted()
modifier = obj_mesh.modifiers.new(name="Ariana Armature", type="ARMATURE")
modifier.object = armature
modifier.use_vertex_groups = True

for obj in list(bpy.context.scene.objects):
    if obj.type == "MESH" and obj is not obj_mesh:
        bpy.data.objects.remove(obj, do_unlink=True)

armature.name = "Ariana_Rig"
obj_mesh.name = "Ariana_OBJ_Skinned"
armature.animation_data.action = action
armature.animation_data.action.name = "Ariana_Walk"

bpy.ops.object.select_all(action="DESELECT")
armature.select_set(True)
obj_mesh.select_set(True)
bpy.context.view_layer.objects.active = armature

bpy.ops.export_scene.fbx(
    filepath=OUTPUT,
    use_selection=True,
    object_types={"ARMATURE", "MESH"},
    use_mesh_modifiers=True,
    add_leaf_bones=False,
    bake_anim=True,
    bake_anim_use_all_actions=False,
    bake_anim_use_nla_strips=False,
    bake_anim_force_startend_keying=True,
    apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_ALL",
    axis_forward="-Z",
    axis_up="Y",
)
print("Exported rigged OBJ with Mixamo walk animation:", OUTPUT)
