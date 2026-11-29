import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbxbin
ver, top, footer = fbxbin.read(sys.argv[1])
print('version', ver, 'footer', len(footer))
objs = [n for n in top if n.name == 'Objects'][0]
for o in objs.children:
    print(o.name, [fbxbin.sval(p) for p in o.props])
    if o.name in ('Material', 'Texture', 'Video'):
        for d, c in o.walk():
            if c.name in ('P', 'RelativeFilename', 'FileName', 'Content'):
                print('   ', c.name, [fbxbin.sval(p) if not (c.name=='Content') else ('len', len(c.props[0][1]) if c.props else 0) for p in c.props])
conns = [n for n in top if n.name == 'Connections'][0]
for c in conns.children: print('C', [fbxbin.sval(p) for p in c.props])
gs = [n for n in top if n.name == 'GlobalSettings']
for d, c in gs[0].walk():
    if c.name == 'P': print('G', [fbxbin.sval(p) for p in c.props])
