"""fetch_audio.py OUT_DIR

Downloads the OpenGameArt CC0 source files of the Origami sound set (ORIGAMI-030) into OUT_DIR:
  OUT_DIR/dl/<file>            every download as fetched (zip or wav)
  OUT_DIR/ex/<name>/...        each zip extracted into its own folder (names below)
  OUT_DIR/pages/<page>.html    the OpenGameArt page of every source (licence evidence, scratch only)

Downloads are untrusted data: OUT_DIR must be a new, empty folder outside the repository. Nothing downloaded is ever
executed; zips are checked for absolute / '..' member paths before extraction. Run with `python3 -I`.
"""
import os
import sys
import urllib.request
import zipfile

FILES = "https://opengameart.org/sites/default/files/"
PAGES = "https://opengameart.org/content/"
UA = {"User-Agent": "Mozilla/5.0 asset-fetch"}

# (download file name, extract folder or None for a plain wav)
DOWNLOADS = [
    ("RPGsounds_Kenney.zip", "RPGsounds_Kenney"),
    ("80-CC0-RPG-SFX_0.zip", "80-CC0-RPG-SFX_0"),
    ("100-CC0-SFX_0.zip", "100-CC0-SFX_0"),
    ("sounds_6.zip", "sounds_6"),
    ("book_flips_-_starninjas.zip", "book_flips_-_starninjas"),
    ("MoreSounds.zip", "MoreSounds"),
    ("legit_audio_-_the_shop_free_sfx_wav.zip", "shop"),
    ("snd_use_map.wav", None),
    ("snd_close_map.wav", None),
    ("bell_ding2.wav", None),
    ("fire.wav", None),
    ("wind%20background%20noise%202.wav", None),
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
    for sub in ("dl", "ex", "pages"):
        os.makedirs(os.path.join(out, sub), exist_ok=True)
    for page in SOURCE_PAGES:
        open(os.path.join(out, "pages", page + ".html"), "wb").write(get(PAGES + page))
    for name, folder in DOWNLOADS:
        data = get(FILES + name)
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
