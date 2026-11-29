"""Edit a Poly Haven binary FBX: rename materials, drop models, strip texture references, set transforms.
Usage: fbxedit.py in.fbx out.fbx spec.json   (spec: {"rename": {old: new}, "drop": [model names],
       "strip_textures": true, "set": {model: {"Lcl Translation": [x,y,z], ...}},
       "offset": {model: [dx,dy,dz]}  -- adds to every vertex of the model's geometry, in geometry-local units (Poly Haven:
       metres, Blender Z-up). Use it instead of a node translation when the FBX has a single model node: Unity makes that node
       the prefab root, so its translation is lost when the instance is placed (review ORIGAMI-026 F-1).)"""
import sys, os, json, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbxbin

def name_of(o):
    return fbxbin.sval(o.props[1])

def main(src, dst, spec):
    ver, top, footer = fbxbin.read(src)
    objs = [n for n in top if n.name == 'Objects'][0]
    conns = [n for n in top if n.name == 'Connections'][0]
    byid = {o.props[0][1]: o for o in objs.children}
    edges = [(c.props[1][1], c.props[2][1]) for c in conns.children]
    remove = set()
    for o in objs.children:
        if o.name == 'Model' and name_of(o) in spec.get('drop', []):
            remove.add(o.props[0][1])
            for a, b in edges:
                if b == o.props[0][1] and a in byid and byid[a].name in ('Geometry',):
                    remove.add(a)
    # materials only used by removed models
    for o in objs.children:
        if o.name == 'Material':
            users = [b for a, b in edges if a == o.props[0][1]]
            if users and all(u in remove for u in users):
                remove.add(o.props[0][1])
    if spec.get('strip_textures'):
        for o in objs.children:
            if o.name in ('Texture', 'Video'):
                remove.add(o.props[0][1])
    kept_names = set()
    for o in objs.children:
        if o.props[0][1] in remove: continue
        if o.name == 'Material':
            old = name_of(o)
            new = spec.get('rename', {}).get(old)
            if new is None: raise SystemExit('material without rename: %s' % old)
            o.props[1] = ('S', new.encode('ascii') + b'\x00\x01Material')
            kept_names.add(new)
            col = spec.get('color', {}).get(new)
            if col:
                p70 = o.find('Properties70')[0]
                for p in p70.children:
                    if fbxbin.sval(p.props[0]) == 'DiffuseColor': p.props[4:] = [('D', float(c)) for c in col]
        if o.name == 'Model':
            s = spec.get('set', {}).get(name_of(o))
            if s:
                p70 = o.find('Properties70')[0]
                for key, val in s.items():
                    hit = [p for p in p70.children if fbxbin.sval(p.props[0]) == key]
                    if hit:
                        p = hit[0]; p.props[4:] = [('D', float(v)) for v in val]
                    else:
                        p70.children.append(fbxbin.Node('P', [('S', key.encode()), ('S', key.replace('Lcl ', 'Lcl ').encode() if False else (b'Lcl Translation' if 'Translation' in key else b'Lcl Rotation' if 'Rotation' in key else b'Lcl Scaling')), ('S', b''), ('S', b'A')] + [('D', float(v)) for v in val], []))
    for mname, d in spec.get('offset', {}).items():
        mids = [o.props[0][1] for o in objs.children if o.name == 'Model' and name_of(o) == mname]
        if not mids: raise SystemExit('offset: no model %s' % mname)
        geos = [byid[a] for a, b in edges if b in mids and a in byid and byid[a].name == 'Geometry']
        if not geos: raise SystemExit('offset: no geometry for %s' % mname)
        for g in geos:
            vn = g.find('Vertices')[0]
            t, (n, data) = vn.props[0]
            xs = list(struct.unpack('<%dd' % n, data))
            for i in range(0, n, 3):
                xs[i] += d[0]; xs[i + 1] += d[1]; xs[i + 2] += d[2]
            vn.props[0] = (t, (n, struct.pack('<%dd' % n, *xs)))  # plain tuple: re-compressed on write
    objs.children = [o for o in objs.children if o.props[0][1] not in remove]
    conns.children = [c for c in conns.children if c.props[1][1] not in remove and c.props[2][1] not in remove]
    # Definitions counts
    counts = {}
    for o in objs.children: counts[o.name] = counts.get(o.name, 0) + 1
    defs = [n for n in top if n.name == 'Definitions'][0]
    total = 0
    new_children = []
    for c in defs.children:
        if c.name == 'ObjectType':
            t = fbxbin.sval(c.props[0])
            if t == 'GlobalSettings':
                n = 1
            else:
                n = counts.get(t, 0)
            if n == 0 and t not in ('GlobalSettings',):
                continue
            for cc in c.children:
                if cc.name == 'Count': cc.props[0] = ('I', n)
            total += n
        new_children.append(c)
    defs.children = new_children
    for c in defs.children:
        if c.name == 'Count': c.props[0] = ('I', total)
    fbxbin.write(dst, ver, top, footer)
    # verify
    ver2, top2, _ = fbxbin.read(dst)
    o2 = [n for n in top2 if n.name == 'Objects'][0]
    print(os.path.basename(dst), os.path.getsize(dst), 'objects', {k: v for k, v in counts.items()}, 'materials', sorted(kept_names))

if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2], json.load(open(sys.argv[3])))
