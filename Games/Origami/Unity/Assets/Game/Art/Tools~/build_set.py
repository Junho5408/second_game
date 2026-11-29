"""Builds the ORIGAMI-024 slice set into an output folder (scratch). Inputs are read-only data files."""
import sys, os, json, shutil
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image
import grade as G
import fbxedit

PH, ACG, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
def ph(pid, suffix): return os.path.join(PH, pid, f'{pid}_{suffix}')
def save_jpg(img, path, q=90):
    os.makedirs(os.path.dirname(path), exist_ok=True); img.convert('RGB').save(path, 'JPEG', quality=q, optimize=True, progressive=False)
def save_png(img, path):
    os.makedirs(os.path.dirname(path), exist_ok=True); img.save(path, 'PNG', optimize=True)

def surface(pid, name, tile=False, size=512):
    d = Image.open(ph(pid, 'diff_1k.jpg')); n = Image.open(ph(pid, 'nor_gl_1k.jpg'))
    if tile: d, n = G.tile2x2(d), G.tile2x2(n)
    save_jpg(G.grade(G.resize_color(d, size)), f'{OUT}/Surfaces/Resources/Surfaces/{name}_Albedo.jpg')
    save_jpg(G.resize_normal(n, size), f'{OUT}/Surfaces/Resources/Surfaces/{name}_NormalGL.jpg', q=90)

surface('red_brick_03', 'RedBrick', tile=True)
surface('painted_plaster_wall', 'OldPlaster')  # ORIGAMI-026: replaces plastered_wall_02 (vertical board seams, review 025 W-2)
surface('dark_wooden_planks', 'DarkPlanks')

# Paper (hero, 512): grade exception — no x0.85, mean rescaled to 0.97 (detail map, review ORIGAMI-024 W-3)
save_jpg(G.grade(G.resize_color(Image.open(os.path.join(ACG, 'Paper003_1K-JPG_Color.jpg')), 512), value=1.0, target_mean=0.97), f'{OUT}/Paper/Resources/Paper/PaperFibre_Albedo.jpg')
save_jpg(G.resize_normal(Image.open(os.path.join(ACG, 'Paper003_1K-JPG_NormalGL.jpg')), 512), f'{OUT}/Paper/Resources/Paper/PaperFibre_NormalGL.jpg', q=90)

def model(pid, set_, name, size, spec, metal=None, rough='rough_1k.jpg'):
    # Opaque materials: FBX DiffuseColor 0.8 -> 1.0, so Unity's _Color does not darken the (already graded) albedo again.
    spec.setdefault('color', {})
    for new in spec['rename'].values():
        if not new.startswith('Glass_'): spec['color'].setdefault(new, [1.0, 1.0, 1.0])
    folder = f'{OUT}/{set_}/Resources/{set_}'
    os.makedirs(folder, exist_ok=True)
    sp = os.path.join(OUT, '_spec_' + name + '.json'); json.dump(spec, open(sp, 'w'))
    fbxedit.main(os.path.join(PH, pid, f'{pid}_1k.fbx'), f'{folder}/{name}.fbx', spec)
    os.remove(sp)
    save_jpg(G.grade(G.resize_color(Image.open(ph(pid, 'diff_1k.jpg')), size)), f'{folder}/{name}_Albedo.jpg')
    save_jpg(G.resize_normal(Image.open(ph(pid, 'nor_gl_1k.jpg')), size), f'{folder}/{name}_NormalGL.jpg', q=90)
    if metal:
        save_png(G.metal_gloss(Image.open(ph(pid, metal)), Image.open(ph(pid, rough)), size), f'{folder}/{name}_MetalGloss.png')

model('wooden_table_02', 'Props', 'Desk', 512, {"rename": {"wooden_table_02": "Wood_Desk"}, "strip_textures": True})
model('chinese_stool', 'Props', 'Stool', 512, {"rename": {"chinese_stool": "Wood_Stool"}, "strip_textures": True})
model('vintage_oil_lamp', 'Props', 'OilLamp', 512,
      {"rename": {"vintage_oil_lamp": "Brass_OilLamp", "vintage_oil_lamp_glass": "Glass_OilLampChimney"},
       "drop": ["vintage_oil_lamp_flame"], "strip_textures": True,
       "color": {"Glass_OilLampChimney": [0.93, 0.86, 0.72]}},
      metal='metal_1k.jpg')
model('office_notepads', 'PropsSmall', 'Notepads', 256,
      {"rename": {"office_notepads": "Paper_Notepads"}, "strip_textures": True,
       "drop": ["office_notepads_a4_a", "office_notepads_a4_b", "office_notepads_a4_c", "office_notepads_note_sheet",
                "office_notepads_sticky_sheet", "office_notepads_yellow_sheet", "office_notepads_yellow_pad"],
       "set": {"office_notepads_a4_stack": {"Lcl Translation": [0, 0, 0]},
               "office_notepads_note_stack": {"Lcl Translation": [0, 1, 7]},
               "office_notepads_sticky_stack": {"Lcl Translation": [-3, 1, -8]}}})
model('brass_vase_04', 'PropsSmall', 'BrassJug', 256, {"rename": {"brass_vase_04": "Brass_Jug"}, "strip_textures": True}, metal='metal_1k.jpg')
def flat_lay(pid, drop):
    """The source FBX keeps Blender's Z-up layout offsets (x, y, 0) on Y-up models, so the items stand in a vertical fan.
    Lay them on the floor plane: (x, y, 0) -> (x, -zmin, -y), with each item's lowest point on y = 0."""
    import struct, fbxbin
    ver, top, _ = fbxbin.read(os.path.join(PH, pid, f'{pid}_1k.fbx'))
    objs = [n for n in top if n.name == 'Objects'][0]; conns = [n for n in top if n.name == 'Connections'][0]
    by = {o.props[0][1]: o for o in objs.children}; out = {}
    for c in conns.children:
        a, b = c.props[1][1], c.props[2][1]
        if a in by and b in by and by[a].name == 'Geometry' and by[b].name == 'Model':
            m = by[b]; name = fbxbin.sval(m.props[1])
            if name in drop: continue
            ps = {fbxbin.sval(p.props[0]): [x[1] for x in p.props[4:]] for p in m.find('Properties70')[0].children}
            t = ps['Lcl Translation']; sc = ps['Lcl Scaling'][2]
            v = by[a].find('Vertices')[0].props[0][1]; xs = struct.unpack('<%dd' % v[0], v[1])
            zmin = min(xs[2::3]) * sc
            out[name] = {"Lcl Translation": [t[0], -zmin, -t[1]]}
    return out

model('stationery_supplies', 'PropsSmall', 'Pencils', 256,
      {"rename": {"stationery_supplies": "Wood_Pencils"}, "strip_textures": True, "drop": ["stationery_supplies_pencilcup"],
       "set": flat_lay('stationery_supplies', ["stationery_supplies_pencilcup"])})
