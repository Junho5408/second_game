"""Software preview: textured, lambert-shaded orthographic views of a binary FBX (data only)."""
import sys, os, struct, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbxbin
from PIL import Image, ImageDraw

def load(path):
    ver, top, footer = fbxbin.read(path)
    objs = [n for n in top if n.name == 'Objects'][0]
    conns = [n for n in top if n.name == 'Connections'][0]
    byid = {o.props[0][1]: o for o in objs.children}
    geo_of_model = {}
    for c in conns.children:
        a, b = c.props[1][1], c.props[2][1]
        if a in byid and b in byid and byid[a].name == 'Geometry' and byid[b].name == 'Model':
            geo_of_model[b] = byid[a]
    meshes = []
    for mid, g in geo_of_model.items():
        m = byid[mid]
        ps = {fbxbin.sval(p.props[0]): [x[1] for x in p.props[4:]] for p in m.find('Properties70')[0].children}
        T = ps.get('Lcl Translation', [0, 0, 0]); R = ps.get('Lcl Rotation', [0, 0, 0]); Sc = ps.get('Lcl Scaling', [1, 1, 1])
        v = g.find('Vertices')[0].props[0][1]; xs = struct.unpack('<%dd' % v[0], v[1])
        pts = []
        rx, ry, rz = [math.radians(a) for a in R]
        for i in range(0, len(xs), 3):
            x, y, z = xs[i] * Sc[0], xs[i + 1] * Sc[1], xs[i + 2] * Sc[2]
            y, z = y * math.cos(rx) - z * math.sin(rx), y * math.sin(rx) + z * math.cos(rx)
            x, z = x * math.cos(ry) + z * math.sin(ry), -x * math.sin(ry) + z * math.cos(ry)
            x, y = x * math.cos(rz) - y * math.sin(rz), x * math.sin(rz) + y * math.cos(rz)
            pts.append((x + T[0], y + T[1], z + T[2]))
        pv = g.find('PolygonVertexIndex')[0].props[0][1]; idx = struct.unpack('<%di' % pv[0], pv[1])
        uvl = g.find('LayerElementUV'); uvs = None; uvi = None
        if uvl:
            u = uvl[0].find('UV')[0].props[0][1]; uvs = struct.unpack('<%dd' % u[0], u[1])
            ui = uvl[0].find('UVIndex'); uvi = struct.unpack('<%di' % ui[0].props[0][1][0], ui[0].props[0][1][1]) if ui else None
        polys = []; cur = []; curuv = []
        for k, i in enumerate(idx):
            j = i if i >= 0 else ~i
            cur.append(j); curuv.append(uvi[k] if uvi else k)
            if i < 0: polys.append((cur, curuv)); cur = []; curuv = []
        meshes.append((pts, polys, uvs, fbxbin.sval(m.props[1])))
    return meshes

def render(path, tex, out, size=360):
    meshes = load(path)
    allp = [p for m in meshes for p in m[0]]
    mn = [min(p[i] for p in allp) for i in range(3)]; mx = [max(p[i] for p in allp) for i in range(3)]
    print(os.path.basename(path), 'bounds cm (x,y,z)', [round(a, 2) for a in mn], [round(a, 2) for a in mx], 'size m', [round((mx[i] - mn[i]) / 100, 3) for i in range(3)])
    texim = Image.open(tex).convert('RGB').resize((256, 256)) if tex else None
    views = [('front', lambda p: (p[0], p[1], p[2])), ('side', lambda p: (-p[2], p[1], p[0])),
             ('3q', lambda p: (p[0] * 0.707 - p[2] * 0.707, p[1] * 0.9 - (p[0] * 0.707 + p[2] * 0.707) * 0.3, p[0] * 0.707 + p[2] * 0.707 + p[1] * 0.3))]
    canvas = Image.new('RGB', (size * 3, size), (40, 40, 48))
    for vi, (vn, f) in enumerate(views):
        tris = []
        for pts, polys, uvs, name in meshes:
            P = [f(p) for p in pts]
            for poly, uvk in polys:
                for t in range(1, len(poly) - 1):
                    a, b, c = P[poly[0]], P[poly[t]], P[poly[t + 1]]
                    ux, uy, uz = b[0] - a[0], b[1] - a[1], b[2] - a[2]; vx, vy, vz = c[0] - a[0], c[1] - a[1], c[2] - a[2]
                    nz = ux * vy - uy * vx; nl = math.sqrt((uy * vz - uz * vy) ** 2 + (uz * vx - ux * vz) ** 2 + nz ** 2) or 1
                    shade = 0.35 + 0.65 * abs(nz / nl)
                    col = (200, 190, 170)
                    if texim and uvs:
                        us = [uvk[0], uvk[t], uvk[t + 1]]
                        uu = sum(uvs[2 * q] for q in us) / 3; vv = sum(uvs[2 * q + 1] for q in us) / 3
                        col = texim.getpixel((int((uu % 1) * 255), int((1 - vv % 1) * 255)))
                    tris.append(((a[2] + b[2] + c[2]) / 3, [a, b, c], tuple(int(ch * shade) for ch in col)))
        tris.sort(key=lambda t: t[0])
        xs = [q[0] for t in tris for q in t[1]]; ys = [q[1] for t in tris for q in t[1]]
        sc = (size - 20) / max(max(xs) - min(xs), max(ys) - min(ys), 1e-6)
        ox = vi * size + (size - (max(xs) - min(xs)) * sc) / 2; oy = size - (size - (max(ys) - min(ys)) * sc) / 2
        d = ImageDraw.Draw(canvas)
        for _, tri, col in tris:
            d.polygon([(ox + (q[0] - min(xs)) * sc, oy - (q[1] - min(ys)) * sc) for q in tri], fill=col)
    canvas.save(out)

if __name__ == '__main__':
    render(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 and sys.argv[2] != '-' else None, sys.argv[3] if len(sys.argv) > 3 else '/dev/null')
