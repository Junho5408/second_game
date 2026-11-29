import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbxbin
for f in sys.argv[2:]:
    ver, top, footer = fbxbin.read(f)
    fbxbin.write(sys.argv[1], ver, top, footer)
    a = open(f, 'rb').read(); b = open(sys.argv[1], 'rb').read()
    print(os.path.basename(f), 'identical' if a == b else 'DIFF len %d vs %d first %d' % (len(a), len(b), next((i for i in range(min(len(a), len(b))) if a[i] != b[i]), -1)))
