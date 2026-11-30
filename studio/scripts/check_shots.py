#!/usr/bin/env python3
"""Pixel sanity report for CI screenshots (ORIGAMI-022; Games/Origami/Docs/research/2026-11-29-artdir-plan.md, -critique.md B5).

Usage:
  check_shots.py [--summary FILE] [--json FILE] [--contact-sheet FILE] [--strict] DIR [DIR ...]
  check_shots.py --games-with-tour JSON_ARRAY

Image mode reads every *.png in each DIR (not recursive) and the tour's shots.json if present, and prints a Markdown report
(also appended to --summary, e.g. $GITHUB_STEP_SUMMARY). Metrics use the Rec. 709 luma of the 8-bit sRGB values / 255:
  mean      mean luma of the whole image
  vignette  mean of the four 10 % corner patches / mean of the central 20 % box
  paper     mean of the central 30 % box (only for shots whose name contains "seated")
  magenta   share of pixels with R>200, G<60, B>200 (a missing shader renders magenta)
Checks (warnings): magenta > 5 %, mean outside 0.06-0.35, vignette > 0.8, seated paper < 0.30, blank image (stddev < 0.005).
A shot "X_nopost" (or "X_nopost_rt") is compared with "X" (or "X_rt"): vignette ratio and mean brightness difference.

Per-shot exemptions (ORIGAMI-058): VIGNETTE_EXEMPT below lists shot names (exact file stem, no suffix matching) whose
composition puts a dark object in the centre box on purpose, so "corners darker than centre" cannot hold. Only the
vignette check is skipped for them (the report shows "(exempt)" after the value); every other check still applies. Add an entry
only with a reason and a DECISIONS.md note of the owning game.

Missing DIR (ORIGAMI-058): reported as "folder missing" in the report and on stderr. With --strict a missing DIR is an
error (exit 2). Report-only: exit 0 if every DIR is missing (nothing to check; the upstream failure is reported by the
step that should have produced the folder). Parent folders of --json / --contact-sheet are created as needed.

Exit codes: 0 = report written (warnings are report-only by default), 1 = warnings with --strict (from ORIGAMI-026),
2 = no PNG found in the existing DIRs, a missing DIR with --strict, an output file that cannot be written, or usage error.

--games-with-tour prints the subset of the given game names whose Unity project has a ShotTour.cs under Assets/
(the workflow's screenshot matrix). Needs no Pillow.
"""
import argparse
import json
import sys
from pathlib import Path

from studio_common import repo_root

MAGENTA_MAX = 0.05
MEAN_MIN, MEAN_MAX = 0.06, 0.35
VIGNETTE_MAX = 0.8
PAPER_MIN = 0.30
BLANK_STD = 0.005
LUMA = (0.2126, 0.7152, 0.0722, 0)

# Shot name (exact stem) -> reason. Skips only the vignette check for that shot; see the module docstring.
VIGNETTE_EXEMPT = {
    # Origami (ORIGAMI-054/058): the boss phase-1 pose looks straight at the dark night window pane, which fills the
    # centre box while the lamp-lit wall fills the corners (CI run 46405288765: vignette 1.66). Visually checked readable.
    "boss_window": "Origami: centre is the dark window pane by design",
}


def games_with_tour(games, root=None):
    root = Path(root) if root else repo_root()
    out = []
    for g in games:
        assets = root / "Games" / g / "Unity" / "Assets"
        if assets.is_dir() and any(assets.rglob("ShotTour.cs")):
            out.append(g)
    return out


def _box(img, fx, fy, fw, fh):
    w, h = img.size
    x0, y0 = int(round(w * fx)), int(round(h * fy))
    x1, y1 = max(x0 + 1, int(round(w * (fx + fw)))), max(y0 + 1, int(round(h * (fy + fh))))
    return x0, y0, min(x1, w), min(y1, h)


def _mean(luma, box):
    from PIL import ImageStat
    return ImageStat.Stat(luma.crop(box)).mean[0] / 255.0


def measure(path):
    """Metrics of one image (dict)."""
    from PIL import Image, ImageChops, ImageStat
    with Image.open(path) as im:
        rgb = im.convert("RGB")
    luma = rgb.convert("L", LUMA)
    st = ImageStat.Stat(luma)
    corners = [
        _box(luma, 0.0, 0.0, 0.1, 0.1), _box(luma, 0.9, 0.0, 0.1, 0.1),
        _box(luma, 0.0, 0.9, 0.1, 0.1), _box(luma, 0.9, 0.9, 0.1, 0.1),
    ]
    corner = sum(_mean(luma, b) for b in corners) / 4.0
    centre = _mean(luma, _box(luma, 0.4, 0.4, 0.2, 0.2))
    paper = _mean(luma, _box(luma, 0.35, 0.35, 0.3, 0.3))
    r, g, b = rgb.split()
    mask = ImageChops.multiply(
        ImageChops.multiply(r.point(lambda v: 255 if v > 200 else 0), g.point(lambda v: 255 if v < 60 else 0)),
        b.point(lambda v: 255 if v > 200 else 0))
    magenta = mask.histogram()[255] / float(rgb.size[0] * rgb.size[1])
    return {
        "width": rgb.size[0], "height": rgb.size[1],
        "mean": st.mean[0] / 255.0, "std": st.stddev[0] / 255.0,
        "corner": corner, "centre": centre, "vignette": corner / centre if centre > 1e-4 else 0.0,
        "paper": paper, "magenta": magenta,
    }


def warnings_for(name, m):
    w = []
    if m["magenta"] > MAGENTA_MAX:
        w.append(f"magenta {m['magenta']:.1%} > {MAGENTA_MAX:.0%}")
    if not (MEAN_MIN <= m["mean"] <= MEAN_MAX):
        w.append(f"mean {m['mean']:.3f} outside {MEAN_MIN}-{MEAN_MAX}")
    if m["vignette"] > VIGNETTE_MAX and name not in VIGNETTE_EXEMPT:
        w.append(f"vignette {m['vignette']:.2f} > {VIGNETTE_MAX}")
    if "seated" in name and m["paper"] < PAPER_MIN:
        w.append(f"paper {m['paper']:.3f} < {PAPER_MIN}")
    if m["std"] < BLANK_STD:
        w.append("blank image")
    return w


def _pair_base(stem):
    """'desk_nopost' -> 'desk', 'desk_nopost_rt' -> 'desk_rt', else None."""
    if stem.endswith("_nopost"):
        return stem[: -len("_nopost")]
    if stem.endswith("_nopost_rt"):
        return stem[: -len("_nopost_rt")] + "_rt"
    return None


def check_dir(d):
    d = Path(d)
    result = {"dir": str(d), "exists": d.is_dir(), "tour": None, "shots": [], "pairs": []}
    if not d.is_dir():
        return result
    tour = d / "shots.json"
    if tour.is_file():
        try:
            result["tour"] = json.loads(tour.read_text(encoding="utf-8-sig"))
        except (OSError, ValueError) as e:
            result["tour"] = {"status": f"unreadable shots.json: {e}"}
    by_stem = {}
    for p in sorted(d.glob("*.png")):
        m = measure(p)
        entry = {"name": p.stem, "file": p.name, **m, "warnings": warnings_for(p.stem, m)}
        result["shots"].append(entry)
        by_stem[p.stem] = entry
    for stem, entry in by_stem.items():
        base = _pair_base(stem)
        if base and base in by_stem:
            b = by_stem[base]
            result["pairs"].append({
                "post": base, "nopost": stem,
                "vignette_post": b["vignette"], "vignette_nopost": entry["vignette"],
                "mean_post": b["mean"], "mean_nopost": entry["mean"],
                "vignette_visible": b["vignette"] < entry["vignette"] - 0.03,
            })
    return result


def render_markdown(results, strict):
    out = ["## Screenshot check" + (" (strict)" if strict else " (report-only)"), ""]
    for r in results:
        out.append(f"### `{r['dir']}`")
        if not r["exists"]:
            out += ["", "_folder missing_", ""]
            continue
        t = r["tour"]
        if t:
            keys = ["status", "exitCode", "device", "deviceName", "deviceVersion", "colorSpace", "hdr", "ppLayer",
                    "ppResources", "uberSupported", "bloomShaderSupported", "antialiasing", "screenWidth", "screenHeight", "seconds"]
            out.append("")
            out.append("Tour: " + ", ".join(f"{k}=`{t.get(k)}`" for k in keys if k in t))
            if t.get("error"):
                out.append(f"Tour error: `{str(t['error']).splitlines()[0]}`")
        out += ["", "| shot | size | mean | vignette | paper | magenta | warnings |", "|---|---|---|---|---|---|---|"]
        for s in r["shots"]:
            paper = f"{s['paper']:.3f}" if "seated" in s["name"] else "-"
            vig = f"{s['vignette']:.2f}" + (" (exempt)" if s["name"] in VIGNETTE_EXEMPT else "")
            out.append(f"| {s['name']} | {s['width']}x{s['height']} | {s['mean']:.3f} | {vig} | {paper} | "
                       f"{s['magenta']:.1%} | {'; '.join(s['warnings']) or 'ok'} |")
        if not r["shots"]:
            out.append("| _no PNG_ | | | | | | |")
        if r["pairs"]:
            out += ["", "| post vs nopost | vignette post / nopost | mean post / nopost | vignette visible |", "|---|---|---|---|"]
            for p in r["pairs"]:
                out.append(f"| {p['post']} / {p['nopost']} | {p['vignette_post']:.2f} / {p['vignette_nopost']:.2f} | "
                           f"{p['mean_post']:.3f} / {p['mean_nopost']:.3f} | {'yes' if p['vignette_visible'] else 'NO'} |")
        out.append("")
    return "\n".join(out) + "\n"


def contact_sheet(results, path, thumb=(320, 180), cols=4):
    from PIL import Image, ImageDraw
    items = [(Path(r["dir"]) / s["file"], f"{Path(r['dir']).name}/{s['name']}") for r in results for s in r["shots"]]
    if not items:
        return False
    rows = (len(items) + cols - 1) // cols
    label_h = 16
    sheet = Image.new("RGB", (cols * thumb[0], rows * (thumb[1] + label_h)), (24, 24, 24))
    draw = ImageDraw.Draw(sheet)
    for i, (p, label) in enumerate(items):
        x, y = (i % cols) * thumb[0], (i // cols) * (thumb[1] + label_h)
        with Image.open(p) as im:
            t = im.convert("RGB")
            t.thumbnail(thumb)
        sheet.paste(t, (x, y + label_h))
        draw.text((x + 4, y + 2), label, fill=(230, 230, 230))
    Path(path).parent.mkdir(parents=True, exist_ok=True)
    sheet.save(path)
    return True


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("dirs", nargs="*")
    ap.add_argument("--summary")
    ap.add_argument("--json", dest="json_out")
    ap.add_argument("--contact-sheet")
    ap.add_argument("--strict", action="store_true")
    ap.add_argument("--games-with-tour", metavar="JSON_ARRAY")
    a = ap.parse_args(argv)

    if a.games_with_tour is not None:
        try:
            games = json.loads(a.games_with_tour)
        except ValueError:
            print("--games-with-tour needs a JSON array", file=sys.stderr)
            return 2
        if not isinstance(games, list) or not all(isinstance(g, str) for g in games):
            print("--games-with-tour needs a JSON array of names", file=sys.stderr)
            return 2
        print(json.dumps(games_with_tour(games)))
        return 0

    if not a.dirs:
        ap.print_usage(sys.stderr)
        return 2
    results = [check_dir(d) for d in a.dirs]
    md = render_markdown(results, a.strict)
    sys.stdout.write(md)
    try:
        if a.summary:
            with open(a.summary, "a", encoding="utf-8") as f:
                f.write(md)
        if a.json_out:
            Path(a.json_out).parent.mkdir(parents=True, exist_ok=True)
            Path(a.json_out).write_text(json.dumps(results, indent=2), encoding="utf-8")
        if a.contact_sheet:
            contact_sheet(results, a.contact_sheet)
    except OSError as e:
        print(f"cannot write output: {e}", file=sys.stderr)
        return 2
    missing = [r["dir"] for r in results if not r["exists"]]
    for d in missing:
        print(f"shots folder missing: {d}", file=sys.stderr)
    if missing and a.strict:
        return 2
    if len(missing) == len(results):
        return 0
    if not any(r["shots"] for r in results):
        print("no PNG found", file=sys.stderr)
        return 2
    if a.strict and any(s["warnings"] for r in results for s in r["shots"]):
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
