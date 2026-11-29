import json, sys, os, urllib.request
UA = {"User-Agent": "Mozilla/5.0 asset-fetch"}
api, out = sys.argv[1], sys.argv[2]
ids = sys.argv[3:]
for pid in ids:
    d = json.load(open(os.path.join(api, f"files_{pid}.json")))
    dest = os.path.join(out, pid); os.makedirs(dest, exist_ok=True)
    urls = []
    if "fbx" in d: urls.append(d["fbx"]["1k"]["fbx"]["url"])
    for k, v in d.items():
        if k in ("fbx", "blend", "gltf", "usd", "mtlx"): continue
        lk = k.lower()
        if any(x in lk for x in ("nor_dx", "arm", "ao", "displacement", "bump", "spec")) : continue
        e = v.get("1k", {}).get("jpg") or v.get("1k", {}).get("png")
        if e: urls.append(e["url"])
    for u in urls:
        fn = os.path.join(dest, u.rsplit("/", 1)[1])
        req = urllib.request.Request(u, headers=UA)
        with urllib.request.urlopen(req) as r, open(fn, "wb") as f: f.write(r.read())
        print(pid, os.path.basename(fn), os.path.getsize(fn))
