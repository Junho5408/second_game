"""fetch_audio.py OUT_DIR

Downloads the OpenGameArt CC0 source files of the Origami sound set (ORIGAMI-030) into OUT_DIR:
  OUT_DIR/dl/<file>            every download as fetched (zip or wav)
  OUT_DIR/ex/<name>/...        each zip extracted into its own folder (names below)
  OUT_DIR/pages/<page>.html    the OpenGameArt page of every source (licence evidence, scratch only)

Downloads are untrusted data: OUT_DIR must be a new, empty folder outside the repository. Nothing downloaded is ever
executed; zips are checked for absolute / '..' member paths before extraction. Run with `python3 -I`.
Every download is pinned (byte size + SHA-256, fetched 2026-11-29): a mismatch stops the script before anything is
written or extracted, so a file replaced upstream cannot silently change the rebuilt sounds. OUT_DIR must not exist
or be empty.
"""
import hashlib
import os
import sys
import urllib.request
import zipfile

FILES = "https://opengameart.org/sites/default/files/"
PAGES = "https://opengameart.org/content/"
UA = {"User-Agent": "Mozilla/5.0 asset-fetch"}

# (download file name, extract folder or None for a plain wav, bytes, sha256)
DOWNLOADS = [
    ("RPGsounds_Kenney.zip", "RPGsounds_Kenney", 690952,
     "3ae398ad63e293f9c450bda22d5d81c3af69c74df66fc1400f33c012c0bbc231"),
    ("80-CC0-RPG-SFX_0.zip", "80-CC0-RPG-SFX_0", 1845114,
     "1c2f06ff4e8563b5b8b745b23cf213c1474142a69bb82bd8f5e10d9b3f7a7bbd"),
    ("100-CC0-SFX_0.zip", "100-CC0-SFX_0", 2921904,
     "a5c135878c132f1c59cca54e60061c296cd0ac27ad031ca2c41b8cd5cab3c706"),
    ("sounds_6.zip", "sounds_6", 974191,
     "aa1889414310c7cfdd8dc291c19d4e4fc21ec987e9238b0d961fb72449c263a4"),
    ("book_flips_-_starninjas.zip", "book_flips_-_starninjas", 136291,
     "0ff49c3677ea0e64544aeda3a0aa2ce71ee5d42b266da9e54421252a5ca5f20f"),
    ("MoreSounds.zip", "MoreSounds", 14937403,
     "9428c1437137d9ea06ba94e13da12488d4c57990a1c32d83db9e7707e69fb3af"),
    ("legit_audio_-_the_shop_free_sfx_wav.zip", "shop", 19385775,
     "87d49c4431fdf5647f3c434455b3bcd402fc757f97f2640b2ef84e2e5db9d86e"),
    ("snd_use_map.wav", None, 584198,
     "7813465b02f279cb268c80b64ad15ec3749edf7e080c2c219e6fcd971580af10"),
    ("bell_ding2.wav", None, 254020,
     "e4a764a1e0a6284f5a5ec80caf3d44c76d3ff8db17ddab8b42abb6b143e83529"),
    ("fire.wav", None, 10324410,
     "85ca0cc60d0c037fff8b185e31ad1fcdbda6ce45eee17c3ee1318d1b8f59e330"),
    ("wind%20background%20noise%202.wav", None, 15708766,
     "9f1fd5c8b37949e6889a7f6acbd822f66e0ab4e918d72bda58d8d8c2c7e85a80"),
]

SOURCE_PAGES = [
    "50-rpg-sound-effects", "80-cc0-rpg-sfx", "100-cc0-sfx", "various-paper-sound-effects", "10-book-page-flips",
    "202-more-sound-effects", "the-shop", "opening-and-closing-a-map-sounds", "bell-dingschimes",
    "fireplace-sound-loop", "mild-wind-background-noise",
]


def get(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=300) as r:
        return r.read()


def main(out):
    if os.path.exists(out) and os.listdir(out):
        raise SystemExit(f"refusing a non-empty output folder: {out}")
    for sub in ("dl", "ex", "pages"):
        os.makedirs(os.path.join(out, sub), exist_ok=True)
    for page in SOURCE_PAGES:
        open(os.path.join(out, "pages", page + ".html"), "wb").write(get(PAGES + page))
    for name, folder, size, sha in DOWNLOADS:
        data = get(FILES + name)
        digest = hashlib.sha256(data).hexdigest()
        if len(data) != size or digest != sha:
            raise SystemExit(f"{name}: got {len(data)} B sha256 {digest}, expected {size} B {sha}")
        path = os.path.join(out, "dl", urllib.request.unquote(name))
        open(path, "wb").write(data)
        print(name, len(data))
        if folder:
            with zipfile.ZipFile(path) as z:
                for member in z.namelist():
                    if member.startswith("/") or ".." in member.split("/"):
                        raise SystemExit("unsafe zip member: " + member)
                z.extractall(os.path.join(out, "ex", folder))


if __name__ == "__main__":
    main(sys.argv[1])
