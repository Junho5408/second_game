"""Builds the ORIGAMI-026 rest-of-room set (Art/ASSETS.md "Night workshop: rest of the room") into an output folder (scratch).
Usage: build_room.py PH_DIR ACG_DIR OGA_DIR OUT_DIR
  PH_DIR  = fetch_ph.py output (Poly Haven ids listed in README "Rebuilding the room set")
  ACG_DIR = folder with Carpet015_1K-JPG_Color.jpg and Carpet015_1K-JPG_NormalGL.jpg (ambientCG)
  OGA_DIR = folder with scissors.obj (from OpenGameArt "individual items.zip") and scissors.png (from "textures_4.zip")
Inputs are read-only data files. Same grade, size classes and FBX edits as build_set.py (ORIGAMI-024)."""
import sys, os, json, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image
import grade as G
import fbxedit, fbxbin

PH, ACG, OGA, OUT = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4]
GLASS_WARM = [0.93, 0.86, 0.72]  # same warm clear glass as Props/OilLamp


def ph(pid, suffix): return os.path.join(PH, pid, f'{pid}_{suffix}')
def save_jpg(img, path, q=90):
    os.makedirs(os.path.dirname(path), exist_ok=True); img.convert('RGB').save(path, 'JPEG', quality=q, optimize=True, progressive=False)
def save_png(img, path):
    os.makedirs(os.path.dirname(path), exist_ok=True); img.save(path, 'PNG', optimize=True)
def tile(img, n):
    w, h = img.size
    out = Image.new(img.mode, (w * n, h * n))
    for i in range(n):
        for j in range(n): out.paste(img, (i * w, j * h))
    return out


def texture(set_, name, diff, nor=None, tiles=1, size=512, crop=None):
    """A texture pair for code-built geometry: <Set>/<name>_Albedo (graded) and <Set>/<name>_NormalGL (renormalised)."""
    folder = f'{OUT}/{set_}/Resources/{set_}'
    d = Image.open(diff)
    if crop: d = d.crop(crop)
    if tiles > 1: d = tile(d, tiles)
    save_jpg(G.grade(G.resize_color(d, size)), f'{folder}/{name}_Albedo.jpg')
    if nor:
        n = Image.open(nor)
        if crop: n = n.crop(crop)
        if tiles > 1: n = tile(n, tiles)
        save_jpg(G.resize_normal(n, size), f'{folder}/{name}_NormalGL.jpg', q=90)


def surface(pid, name, tiles=1, diff='diff_1k.jpg'):
    texture('Surfaces', name, ph(pid, diff), ph(pid, 'nor_gl_1k.jpg'), tiles=tiles)


def translations(pid):
    """Lcl Translation (cm) of every model of a source FBX (missing = 0)."""
    ver, top, _ = fbxbin.read(ph(pid, '1k.fbx'))
    objs = [n for n in top if n.name == 'Objects'][0]
    out = {}
    for m in objs.children:
        if m.name != 'Model': continue
        ps = {fbxbin.sval(p.props[0]): [x[1] for x in p.props[4:]] for p in m.find('Properties70')[0].children}
        out[fbxbin.sval(m.props[1])] = ps.get('Lcl Translation', [0.0, 0.0, 0.0])
    return out


def lift(pid, dy_cm, models=None):
    """Raise every model by dy_cm (cm, parent Y-up space) so the lowest point rests on y = 0."""
    return {k: {"Lcl Translation": [t[0], t[1] + dy_cm, t[2]]} for k, t in translations(pid).items() if models is None or k in models}


def model(pid, set_, name, size, spec, metal=None, rough='rough_1k.jpg'):
    """Same recipe as build_set.model(): opaque FBX colour white, textures stripped, <name>_Albedo/_NormalGL(/_MetalGloss)."""
    spec.setdefault('color', {})
    for new in spec['rename'].values():
        if not new.startswith('Glass_'): spec['color'].setdefault(new, [1.0, 1.0, 1.0])
    folder = f'{OUT}/{set_}/Resources/{set_}'
    os.makedirs(folder, exist_ok=True)
    fbxedit.main(ph(pid, '1k.fbx'), f'{folder}/{name}.fbx', spec)
    save_jpg(G.grade(G.resize_color(Image.open(ph(pid, 'diff_1k.jpg')), size)), f'{folder}/{name}_Albedo.jpg')
    save_jpg(G.resize_normal(Image.open(ph(pid, 'nor_gl_1k.jpg')), size), f'{folder}/{name}_NormalGL.jpg', q=90)
    if metal:
        save_png(G.metal_gloss(Image.open(ph(pid, metal)), Image.open(ph(pid, rough)), size), f'{folder}/{name}_MetalGloss.png')


# ---------------------------------------------------------------- surfaces for code-built geometry (Surfaces, 512)
surface('wood_table_001', 'DarkWood', tiles=2)            # 1.5 m source -> 3.0 m repeat (170 px/m): beams, frames, moulding
surface('rough_pine_door', 'PineDoor')                     # 2.0 m: the door leaf (map the whole texture once onto the leaf)
surface('slate_floor_03', 'HearthStone')                   # 2.0 m: hearth floor slab + mantel shelf
surface('dark_brick_wall', 'FireboxBrick', tiles=2)        # 1.05 m -> 2.1 m: sooty firebox inside
surface('bark_brown_02', 'LogBark')                        # 1.0 m: the three logs (code-built cylinders)
surface('rust_coarse_01', 'WroughtIron')                   # 2.2 m: fire grate, andirons, door hinges / handle plate
# the 2.0 x 1.4 rug: ambientCG Carpet015, a rust woven carpet, 0.40 m repeat (1280 px/m, the weave stays readable at the
# player's feet; a 2 x 2 tiling blurred it into flat colour). Darken it to red-brown with _Color (ASSETS.md)
texture('Surfaces', 'RugWeave', os.path.join(ACG, 'Carpet015_1K-JPG_Color.jpg'), os.path.join(ACG, 'Carpet015_1K-JPG_NormalGL.jpg'))

# chalkboard slate (Props, 512): the board region of the standing_chalkboard_01 board map (rows 0-767; the wooden
# ledge below is cut off), stretched to a square; one repeat per 0.80 x 0.55 board
cb = 'standing_chalkboard_01'
texture('Props', 'Chalkboard', ph(cb, 'board_diff_1k.jpg'), ph(cb, 'board_nor_gl_1k.jpg'), crop=(0, 0, 1024, 768))

# book cloth and page edges (PropsSmall, 256) for code-built books; one 0.30 m source repeat per texture
bp = 'book_pattern'
texture('PropsSmall', 'BookClothRed', ph(bp, 'col2_1k.jpg'), ph(bp, 'nor_gl_1k.jpg'), size=256)
os.replace(f'{OUT}/PropsSmall/Resources/PropsSmall/BookClothRed_NormalGL.jpg', f'{OUT}/PropsSmall/Resources/PropsSmall/BookCloth_NormalGL.jpg')
texture('PropsSmall', 'BookClothGreen', ph(bp, 'col1_1k.jpg'), size=256)
texture('PropsSmall', 'BookPages', ph(bp, 'page_1k.jpg'), size=256)

# ---------------------------------------------------------------- models
model('vintage_day_bed', 'Props', 'Bed', 512, {"rename": {"vintage_day_bed": "Fabric_DayBed"}, "strip_textures": True})
model('wooden_bookshelf_worn', 'Props', 'Bookshelf', 512, {"rename": {"wooden_bookshelf_worn": "Wood_Bookshelf"}, "strip_textures": True})
drawers = {f'vintage_wooden_drawer_01_drawer0{i}': {"Lcl Translation": [0, 0, 0]} for i in range(1, 7)}  # all drawers shut
model('vintage_wooden_drawer_01', 'Props', 'Counter', 512,
      {"rename": {"vintage_wooden_drawer_01": "Wood_Counter"}, "strip_textures": True, "set": drawers})
model('wooden_lantern_01', 'Props', 'Lantern', 512,
      {"rename": {"wooden_lantern_01": "Iron_Lantern", "wooden_lantern_01_glass": "Glass_LanternPane"},
       "color": {"Glass_LanternPane": GLASS_WARM}, "strip_textures": True, "set": lift('wooden_lantern_01', 1.14)},
      metal='metal_1k.jpg')
model('wooden_crate_01', 'Props', 'Crate', 512,
      {"rename": {"wooden_crate_01": "Wood_Crate"}, "strip_textures": True, "set": lift('wooden_crate_01', 0.79)})

# pocket watch: lies face up (Lcl Rotation -90 -> 180 about x: the dial, Blender -y, points up), then lifted 0.68 cm
watch = {k: {"Lcl Rotation": [180.0, 0.0, 0.0], "Lcl Translation": [t[0], t[1] + 0.68, t[2]]}
         for k, t in translations('vintage_pocket_watch').items()}
model('vintage_pocket_watch', 'PropsSmall', 'PocketWatch', 256,
      {"rename": {"vintage_pocket_watch": "Brass_PocketWatch", "vintage_pocket_watch_glass": "Glass_WatchCrystal",
                  "vintage_pocket_watch_hands": "Iron_WatchHands"},
       "color": {"Glass_WatchCrystal": GLASS_WARM, "Iron_WatchHands": [0.06, 0.05, 0.04]},
       "strip_textures": True, "set": watch}, metal='metal_1k.jpg')
model('round_spectacles', 'PropsSmall', 'Spectacles', 256,
      {"rename": {"round_spectacles": "Iron_Spectacles", "round_spectacles_glass": "Glass_SpectacleLens"},
       "color": {"Glass_SpectacleLens": GLASS_WARM}, "strip_textures": True,
       # single model node: Unity makes it the prefab root, so a node lift is lost on placement (review 026 F-1).
       # Bake the 2.31 cm into the vertices instead: geometry is Blender Z-up metres, Z maps to Unity y.
       "offset": {"round_spectacles": [0.0, 0.0, 0.0231]}},
      metal='metal_1k.jpg')

# ---------------------------------------------------------------- scissors (OpenGameArt, OBJ)
def scissors(length=0.18):
    """scissors.obj stands upright (blade along +y, thin along z) in arbitrary units. Lay it flat and scale it to a real
    length: (x, y, z) -> s * (x - cx, z - zmin, -(y - cy)) (a rotation, so the winding is kept), normals rotated the same.
    The single material becomes Iron_Scissors (Kd 1, so _Color does not darken the graded albedo)."""
    src = open(os.path.join(OGA, 'scissors.obj'), encoding='ascii').read().split('\n')
    vs = [tuple(map(float, l.split()[1:4])) for l in src if l.startswith('v ')]
    xs, ys, zs = zip(*vs)
    s = length / (max(ys) - min(ys))
    cx, cy, zmin = (max(xs) + min(xs)) / 2, (max(ys) + min(ys)) / 2, min(zs)
    out = ['# ORIGAMI-026: OpenGameArt "11 Common Household Items" scissors.obj (Drummyfish, CC0), laid flat, metres', 'mtllib Scissors.mtl']
    for l in src:
        if l.startswith('v '):
            x, y, z = map(float, l.split()[1:4])
            out.append('v %.6f %.6f %.6f' % (s * (x - cx), s * (z - zmin), -s * (y - cy)))
        elif l.startswith('vn '):
            x, y, z = map(float, l.split()[1:4])
            out.append('vn %.4f %.4f %.4f' % (x, z, -y))
        elif l.startswith(('vt ', 'f ', 's ', 'o ')):
            out.append(l)
        elif l.startswith('usemtl'):
            out.append('usemtl Iron_Scissors')
    folder = f'{OUT}/PropsSmall/Resources/PropsSmall'
    os.makedirs(folder, exist_ok=True)
    open(f'{folder}/Scissors.obj', 'w', encoding='ascii', newline='\n').write('\n'.join(out) + '\n')
    open(f'{folder}/Scissors.mtl', 'w', encoding='ascii', newline='\n').write(
        '# ORIGAMI-026: material renamed for ArtImportRules (metal kind); maps are bound by name\n'
        'newmtl Iron_Scissors\nKd 1.000000 1.000000 1.000000\nKs 0.500000 0.500000 0.500000\nd 1.000000\nillum 2\n')
    # 228 x 722 RGBA atlas -> RGB, 256 x 256 (UVs are 0-1, so the non-uniform resize keeps the mapping)
    a = Image.open(os.path.join(OGA, 'scissors.png')).convert('RGB').resize((256, 256), Image.LANCZOS)
    save_jpg(G.grade(a), f'{folder}/Scissors_Albedo.jpg')

scissors()
