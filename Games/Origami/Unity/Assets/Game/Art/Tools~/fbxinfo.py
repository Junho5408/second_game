import sys, os, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbxbin
ver, top, footer = fbxbin.read(sys.argv[1])
objs = [n for n in top if n.name == 'Objects'][0]
ids = {}
for o in objs.children:
    ids[o.props[0][1]] = (o.name, fbxbin.sval(o.props[1]))
conns = [n for n in top if n.name == 'Connections'][0]
par = {}
for c in conns.children:
    a, b = c.props[1][1], c.props[2][1]
    extra = fbxbin.sval(c.props[3]) if len(c.props) > 3 else ''
    par.setdefault(b, []).append((a, extra))
gs = [n for n in top if n.name == 'GlobalSettings'][0]
for d, c in gs.walk():
    if c.name == 'P' and fbxbin.sval(c.props[0]) in ('UpAxis','UpAxisSign','FrontAxis','CoordAxis','UnitScaleFactor','OriginalUnitScaleFactor'):
        print('G', fbxbin.sval(c.props[0]), c.props[-1][1])
for o in objs.children:
    nm = fbxbin.sval(o.props[1])
    if o.name == 'Material':
        ps = {fbxbin.sval(p.props[0]): [x[1] for x in p.props[4:]] for p in o.find('Properties70')[0].children}
        kids = [(ids.get(a, ('?', '?')), e) for a, e in par.get(o.props[0][1], [])]
        print('MAT', nm, {k: v for k, v in ps.items() if k in ('DiffuseColor', 'Opacity', 'TransparencyFactor', 'TransparentColor', 'EmissiveColor', 'EmissiveFactor')}, kids)
    if o.name == 'Model':
        ps = {fbxbin.sval(p.props[0]): [x[1] for x in p.props[4:]] for p in o.find('Properties70')[0].children}
        print('MODEL', nm, {k: v for k, v in ps.items() if k.startswith('Lcl') or 'Pre' in k or 'Pivot' in k}, 'parents', [ids.get(b, b) for b, l in par.items() if any(a == o.props[0][1] for a, _ in l)])
    if o.name == 'Geometry':
        v = o.find('Vertices')[0].props[0][1]
        xs = struct.unpack('<%dd' % v[0], v[1])
        mn = [min(xs[i::3]) for i in range(3)]; mx = [max(xs[i::3]) for i in range(3)]
        pv = o.find('PolygonVertexIndex')[0].props[0][1]
        idx = struct.unpack('<%di' % pv[0], pv[1])
        npoly = sum(1 for i in idx if i < 0)
        tri = 0; k = 0
        for i in idx:
            k += 1
            if i < 0: tri += k - 2; k = 0
        lem = o.find('LayerElementMaterial')
        mi = ''
        if lem:
            mi = fbxbin.sval(lem[0].find('MappingInformationType')[0].props[0])
        print('GEOM', nm, 'verts', v[0] // 3, 'polys', npoly, 'tris', tri, 'min', [round(x, 2) for x in mn], 'max', [round(x, 2) for x in mx], 'matmap', mi)
