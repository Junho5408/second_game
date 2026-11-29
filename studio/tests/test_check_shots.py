import json

import pytest

from conftest import run_script

PIL = pytest.importorskip("PIL")
from PIL import Image, ImageDraw  # noqa: E402

import check_shots  # noqa: E402

W, H = 320, 180


def solid(path, rgb):
    Image.new("RGB", (W, H), rgb).save(path)


def vignetted(path, centre=150, corner=20):
    """Bright centre, dark border: vignette ratio well below 0.8, mean inside the band."""
    im = Image.new("RGB", (W, H), (corner,) * 3)
    d = ImageDraw.Draw(im)
    d.ellipse((W * 0.2, H * 0.15, W * 0.8, H * 0.85), fill=(centre,) * 3)
    im.save(path)


def test_metrics_of_a_solid_grey_image(tmp_path):
    p = tmp_path / "a.png"
    solid(p, (128, 128, 128))
    m = check_shots.measure(p)
    assert m["width"] == W and m["height"] == H
    assert m["mean"] == pytest.approx(128 / 255, abs=0.005)
    assert m["vignette"] == pytest.approx(1.0, abs=0.01)
    assert m["magenta"] == 0.0
    assert m["std"] < check_shots.BLANK_STD


def test_luma_uses_rec709_weights(tmp_path):
    p = tmp_path / "g.png"
    solid(p, (0, 255, 0))
    assert check_shots.measure(p)["mean"] == pytest.approx(0.7152, abs=0.005)


def test_magenta_share_counts_only_missing_shader_pink(tmp_path):
    p = tmp_path / "m.png"
    im = Image.new("RGB", (W, H), (60, 50, 40))
    ImageDraw.Draw(im).rectangle((0, 0, W // 10 - 1, H - 1), fill=(255, 0, 255))   # 10 % of the columns
    ImageDraw.Draw(im).rectangle((W // 2, 0, W // 2 + 9, H - 1), fill=(200, 0, 200))  # not > 200 -> not counted
    im.save(p)
    m = check_shots.measure(p)
    assert m["magenta"] == pytest.approx(0.10, abs=0.002)
    assert any("magenta" in w for w in check_shots.warnings_for("x", m))


def test_vignetted_image_passes_every_check(tmp_path):
    p = tmp_path / "desk.png"
    vignetted(p)
    m = check_shots.measure(p)
    assert m["vignette"] < 0.5
    assert check_shots.MEAN_MIN <= m["mean"] <= check_shots.MEAN_MAX
    assert check_shots.warnings_for("desk", m) == []


def test_thresholds_produce_warnings(tmp_path):
    bright = tmp_path / "bright.png"
    solid(bright, (240, 240, 240))
    w = check_shots.warnings_for("bright", check_shots.measure(bright))
    assert any("mean" in x for x in w) and any("vignette" in x for x in w) and "blank image" in w

    dark = tmp_path / "dark.png"
    solid(dark, (5, 5, 5))
    assert any("mean" in x for x in check_shots.warnings_for("dark", check_shots.measure(dark)))


def test_seated_shot_checks_the_paper_area(tmp_path):
    p = tmp_path / "seated.png"
    vignetted(p, centre=60, corner=10)   # centre 30 % box ~0.23 < 0.30
    m = check_shots.measure(p)
    assert any("paper" in w for w in check_shots.warnings_for("seated", m))
    assert not any("paper" in w for w in check_shots.warnings_for("desk", m)), "paper rule only for seated shots"
    q = tmp_path / "seated_ok.png"
    vignetted(q, centre=200, corner=10)
    assert not any("paper" in w for w in check_shots.warnings_for("seated", check_shots.measure(q)))


def test_pairs_post_with_nopost_and_rt_variants(tmp_path):
    vignetted(tmp_path / "desk.png")
    solid(tmp_path / "desk_nopost.png", (120, 120, 120))
    vignetted(tmp_path / "desk_rt.png")
    solid(tmp_path / "desk_nopost_rt.png", (120, 120, 120))
    r = check_shots.check_dir(tmp_path)
    pairs = {(p["post"], p["nopost"]): p for p in r["pairs"]}
    assert set(pairs) == {("desk", "desk_nopost"), ("desk_rt", "desk_nopost_rt")}
    assert all(p["vignette_visible"] for p in pairs.values())


def test_cli_is_report_only_by_default_and_writes_summary_json_and_sheet(tmp_path):
    shots = tmp_path / "player"
    shots.mkdir()
    solid(shots / "door.png", (250, 250, 250))   # several warnings
    vignetted(shots / "desk.png")
    (shots / "shots.json").write_text(json.dumps({"status": "ok", "device": "Direct3D11",
                                                  "deviceName": "Microsoft Basic Render Driver", "colorSpace": "Linear"}))
    summary = tmp_path / "summary.md"
    summary.write_text("# before\n")
    out_json = tmp_path / "metrics.json"
    sheet = tmp_path / "sheet" / "contact.png"
    r = run_script("check_shots.py", shots, tmp_path / "missing", "--summary", summary, "--json", out_json,
                   "--contact-sheet", sheet)
    assert r.returncode == 0, r.stderr
    text = summary.read_text()
    assert text.startswith("# before\n"), "appends to the step summary"
    assert "report-only" in text and "| door |" in text and "| desk |" in text
    assert "Direct3D11" in text and "Microsoft Basic Render Driver" in text
    assert "_folder missing_" in text
    data = json.loads(out_json.read_text())
    assert [s["name"] for s in data[0]["shots"]] == ["desk", "door"]
    assert data[1]["exists"] is False
    with Image.open(sheet) as im:
        assert im.size[0] == 4 * 320


def test_cli_strict_fails_on_warnings(tmp_path):
    solid(tmp_path / "door.png", (250, 250, 250))
    assert run_script("check_shots.py", tmp_path, "--strict").returncode == 1
    clean = tmp_path / "clean"
    clean.mkdir()
    vignetted(clean / "desk.png")
    assert run_script("check_shots.py", clean, "--strict").returncode == 0


def test_cli_without_any_png_exits_2(tmp_path):
    (tmp_path / "empty").mkdir()
    r = run_script("check_shots.py", tmp_path / "empty", tmp_path / "missing")
    assert r.returncode == 2
    assert run_script("check_shots.py").returncode == 2


def test_games_with_tour_lists_only_games_with_a_shot_tour(tmp_path):
    for g in ("Alpha", "Beta", "Gamma"):
        (tmp_path / "Games" / g / "Unity" / "Assets" / "Game").mkdir(parents=True)
    tour = tmp_path / "Games" / "Beta" / "Unity" / "Assets" / "Game" / "Scripts" / "Systems"
    tour.mkdir(parents=True)
    (tour / "ShotTour.cs").write_text("// tour")
    r = run_script("check_shots.py", "--games-with-tour", '["Alpha", "Beta", "Nope"]', env_root=tmp_path)
    assert r.returncode == 0, r.stderr
    assert json.loads(r.stdout) == ["Beta"]
    assert json.loads(run_script("check_shots.py", "--games-with-tour", "[]", env_root=tmp_path).stdout) == []
    assert run_script("check_shots.py", "--games-with-tour", "{bad", env_root=tmp_path).returncode == 2
