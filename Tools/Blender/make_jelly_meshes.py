# Generates rounded jelly block FBX meshes for Unity.
# Run: blender -b -P Tools/Blender/make_jelly_meshes.py
import os
import bpy

OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Models", "Jelly")
# name: (width X, depth Unity-Z, height) — matches the old cube prefab scales
SIZES = {
    "Jelly_1x1": (0.45, 0.45, 0.45),
    "Jelly_1x2_H": (0.95, 0.45, 0.45),
    "Jelly_2x1_V": (0.45, 0.95, 0.45),
    "Jelly_2x2": (0.95, 0.95, 0.45),
}
BEVEL = 0.12
os.makedirs(OUT_DIR, exist_ok=True)

for name, (w, d, h) in SIZES.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.mesh.primitive_cube_add(size=1)
    obj = bpy.context.active_object
    obj.name = name
    obj.data.name = name
    obj.scale = (w, d, h)
    bpy.ops.object.transform_apply(scale=True)

    bev = obj.modifiers.new("Bevel", "BEVEL")
    bev.width = BEVEL
    bev.segments = 5
    bev.limit_method = "NONE"
    bev.profile = 0.5
    bpy.ops.object.modifier_apply(modifier=bev.name)

    # Soft pillow top: push top vertices up a little more toward the centre
    for v in obj.data.vertices:
        if v.co.z > 0:
            fx = 1 - min(1, abs(v.co.x) / (w / 2))
            fy = 1 - min(1, abs(v.co.y) / (d / 2))
            v.co.z += 0.04 * fx * fy

    bpy.ops.object.shade_smooth()

    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT_DIR, name + ".fbx"),
        use_selection=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
    )
    print("exported", name)
