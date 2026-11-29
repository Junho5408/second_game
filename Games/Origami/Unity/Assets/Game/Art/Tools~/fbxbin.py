"""Minimal binary FBX reader/writer (data only, never executes anything)."""
import struct, zlib

MAGIC = b"Kaydara FBX Binary  \x00\x1a\x00"

class ArrayVal(tuple):
    def __new__(cls, n, data, enc=1, raw=None):
        o = tuple.__new__(cls, (n, data)); o.enc = enc; o.raw = raw; return o

class Node:
    def __init__(self, name, props, children, sentinel=None):
        self.name, self.props, self.children, self.sentinel = name, props, children, sentinel
    def find(self, name):
        return [c for c in self.children if c.name == name]
    def walk(self, depth=0):
        yield depth, self
        for c in self.children:
            yield from c.walk(depth + 1)

def _read_prop(b, o):
    t = chr(b[o]); o += 1
    if t == 'Y': return (t, struct.unpack_from('<h', b, o)[0]), o + 2
    if t == 'C': return (t, b[o]), o + 1
    if t == 'I': return (t, struct.unpack_from('<i', b, o)[0]), o + 4
    if t == 'F': return (t, struct.unpack_from('<f', b, o)[0]), o + 4
    if t == 'D': return (t, struct.unpack_from('<d', b, o)[0]), o + 8
    if t == 'L': return (t, struct.unpack_from('<q', b, o)[0]), o + 8
    if t in 'SR':
        n = struct.unpack_from('<I', b, o)[0]; o += 4
        return (t, bytes(b[o:o + n])), o + n
    if t in 'fdlibc':
        n, enc, clen = struct.unpack_from('<III', b, o); o += 12
        raw = bytes(b[o:o + clen]); o += clen
        data = zlib.decompress(raw) if enc == 1 else raw
        return (t, ArrayVal(n, data, enc, raw)), o
    raise ValueError('prop type %r at %d' % (t, o - 1))

def _read_node(b, o, wide):
    if wide:
        end, nprops, plen = struct.unpack_from('<QQQ', b, o); o += 24
    else:
        end, nprops, plen = struct.unpack_from('<III', b, o); o += 12
    nlen = b[o]; o += 1
    if end == 0:
        return None, o
    name = bytes(b[o:o + nlen]).decode('ascii'); o += nlen
    props = []
    for _ in range(nprops):
        p, o = _read_prop(b, o); props.append(p)
    children = []; sentinel = False
    while o < end:
        c, o = _read_node(b, o, wide)
        if c is None: sentinel = True; break
        children.append(c)
    return Node(name, props, children, sentinel), end

def read(path):
    b = open(path, 'rb').read()
    assert b[:23] == MAGIC, 'not binary FBX'
    ver = struct.unpack_from('<I', b, 23)[0]
    wide = ver >= 7500
    o = 27; top = []
    while True:
        n, o = _read_node(b, o, wide)
        if n is None: break
        top.append(n)
    footer = b[o:]
    return ver, top, footer

def _write_prop(t, v):
    out = t.encode('ascii')
    if t == 'Y': return out + struct.pack('<h', v)
    if t == 'C': return out + bytes([v])
    if t == 'I': return out + struct.pack('<i', v)
    if t == 'F': return out + struct.pack('<f', v)
    if t == 'D': return out + struct.pack('<d', v)
    if t == 'L': return out + struct.pack('<q', v)
    if t in 'SR': return out + struct.pack('<I', len(v)) + v
    n, data = v
    if isinstance(v, ArrayVal) and v.raw is not None:
        return out + struct.pack('<III', n, v.enc, len(v.raw)) + v.raw
    comp = zlib.compress(data, 9)
    return out + struct.pack('<III', n, 1, len(comp)) + comp

def _write_node(n, offset, wide):
    hdr = 25 if wide else 13
    name = n.name.encode('ascii')
    pbytes = b''.join(_write_prop(t, v) for t, v in n.props)
    start = offset + hdr + len(name) + len(pbytes)
    body = b''; cur = start
    for c in n.children:
        cb = _write_node(c, cur, wide); body += cb; cur += len(cb)
    if (n.sentinel if n.sentinel is not None else (n.children or not n.props)):
        body += b'\x00' * hdr; cur += hdr
    end = cur
    fmt = '<QQQ' if wide else '<III'
    return struct.pack(fmt, end, len(n.props), len(pbytes)) + bytes([len(name)]) + name + pbytes + body

def write(path, ver, top, footer):
    wide = ver >= 7500
    out = bytearray(MAGIC + struct.pack('<I', ver))
    for n in top:
        out += _write_node(n, len(out), wide)
    out += b'\x00' * (25 if wide else 13)
    # footer: 16-byte id, then zero padding to 16-byte alignment, then version, 120 zeros, magic (16)
    fid = footer[:16]
    tail = footer[-(4 + 120 + 16):]
    out += fid
    pad = 16 - (len(out) % 16)   # observed in Poly Haven/Blender files: 1..16, and +16 when it would be < 4
    if pad < 4: pad += 16
    out += b'\x00' * pad + tail
    open(path, 'wb').write(bytes(out))

def sval(p):
    t, v = p
    if t in 'SR': return v.split(b'\x00\x01')[0].decode('utf-8', 'replace')
    if t in 'fdlibc': return '<array %d>' % v[0]
    return v
