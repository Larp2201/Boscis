"""Big solid letters for the short films when a part of the story begins (Visual/FilmTale.cs). Font: Anton (Open Font License); only its shapes are used, no font is in the game.
Run: python3 tools/blender/make_titles.py <Anton.ttf>"""
import os, sys
FONT = os.path.abspath(sys.argv[1]); sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.argv = sys.argv[:1]
from make_island import *

def word(text, size, z):
    c = bpy.data.curves.new("t", "FONT"); c.body = text; c.font = bpy.data.fonts.load(FONT); c.size = size; c.align_x = "CENTER"; c.extrude = .09 * size; c.bevel_depth = .012 * size; c.resolution_u = 4
    o = bpy.data.objects.new("t", c); bpy.context.collection.objects.link(o); o.rotation_euler = (math.radians(90), 0, 0); o.location = (0, 0, z)
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.convert(target="MESH"); bpy.ops.object.transform_apply(location=True, rotation=True); return bpy.context.view_layer.objects.active

def title(name, big, small=None):
    reset(); parts = {"White_Big": [word(big, 1.6, 0)]}
    if small: parts["PaintYellow_Small"] = [word(small, .8, -.95)]
    out(name, parts, ao=0, dist=.1)

title("TitleArc1", "ARC 1"); title("TitleArc2", "ARC 2"); title("TitleArc3", "ARC 3", "PART 1"); title("TitleArc4", "ARC 3", "PART 2")
